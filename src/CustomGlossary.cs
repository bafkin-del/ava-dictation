using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ava {
  // The user's own glossary: Persian (or mixed) phrases mapped to Latin
  // terms, one "source = target" pair per line in Settings, saved locally.
  // Applied like the built-in tables with longest-phrase-first whole-phrase
  // matching. User output is protected while built-in transforms run.
  // Malformed lines are ignored. All data arrives at runtime, so this file
  // stays plain ASCII.
  internal static class CustomGlossary {
    internal static Dictionary<string,string> Parse(string text){
      var pairs=new Dictionary<string,string>(StringComparer.Ordinal);
      if(String.IsNullOrEmpty(text))return pairs;
      foreach(string raw in text.Split(new char[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
        string line=raw.Trim();
        if(line.Length==0)continue;
        int split=line.IndexOf('=');
        if(split<=0||split>=120)continue;
        string source=Normalize(line.Substring(0,split).Trim()),target=line.Substring(split+1).Trim();
        if(source.Length==0||source.Length>60||target.Length==0||target.Length>60)continue;
        if(pairs.Count>=30)break;
        if(!pairs.ContainsKey(source))pairs.Add(source,target);
      }
      return pairs;
    }
    internal static string Apply(string text,string glossary){
      return Apply(text,glossary,value=>value);
    }
    internal static string Apply(string text,string glossary,Func<string,string> transform){
      if(String.IsNullOrEmpty(text))return text;
      var pairs=Parse(glossary);
      if(pairs.Count==0)return transform(text);
      var keys=pairs.Keys.OrderByDescending(k=>k.Length).ToList();
      string pattern=@"https?://[^\s]+|www\.[^\s]+|[^\s@]+@[^\s@]+\.[^\s@]+|(?<term>(?<![\p{L}\p{M}\p{N}_\u200c/:@.\-])(?:"+String.Join("|",keys.Select(k=>Regex.Escape(Normalize(k)).Replace("ی","[یي]").Replace("ک","[کك]").Replace(@"\ ",@"[ \t\u200c]+")))+@")(?!(?:[\p{L}\p{M}\p{N}_\u200c/:@\-]|\.[\p{L}\p{N}])))";
      var matcher=new Regex(pattern,RegexOptions.Compiled|RegexOptions.CultureInvariant);
      var lookup=pairs.ToDictionary(p=>Normalize(p.Key),p=>p.Value,StringComparer.Ordinal);
      string prefix;
      do{prefix="AVACUSTOM"+Guid.NewGuid().ToString("N")+"X";}while(text.Contains(prefix)||glossary.Contains(prefix));
      var protectedText=new List<string>();
      string shielded=matcher.Replace(text,match=>{
        protectedText.Add(match.Groups["term"].Success?lookup[Normalize(match.Value)]:match.Value);
        return prefix+(protectedText.Count-1).ToString(System.Globalization.CultureInfo.InvariantCulture)+"Z";
      });
      string result=transform(shielded);
      for(int i=0;i<protectedText.Count;i++)result=result.Replace(prefix+i.ToString(System.Globalization.CultureInfo.InvariantCulture)+"Z",protectedText[i]);
      return result;
    }
    internal static string Keys(string glossary){
      return String.Join("\n",Parse(glossary).Keys.ToArray());
    }
    private static string Normalize(string text){return Regex.Replace(text.Replace('\u064a','\u06cc').Replace('\u0643','\u06a9'),"[ \t\u200c]+"," ");}
  }
}
