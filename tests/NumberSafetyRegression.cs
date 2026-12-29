using System;

namespace Ava {
  internal static class NumberSafetyRegression {
    private static void Number(string input,string expected){
      string actual=PersianNumbers.Apply(input);
      RegressionTests.Require(actual==expected,"Expected '"+expected+"'; got '"+actual+"' for '"+input+"'.");
    }
    internal static void Run(){
      RegressionTests.Check("number conversion preserves conjunctions and ambiguous one or no",()=>{
        Number("سردرد و یک بار تهوع","سردرد و یک بار تهوع");
        Number("تب ندارد و نه سرفه","تب ندارد و نه سرفه");
        Number("دو و سه","2 و 3");Number("دو و نه","2 و نه");
        Number("ده و بیست","10 و 20");Number("دو سه روز","2 3 روز");
        Number("یک نه","یک نه");Number("و دو","و 2");
        Number("صفر هزار","0 1000");Number("میلیون هزار","1000000 1000");
      });
      RegressionTests.Check("number conversion preserves punctuation and sentence boundaries",()=>{
        Number("فشار صد و پنجاه، ضربان هشتاد.","فشار 150، ضربان 80.");
        Number("«بیست و پنج»، (دو).","«25»، (2).");
        Number("بیست، و پنج","20، و 5");Number("بیست و (پنج)","20 و (5)");
        Number("بیست\nو پنج","20\nو 5");
      });
      RegressionTests.Check("number conversion accepts grammatical compounds scales and half fractions",()=>{
        Number("بیست و پنج","25");Number("صد و پنجاه","150");Number("سی و نه","39");
        Number("دویست و هفده","217");Number("صد و یک","101");
        Number("دو و نیم","2.5");Number("یک و نیم","1.5");Number("بیست و پنج و نیم","25.5");
        Number("دو هزار و پانصد و پنجاه","2550");
        Number("دو میلیون و سیصد هزار و پانصد و شصت و هفت","2300567");
        Number("یک میلیارد و دو میلیون و سه هزار و چهار","1002003004");
        Number("دو هزار میلیارد","2000000000000");
        Number("هزار و نیم","1000.5");
        Number("میلیون و هزار و یک","1001001");
        Number("صفر و پنج","0 و 5");
        Number("دوز دوم، روز بیستم و 1.5 mg","دوز دوم، روز بیستم و 1.5 mg");
        RegressionTests.Require(PersianNumbers.CheckNumbers()==null,"Existing number sample regressed.");
      });
      RegressionTests.Check("custom glossary works independently of built-in processing toggles",()=>{
        foreach(bool tidy in new[]{false,true})foreach(bool medical in new[]{false,true}){
          RegressionTests.Require(TranscriptText.Apply("ضربان قلب",tidy,medical,"ضربان قلب=heart rate")=="heart rate","Glossary was disabled or its output rewritten.");
          RegressionTests.Require(TranscriptText.Apply("custom",tidy,medical,"custom=صد و پنجاه نقطه")=="صد و پنجاه نقطه","Glossary output was rewritten by a built-in pass.");
          RegressionTests.Require(TranscriptText.Apply("كتاب ها",tidy,medical,"کتاب ها=books")=="books","Normalized glossary matching regressed.");
        }
      });
      RegressionTests.Check("half fractions scale with their number rather than changing its value",()=>{
        Number("دو و نیم میلیون","2500000");
        Number("یک و نیم هزار و بیست","1520");
        Number("صفر و نیم میلیون","500000");
        Number("دو و نیم میلیون و سه هزار و نیم","2503000.5");
      });
      foreach(var example in new[]{
        Tuple.Create("دو هزار و سه هزار","2000 و 3000"),
        Tuple.Create("سه میلیون و چهار میلیون","3000000 و 4000000"),
        Tuple.Create("بیست و یک هزار و سی و پنج هزار","21000 و 35000")
      })RegressionTests.Check("repeated scale keeps separate number phrases: "+example.Item1,()=>Number(example.Item1,example.Item2));
      RegressionTests.Check("scale rollback preserves valid compounds fractions and boundaries",()=>{
        Number("دو هزار و سه نفر","2003 نفر");
        Number("دو هزار و سه میلیون","2000 و 3000000");
        Number("دو میلیون و سه هزار","2003000");
        Number("دو هزار و سه و نیم هزار","2000 و 3500");
        Number("دو میلیون و سه و نیم هزار و چهار","2003504");
        Number("دو هزار، و سه هزار.","2000، و 3000.");
        Number("دو هزار\nو سه هزار","2000\nو 3000");
        Number("«دو هزار و سه هزار»","«2000 و 3000»");
      });
      RegressionTests.Check("disabled tidy skips numbers and spoken punctuation",()=>{
        string raw="بیمار صد و پنجاه نقطه";
        RegressionTests.Require(TranscriptText.Apply(raw,false,false,"")==raw,"Disabled tidy rewrote the raw text.");
        RegressionTests.Require(TranscriptText.Apply(raw,true,false,"")=="بیمار 150.","Enabled tidy did not convert the number and spoken punctuation.");
        RegressionTests.Require(TranscriptText.Apply("بیمار دو نقطه",true,false,"")=="بیمار:","Number conversion hid the spoken colon command.");
        RegressionTests.Require(TranscriptText.Apply("سه نقطه",true,false,"")=="...","Number conversion hid the spoken ellipsis command.");
      });
    }
  }
}
