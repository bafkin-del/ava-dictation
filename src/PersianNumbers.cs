using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Ava {
  // Persian number words become digits («صد و پنجاه و پنج» → 155).
  // Ordinals (اول، دوم، …مین، نخست) always stay words, and so do bare یک/نه
  // (indefinite «a», answer «no») unless inside a real compound («سی و نه»
  // → 39). Runs after the medical/abbreviation passes so dosage phrases
  // («شش ساعت یک بار» → q6h) are consumed first and never see digits here.
  // Latin tokens, existing digits and punctuation ride through untouched.
  // This file is compiled as UTF-8 with a byte order mark.
  internal static class PersianNumbers {
    private static readonly Dictionary<string,long> Cardinals=new Dictionary<string,long>(StringComparer.Ordinal){
      {"صفر",0},{"یک",1},{"دو",2},{"سه",3},{"چهار",4},{"پنج",5},{"شش",6},{"هفت",7},{"هشت",8},{"نه",9},{"ده",10},
      {"یازده",11},{"دوازده",12},{"سیزده",13},{"چهارده",14},{"پانزده",15},{"شانزده",16},{"هفده",17},{"هجده",18},{"نوزده",19},{"بیست",20},
      {"سی",30},{"چهل",40},{"پنجاه",50},{"شصت",60},{"هفتاد",70},{"هشتاد",80},{"نود",90},
      {"صد",100},{"یکصد",100},{"دویست",200},{"سیصد",300},{"چهارصد",400},{"پانصد",500},{"ششصد",600},{"هفتصد",700},{"هشتصد",800},{"نهصد",900},
      {"هزار",1000},{"میلیون",1000000},{"میلیارد",1000000000}
    };
    private static readonly HashSet<string> Ordinals=new HashSet<string>(StringComparer.Ordinal){
      "اول","دوم","سوم","چهارم","پنجم","ششم","هفتم","هشتم","نهم","دهم","نخست","نخستین"
    };
    private static readonly Regex Token=new Regex(@"\S+",RegexOptions.Compiled);
    private static readonly Regex Mixed=new Regex(@"[0-9A-Za-z\u06f0-\u06f9]",RegexOptions.Compiled);
    internal const string SampleNumbers="یک بیمار با فشار صد و پنجاه به اورژانس مراجعه کرد و دوز دوم را گرفت.";
    internal const string SampleNumbersResult="یک بیمار با فشار 150 به اورژانس مراجعه کرد و دوز دوم را گرفت.";
    internal static string CheckNumbers(){string result=Apply(SampleNumbers);return result==SampleNumbersResult?null:result;}
    private static string Key(string token){return token.Replace('\u064a','\u06cc').Replace('\u0643','\u06a9');}
    private static string Strip(string token){
      int head=0,tail=token.Length;
      while(head<tail&&char.IsPunctuation(token[head]))head++;
      while(tail>head&&char.IsPunctuation(token[tail-1]))tail--;
      return head<tail?token.Substring(head,tail-head):"";
    }
    private static bool IsOrdinal(string key){
      if(Ordinals.Contains(key))return true;
      if(key.EndsWith("مین",StringComparison.Ordinal)&&key.Length>3){
        string stem=key.Substring(0,key.Length-3);
        long value;return Cardinals.TryGetValue(stem,out value);
      }
      return false;
    }
    private static void Verbatim(string text,StringBuilder result,ref int cursor,int index,string token){
      result.Append(text,cursor,index-cursor);result.Append(token);cursor=index+token.Length;
    }
    internal static string Apply(string text){
      if(String.IsNullOrEmpty(text))return text;
      var spans=new List<Tuple<int,string>>();
      foreach(Match match in Token.Matches(text))spans.Add(Tuple.Create(match.Index,match.Value));
      var result=new StringBuilder();int cursor=0;
      for(int i=0;i<spans.Count;){
        string core=Strip(spans[i].Item2),key=Key(core);
        if(core.Length==0||Mixed.IsMatch(core)||IsOrdinal(key)||(!Cardinals.ContainsKey(key)&&key!="و"&&key!="نیم")){Verbatim(text,result,ref cursor,spans[i].Item1,spans[i].Item2);i++;continue;}
        long total=0,current=0;bool fraction=false;int countCard=0,j=i,commitJ=i;long commitTotal=0;bool commitFraction=false;
        while(j<spans.Count){
          string part=Strip(spans[j].Item2),partKey=Key(part);
          if(part.Length==0||Mixed.IsMatch(part)||IsOrdinal(partKey))break;
          if(partKey=="و"){j++;continue;}
          if(partKey=="نیم"){if(countCard==0)break;fraction=true;j++;commitJ=j;commitTotal=total+current;commitFraction=true;continue;}
          long value;
          if(!Cardinals.TryGetValue(partKey,out value))break;
          countCard++;
          if(value>=1000){current=(current==0?1:current)*value;total+=current;current=0;}
          else current+=value;
          commitJ=j+1;commitTotal=total+current;commitFraction=fraction;
          j++;
        }
        if(countCard==0){Verbatim(text,result,ref cursor,spans[i].Item1,spans[i].Item2);i++;continue;}
        if(countCard==1&&!commitFraction){
          string only=Key(Strip(spans[i].Item2));
          if(only=="یک"||only=="نه"){Verbatim(text,result,ref cursor,spans[i].Item1,spans[i].Item2);i++;continue;}
        }
        int start=spans[i].Item1,end=spans[commitJ-1].Item1+spans[commitJ-1].Item2.Length;
        result.Append(text,cursor,start-cursor);
        result.Append(commitTotal.ToString()+(commitFraction?".5":""));
        cursor=end;i=commitJ;
      }
      result.Append(text,cursor,text.Length-cursor);
      return result.ToString();
    }
  }
}