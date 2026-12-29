using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ava {
  // The user's own glossary: Persian (or mixed) phrases mapped to Latin
  // terms, one "source = target" pair per line in Settings, saved locally.
  // Applied like the built-in tables with longest-phrase-first whole-phrase
  // matching. User output is protected while built-in transforms run.
  // Legacy preferences skip invalid rows. The editor reports the first error.
  internal static class CustomGlossary {
    internal const int Limit=30;
    internal static Dictionary<string,string> Parse(string text){
      string error;
      return Parse(text,out error);
    }
    internal static Dictionary<string,string> Parse(string text,out string error){
      var pairs=new Dictionary<string,string>(StringComparer.Ordinal);
      error=null;
      int number=0;
      foreach(string raw in (text??"").Replace("\r\n","\n").Replace('\r','\n').Split('\n')){
        number++;
        string line=raw.Trim();
        if(line.Length==0)continue;
        int split=line.IndexOf('=');
        string source=split>0?Normalize(line.Substring(0,split).Trim()):"";
        string target=split>0?line.Substring(split+1).Trim():"";
        string problem=null;
        if(source.Length==0||target.Length==0)problem="Use phrase = replacement.";
        else if(source.Length>60||target.Length>60||split>=120)problem="Use up to 60 characters on each side.";
        else if(pairs.ContainsKey(source))problem="This phrase is already defined.";
        else if(pairs.Count>=Limit)problem="Use at most 30 pairs.";
        else pairs.Add(source,target);
        if(problem!=null&&error==null)error="Line "+number+": "+problem;
      }
      return pairs;
    }
    // One immutable matcher, replaced when the user's vocabulary changes.
    private static readonly object CacheLock=new object();
    private static string cachedGlossary;
    private static Regex cachedMatcher;
    private static Regex Matcher(string glossary,Dictionary<string,string> pairs){
      lock(CacheLock){
        if(cachedGlossary==glossary&&cachedMatcher!=null)return cachedMatcher;
        var keys=pairs.Keys.OrderByDescending(k=>k.Length).ToList();
        string pattern=@"https?://[^\s]+|www\.[^\s]+|[^\s@]+@[^\s@]+\.[^\s@]+|(?<term>(?<![\p{L}\p{M}\p{N}_\u200c/:@.\-])(?:"+String.Join("|",keys.Select(k=>Regex.Escape(Normalize(k)).Replace("ی","[یي]").Replace("ک","[کك]").Replace(@"\ ",@"[ \t\u200c]+")))+@")(?!(?:[\p{L}\p{M}\p{N}_\u200c/:@\-]|\.[\p{L}\p{N}])))";
        cachedMatcher=new Regex(pattern,RegexOptions.CultureInvariant,TimeSpan.FromSeconds(2));
        cachedGlossary=glossary;
        return cachedMatcher;
      }
    }
    internal static string Apply(string text,string glossary){
      return Apply(text,glossary,value=>value);
    }
    internal static string Apply(string text,string glossary,Func<string,string> transform){
      if(String.IsNullOrEmpty(text))return text;
      var pairs=Parse(glossary);
      if(pairs.Count==0)return transform(text);

      var matcher=Matcher(glossary,pairs);

      string prefix;
      do{prefix="AVACUSTOM"+Guid.NewGuid().ToString("N")+"X";}while(text.Contains(prefix)||glossary.Contains(prefix));
      var protectedText=new List<string>();
      string shielded=matcher.Replace(text,match=>{
        protectedText.Add(match.Groups["term"].Success?pairs[Normalize(match.Value)]:match.Value);
        return prefix+(protectedText.Count-1).ToString(System.Globalization.CultureInfo.InvariantCulture)+"Z";
      });
      string result=transform(shielded);
      if(protectedText.Count==0)return result;
      return Regex.Replace(result,prefix+@"([0-9]+)Z",m=>protectedText[Int32.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)]);
    }
    internal static string KnownWords(string glossary){var pairs=Parse(glossary);return String.Join("\n",pairs.Keys.Concat(pairs.Values).Distinct());}
    internal static string Keys(string glossary){
      return String.Join("\n",Parse(glossary).Keys.ToArray());
    }
    internal static string Normalize(string text){return Regex.Replace(text.Replace('\u064a','\u06cc').Replace('\u0643','\u06a9'),"[ \t\u200c]+"," ");}
  }
}
