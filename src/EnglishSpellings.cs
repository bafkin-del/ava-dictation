using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  // A second pass may translate parts of the sentence. Only offer sound-aligned spans.
  internal static class EnglishSpellings {
    static readonly Lazy<Dictionary<string,string>> lexicon=new Lazy<Dictionary<string,string>>(Load);
    static readonly HashSet<string> Ignore=new HashSet<string>(
      "a an the from they what that when there very this some have will them would your want good with think make been should know first really about their".Split(' '));
    static readonly HashSet<string> PersianStop=new HashSet<string>("و هم به با رو یه یا که از برای توی را می در این اون من ما میشه باید".Split(' '));
    static Dictionary<string,string> Load(){
      var phones="B CH D DH F G HH JH K L M N NG P R S SH T TH V W Z ZH Y AA AE AH AO AW AY EH ER EY IH IY OW OY UH UW".Split(' ');
      var sounds="b c d z f g h j k l m n ng p r s S t s v v z Z I A a e A aU AI e er eI i I U UI u U".Split(' ');
      var lookup=phones.Zip(sounds,(p,s)=>new{p,s}).ToDictionary(k=>k.p,k=>k.s);
      var entries=new Dictionary<string,string>(StringComparer.Ordinal);
      foreach(var line in File.ReadLines(TinySpeech.Verify("cmudict.dict"))){
        var tokens=line.Split(' ');
        if(tokens.Length<2||tokens[0].Any(c=>c<'a'||c>'z'))continue;
        var spoken=new StringBuilder();
        for(int i=1;i<tokens.Length;i++){
          if(tokens[i].StartsWith("#",StringComparison.Ordinal))break;
          string part;
          if(lookup.TryGetValue(tokens[i].TrimEnd('0','1','2'),out part))spoken.Append(part);
        }
        if(spoken.Length>0)entries[tokens[0]]=spoken.ToString();
      }
      return entries;
    }
    static string Sounds(string text){
      const string letters="بتثجچحخدذرزژسشصضطظغفقکگلمنهپاآأإعءیيو";
      const string symbols="btsjchxdzrzZsSsztzqfqkglmnhpAAAAAAIIU";
      var value=new StringBuilder();
      foreach(char c in text){
        int i=letters.IndexOf(c);
        if(i<0)return "";
        value.Append(symbols[i]);
      }
      return value.ToString();
    }
    static double Distance(string a,string b){
      var prev=new double[a.Length+1];var next=new double[prev.Length];
      for(int j=0;j<a.Length;j++)prev[j+1]=prev[j]+("AIU".Contains(a[j])?.25:.92);
      foreach(char y in b){
        double skip="aeiu".Contains(y)?.06:"AIU".Contains(y)?.29:.95;
        next[0]=prev[0]+skip;
        for(int j=0;j<a.Length;j++){
          char x=a[j];
          double cost=x==y?0:(x=='U'&&y=='v'||"AIU".Contains(x)&&"aeiu".Contains(y))?.15:
            (x=='A'&&"IU".Contains(y)||x=='I'&&y=='U'||y=='A'&&x=='U')?.3:
            ("zsjSZ".Contains(x)&&"zsjSZ".Contains(y)||x=='h'&&"aeiu".Contains(y))?.47:1;
          next[j+1]=Math.Min(prev[j]+cost,Math.Min(prev[j+1]+skip,next[j]+("AIU".Contains(x)?.26:.96)));
        }
        var tmp=prev;prev=next;next=tmp;
      }
      return prev[a.Length]/Math.Max(a.Length,b.Length);
    }
    sealed class Hit {
      internal int Left,Right,From,To;
      internal string Word;
      internal double Cost;
    }
    internal static List<Suggestion> Find(string original,string english,CancellationToken cancel){
      var results=new List<Suggestion>();
      if(String.IsNullOrWhiteSpace(english)||original.Length>3500)return results;
      var source=Regex.Matches(original,@"[\p{L}\p{M}\p{N}_‌]+").Cast<Match>().ToArray();
      var words=Regex.Matches(english.ToLowerInvariant(),@"[a-z]+").Cast<Match>().Select(m=>m.Value).Take(100).ToArray();
      if(source.Length>140)return results;
      var hit=new List<Hit>();
      var sounds=source.Select(m=>PersianStop.Contains(m.Value)?"":Sounds(m.Value)).ToArray();
      for(int i=0;i<words.Length;i++){
        cancel.ThrowIfCancellationRequested();
        string pronunciation="",target="";
        for(int k=i;k<Math.Min(i+3,words.Length);k++){
          string sound;
          if(!lexicon.Value.TryGetValue(words[k],out sound))break;
          target+=(k==i?"":" ")+words[k];pronunciation+=sound;
          if(target.Length<4||pronunciation.Length<3||Ignore.Contains(words[i])||Ignore.Contains(words[k]))continue;
          for(int j=0;j<source.Length;j++){
            string typed="";
            for(int l=j;l<Math.Min(j+3,source.Length);l++){
              if(sounds[l].Length==0)break;
              if(l>j&&original.Substring(source[l-1].Index+source[l-1].Length,source[l].Index-source[l-1].Index-source[l-1].Length).Any(c=>c!=' '))break;
              typed+=sounds[l];
              if(typed.Length<3||typed.Length>pronunciation.Length*1.3||typed.Length<pronunciation.Length*.48)continue;
              double distance=Distance(typed,pronunciation);
              if(distance<=.12&&(typed.Length>3||distance<.1))
                hit.Add(new Hit{Cost=distance-.012*typed.Length,Left=j,Right=l,From=i,To=k,Word=target});
            }
          }
        }
      }
      var used=new HashSet<int>();var matched=new HashSet<int>();
      foreach(var h in hit.OrderBy(v=>v.Cost).ThenBy(v=>v.Left).ThenBy(v=>v.Right)){
        var left=Enumerable.Range(h.Left,h.Right-h.Left+1);
        var right=Enumerable.Range(h.From,h.To-h.From+1);
        if(left.Any(used.Contains)||right.Any(matched.Contains))continue;
        used.UnionWith(left);matched.UnionWith(right);
        int start=source[h.Left].Index,length=source[h.Right].Index+source[h.Right].Length-start;
        results.Add(new Suggestion{Start=start,Length=length,Original=original.Substring(start,length),Options=new[]{h.Word},Kind="speech"});
      }
      return results.OrderBy(item=>item.Start).ToList();
    }
  }

  internal sealed partial class PreviewForm {
    internal void KeepOtherSpellings(Suggestion applied,List<Suggestion> proposals,int delta){
      var keep=new List<Suggestion>();
      foreach(var item in proposals){
        if(item.Start+item.Length<=applied.Start)keep.Add(item);
        else if(item.Start>=applied.Start+applied.Length)keep.Add(new Suggestion{Start=item.Start+delta,Length=item.Length,Original=item.Original,Options=item.Options,Kind=item.Kind});
      }
      spokenSuggestions=keep;
    }
    CancellationTokenSource spellingPass;
    List<Suggestion> spokenSuggestions=new List<Suggestion>();
    void CancelEnglishPass(){if(spellingPass!=null)spellingPass.Cancel();}
    internal void OfferEnglishPass(byte[] wav){
      var command=new ToolStripMenuItem(Ui.T("Find English spellings · offline","یافتن املای انگلیسی • آفلاین"));
      noteMenu.Items.Insert(2,command);
      OfferWordingCheck(command);
      VisibleChanged+=(s,e)=>{if(!Visible)CancelEnglishPass();};
      command.Click+=async(s,e)=>{
        if(spellingPass!=null){CancelEnglishPass();return;}
        string text=Editor.Text,caption=command.Text;
        if(text.Length>3500||wav.Length>32000*45+44){
          hint.Text=Ui.T("Use a short recording for this check.","برای این بررسی از ضبط کوتاه استفاده کنید.");return;
        }
        int revision=textRevision;
        using(var cancel=new CancellationTokenSource()){
          var wording=noteMenu.Items["CheckMixedWording"];
          if(wording!=null)wording.Enabled=false;
          spellingPass=cancel;command.Text=Ui.T("Cancel English check","لغو بررسی انگلیسی");
          hint.Text=Ui.T("Checking English spellings locally…","بررسی محلی املای انگلیسی…");
          try{
            var heard=await OfflineTranscriber.Run(wav,OfflineModels.All[0].Id,"",cancel.Token,true,null,null,OfflinePromptStyle.None);
            var matches=await Task.Run(()=>EnglishSpellings.Find(text,heard,cancel.Token),cancel.Token);
            if(IsDisposed||Disposing||cancel.IsCancellationRequested||!Visible||revision!=textRevision||Editor.Text!=text)return;
            spokenSuggestions=matches;spellingRevision++;RefreshSuggestions();
            hint.Text=matches.Count==0?Ui.T("No matching spellings.","املای مشابهی پیدا نشد."):
              Ui.T("Possible English words · review before changing","پیشنهاد واژه‌های انگلیسی • بررسی کنید");
          }catch(OperationCanceledException){if(!IsDisposed)hint.Text=Ui.T("Check canceled","بررسی لغو شد");}
          catch(Exception){if(!IsDisposed)hint.Text=Ui.T("English check unavailable. Your text is safe.","بررسی انگلیسی در دسترس نیست.");}
          finally{spellingPass=null;if(!IsDisposed&&!Disposing){command.Text=caption;if(wording!=null)wording.Enabled=true;}}
        }
      };
    }
  }
}
