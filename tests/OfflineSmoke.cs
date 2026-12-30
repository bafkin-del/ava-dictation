using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed class OfflineSampleCapture : IAudioCapture {
    internal byte[] Audio;
    public float Level { get { return 0; } }
    public float Speech { get { return 0; } }
    public float Activity { get { return 0; } }
    public bool HighNoise { get; set; }
    public bool Active { get; private set; }
    public void Start(string key = "") { Active = true; }
    public byte[] Stop() { Active = false; return Audio; }
    public byte[] TakeSegment() { return Audio; }
    public void KeepRecentSilence() { }
    public void Dispose() { Active = false; }
  }
  internal sealed class OfflineRejectNetwork : HttpMessageHandler {
    internal int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) {
      Calls++; throw new Exception("Offline test attempted a cloud HTTP request.");
    }
  }
  internal static class OfflineSmoke {
    private static readonly List<string> Report = new List<string>();
    private static void Log(string value) { Report.Add(value); Console.WriteLine(value); }
    private static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    private static void Capture(Form form, string report, string name) {
      form.Refresh(); Application.DoEvents(); Native.DwmFlush(); Native.Rect bounds; Native.GetWindowRect(form.Handle, out bounds);
      using (var image = new Bitmap(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top)) {
        using (var graphics = Graphics.FromImage(image)) graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, image.Size);
        image.Save(Path.Combine(Path.GetDirectoryName(report), name + ".png"));
      }
    }
    private static async Task TestRibbon(Form host,TextBox destination){
      using(var app=new FloatingForm(true,new Transcriber(new RegressionHandler()),null,null,new RegressionCapture())){
        app.Show();await TestDesktop.Focus(host,destination);
        RegressionTests.Set(app,"autoInsert",false);
        await app.Toggle();await app.Toggle();
        var primary=(RibbonButton)RegressionTests.Get(app,"primary");
        Require(app.Preview!=null&&app.Preview.RibbonMode&&destination.Focused&&primary.InsertAction,
          "Quick review expected the original field. Preview="+(app.Preview!=null)+" strip="+(app.Preview!=null&&app.Preview.RibbonMode)
          +" focus="+destination.Focused+" active="+(Form.ActiveForm==null?"none":Form.ActiveForm.GetType().Name)+" action="+primary.Text+" state="+app.State+" status="+RegressionTests.Get(app,"detail"));
        var saved=app.LastText;
        int writes=0;
        EventHandler changed=(o,e)=>writes++;
        destination.TextChanged+=changed;
        try{
          primary.PerformClick();
          primary.PerformClick();
          await Task.Delay(350);
          Require(writes==1&&destination.Text==saved&&app.Preview==null&&app.State==DictationState.Inserted,"Quick insertion duplicated, changed, or lost text.");
        }finally{destination.TextChanged-=changed;}
        Log("PASS: quick review keeps the original field active and inserts once even on a double click.");
        await TestDesktop.Focus(host,destination);
        await app.Toggle();await app.Toggle();
        Require(app.Preview!=null&&app.Preview.RibbonMode,"Second short note skipped the quick strip.");
        using(var other=new IsolatedDestination{Location=new Point(4,4),Size=new Size(152,24)}){
          host.Controls.Add(other);other.BringToFront();other.Focus();
          Require(other.Focused,"Fixture could not focus second field.");
          primary.PerformClick();await Task.Delay(200);
          Require(other.Text==""&&destination.Text==""&&app.LastText==saved&&app.Preview!=null&&!app.Preview.RibbonMode,"Changed destination accepted text or lost the note.");
        }
        Log("PASS: quick action on a stale field holds the draft for editing without pasting.");
        app.Close();
      }
    }
    // Control completion explicitly. The assertion must not depend on inference speed.
    private sealed class DelayedResponse:HttpMessageHandler {
      internal readonly TaskCompletionSource<HttpResponseMessage> Result=new TaskCompletionSource<HttpResponseMessage>();
      protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
        return Result.Task;
      }
    }
    private static async Task TestDelayedReview(Form host,TextBox original){
      var handler=new DelayedResponse();
      using(var app=new FloatingForm(true,new Transcriber(handler),null,null,new RegressionCapture()))
      using(var other=new IsolatedDestination{Top=4,Width=155}){
        host.Controls.Add(other);other.BringToFront();app.Show();
        await TestDesktop.Focus(host,original);
        await app.Toggle();
        var pending=app.Toggle();
        Require(app.IsBusy,"Delayed test must be transcribing.");
        other.Focus();
        Require(other.Focused,"Could not select the second field.");
        string note=String.Join(" ",Enumerable.Repeat("Sample meeting notes",14));
        handler.Result.SetResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK){
          Content=new StringContent("{\"text\":\""+note+"\"}")
        });
        await Complete(app,pending);await Task.Delay(150);
        Require(app.State==DictationState.Ready&&app.Preview!=null&&!app.Preview.RibbonMode&&app.LastText.Length>180,
          "The delayed transcript did not open for full review.");
        Require(other.Focused&&Native.GetForegroundWindow()==host.Handle&&other.TextLength==0&&original.TextLength==0,
          "A delayed full note took keyboard focus or inserted text after the destination changed.");
        Require(!await app.InsertPreview()&&other.TextLength==0&&original.TextLength==0,"A stale destination remained attached.");
        app.Close();
      }
      Log("PASS: delayed full review preserves the new focus, discards the stale target and keeps the note.");
    }
    private static bool EngineStillRunning() {
      // A different installation may legitimately be transcribing at the same time.
      foreach(var process in Process.GetProcessesByName("whisper-cli")){
        using(process)try{
          if(!process.HasExited&&String.Equals(process.MainModule.FileName,OfflineTranscriber.EnginePath,StringComparison.OrdinalIgnoreCase))return true;
        }catch(InvalidOperationException){/* Process exited during enumeration. */}
      }
      return false;
    }
    private static async Task Complete(FloatingForm floating, Task pending) {
      if (await Task.WhenAny(pending, Task.Delay(80000)) != pending) {
        await floating.Toggle(); await pending; throw new Exception("Offline test exceeded 80 seconds; cancelled its worker.");
      }
      await pending;
    }
    private static async Task RecordSample(Form host, TextBox box, FloatingForm floating) {
      await TestDesktop.Focus(host,box);
      Target expected=Native.Capture();
      await floating.Toggle(); Require(floating.IsRecording, "Offline recording action did not start.");
      await Complete(floating, floating.Toggle()); await Task.Delay(150);
      if(floating.State!=DictationState.Inserted)Log("Field valid at completion="+Native.Matches(expected)+" host focused="+(Native.GetForegroundWindow()==host.Handle)+" status="+RegressionTests.Get(floating,"detail"));
      Require(!floating.IsBusy && floating.State == DictationState.Inserted, "Offline result was not inserted: " + floating.State);
      Require(box.Text == floating.LastText && box.Text.Length > 10, "Offline transcript did not reach the native field.");
    }
    [STAThread] private static void Main(string[] args) {
      if(args.Length!=3||(args[2]!="--isolated"&&args[2]!="--desktop"))throw new ArgumentException("Expected --isolated or --desktop.");
      Native.IsolatedTest=args[2]=="--isolated";
      Log(Native.IsolatedTest?"MODE: isolated field transport":"MODE: desktop clipboard");
      Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
      Native.SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
      string report = args[0], samples = args[1];
      var host = new Form { Text = "Ava offline public-sample verification", ClientSize = new Size(680,260), StartPosition = FormStartPosition.CenterScreen };
      TextBox box = Native.IsolatedTest ? new IsolatedDestination() : new TextBox();
      box.Multiline=true;box.Location=new Point(16,16);box.Size=new Size(648,228);box.Font=new Font("Tahoma",14);
      host.Controls.Add(box);
      host.Shown += async (sender, eventArgs) => {
        try {
          if(Native.IsolatedTest){await WindowsFields.Check(host,Log);await TestRibbon(host,box);await TestDelayedReview(host,box);}
          var handler = new OfflineRejectNetwork();
          var capture = new OfflineSampleCapture { Audio = File.ReadAllBytes(Path.Combine(samples,"persian-english.mp3")) };
          string[] before = Directory.GetDirectories(Path.GetTempPath(),"Ava-*");
          using (var floating = new FloatingForm(true,new Transcriber(handler),new SpeechSettings(),null,capture)) {
            floating.Show(); floating.LastText = "";
            var watch = Stopwatch.StartNew();
            floating.SetEnglishMode(false); await RecordSample(host,box,floating);
            Require(System.Text.RegularExpressions.Regex.IsMatch(box.Text,"[\u0600-\u06ff]"),"Persian offline selection produced no Persian letters.");
            Log("PASS: explicit Persian -> offline model -> native insertion; " + watch.Elapsed.TotalSeconds.ToString("F2") + " seconds.");
            Capture(floating,report,"offline-persian-toolbar");
            capture.Audio = File.ReadAllBytes(Path.Combine(samples,"jfk.wav"));
            floating.SetEnglishMode(true); await RecordSample(host,box,floating);
            Require(box.Text.IndexOf("country",StringComparison.OrdinalIgnoreCase)>=0,"English public sample was not recognized in English.");
            Log("PASS: explicit English -> same offline model -> native English insertion.");
            floating.SetEnglishMode(false);await TestDesktop.Focus(host,box);
            Target original=(Target)RegressionTests.Get(floating,"target");
            Require(Native.Matches(original),"Test field identity changed before Retry.");
            bool lostHost=false,lostBox=false;
            using(var monitor=new System.Windows.Forms.Timer{Interval=80}){
              monitor.Tick+=(s,e)=>{if(floating.IsBusy){lostHost|=Native.GetForegroundWindow()!=host.Handle;lostBox|=!box.Focused;}};
              monitor.Start();await Complete(floating,floating.RetryAudio());monitor.Stop();
            }
            await Task.Delay(150);
            if(lostHost||lostBox)Log("Fixture focus changed during retry. Window="+lostHost+" field="+lostBox);
            Require(floating.State==DictationState.Inserted&&box.Text.IndexOf("country",StringComparison.OrdinalIgnoreCase)>=0,"Retry failed. state="+floating.State+" / audioEnglish="+RegressionTests.Get(floating,"audioEnglish")+" / target still valid="+Native.Matches((Target)RegressionTests.Get(floating,"target"))+" / status="+RegressionTests.Get(floating,"detail"));
            Require((bool)RegressionTests.Get(floating,"audioEnglish"),"Retry changed the retained audio language.");
            Log("PASS: English recording Retry remains English after selecting Persian for the next recording.");
            floating.TogglePreview();await Task.Delay(200);Capture(floating.Preview,report,"offline-english-preview");floating.TogglePreview();
            using(var preview=new PreviewForm("metforman metforman",false,()=>Task.FromResult(false),()=>Task.FromResult(0))) {
              preview.StartPosition=FormStartPosition.CenterScreen;preview.Show();await Task.Delay(150);
              var suggestion=new Suggestion{Start=10,Length=9,Original="metforman",Options=new[]{"metformin"}};
              Require(preview.ApplySuggestion(suggestion,"metformin",(int)RegressionTests.Get(preview,"textRevision")),"Preview correction was not applied.");
              Capture(preview,report,"preview-single-correction");
              preview.Controls.OfType<PillButton>().Single(button=>button.Text=="Undo fix").PerformClick();
              Require(preview.Editor.Text=="metforman metforman","Undo fix button failed.");preview.Close();
            }
            using(var settings=new SettingsDialog(new SpeechSettings(),"",true,englishMode:true)) {
              settings.Show();await Task.Delay(150);
              var language=settings.Fields<ComboBox>().Single(control=>control.AccessibleName=="Dictation language");
              settings.Controls.OfType<TabControl>().Single().SelectedTab=(TabPage)language.Parent;Capture(settings,report,"offline-language-settings");
              Require(language.SelectedIndex==1,"Settings ignored English selection.");settings.Close();
            }
            Require(!(bool)RegressionTests.Get(floating,"editedNote"),"Opening a preview incorrectly marked the unedited note as edited.");
            Task pending=floating.RetryAudio();await Task.Delay(150);await floating.Toggle();await pending;
            Require(!floating.IsBusy&&floating.State==DictationState.Error,"Offline cancellation did not finish cleanly.");
            Require(!EngineStillRunning(),"Offline worker survived cancellation.");
            Require(Directory.GetDirectories(Path.GetTempPath(),"Ava-*").Length==before.Length,"Offline temporary files leaked.");
            Require(handler.Calls==0,"Offline path made HTTP requests.");
            Log("PASS: offline cancel releases worker/temp files; zero cloud HTTP calls.");floating.Close();
          }
        } catch(Exception error) { Log("FAIL: "+error); Environment.ExitCode=1; }
        finally { File.WriteAllLines(report,Report);host.Close(); }
      };
      Application.Run(host);
    }
  }
}
