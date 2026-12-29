using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class SuggestedSpellings {
    internal static Dictionary<string,string> Read(string pairs){
      return new SpellingBook(pairs).Active();
    }
    internal static Dictionary<string,string> ParsePage(string pairs){
      var dict=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
      if(pairs.Length>16000)throw new FormatException("Spelling list exceeds 16,000 characters.");
      foreach(string row in pairs.Split('\n')){
        if(String.IsNullOrWhiteSpace(row))continue;
        string[] pair=row.Trim().Split('=');
        if(pair.Length!=2||pair.Any(x=>String.IsNullOrWhiteSpace(x)||x.Length>90)||dict.ContainsKey(pair[0].Trim()))
          throw new FormatException(Ui.T("Use a unique word or phrase = spelling on each line.","هر عبارت فقط یک بار و به صورت عبارت = املا وارد شود."));
        dict.Add(pair[0].Trim(),pair[1].Trim());
      }
      return dict;
    }
    internal static List<Suggestion> Find(string text,string pairs){
      var result=new List<Suggestion>();
      if(String.IsNullOrEmpty(pairs))return result;
      var dict=Read(pairs);
      if(dict.Count==0)return result;
      var pattern=@"(?<![\p{L}\p{M}\p{N}_‌])(?:"+String.Join("|",dict.Keys.OrderByDescending(x=>x.Length).Select(Regex.Escape))+@")(?![\p{L}\p{M}\p{N}_‌])";
      foreach(Match m in Regex.Matches(text,pattern,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(350))){
        string value;
        if(dict.TryGetValue(m.Value,out value)&&m.Value!=value)
          result.Add(new Suggestion{Start=m.Index,Length=m.Length,Original=m.Value,Options=new[]{value},Kind="personal"});
        if(result.Count>=128)break;
      }
      return result;
    }
  }

  internal sealed class Playback : IDisposable {
    SoundPlayer player;
    MemoryStream stream;
    internal void Play(byte[] wave,int from=0,int to=Int32.MaxValue){
      Dispose();
      if(wave==null||wave.Length<=44)return;
      from=Math.Max(0,from)&~1;to=Math.Min(to,wave.Length-44)&~1;
      if(from>=to)return;
      var pcm=new byte[to-from];Buffer.BlockCopy(wave,44+from,pcm,0,pcm.Length);
      stream=new MemoryStream(Recorder.Wrap(pcm));
      player=new SoundPlayer(stream);player.Play();
    }
    public void Dispose(){
      if(player!=null){player.Stop();player.Dispose();player=null;}
      if(stream!=null){stream.Dispose();stream=null;}
    }
  }

  internal sealed partial class PreviewForm {
    private string personal="";
    private int spellingRevision;
    private readonly Playback audioPlayer=new Playback();
    private List<SpeechWord> candidate;
    private int comparedAt,changeIndex=-1;
    private readonly List<Suggestion> differences=new List<Suggestion>();
    internal void RefreshSpellings(string pairs){
      personal=pairs;spellingRevision++;
      suggestionTimer.Stop();suggestionTimer.Start();
    }
    private bool notesOnly;
    internal void NotesOnly(bool value){
      notesOnly=value;
      if(value)ExpandRibbon();
      insert.Enabled=copy.Enabled=!value&&!String.IsNullOrWhiteSpace(Editor.Text);
      insert.Text=value?Ui.T("Notes only","فقط یادداشت"):insert.Text;
      if(value)hint.Text=Ui.T("Export with Ctrl+S · Insertion off","ذخیره با Ctrl+S • درج غیرفعال");
    }
    internal void AttachSpeech(Task<List<SpeechWord>> other,byte[] wav,bool notes,Action<string> remember,string pairs){
      NotesOnly(notes);
      if(!String.IsNullOrEmpty(pairs))RefreshSpellings(pairs);
      noteMenu.Items.Add(Ui.T("Suggest selection next time…","پیشنهاد این عبارت در آینده…"),null,(s,e)=>remember(Editor.SelectedText));
      if(wav!=null){
        noteMenu.Items.Add(Ui.T("Play last recording","پخش آخرین ضبط"),null,(s,e)=>audioPlayer.Play(wav));
        noteMenu.Items.Add(Ui.T("Stop playback","توقف پخش"),null,(s,e)=>audioPlayer.Dispose());
        VisibleChanged+=(s,e)=>{if(!Visible)audioPlayer.Dispose();};
      }
      if(other==null)return;
      var show=new ToolStripMenuItem(Ui.T("Compare TinyASR…","مقایسه با تاینی…"));
      show.Click+=async(s,e)=>{
        show.Enabled=false;
        try{
          var words=await other;
          if(IsDisposed||!Visible)return;
          if(words==null||words.Count==0){MessageBox.Show(this,Ui.T("No second transcript is available. Your note is unchanged.","متن دوم در دسترس نیست."),"Ava");return;}
          CompareWords(words,wav);
        }finally{if(!IsDisposed)show.Enabled=true;}
      };
      noteMenu.Items.Add(show);
      LoadDifference(other);
    }
    private async void LoadDifference(Task<List<SpeechWord>> other){
      comparedAt=textRevision;
      var words=await other;
      if(IsDisposed||words==null||words.Count==0||textRevision!=comparedAt||draft.Edited)return;
      candidate=words;
      string text=Editor.Text;
      // The audio held by Auto describes only the most recent segment.
      int start=text.LastIndexOf('\n')+1;
      differences.AddRange(FindDifferences(text,start,SpeechWord.Render(words)));
      if(differences.Count>0)hint.Text=Ui.T("F8 · Compare speech results","مقایسهٔ تشخیص‌ها • F8");
    }
    internal static List<Suggestion> FindDifferences(string text,int start,string other){
      var left=Regex.Matches(text.Substring(start),@"\S+").Cast<Match>().ToArray();
      var right=Regex.Matches(other,@"\S+").Cast<Match>().ToArray();
      var changes=new List<Suggestion>();
      if((long)(left.Length+1)*(right.Length+1)>500000||left.Length==0)return changes;
      int[,] lcs=new int[left.Length+1,right.Length+1];
      for(int i=left.Length-1;i>=0;i--)for(int j=right.Length-1;j>=0;j--)
        lcs[i,j]=left[i].Value==right[j].Value?1+lcs[i+1,j+1]:Math.Max(lcs[i+1,j],lcs[i,j+1]);
      int a=0,b=0;
      while(a<left.Length||b<right.Length){
        if(a<left.Length&&b<right.Length&&left[a].Value==right[b].Value){a++;b++;continue;}
        int first=a,begin=b;
        while(a<left.Length||b<right.Length){
          if(a<left.Length&&b<right.Length&&left[a].Value==right[b].Value)break;
          if(b>=right.Length||a<left.Length&&lcs[a+1,b]>=lcs[a,b+1])a++;else b++;
        }
        // Include one common anchor for an insertion or deletion so the edit is reversible.
        if(first==a||begin==b){
          if(first>0&&begin>0){first--;begin--;}
          else if(a<left.Length&&b<right.Length){a++;b++;}
          else continue;
        }
        int pos=start+left[first].Index,end=start+left[a-1].Index+left[a-1].Length;
        string replacement=other.Substring(right[begin].Index,right[b-1].Index+right[b-1].Length-right[begin].Index);
        changes.Add(new Suggestion{Start=pos,Length=end-pos,Original=text.Substring(pos,end-pos),Options=new[]{replacement},Kind="alternative"});
      }
      return changes;
    }
    private bool NextDifference(bool reverse){
      if(candidate==null||comparedAt!=textRevision||differences.Count==0)return false;
      int total=differences.Count+uncertain.Count;
      changeIndex=reverse?(changeIndex<=0?total-1:changeIndex-1):(changeIndex+1)%total;
      if(changeIndex>=differences.Count){
        var span=uncertain[changeIndex-differences.Count];
        Editor.Select(span.Start,span.Length);hint.Text=Ui.T("Uncertain word","واژهٔ نامطمئن");
      }else{
        var item=differences[changeIndex];
        Editor.Select(item.Start,item.Length);hint.Text="TinyASR · "+item.Options[0]+"   ·   Ctrl+F8";
      }
      Editor.Focus();Editor.ScrollToCaret();return true;
    }
    private bool AcceptDifference(){
      if(comparedAt!=textRevision||changeIndex<0||changeIndex>=differences.Count)return false;
      var item=differences[changeIndex];
      return Editor.SelectionStart==item.Start&&Editor.SelectionLength==item.Length&&ApplySuggestion(item,item.Options[0],comparedAt);
    }
    private void CompareWords(List<SpeechWord> words,byte[] wav){
      using(var window=new Form{Text=Ui.T("Last recording · TinyASR","آخرین ضبط • تاینی"),ClientSize=new Size(542,339),Font=Ui.Face(10),BackColor=Ui.Paper,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
        var text=SpeechWord.Render(words);
        var box=new RichTextBox{ReadOnly=true,DetectUrls=false,Text=text,RightToLeft=TextDirection(text),Bounds=new Rectangle(18,18,506,245),Font=Ui.Face(12),HideSelection=false};
        var play=new Button{Text=Ui.T("Play selection","پخش انتخاب"),Bounds=new Rectangle(18,280,149,39)};
        var stop=new Button{Text=Ui.T("Stop","توقف"),Bounds=new Rectangle(177,280,95,39)};
        var close=new Button{Text=Ui.T("Close","بستن"),Bounds=new Rectangle(420,280,104,39),DialogResult=DialogResult.OK};
        play.Click+=(s,e)=>{
          int pos=0;double start=-1,end=0;
          foreach(var w in words){
            if(pos!=0&&!w.join)pos++;
            if(pos+w.text.Length>box.SelectionStart&&pos<box.SelectionStart+Math.Max(1,box.SelectionLength)){
              if(start<0)start=w.start;end=w.end;
            }
            pos+=w.text.Length;
          }
          if(start>=0)audioPlayer.Play(wav,(int)((start-.2)*32000),(int)((end+.3)*32000));
        };
        stop.Click+=(s,e)=>audioPlayer.Dispose();
        window.Controls.AddRange(new Control[]{box,play,stop,close});window.CancelButton=close;
        Ui.Skin(window);window.ShowDialog(this);audioPlayer.Dispose();
      }
    }
  }
}
