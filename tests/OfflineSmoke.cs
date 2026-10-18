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
    private static async Task Complete(FloatingForm floating, Task pending) {
      if (await Task.WhenAny(pending, Task.Delay(80000)) != pending) {
        await floating.Toggle(); await pending; throw new Exception("Offline test exceeded 80 seconds; cancelled its worker.");
      }
      await pending;
    }
    private static async Task RecordSample(Form host, TextBox box, FloatingForm floating) {
      await TestDesktop.Focus(host,box);
      await floating.Toggle(); Require(floating.IsRecording, "Offline recording action did not start.");
      await Complete(floating, floating.Toggle()); await Task.Delay(150);
      Require(!floating.IsBusy && floating.State == DictationState.Inserted, "Offline result was not inserted: " + floating.State);
      Require(box.Text == floating.LastText && box.Text.Length > 10, "Offline transcript did not reach the native field.");
    }
    [STAThread] private static void Main(string[] args) {
      Native.SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
      string report = args[0], samples = args[1];
      var host = new Form { Text = "Ava offline public-sample verification", ClientSize = new Size(680,260), StartPosition = FormStartPosition.CenterScreen };
      var box = new TextBox { Multiline = true, Location = new Point(16,16), Size = new Size(648,228), Font = new Font("Tahoma",14) };
      host.Controls.Add(box);
      host.Shown += async (sender, eventArgs) => {
        try {
          var handler = new OfflineRejectNetwork();
          var capture = new OfflineSampleCapture { Audio = File.ReadAllBytes(Path.Combine(samples,"persian-english.mp3")) };
          string[] before = Directory.GetDirectories(Path.GetTempPath(),"Ava-*");
          using (var floating = new FloatingForm(true,new Transcriber(handler),new SpeechSettings(),null,capture)) {
            floating.Show(); floating.LastText = "";
            var watch = Stopwatch.StartNew();
            floating.SetEnglishMode(false); await RecordSample(host,box,floating);
            Require(System.Text.RegularExpressions.Regex.IsMatch(box.Text,"[\u0600-\u06ff]"),"Persian offline selection produced no Persian letters.");
            Log("PASS: explicit Persian -> bundled GPU model -> native insertion; " + watch.Elapsed.TotalSeconds.ToString("F2") + " seconds.");
            Capture(floating,report,"offline-persian-toolbar");
            capture.Audio = File.ReadAllBytes(Path.Combine(samples,"jfk.wav"));
            floating.SetEnglishMode(true); await RecordSample(host,box,floating);
            Require(box.Text.IndexOf("country",StringComparison.OrdinalIgnoreCase)>=0,"English public sample was not recognized in English.");
            Log("PASS: explicit English -> same offline model -> native English insertion.");
            floating.SetEnglishMode(false);await TestDesktop.Focus(host,box);
            await Complete(floating,floating.RetryAudio());await Task.Delay(150);
            Require(floating.State==DictationState.Inserted&&box.Text.IndexOf("country",StringComparison.OrdinalIgnoreCase)>=0,"Retry did not retain the English recording after selecting Persian.");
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
              var language=settings.Controls.OfType<ComboBox>().Single(control=>control.AccessibleName=="Dictation language");
              settings.ScrollControlIntoView(language);Capture(settings,report,"offline-language-settings");
              Require(language.SelectedIndex==1,"Settings ignored English selection.");settings.Close();
            }
            Task pending=floating.RetryAudio();await Task.Delay(150);await floating.Toggle();await pending;
            Require(!floating.IsBusy&&floating.State==DictationState.Error,"Offline cancellation did not finish cleanly.");
            Require(Process.GetProcessesByName("whisper-cli").Length==0,"Offline worker survived cancellation.");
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
