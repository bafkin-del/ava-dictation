using System;
using System.Linq;

namespace Ava {
  internal struct PunctCommand {
    internal string Words,Symbol;
    internal string[] Guard;
  }
  // Spoken punctuation for hands-free dictation, Persian and English. A
  // command counts only at the start or end of a fresh utterance, so
  // mid-sentence lookalikes («نقطه قوت», anatomical "colon", "period pain")
  // are never touched; start edges additionally check a guard tail list.
  // Newline commands land as line breaks in the note. The preview applies
  // nothing by itself: this runs once on recognized text, never on edits.
  // Persian literals live here because this file compiles as UTF-8 with BOM.
  internal static class Punctuation {
    private static readonly PunctCommand[] Fa={
      new PunctCommand{Words="پاراگراف جدید",Symbol="\n\n"},
      new PunctCommand{Words="علامت سوال",Symbol="؟"},
      new PunctCommand{Words="علامت تعجب",Symbol="!"},
      new PunctCommand{Words="نقطه‌ویرگول",Symbol="؛"},
      new PunctCommand{Words="خط جدید",Symbol="\n"},
      new PunctCommand{Words="سه نقطه",Symbol="..."},
      new PunctCommand{Words="دو نقطه",Symbol=":"},
      new PunctCommand{Words="ویرگول",Symbol="،"},
      new PunctCommand{Words="سرخط",Symbol="\n"},
      new PunctCommand{Words="گیومه",Symbol="«»"},
      new PunctCommand{Words="نقطه",Symbol=".",Guard=new[]{"قوت","ضعف","عطف","نظر","نظرات"}},
    };
    private static readonly PunctCommand[] En={
      new PunctCommand{Words="question mark",Symbol="?"},
      new PunctCommand{Words="exclamation mark",Symbol="!"},
      new PunctCommand{Words="exclamation point",Symbol="!"},
      new PunctCommand{Words="new paragraph",Symbol="\n\n"},
      new PunctCommand{Words="new line",Symbol="\n"},
      new PunctCommand{Words="newline",Symbol="\n"},
      new PunctCommand{Words="ellipsis",Symbol="..."},
      new PunctCommand{Words="semicolon",Symbol=";"},
      new PunctCommand{Words="colon",Symbol=":",Guard=new[]{"cancer","polyp"}},
      new PunctCommand{Words="period",Symbol=".",Guard=new[]{"pain","cramps","bleeding"}},
      new PunctCommand{Words="comma",Symbol=","},
    };
    private static readonly PunctCommand[] Ordered=Fa.Concat(En).OrderByDescending(c=>c.Words.Length).ToArray();
    internal const string SamplePunct="بیمار تب دارد نقطه";
    internal const string SamplePunctResult="بیمار تب دارد.";
    internal static string CheckPunct(){
      if(Apply(SamplePunct)!=SamplePunctResult)return "basic: "+Apply(SamplePunct);
      if(Apply("نقطه قوت تیم مهم است")!="نقطه قوت تیم مهم است")return "guard failed";
      if(Apply("the patient has chest pain question mark")!="the patient has chest pain?")return "english failed";
      if(Apply("نتیجه آماده است خط جدید")!="نتیجه آماده است\n")return "newline failed";
      return null;
    }
    private static bool BoundaryBefore(string text,int index){
      return index<=0||char.IsWhiteSpace(text[index-1]);
    }
    private static bool BoundaryAfter(string text,int index){
      return index>=text.Length||char.IsWhiteSpace(text[index]);
    }
    private static string[] Forms(string words){
      string spaced=words.Replace("　"," ").Replace("  "," ");
      string zwnj=words.Replace(" ","\u200c");
      return spaced==words?(zwnj==words?new[]{words}:new[]{words,zwnj}):new[]{words,spaced,zwnj};
    }
    internal static string Apply(string text){
      if(String.IsNullOrWhiteSpace(text))return text;
      string lowered=text.ToLowerInvariant();
      foreach(var command in Ordered){
        foreach(string form in Forms(command.Words)){
          string match=form.ToLowerInvariant();
          string trimmed=text.TrimEnd();
          if(trimmed.Length>=match.Length&&trimmed.ToLowerInvariant().EndsWith(match)&&BoundaryBefore(trimmed,trimmed.Length-match.Length)){
            int cut=trimmed.Length-match.Length;
            int start=cut;while(start>0&&char.IsWhiteSpace(trimmed[start-1]))start--;
            return ApplyStart(trimmed.Substring(0,start)+command.Symbol);
          }
        }
      }
      return ApplyStart(text);
    }
    private static string ApplyStart(string text){
      string lowered=text.ToLowerInvariant();
      string trimmed=text.TrimStart();
      string loweredTrimmed=trimmed.ToLowerInvariant();
      foreach(var command in Ordered){
        foreach(string form in Forms(command.Words)){
          string match=form.ToLowerInvariant();
          if(loweredTrimmed.Length>=match.Length&&loweredTrimmed.StartsWith(match)&&BoundaryAfter(trimmed,match.Length)){
            if(command.Guard!=null){
              string rest=trimmed.Substring(match.Length).TrimStart();
              int end=0;while(end<rest.Length&&!char.IsWhiteSpace(rest[end])&&!char.IsPunctuation(rest[end]))end++;
              string tail=rest.Substring(0,end).ToLowerInvariant();
              bool blocked=false;
              foreach(string guard in command.Guard)if(tail==guard.ToLowerInvariant()){blocked=true;break;}
              if(blocked)continue;
            }
            return command.Symbol+trimmed.Substring(match.Length);
          }
        }
      }
      return text;
    }
  }
}