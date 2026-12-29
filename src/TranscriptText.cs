namespace Ava {
  internal static class TranscriptText {
    internal static string Apply(string text,bool tidyPersian,bool medicalEnglish,string customGlossary){
      return ApplyForModel(text,tidyPersian,medicalEnglish,customGlossary,null);
    }
    internal static string ApplyForModel(string text,bool tidyPersian,bool medicalEnglish,string customGlossary,string model){
      if(tidyPersian)text=PersianText.Tidy(text);
      bool mixed=tidyPersian&&model=="offline-combined"&&MixedSpellings.Eligible(text);
      return CustomGlossary.Apply(text,customGlossary,value=>{
        if(medicalEnglish)value=Abbreviations.Apply(MedicalTerms.Apply(value));
        if(!tidyPersian)return value;
        value=PersianNumbers.Apply(Punctuation.Apply(value));
        if(mixed)value=MixedSpellings.Apply(value);
        return OfflineModels.Conversation(model)?ConversationSpelling.Apply(value):value;
      });
    }
  }
}
