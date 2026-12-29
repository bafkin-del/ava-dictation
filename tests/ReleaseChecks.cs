using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ava {
  // Runs without a desktop, input devices, credentials, GPU or network.
  internal static class ReleaseChecks {
    private static int passed,failed;
    private static void Check(string name,Action test){
      try{test();passed++;Console.WriteLine("PASS: "+name);}
      catch(Exception error){failed++;Console.WriteLine("FAIL: "+name+" - "+error.GetBaseException().Message);}
    }
    private static void Expect(bool value){if(!value)throw new Exception("Unexpected result.");}
    private static TimeSpan At(double seconds){return TimeSpan.FromSeconds(seconds);}
    private static void Main(string[] args){
      string folder=args[0];
      Directory.CreateDirectory(folder);
      Check("legacy settings keep Auto timings and offline defaults",()=>{
        var p=new LocalPreferences();
        Expect(p.PauseSeconds==3&&p.FollowUpSeconds==10&&!p.DisableRecovery&&!p.ReviewUncertain&&p.OfflineModel=="offline-large-v3-turbo");
      });
      Check("fresh installs select the installed model even when setup is skipped",()=>{
        Expect(OfflineModels.FirstAvailable("offline-large-v3-turbo",id=>id=="offline-small").Id=="offline-small");
        Expect(OfflineModels.FirstAvailable(null,id=>id=="offline-persian").Id=="offline-persian");
        Expect(OfflineModels.FirstAvailable("offline-small",id=>true).Id=="offline-small");
        Expect(OfflineModels.FirstAvailable(null,id=>false).Id=="offline-large-v3-turbo");
      });
      Check("English after a Persian model uses Small when Large is absent",()=>{
        Expect(OfflineModels.EnglishModel(id=>id=="offline-small")=="offline-small");
        Expect(OfflineModels.EnglishModel(id=>true)=="offline-large-v3-turbo");
        Expect(OfflineModels.EnglishModel(id=>false)=="offline-large-v3-turbo");
        Expect(OfflineModels.ForLanguage("offline-persian",false)=="offline-persian");
        Expect(OfflineModels.ForLanguage("offline-small",true)=="offline-small");
      });
      Check("settings validate timing and offline model bounds",()=>{
        var p=new LocalPreferences{PauseSeconds=0,FollowUpSeconds=61,OfflineModel="cloud"};p.Validate();
        Expect(p.PauseSeconds==3&&p.FollowUpSeconds==10&&p.OfflineModel=="offline-large-v3-turbo");
      });
      Check("custom recording and review options survive a settings round trip",()=>{
        var store=new LocalStore(folder);
        store.SavePreferences(new LocalPreferences{PauseSeconds=2,FollowUpSeconds=45,ReviewUncertain=true,DisableRecovery=true,OfflineModel="offline-small"});
        var p=store.LoadPreferences();
        Expect(p.PauseSeconds==2&&p.FollowUpSeconds==45&&p.ReviewUncertain&&p.DisableRecovery&&p.OfflineModel=="offline-small");
        string json=File.ReadAllText(Path.Combine(folder,"settings.json"));
        Expect(!json.Contains("OpenAiKey")&&!json.Contains("GoogleKey")&&!json.Contains("Provider"));
      });
      Check("corrupt settings recover and the next save preserves the healthy copy",()=>{
        string dir=Path.Combine(folder,"backup");var store=new LocalStore(dir);
        store.SavePreferences(new LocalPreferences{Dictionary="saved"});store.SavePreferences(new LocalPreferences{Dictionary="latest"});
        string file=Path.Combine(dir,"settings.json");File.WriteAllText(file,"{bad");
        Expect(store.LoadPreferences().Dictionary=="saved"&&store.UsedBackup);
        store.SavePreferences(new LocalPreferences{Dictionary="new"});
        Expect(!store.UsedBackup&&store.LoadPreferences().Dictionary=="new");
        File.WriteAllText(file,"null");Expect(store.LoadPreferences().Dictionary=="saved");
      });
      Check("legacy JSON without new fields still loads",()=>{
        string dir=Path.Combine(folder,"legacy");Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,"settings.json"),"{\"Dictionary\":\"old\",\"EnglishMode\":true}");
        var value=new LocalStore(dir).LoadPreferences();
        Expect(value.Dictionary=="old"&&value.EnglishMode&&value.PauseSeconds==3&&!value.DisableRecovery);
      });
      Check("UTF-8 export preserves Persian, ZWNJ and line endings",()=>{
        string path=Path.Combine(folder,"bilingual.txt"),note="می‌روم\r\nAva";
        FloatingForm.WriteText(path,note);
        Expect(File.ReadAllText(path,Encoding.UTF8)==note);
      });
      Check("Auto expires on initial silence without taking a segment",()=>{
        var a=new AutoSession();a.Start();
        Expect(!a.Capturing&&a.Observe(0,0,At(9),false)==AutoAction.Waiting&&a.Observe(0,0,At(10),false)==AutoAction.Expired);
      });
      Check("Auto uses configured pause and follow-up countdowns",()=>{
        var a=new AutoSession();a.Start(2,7);
        Expect(a.Observe(1,1,At(1),false)==AutoAction.Capturing);
        Expect(a.Observe(0,0,At(2.9),false)==AutoAction.Capturing&&a.Observe(0,0,At(3),false)==AutoAction.Segment);
        a.SegmentTaken();Expect(a.Observe(0,0,At(20),true)==AutoAction.Waiting);
        a.Completed(At(21));Expect(a.Remaining(At(22))==6&&a.Observe(0,0,At(28),false)==AutoAction.Expired);
      });
      Check("Auto segments at the provider limit even during continuous speech",()=>{
        var a=new AutoSession();a.Start(3,10,420);a.Observe(1,1,At(2),false);
        Expect(a.Observe(1,1,At(422),false)==AutoAction.Segment);
      });
      Check("Auto appends a previously failed segment and replaces only its own retry",()=>{
        var r=new AutoTranscript();
        r.BeginSegment();r.Accept("first",new ConfidenceText("A"));
        r.BeginSegment();Expect(r.Combined.Text=="A");
        r.Accept("second",new ConfidenceText("B"));
        Expect(r.Combined.Text=="A"+Environment.NewLine+"B");
        r.Accept("retry",new ConfidenceText("C"));
        Expect(r.Original=="first"+Environment.NewLine+"retry"&&r.Combined.Text=="A"+Environment.NewLine+"C");
      });
      Check("only opt-in users with actual uncertain spans are routed to review",()=>{
        var marked=new ConfidenceText("test",new List<ConfidenceSpan>{new ConfidenceSpan{Start=0,Length=4}});
        Expect(!FloatingForm.NeedsReview(false,marked)&&FloatingForm.NeedsReview(true,marked)&&!FloatingForm.NeedsReview(true,new ConfidenceText("test")));
      });
      Check("field identity rejects missing or changed automation ID and passwords",()=>{
        var t=new Target{Window=(IntPtr)1,Focus=(IntPtr)2,Process=3,Editable=true,Element=new[]{1,2}};
        var b=t;Expect(Native.SameField(t,b));b.Element=null;Expect(!Native.SameField(t,b)&&!Native.SameField(b,t));
        b.Element=new[]{2,1};Expect(!Native.SameField(t,b));b=t;b.Password=true;Expect(!Native.SameField(t,b));
        b=t;b.Editable=false;Expect(!Native.SameField(t,b));b=t;b.Process++;Expect(!Native.SameField(t,b));
      });
      Check("typing keys and conflicting shortcuts cannot become global bindings",()=>{
        Expect(Shortcuts.Parse("A",Shortcuts.RecordDefault).Equals(Shortcuts.RecordDefault));
        Expect(!Shortcuts.SafeBinding(new Shortcut{Modifiers=4,Key=0x20}));
        Expect(Shortcuts.SafeBinding(new Shortcut{Key=0x77})&&Shortcuts.SafeBinding(Shortcuts.RecordDefault));
        Expect(!Shortcuts.Distinct(Shortcuts.RecordDefault,Shortcuts.InsertDefault,Shortcuts.InsertDefault));
      });
      Check("glossary identifies normalized duplicates by line number",()=>{
        string error;var p=CustomGlossary.Parse("ک = first\r\n\r\nك = other",out error);
        Expect(error.StartsWith("Line 3")&&p.Count==1&&p["ک"]=="first");
      });
      Check("glossary explains malformed, long and over-capacity entries",()=>{
        string error;CustomGlossary.Parse("no pair",out error);Expect(error!=null);
        CustomGlossary.Parse("x="+new string('y',61),out error);Expect(error!=null);
        Expect(CustomGlossary.Parse(String.Join("\n",Enumerable.Range(1,31).Select(i=>"x"+i+"=y")),out error).Count==30&&error.StartsWith("Line 31"));
      });
      Check("matcher refreshes after a glossary edit and retains literal replacements",()=>{
        Expect(CustomGlossary.Apply("a a b","a=$1")=="$1 $1 b");
        Expect(CustomGlossary.Apply("a a b","b=hello")=="a a hello");
      });
      Check("confidence mapping handles repeated terms after newline normalization",()=>{
        var r=new ConfidenceText("test\r\ntest",new List<ConfidenceSpan>{new ConfidenceSpan{Start=6,Length=4}});
        Expect(r.ForText("test\ntest").Spans.Single().Start==5&&r.ForText("test").Spans.Count==0);
      });
      Check("malformed provider errors do not display response bodies",()=>{
        foreach(var model in new[]{"gpt-transcribe","gemini-2.5-flash"}){
          bool rejected=false;
          try{new Transcriber(new BrokenResponse()).Run(new byte[64],"test",model,"",CancellationToken.None).GetAwaiter().GetResult();}
          catch(InvalidOperationException error){rejected=error.Message.Contains("retry")&&!error.Message.Contains("private");}
          Expect(rejected);
        }
      });
      Check("pre-cancelled work never reaches a provider or local worker",()=>{
        foreach(var model in new[]{"offline-small","gpt-transcribe","gemini-2.5-flash"}){
          var handler=new BrokenResponse();bool stopped=false;
          try{new Transcriber(handler).Run(new byte[64],"test",model,"",new CancellationToken(true)).GetAwaiter().GetResult();}
          catch(OperationCanceledException){stopped=true;}
          Expect(stopped&&handler.Calls==0);
        }
      });
      Console.WriteLine("Non-interactive checks passed: "+passed+", failed: "+failed);
      Environment.ExitCode=failed==0?0:1;
    }
    private sealed class BrokenResponse:HttpMessageHandler {
      internal int Calls;
      protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
        Calls++;return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{private")});
      }
    }
  }
}
