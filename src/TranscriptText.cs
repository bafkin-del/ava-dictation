namespace Ava {
  internal static class TranscriptText {
    internal static string Apply(string text,bool tidyPersian,bool medicalEnglish,string customGlossary){
      if(tidyPersian)text=PersianText.Tidy(text);
      return CustomGlossary.Apply(text,medicalEnglish?customGlossary:"",value=>{
        if(medicalEnglish)value=Abbreviations.Apply(MedicalTerms.Apply(value));
        return Punctuation.Apply(PersianNumbers.Apply(value));
      });
    }
  }
}
