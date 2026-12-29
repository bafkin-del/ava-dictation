using System.Collections.Generic;

namespace Ava {
  // Per-preview caches; used only by its single background search. Never saved.
  internal sealed class SuggestionSearch {
    private readonly string known;
    private readonly bool medical;
    private readonly Dictionary<string,string[]> persian=new Dictionary<string,string[]>();
    private readonly Dictionary<string,string[]> english=new Dictionary<string,string[]>();
    internal int CachedWords {get{return persian.Count+english.Count;}}
    internal SuggestionSearch(string vocabulary,bool medicalEnglish=true){known=vocabulary;medical=medicalEnglish;}
    internal List<Suggestion> Find(string text){
      var result=PersianSuggestions.Find(text,known,persian);
      if(medical)result.AddRange(MedicalEnglish.Find(text,known,english));
      result.Sort((left,right)=>left.Start.CompareTo(right.Start));return result;
    }
  }
}
