using System;
using System.Collections.Generic;
using System.Linq;

namespace Ava {
  internal static class SuggestionSafetyRegression {
    internal static void Run() {
      RegressionTests.Check("valid Persian negatives never suggest their positive forms", () => {
        foreach(string word in new[]{"ندارد","نبود","نرفت","نگفت","نمی‌تواند","غیرطبیعی"})
          RegressionTests.Require(PersianSuggestions.Find(word,"").Count==0,"A valid negative was flagged: "+word);
      });
      RegressionTests.Check("Persian negative typos retain negative correction options", () => {
        var found=PersianSuggestions.Find("ندارذ","");
        RegressionTests.Require(found.Count==1&&found[0].Options.Contains("ندارد"),"The negative correction disappeared.");
        RegressionTests.Require(!found[0].Options.Contains("دارد"),"The negative typo suggested دارد.");
        var cache=new Dictionary<string,string[]>();
        PersianSuggestions.Find("ندارذ","",cache);
        RegressionTests.Require(!PersianSuggestions.Find("ندارذ","",cache)[0].Options.Contains("دارد"),"Cached options changed polarity.");
      });
      RegressionTests.Check("Persian fuzzy suggestions preserve attached punctuation", () => {
        foreach(string text in new[]{"ندارد،","ندارد.","«ندارد»","\"ندارد\""})
          RegressionTests.Require(PersianSuggestions.Find(text,"").Count==0,"Punctuation made a valid negative look misspelled: "+text);
        string source="«ندارذ»،";
        var found=PersianSuggestions.Find(source,"");
        RegressionTests.Require(found.Count==1&&found[0].Options.Contains("ندارد"),"The punctuated typo lost its correction.");
        var suggestion=found[0];
        RegressionTests.Require(suggestion.Start==1&&suggestion.Length==5&&suggestion.Original=="ندارذ","Replacement included attached punctuation.");
        string corrected=source.Substring(0,suggestion.Start)+"ندارد"+source.Substring(suggestion.Start+suggestion.Length);
        RegressionTests.Require(corrected=="«ندارد»،","Applying a correction removed punctuation.");
      });
      RegressionTests.Check("ordinary Persian Nun nouns retain typo suggestions", () => {
        RegressionTests.Require(PersianSuggestions.Find("نسخه نتیجه نان","").Count==0,"Known nouns were flagged.");
        var found=PersianSuggestions.Find("نسخع","");
        RegressionTests.Require(found.Count==1&&found[0].Options.Contains("نسخه"),"An ordinary Nun noun lost its suggestion.");
        RegressionTests.Require(PersianSuggestions.CheckExtra()==null,"Existing homophone suggestions regressed.");
      });
      RegressionTests.Check("English clinical typo suggestions preserve recognizable contrast prefixes", () => {
        RequireOption("hypotensoin","hypotension","hypertension");
        RequireOption("hypertensoin","hypertension","hypotension");
        RequireOption("hypokalema","hypokalemia","hyperkalemia");
        RequireOption("abnorml","abnormal","normal");
        RequireOption("irreglar","irregular","regular");
        RequireOption("preoperativ","preoperative","postoperative");
      });
      RegressionTests.Check("ambiguous clinical prefixes do not offer opposing conditions", () => {
        var found=MedicalEnglish.Suggest("hypetension");
        RegressionTests.Require(!found.Contains("hypertension")&&!found.Contains("hypotension"),"Ambiguous input offered a clinical polarity guess.");
      });
      RegressionTests.Check("known English clinical words and ordinary drug typos stay stable", () => {
        RegressionTests.Require(MedicalEnglish.Suggest("hypotension").Count==0,"A known condition offered an opposite.");
        RegressionTests.Require(MedicalEnglish.Suggest("metforman").Contains("metformin"),"A normal drug correction was suppressed.");
        RegressionTests.Require(MedicalEnglish.Find("normal abnormal regular irregular","").Count==0,"Known contrasts were flagged.");
      });
    }
    private static void RequireOption(string input,string wanted,string opposite) {
      var found=MedicalEnglish.Suggest(input);
      RegressionTests.Require(found.Contains(wanted),"Missing "+wanted+" for "+input);
      RegressionTests.Require(!found.Contains(opposite),input+" suggested "+opposite);
    }
  }
}
