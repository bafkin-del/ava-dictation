using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Ava {
  // Persian spelling/spacing hygiene for recognized transcripts. Whisper and
  // cloud providers leak Arabic code points (ي ك ى ة), Arabic-Indic digits,
  // tatweel and diacritics, and leave the half-space split off می/نمی and
  // ها/های/ترین. Character mapping runs once on the whole text, then a
  // per-line pass reformats only lines that actually contain Persian letters,
  // so Latin-only lines keep their ASCII comma and spacing exactly as
  // written. The joins mirror the suggestion engine's gates (neighbour starts
  // with a Persian letter, two letters or more, no Latin/digit mix, no
  // half-space yet) and never cross punctuation or line breaks. The
  // recognition vocabulary hint is bounded here too: every token, Latin or
  // Persian, is kept and the hint is capped on a token boundary so the
  // Persian instruction stays the dominant closing context.
  // Test sample strings live here because this file is compiled as UTF-8
  // with a byte order mark.
  internal static class PersianText {
    private static readonly Regex Mixed=new Regex(@"[0-9A-Za-z\u06f0-\u06f9@._:/\\-]",RegexOptions.Compiled);
    private static readonly string[] Prefixes={"می","نمی"};
    private static readonly string[] Suffixes={"ها","های","تر","ترین"};
    internal const string SampleTidy="بيمــــار ديدَ مستشفى علي دورة روز\u0661\u0662\u0663 كتاب ها را برد, مي شود بهتر.\nhello, world";
    internal const string SampleTidyResult="بیمار دید مستشفی علی دوره روز۱۲۳ کتاب‌ها را برد، می‌شود بهتر.\nhello, world";
    internal static string Tidy(string text){
      if(String.IsNullOrEmpty(text))return text;
      text=text.Replace('\u064a','\u06cc').Replace('\u0649','\u06cc').Replace('\u0643','\u06a9').Replace('\u0629','\u0647');
      text=Regex.Replace(text,@"[\u0660-\u0669]",digit=>((char)(digit.Value[0]+144)).ToString());
      text=Regex.Replace(text,@"[\u0640\u064b-\u0652\u0670]","");
      text=Regex.Replace(text,@"\u200c{2,}","\u200c");
      // A ZWNJ needs a real character on both sides: drop runs beside a space
      // or sitting at the start/end of a line.
      text=Regex.Replace(text,@"(^|[\s\r\n])\u200c+","$1");
      text=Regex.Replace(text,@"\u200c+([\s\r\n]|$)","$1");
      return Regex.Replace(text,@"[^\r\n]+",line=>{
        string value=line.Value;
        if(!Regex.IsMatch(value,@"[\u0621-\u063a\u0641-\u064a\u0649\u0629\u067e\u0686\u0698\u06a9\u06af\u06cc]"))return value;
        value=Regex.Replace(value,@"https?://[^\s]+|www\.[^\s]+|(?<=\d),(?=\d)|(?<comma>,)",match=>match.Groups["comma"].Success?"\u060c":match.Value,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        value=Regex.Replace(value,@"[ \t]{2,}"," ");
        value=Regex.Replace(value,@"[ \t]+([،؛؟.!:;])","$1");
        value=Regex.Replace(value,@"([،؛؟])(?=[^\s،؛؟)\]}»])","$1 ");
        return JoinHalves(value);
      });
    }
    private static string JoinHalves(string line){
      var parts=Regex.Matches(line,@"\S+");
      var result=new StringBuilder();int cursor=0;
      for(int i=0;i<parts.Count;i++){
        Match current=parts[i];
        if(Array.IndexOf(Prefixes,current.Value)>=0&&i+1<parts.Count&&Joinable(parts[i+1].Value)){
          Match next=parts[i+1];
          result.Append(line,cursor,current.Index+current.Value.Length-cursor).Append('\u200c').Append(next.Value);
          cursor=next.Index+next.Value.Length;i++;continue;
        }
        if(i>0&&cursor<current.Index&&Array.IndexOf(Suffixes,current.Value)>=0&&Joinable(parts[i-1].Value)){
          result.Append('\u200c');cursor=current.Index;
        }
        result.Append(line,cursor,current.Index+current.Value.Length-cursor);
        cursor=current.Index+current.Value.Length;
      }
      return result.Append(line,cursor,line.Length-cursor).ToString();
    }
    private static bool Joinable(string token){
      if(token.Length<2||token.Contains("\u200c"))return false;
      foreach(char letter in token)if(!char.IsLetterOrDigit(letter))return false;
      return !Mixed.IsMatch(token)&&PersianLetter(token[0]);
    }
    private static bool PersianLetter(char letter){
      return (letter>='\u0621'&&letter<='\u064a')||letter=='\u067e'||letter=='\u0686'||letter=='\u0698'||letter=='\u06a9'||letter=='\u06af'||letter=='\u06cc';
    }
    internal static string BoundHint(string vocabulary,int limit){
      if(limit<=0||String.IsNullOrWhiteSpace(vocabulary))return "";
      var kept=new StringBuilder();
      foreach(Match token in Regex.Matches(vocabulary,@"\S+")){
        if(kept.Length+(kept.Length>0?1:0)+token.Length>limit)break;
        if(kept.Length>0)kept.Append(' ');
        kept.Append(token.Value);
      }
      return kept.ToString();
    }
    internal static string CheckTidy(){
      if(Tidy(" \u0647\u0627")!=" \u0647\u0627"||Tidy(" \u062a\u0631\u06cc\u0646")!=" \u062a\u0631\u06cc\u0646")return "leading suffix";
      if(Tidy(SampleTidy)!=SampleTidyResult)return "sample: "+Tidy(SampleTidy);
      if(Tidy("می شود کتاب ها")!="می‌شود کتاب‌ها")return "half-space: "+Tidy("می شود کتاب ها");
      if(Tidy("hello, world")!="hello, world")return "latin line: "+Tidy("hello, world");
      return null;
    }
  }
}
