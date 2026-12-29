using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed class RegressionCapture : IAudioCapture {
    public float Level { get { return 0; } }
    public float Speech { get { return 0; } }
    public float Activity { get { return 0; } }
    public bool HighNoise { get; set; }
    public bool Active { get; private set; }
    public void Start(string key = "") { Active = true; }
    public byte[] Stop() { Active = false; return new byte[100]; }
    public byte[] TakeSegment() { return new byte[100]; }
    public void KeepRecentSilence() { }
    public void Dispose() { Active = false; }
  }
  internal sealed class RegressionHandler : HttpMessageHandler {
    internal readonly List<bool> English = new List<bool>();
    internal int Status = 200;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) {
      var languages = new List<string>();
      foreach(var part in (MultipartFormDataContent)request.Content)
        if(part.Headers.ContentDisposition.Name.Trim('"')=="languages[]")languages.Add(await part.ReadAsStringAsync());
      RegressionTests.Require(languages.Count==1&&(languages[0]=="fa"||languages[0]=="en"),"Missing or invalid multipart language field.");
      English.Add(languages[0]=="en");
      await Task.Delay(20, token);
      return new HttpResponseMessage((HttpStatusCode)Status) { Content = new StringContent("{\"text\":\"hello\"}") };
    }
  }
  internal static class RegressionTests {
    private static readonly List<string> Report = new List<string>();
    private static int failures;
    internal static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    internal static object Get(object value, string field) { var flags=BindingFlags.Instance|BindingFlags.NonPublic;
      var info=value.GetType().GetField(field,flags);
      return info!=null?info.GetValue(value):value.GetType().GetProperty(field,flags).GetValue(value,null); }
    internal static void Set(object value, string field, object data) { value.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(value, data); }
    internal static MethodInfo Method(Type type, string name) { return type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic); }
    internal static void Check(string name, Action test) {
      try { test(); Log("PASS: " + name); }
      catch (Exception error) { failures++; Log("FAIL: " + name + " — " + error.GetBaseException().Message); }
    }
    private static void Log(string text) { Report.Add(text); Console.WriteLine(text); }
    private static string ProcessText(string text, string glossary) {
      Type type = typeof(FloatingForm).Assembly.GetType("Ava.TranscriptText");
      if (type != null) return (string)Method(type, "Apply").Invoke(null, new object[] { text, false, true, glossary });
      return Punctuation.Apply(PersianNumbers.Apply(Abbreviations.Apply(MedicalTerms.Apply(CustomGlossary.Apply(text, glossary)))));
    }
    private static void Glossary() {
      Check("custom glossary preserves URLs and email", () => {
        Require(CustomGlossary.Apply("hello https://example.com a@b.test", "hello=hi") == "hi https://example.com a@b.test", "Protected links must not be looked up as glossary terms.");
      });
      Check("custom output wins over every built-in pass", () => {
        string term = "\u0636\u0631\u0628\u0627\u0646 \u0642\u0644\u0628";
        Require(ProcessText(term, term + "=heart rate") == "heart rate", "Built-in abbreviations overwrote user output.");
        Require(ProcessText("custom", "custom=new line") == "new line", "Spoken-punctuation processing overwrote user output.");
        Require(ProcessText(term + " custom", "custom=heart rate") == "HR heart rate", "Unprotected built-in terminology stopped working.");
      });
      Check("normalized duplicate glossary keys do not crash", () => {
        Require(CustomGlossary.Apply("\u06a9", "\u06a9=first\n\u0643=second") == "first", "First normalized key should win.");
      });
    }
    private static Task Finish(FloatingForm floating, bool english) {
      return (Task)Method(typeof(FloatingForm), "Finish").Invoke(floating, new object[] { false, false, false, english });
    }
    private static async Task Lifecycle(Form host) {
      var handler = new RegressionHandler();
      using (var floating = new FloatingForm(true, new Transcriber(handler), null, null, new RegressionCapture())) {
        Set(floating, "autoInsert", false); floating.Show();
        await Finish(floating, true);
        await floating.RetryAudio();
        Check("Retry retains English mode with the recorded audio", () => Require(handler.English.Count == 2 && handler.English[0] && handler.English[1], "English-only recording retried in Persian mode."));
        handler.Status = 429;
        await Finish(floating, true);
        handler.Status = 200;
        await floating.RetryAudio();
        Check("Retry after provider failure retains audio language", () => Require(handler.English[handler.English.Count - 1], "Failed English recording retried in Persian mode."));
        if (floating.Preview != null) floating.Preview.Close();
        floating.BeginInvoke(new Action(() => floating.OpenSettings()));
        await Task.Delay(200);
        var settings = Application.OpenForms.OfType<SettingsDialog>().FirstOrDefault();
        Native.PostMessage(floating.Handle, 0x0312, new IntPtr(1), IntPtr.Zero);
        await Task.Delay(200);
        Check("Settings blocks global record hotkeys", () => Require(settings != null && !floating.IsRecording, "Record shortcut started capture behind the Settings dialog."));
        if (settings != null) { settings.DialogResult = DialogResult.Cancel; settings.Close(); }
        await Task.Delay(100);
        if (floating.IsRecording) await floating.Toggle();
        Check("Settings modal guard is reset after Cancel", () => Require(!(bool)Get(floating, "dialogOpen"), "Settings left shortcut handling locked."));
        Check("explicit English selection works without a held shortcut", () => {
          var select = Method(typeof(FloatingForm), "SetEnglishMode");
          Require(select != null, "Explicit Persian/English selection is missing.");
          select.Invoke(floating, new object[] { true });
          Require((bool)Method(typeof(FloatingForm), "TakeHoldVote").Invoke(floating, null), "Explicit English mode still requires holding a shortcut.");
          select.Invoke(floating, new object[] { false });
          Require(!(bool)Method(typeof(FloatingForm), "TakeHoldVote").Invoke(floating, null), "Persian selection did not restore the default.");
        });
        floating.Close();
      }
      host.Activate();
    }
    private static void Preferences(string reportPath) {
      Check("language preference survives isolated storage roundtrip", () => {
        string folder = Path.Combine(Path.GetDirectoryName(reportPath), "isolated-language-preferences");
        var store = new LocalStore(folder);
        var value = new LocalPreferences();
        var property = typeof(LocalPreferences).GetProperty("EnglishMode");
        Require(property != null, "Language choice is not persisted.");
        property.SetValue(value, true, null); store.SavePreferences(value);
        Require((bool)property.GetValue(store.LoadPreferences(), null), "Saved English selection was not restored.");
        using (var floating = new FloatingForm(true, new Transcriber(new RegressionHandler()), null, store, new RegressionCapture())) {
          Require((bool)Method(typeof(FloatingForm), "TakeHoldVote").Invoke(floating, null), "Startup ignored the saved English choice.");
          Method(typeof(FloatingForm), "SetEnglishMode").Invoke(floating, new object[] { false });
          Require(!(bool)property.GetValue(store.LoadPreferences(), null), "Menu language selection was not saved.");
          floating.Close();
        }
      });
    }
    [STAThread] private static void Main(string[] args) {
      Native.SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
      string reportPath = args[0];
      var host = new Form { Text = "Ava isolated reliability regression tests" };
      host.Shown += async (sender, eventArgs) => {
        try { PersianTextRegression.Run(); NumberSafetyRegression.Run(); SuggestionSafetyRegression.Run(); RecorderRegression.Run(); ConfidenceRegression.Run(); ArgonRegression.Run(); Glossary(); await Lifecycle(host); Preferences(reportPath); PreviewRegression.Run(); RawPreviewRegression.Run(); await ReleaseRegression.Run(reportPath); RedesignTests.Run(reportPath); await RibbonTests.Run(reportPath); SpeechTests.Regression(reportPath); }
        catch (Exception error) { failures++; Log("FAIL: regression harness — " + error); }
        finally {
          Log("Regression failures: " + failures);
          File.WriteAllLines(reportPath, Report); Environment.ExitCode = failures == 0 ? 0 : 1; host.Close();
        }
      };
      Application.Run(host);
    }
  }
}
