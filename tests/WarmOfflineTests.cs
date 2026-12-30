using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class WarmOfflineTests {
    private static readonly List<string> Report=new List<string>();
    private static void Log(string text){Report.Add(text);Console.WriteLine(text);}
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    private static async Task<string> Recognize(Transcriber service,byte[] audio,string model,bool english,string label){
      var watch=Stopwatch.StartNew();string text=await service.Run(audio,"",model,"",CancellationToken.None,english);watch.Stop();
      Require(text.Length>0,"Empty public-sample transcript: "+label);Log("METRIC: "+label+" seconds="+watch.Elapsed.TotalSeconds.ToString("F3"));return text;
    }
    private static bool Exists(int id){try{using(var process=Process.GetProcessById(id))return !process.HasExited;}catch(ArgumentException){return false;}}
    private static async Task SetWarmOption(FloatingForm floating,bool enabled){
      floating.BeginInvoke(new Action(()=>floating.OpenSettings()));await Task.Delay(200);
      var settings=Application.OpenForms.OfType<SettingsDialog>().Single();
      settings.Fields<CheckBox>().Single(control=>control.AccessibleName=="Keep offline model warm").Checked=enabled;
      ((Button)settings.AcceptButton).PerformClick();await Task.Delay(150);
      ReleaseTestShortcuts(floating);
    }
    private static void ReleaseTestShortcuts(FloatingForm floating){
      // Long-running tests invoke commands directly. Global shortcuts are
      // tested in SelfTest and should remain available to other applications.
      if(!Native.IsolatedTest)return;
      Native.UnregisterHotKey(floating.Handle,1);Native.UnregisterHotKey(floating.Handle,2);
    }
    private static void Gpu(string label){
      var info=new ProcessStartInfo{FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"nvidia-smi.exe"),Arguments="--query-gpu=memory.used --format=csv,noheader,nounits",UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
      if(!File.Exists(info.FileName)||!File.Exists(Path.Combine(Path.GetDirectoryName(OfflineTranscriber.EnginePath),"ggml-cuda.dll")))return;
      using(var process=Process.Start(info)){string value=process.StandardOutput.ReadToEnd().Trim();process.WaitForExit();Log("METRIC: "+label+" device GPU MiB="+value);}
    }
    private static void Capture(Form form,string report,string name){
      // A non-input desktop cannot use screen capture. Screenshots are covered by the UI suite.
      if(Native.IsolatedTest)return;
      form.Refresh();Application.DoEvents();Native.DwmFlush();Native.Rect bounds;Native.GetWindowRect(form.Handle,out bounds);
      using(var image=new Bitmap(bounds.Right-bounds.Left,bounds.Bottom-bounds.Top)){
        using(var graphics=Graphics.FromImage(image))graphics.CopyFromScreen(bounds.Left,bounds.Top,0,0,image.Size);
        image.Save(Path.Combine(Path.GetDirectoryName(report),name+".png"));
      }
    }
    private static async Task CrashLifetime(string report,string samples){
      string ready=Path.Combine(Path.GetDirectoryName(report),"job-child-worker-id.txt");if(File.Exists(ready))File.Delete(ready);
      var start=new ProcessStartInfo{FileName=Assembly.GetExecutingAssembly().Location,Arguments="--job-child "+OfflineTranscriber.Quote(ready)+" "+OfflineTranscriber.Quote(samples),UseShellExecute=false,CreateNoWindow=true};
      using(var child=Process.Start(start)){
        try{
          for(int i=0;i<700&&!File.Exists(ready)&&!child.HasExited;i++)await Task.Delay(100);
          Require(File.Exists(ready),"Crash-lifetime child failed to start its worker.");int id=Int32.Parse(File.ReadAllText(ready));
          Require(Exists(id),"Crash-lifetime worker was not alive.");child.Kill();child.WaitForExit();
          for(int i=0;i<40&&Exists(id);i++)await Task.Delay(100);
          Require(!Exists(id),"Worker survived the owning Ava process being killed.");Log("PASS: Windows job kills the warm worker when its owning process crashes.");
        }finally{if(!child.HasExited){child.Kill();child.WaitForExit();}}
      }
    }
    private static async Task Run(Form host,TextBox box,string report,string samples,bool beta){
      byte[] fa=File.ReadAllBytes(Path.Combine(samples,"persian-english.mp3")),en=File.ReadAllBytes(Path.Combine(samples,"jfk.wav"));
      var reject=new OfflineRejectNetwork();var service=new Transcriber(reject);const string large="offline-large-v3-turbo",small="offline-small";
      Gpu("baseline");
      string cold=await Recognize(service,fa,large,false,"cold CLI 1");string coldSecond=await Recognize(service,fa,large,false,"cold CLI 2");
      service.KeepOfflineWarm=true;
      string first=await Recognize(service,fa,large,false,"warm startup");int id=WarmOffline.WorkerId;
      string second=await Recognize(service,fa,large,false,"warm reuse 1");await Recognize(service,fa,large,false,"warm reuse 2");
      Log("PUBLIC SAMPLE cold 1: "+cold);Log("PUBLIC SAMPLE cold 2: "+coldSecond);Log("PUBLIC SAMPLE warm first: "+first);Log("PUBLIC SAMPLE warm repeat: "+second);
      Require(id!=0&&WarmOffline.WorkerId==id,"Warm inference reloaded the process.");
      Func<string,string> tidy=value=>System.Text.RegularExpressions.Regex.Replace(value,"\\s+"," ").Trim();
      Require(tidy(cold)==tidy(first)&&tidy(first)==tidy(second),"Equivalent decode settings changed the public Persian sample transcript.");
      using(var process=Process.GetProcessById(id)){process.Refresh();Log("METRIC: warm worker RAM MiB="+(process.WorkingSet64/1048576.0).ToString("F1"));}
      Gpu("warm loaded");Log("PASS: repeated warm inference reuses one process and matches the cold public-sample transcript.");
      string english=await Recognize(service,en,large,true,"warm English");Require(english.IndexOf("country",StringComparison.OrdinalIgnoreCase)>=0,"Warm English request did not use English.");
      string again=await Recognize(service,fa,large,false,"warm Persian after English");Require(tidy(again)==tidy(first),"Warm worker leaked English mode/context into the next Persian request.");
      Log("PASS: language and prompt are isolated per warm request.");
      var worker=typeof(WarmOffline).GetField("worker",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
      var address=(Uri)RegressionTests.Get(worker,"Address");
      Require(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Where(endpoint=>endpoint.Port==address.Port).All(endpoint=>IPAddress.IsLoopback(endpoint.Address)),"Warm worker bound a non-loopback address.");
      using(var http=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false})){
        using(var response=await http.GetAsync(address.GetLeftPart(UriPartial.Authority)+"/"))Require(response.StatusCode==HttpStatusCode.NotFound,"Worker exposed a public web root.");
        using(var response=await http.PostAsync(address.GetLeftPart(UriPartial.Authority)+"/inference",new StringContent("")))Require(response.StatusCode==HttpStatusCode.NotFound,"Unguessable request path was not enforced.");
      }
      Log("PASS: loopback-only listener, no default public root/inference route.");
      string prefs=Path.Combine(Path.GetDirectoryName(report),"isolated-warm-preferences");var store=new LocalStore(prefs);store.SavePreferences(new LocalPreferences{KeepOfflineWarm=true});
      using(var floating=new FloatingForm(true,new Transcriber(new OfflineRejectNetwork()),new SpeechSettings(),store,new OfflineSampleCapture{Audio=fa})){
        floating.Show();ReleaseTestShortcuts(floating);await TestDesktop.Focus(host,box);
        if(Native.IsolatedTest){
          var original=Native.Capture();
          using(var other=new IsolatedDestination{Top=8,Width=100}){
            host.Controls.Add(other);other.BringToFront();other.Focus();
            Require(other.Focused&&original.Focus==box.Handle&&original.Editable&&
              !await Native.Paste("stale",original)&&box.TextLength==0&&other.TextLength==0,
              "Warm test allowed a write after switching fields.");
          }
          await TestDesktop.Focus(host,box);
          Log("PASS: changing fields on the test desktop rejects a stale insertion into either field.");
        }
        for(int pass=0;pass<3;pass++){
          if(pass>0)await TestDesktop.Focus(host,box);
          Require(box.TextLength==0,"Warm test requires an empty field.");
          int changes=0;
          EventHandler count=(sender,e)=>changes++;
          box.TextChanged+=count;
          await floating.Toggle();
          var destination=(Target)RegressionTests.Get(floating,"target");
          Require(floating.IsRecording&&destination.Focus==box.Handle&&destination.Editable,"Warm fixture lost its intended field before recognition.");
          await floating.Toggle();
          for(int i=0;i<20&&box.Text.Length==0&&floating.State==DictationState.Inserted;i++)await Task.Delay(40);
          box.TextChanged-=count;
          Require(floating.State==DictationState.Inserted&&box.Text==floating.LastText&&box.Text.Length>0&&(!Native.IsolatedTest||changes==1),
            "Warm insert "+pass+" state="+floating.State+" correctField="+Native.Matches(destination)+" focused="+box.Focused+
            " modifiersReleased="+Shortcuts.ModifiersDown(0)+" detail="+RegressionTests.Get(floating,"detail")+" worker="+WarmOffline.WorkerId+" changes="+changes+" expectedChars="+floating.LastText.Length+" actualChars="+box.Text.Length);
          Require(WarmOffline.WorkerId==id,"Warm worker unexpectedly replaced between inserts.");
        }
        Log("PASS: three consecutive warm results each reached only the selected textbox exactly once.");
        Require(WarmOffline.WorkerId==id,"App warm setting did not reuse the loaded worker.");Log("PASS: persisted opt-in setting routes actual app recognition/insertion through the warm worker.");
        floating.SetMini(true);await Task.Delay(600);Capture(floating.Mini,report,"optimized-mini");floating.SetMini(false);
        using(var settings=new SettingsDialog(new SpeechSettings(),"",true,keepOfflineWarm:true)){
          settings.Show();settings.Controls.OfType<TabControl>().Single().SelectedIndex=1;await Task.Delay(150);Capture(settings,report,"warm-offline-settings");settings.Close();
        }
        await SetWarmOption(floating,false);await WarmOffline.Released;
        Require(!Exists(id)&&WarmOffline.WorkerId==0&&!store.LoadPreferences().KeepOfflineWarm,"Disabling warm mode did not unload and persist.");
        Log("PASS: disabling warm mode in Settings immediately unloads the worker and persists the choice.");
        await SetWarmOption(floating,true);await TestDesktop.Focus(host,box);await floating.Toggle();await floating.Toggle();
        Require(WarmOffline.WorkerId!=0&&store.LoadPreferences().KeepOfflineWarm,"Re-enabling warm mode did not restore local recognition.");id=WarmOffline.WorkerId;
        floating.Close();await WarmOffline.Released;Require(!Exists(id)&&WarmOffline.WorkerId==0,"App close left its warm worker running.");
      }
      Log("PASS: app close releases the warm model and process.");
      if(beta){
        Log("INFO: beta package uses stock models. Run without -Beta for developer Bilingual and Conversation packs.");
      }else{
        Require(OfflineTranscriber.ModelPath("offline-bilingual")!=OfflineTranscriber.ModelPath("offline-mixed"),"Ava Bilingual must use separate weights.");
        string bilingual=await Recognize(service,fa,"offline-bilingual",false,"Bilingual warm review");
        Require(WarmOffline.WorkerId!=0,"Bilingual model dropped to the CLI.");
        WarmOffline.Stop();await WarmOffline.Released;
        service.KeepOfflineWarm=false;
        string coldBilingual=await Recognize(service,fa,"offline-bilingual",false,"Bilingual cold review");
        Require(!String.IsNullOrWhiteSpace(bilingual)&&!String.IsNullOrWhiteSpace(coldBilingual),"Missing bilingual transcript.");
        service.KeepOfflineWarm=true;
        Log("PASS: Ava Bilingual recognizes public mixed audio through both CLI and warm worker.");
        Require(OfflineTranscriber.ModelPath("offline-conversation")!=OfflineTranscriber.ModelPath("offline-bilingual"),"Conversation must use separate weights.");
        string conversation=await Recognize(service,fa,"offline-conversation",false,"Conversation warm review");
        Require(WarmOffline.WorkerId!=0,"Conversation dropped to the CLI.");
        WarmOffline.Stop();await WarmOffline.Released;
        service.KeepOfflineWarm=false;
        string coldConversation=await Recognize(service,fa,"offline-conversation",false,"Conversation cold review");
        Require(!String.IsNullOrWhiteSpace(conversation)&&!String.IsNullOrWhiteSpace(coldConversation),"Missing conversation transcript.");
        service.KeepOfflineWarm=true;
        Log("PASS: Ava Conversation recognizes public mixed audio through both CLI and warm worker.");
      }
      await Recognize(service,fa,small,false,"Small warm startup");int smallId=WarmOffline.WorkerId;
      await Recognize(service,fa,small,false,"Small warm reuse");
      WarmOffline.Touch();WarmOffline.ReleaseIfIdle(DateTime.UtcNow+TimeSpan.FromSeconds(60));Require(WarmOffline.WorkerId==smallId,"Worker unloaded before the idle limit.");
      WarmOffline.ReleaseIfIdle(DateTime.UtcNow+TimeSpan.FromSeconds(121));await WarmOffline.Released;Require(!Exists(smallId)&&WarmOffline.WorkerId==0,"Two-minute idle policy did not unload the worker.");
      Log("PASS: idle-unload policy retains at 60 seconds and actually releases after simulated 121 seconds.");
      await Recognize(service,fa,small,false,"Small reload after idle");int old=WarmOffline.WorkerId;
      await Recognize(service,fa,large,false,"model switch Small to Large");Require(WarmOffline.WorkerId!=old&&!Exists(old),"Model change retained the previous model process.");
      using(var cancel=new CancellationTokenSource()){
        int pendingWorker=WarmOffline.WorkerId;
        Task<string> pending=service.Run(en,"",large,"",cancel.Token,true);await Task.Delay(100);cancel.Cancel();bool cancelled=false;
        try{await pending;}catch(OperationCanceledException){cancelled=true;}
        Require(cancelled&&WarmOffline.WorkerId==0,"Warm cancellation did not cancel/release.");await WarmOffline.Released;
        Require(pendingWorker!=0&&!Exists(pendingWorker),"Cancelled server survived.");
      }
      Require(reject.Calls==0,"Offline inference invoked a cloud handler.");
      Log("PASS: model switch releases the old model; cancellation kills/releases; zero cloud calls.");Gpu("after unload");
      await CrashLifetime(report,samples);
      await Recognize(service,fa,small,false,"early idle callback setup");
      // Given a loaded worker with 300 ms left, when its callback runs early,
      // then cleanup must still happen when the deadline is reached.
      typeof(WarmOffline).GetField("lastUse",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.UtcNow-TimeSpan.FromMinutes(2)+TimeSpan.FromMilliseconds(300));
      WarmOffline.ReleaseIfIdle(DateTime.UtcNow);
      await Task.Delay(1500);await WarmOffline.Released;
      Require(WarmOffline.WorkerId==0,"Early idle callback did not reschedule worker cleanup.");
      Log("PASS: early idle callback reschedules cleanup instead of retaining the worker.");
      await Recognize(service,fa,small,false,"real idle timer setup");int timedId=WarmOffline.WorkerId;
      await Task.Delay(125000);await WarmOffline.Released;
      Require(WarmOffline.WorkerId==0&&!Exists(timedId),"Real two-minute idle timer left its worker running.");
      Log("PASS: real two-minute wall-clock idle timer unloads the worker without app intervention.");
    }
    [STAThread]private static void Main(string[] args){
      if(args[0]=="--job-child"){
        try{var service=new Transcriber(new OfflineRejectNetwork()){KeepOfflineWarm=true};service.Run(File.ReadAllBytes(Path.Combine(args[2],"jfk.wav")),"","offline-small","",CancellationToken.None,true).GetAwaiter().GetResult();File.WriteAllText(args[1],WarmOffline.WorkerId.ToString());Thread.Sleep(Timeout.Infinite);}
        catch{Environment.ExitCode=1;}return;
      }
      if((args.Length!=3&&(args.Length!=4||args[3]!="--beta"))||(args[2]!="--isolated"&&args[2]!="--desktop"))throw new ArgumentException("Expected --isolated or --desktop.");
      Native.IsolatedTest=args[2]=="--isolated";
#if AVA_WARM_FIXTURE
      if(Native.IsolatedTest){
        Log("MODE: private test desktop, isolated field transport");
        PrivateTestDesktop.Run(()=>RunUi(args));return;
      }
#endif
      Log(Native.IsolatedTest?"MODE: isolated field transport":"MODE: desktop clipboard");
      RunUi(args);
    }
    private static void RunUi(string[] args){
      Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
      Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
      var host=new Form{Text="Ava public-sample warm-worker verification",ClientSize=new Size(680,260),StartPosition=FormStartPosition.CenterScreen};
      TextBox box=Native.IsolatedTest?new IsolatedDestination():new TextBox();
      box.Multiline=true;box.Location=new Point(16,16);box.Size=new Size(648,228);host.Controls.Add(box);
      host.Shown+=async(s,e)=>{
        try{await Run(host,box,args[0],args[1],args.Length==4);}
        catch(Exception error){Log("FAIL: "+error);Environment.ExitCode=1;}
        finally{WarmOffline.Stop();File.WriteAllLines(args[0],Report);host.Close();}
      };Application.Run(host);
    }
  }
}
