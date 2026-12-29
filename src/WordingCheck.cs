using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ava {
  // Compare words only. Each result points to its original span, never a rewritten note.
  internal static class WordingCheck {
    static readonly Regex Word=new Regex(@"[\p{L}\p{M}\p{N}]+",RegexOptions.CultureInvariant);
    static readonly Regex Persian=new Regex(@"[آ-ی]",RegexOptions.CultureInvariant);
    static readonly Regex Unsupported=new Regex(@"[^\p{L}\p{M}\p{N}\p{P}\s‌]|[<>@/\\]|https?[:.]|www\.",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex Sensitive=new Regex(@"^(?:\p{N}|نمی|نیست|ندار|نشد|نبود|نخور|نکن|نرو|نخواه|نه$|بدون$|هرگز$|هیچ$|منفی$|مثبت$|صفر$|یک$|دو$|سه$|چهار$|پنج$|شش$|هفت$|هشت$|نه$|ده$|صد$|هزار$|میلی|گرم$|واحد$|دوز$|لیتر$|درصد$|(?:no|not|never|none|cannot|without|negative|positive|don|won|isn|didn|wasn|shouldn|aren|zero|one|two|three|four|five|six|seven|eight|nine|ten|hundred|thousand|mg|ml|mcg|g|l|units?|dose|percent)$)",RegexOptions.CultureInvariant);
    static string Key(Match token){
      return token.Value.Normalize().ToLowerInvariant().Replace('ي','ی').Replace('ى','ی').Replace('ك','ک');
    }
    static Match[] Parse(string text){
      return Word.Matches(text).Cast<Match>().ToArray();
    }
    internal static string Input(string text){
      if(String.IsNullOrWhiteSpace(text)||text.Length>700||!Persian.IsMatch(text)||Unsupported.IsMatch(text))return "";
      var words=Parse(text);
      if(words.Length<3||words.Length>64||words.Any(w=>w.Length>48))return "";
      return String.Join(" ",words.Select(Key));
    }
    static bool Protected(Match m){
      return m.Value.Any(Char.IsDigit)||m.Value.Any(Char.IsUpper)||Sensitive.IsMatch(Key(m));
    }
    static bool PlainGap(string text,Match[] words,int start,int end){
      for(int k=start+1;k<end;k++){
        int pos=words[k-1].Index+words[k-1].Length;
        string gap=text.Substring(pos,words[k].Index-pos);
        if(gap!=" "&&gap!="‌")return false;
      }
      return true;
    }
    internal static List<Suggestion> Find(string text,string response){
      var list=new List<Suggestion>();
      if(Input(text)==""||String.IsNullOrWhiteSpace(response)||response.Length>850||
         Regex.IsMatch(response,@"[^\p{L}\p{M}\p{N} ‌]"))return list;
      var a=Parse(text);var b=Parse(response);
      int n=a.Length,m=b.Length;
      if(m<2||m>72||Math.Abs(n-m)>3||b.Any(w=>w.Length>40))return list;
      var ak=a.Select(Key).ToArray();var bk=b.Select(Key).ToArray();
      var lcs=new int[n+1,m+1];
      for(int i=n-1;i>=0;i--)for(int j=m-1;j>=0;j--)
        lcs[i,j]=ak[i]==bk[j]?1+lcs[i+1,j+1]:Math.Max(lcs[i+1,j],lcs[i,j+1]);
      // Reject broad rewrites even though each surviving span needs explicit approval.
      if(lcs[0,0]<Math.Max(2,Math.Max(n,m)-Math.Min(6,Math.Max(2,Math.Max(n,m)/3))))return list;
      int x=0,y=0;
      while(x<n||y<m){
        if(x<n&&y<m&&ak[x]==bk[y]){x++;y++;continue;}
        int start=x,other=y;
        while((x<n||y<m)&&!(x<n&&y<m&&ak[x]==bk[y])){
          if(y==m||(x<n&&lcs[x+1,y]>=lcs[x,y+1]))x++;
          else y++;
        }
        // Never suggest deleting or adding a word on its own. Reject a response
        // if it touches a number, a protected term, a capitalized name or a negation.
        if(a.Skip(start).Take(x-start).Any(Protected)||b.Skip(other).Take(y-other).Any(Protected))return new List<Suggestion>();
        if(start==x||other==y||x-start>3||y-other>3||!PlainGap(text,a,start,x))continue;
        int pos=a[start].Index,len=a[x-1].Index+a[x-1].Length-pos;
        string before=text.Substring(pos,len),after=String.Join(" ",bk.Skip(other).Take(y-other));
        if(len<2||len>52||after.Length<2||after.Length>52||after.Length>3*len+4||len>3*after.Length+4)continue;
        list.Add(new Suggestion{Start=pos,Length=len,Original=before,Options=new[]{after},Kind="wording"});
      }
      return list;
    }
  }
}
