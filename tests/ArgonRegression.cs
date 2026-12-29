using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
namespace Ava {
  internal static class ArgonRegression {
    private static string Json(params object[] segments){return new JavaScriptSerializer().Serialize(new Dictionary<string,object>{{"transcription",segments}});}
    private static object Segment(params object[] tokens){return new Dictionary<string,object>{{"tokens",tokens}};}
    private static object Token(string word,double p){return new Dictionary<string,object>{{"text",word},{"p",p}};}
    private static ConfidenceText Repeated(){return OfflineTranscriber.ParseConfidence(Json(Segment(Token("patient",0.9)),Segment(Token(" patient",0.2))),"patient patient");}
    private static bool Underlined(PreviewForm preview,int start,int length){preview.Editor.Select(start,length);return preview.Editor.SelectionFont!=null&&preview.Editor.SelectionFont.Underline;}
    internal static void Run(){
      RegressionTests.Check("general preview disables English medical suggestions but preserves Persian spelling",()=>{
        var general=new SuggestionSearch("",false);var medical=new SuggestionSearch("",true);
        RegressionTests.Require(general.Find("diabetis metforman").Count==0,"Medical suggestions leaked into general mode.");
        RegressionTests.Require(medical.Find("diabetis metforman").Count==2,"Medical typo suggestions disappeared.");
        RegressionTests.Require(general.Find(PersianSuggestions.SampleNote).Count>0,"General mode disabled Persian suggestions too.");
        using(var preview=new PreviewForm("diabetis",false,()=>Task.FromResult(false),()=>Task.FromResult(0),"","",false)){
          var search=(SuggestionSearch)RegressionTests.Get(preview,"search");RegressionTests.Require(search.Find("diabetis").Count==0,"Preview ignored the selected medical mode.");
        }
      });
      RegressionTests.Check("known output vocabulary protects glossary targets and ordinary English",()=>{
        string known=CustomGlossary.KnownWords("custom=metforman-x");
        RegressionTests.Require(new SuggestionSearch(known,true).Find("metforman-x").Count==0,"A user-chosen glossary target was flagged as a typo.");
        RegressionTests.Require(MedicalTerms.KnownWords().Contains("myocardial infarction")&&Abbreviations.KnownWords().Contains("HR"),"Built-in output terms are missing from protected vocabulary.");
        RegressionTests.Require(MedicalEnglish.Find("cold sign line code user note date color column stock hash turn","").Count==0,"Ordinary English received medical typo suggestions.");
      });
      RegressionTests.Check("confidence identifies only the low probability occurrence across segments",()=>{
        var result=Repeated();RegressionTests.Require(result.Spans.Count==1&&result.Spans[0].Start==8&&result.Spans[0].Length==7,"Confident occurrences changed the uncertain occurrence count or offset.");
        using(var preview=new PreviewForm(result.Text,false,()=>Task.FromResult(false),()=>Task.FromResult(0))){preview.Show();preview.SetConfidence(result);RegressionTests.Require(!Underlined(preview,0,7)&&Underlined(preview,8,7),"Preview underlined the wrong repeated occurrence.");preview.Close();}
      });
      RegressionTests.Check("confidence keeps separate request snapshots and drops malformed metadata",()=>{
        var first=Repeated();var second=OfflineTranscriber.ParseConfidence("malformed","patient patient");
        RegressionTests.Require(first.Spans.Count==1&&second.Spans.Count==0,"Confidence leaked across parses or mutated an earlier result.");
        RegressionTests.Require(OfflineTranscriber.ParseConfidence(Json(Segment(Token("missing",0.2))),"different").Spans.Count==0,"Mismatched transcript metadata produced a mark.");
      });
      RegressionTests.Check("cleanup refuses changed counts neighbors and ZWNJ compounds",()=>{
        var result=Repeated();RegressionTests.Require(result.ForText("patient").Spans.Count==0,"Deleting one repeat reassigned its mark.");
        RegressionTests.Require(result.ForText("patient other patient").Spans.Count==0,"Changed neighboring context reassigned a mark.");
        var persian=OfflineTranscriber.ParseConfidence(Json(Segment(Token("می",0.2),Token(" شود",0.9),Token(" می",0.9))),"می شود می");
        RegressionTests.Require(persian.ForText("می‌شود می").Spans.Count==0,"Merged Persian prefix marked a different standalone occurrence.");
        var normalized=OfflineTranscriber.ParseConfidence(Json(Segment(Token(" كي",0.2))),"كي").ForText("کی");
        RegressionTests.Require(normalized.Spans.Count==1&&normalized.Spans[0].Length==2,"Safe Persian letter normalization lost its mark.");
      });
      RegressionTests.Check("automatic transcript confidence retains segments and retry offsets",()=>{
        var parts=new List<ConfidenceText>{Repeated(),Repeated()};var combined=ConfidenceText.Combine(parts);
        RegressionTests.Require(combined.Spans.Count==2&&combined.Spans[1].Start==Repeated().Text.Length+Environment.NewLine.Length+8,"Automatic segment marks targeted an earlier segment.");
        parts[1]=new ConfidenceText("replacement");combined=ConfidenceText.Combine(parts);
        RegressionTests.Require(combined.Spans.Count==1&&combined.Spans[0].Start==8,"Retry retained marks from replaced audio.");
      });
      RegressionTests.Check("edited preview refuses stale confidence and preserves selection",()=>{
        var result=Repeated();using(var preview=new PreviewForm(result.Text,false,()=>Task.FromResult(false),()=>Task.FromResult(0))){preview.Show();preview.Editor.Select(2,2);preview.SetConfidence(result);RegressionTests.Require(preview.Editor.SelectionStart==2&&preview.Editor.SelectionLength==2,"Confidence changed the editing selection.");preview.Editor.Text="patient changed";preview.SetConfidence(result);RegressionTests.Require(!Underlined(preview,0,7),"Stale confidence marked edited text.");preview.Close();}
      });
      RegressionTests.Check("warm result owns occurrence confidence and clears absent metadata",()=>{
        var serializer=new JavaScriptSerializer();var result=serializer.Deserialize<Dictionary<string,object>>("{\"text\":\"patient patient\",\"segments\":[{\"words\":[{\"word\":\"patient\",\"probability\":0.9}]},{\"words\":[{\"word\":\" patient\",\"probability\":0.2}]}]}");
        ConfidenceText confidence=null;WarmOffline.AddMarks(result,new List<string>(),value=>confidence=value);
        RegressionTests.Require(confidence!=null&&confidence.Spans.Count==1&&confidence.Spans[0].Start==8,"Warm confidence differed from cold occurrence mapping.");
        WarmOffline.AddMarks(new Dictionary<string,object>{{"text","new"}},null,value=>confidence=value);RegressionTests.Require(confidence.Text=="new"&&confidence.Spans.Count==0,"Missing warm metadata retained old confidence.");
      });
      RegressionTests.Check("invalid audio resets confidence before rejecting a new request",()=>{
        var transcriber=new Transcriber(new RegressionHandler()){LastConfidence=Repeated()};
        try{transcriber.Run(new byte[0],"","gpt-transcribe","",CancellationToken.None).GetAwaiter().GetResult();throw new Exception("Empty audio was accepted.");}catch(InvalidOperationException){}
        RegressionTests.Require(transcriber.LastConfidence.Spans.Count==0,"Rejected request kept prior confidence.");
      });
      RegressionTests.Check("prompt experiments are optional bounded and no-prompt works in both languages",()=>{
        foreach(bool english in new[]{true,false}){
          RegressionTests.Require(OfflineTranscriber.Prompt("hint",english)==OfflineTranscriber.Prompt("hint",english,OfflinePromptStyle.Current),"Default prompt changed.");
          RegressionTests.Require(OfflineTranscriber.Prompt("hint",english,OfflinePromptStyle.None)=="","No-prompt experiment still sent hints or instructions.");
          foreach(OfflinePromptStyle style in Enum.GetValues(typeof(OfflinePromptStyle)))RegressionTests.Require(OfflineTranscriber.Prompt(new string('x',1000),english,style).Length<=600,"An experimental prompt exceeded the existing limit.");
        }
        var prompts=new HashSet<string>(new[]{OfflineTranscriber.Prompt("",false,OfflinePromptStyle.Current),OfflineTranscriber.Prompt("",false,OfflinePromptStyle.NeutralPersian),OfflineTranscriber.Prompt("",false,OfflinePromptStyle.BilingualLatinPreserving)});
        RegressionTests.Require(prompts.Count==3,"Prompt ablations are identical.");
      });
    }
  }
}