using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class GoogleProviderTest {
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    internal static async Task Run(Transcriber service,TestHandler handler,List<string> report) {
      byte[] wav=new byte[100];handler.Delay=20;
      string text=await service.Run(wav,"test-only-google","gemini-3.8-flash","Kubernetes",CancellationToken.None);
      Require(text.Contains("لطفاً")&&text.Contains("presentation")&&!text.Contains("internal reasoning"),"Google response parsing or thought filtering failed.");
      Require(handler.GoogleEndpoint&&handler.GoogleHeader&&!handler.OpenAiHeader,"Google endpoint or isolated credential header failed.");
      Require(handler.Body.Contains(Convert.ToBase64String(wav))&&handler.Body.Contains("audio/wav")&&handler.Body.Contains("Kubernetes")&&handler.Body.Contains("without translation")&&!handler.Body.Contains("test-only-google"),"Google inline WAV/prompt or key exclusion failed.");
      handler.FinishReason="MAX_TOKENS";bool rejected=false;
      try{await service.Run(wav,"test-only-google","gemini-3.8-flash","",CancellationToken.None);}catch(InvalidOperationException){rejected=true;}
      Require(rejected,"Incomplete Google transcript was accepted.");handler.FinishReason="STOP";
      handler.Status=429;rejected=false;
      try{await service.Run(wav,"test-only-google","gemini-3.8-flash","",CancellationToken.None);}catch(InvalidOperationException error){rejected=error.Message.Contains("Google quota");}
      Require(rejected,"Google quota error was not actionable.");handler.Status=200;
      using(var cancellation=new CancellationTokenSource()){cancellation.Cancel();rejected=false;try{await service.Run(wav,"test-only-google","gemini-3.8-flash","",cancellation.Token);}catch(OperationCanceledException){rejected=true;}Require(rejected,"Google cancellation did not propagate.");}
      report.Add("PASS: Google REST routing, header-only key isolation, inline WAV, bilingual vocabulary prompt, thought filtering, incomplete response rejection, quota error and cancellation (simulated provider).");
    }
    internal static async Task Settings(List<string> report,Action<Form,string> capture) {
      var original=new SpeechSettings {Provider=SpeechProvider.OpenAI,OpenAiKey="test-only",GoogleKey="test-only-google"};
      using(var dialog=new SettingsDialog(original,"Kubernetes",true)) {
        dialog.Show();dialog.Controls.OfType<TabControl>().Single().SelectedIndex=1;await Task.Delay(160);capture(dialog,"native-settings");
        var provider=dialog.Fields<ComboBox>().Single(c=>c.AccessibleName=="Speech provider");
        provider.SelectedIndex=1;await Task.Delay(100);capture(dialog,"google-settings");
        var key=dialog.Fields<TextBox>().Single(c=>c.AccessibleName=="Google Gemini API key");
        Require(key.UseSystemPasswordChar&&key.Text=="test-only-google","Google field is unmasked or has the wrong provider key.");key.Text="edited-google-test";
        provider.SelectedIndex=2;Require(key.Text=="test-only","Provider switch exposed the wrong key.");provider.SelectedIndex=1;Require(key.Text=="edited-google-test","Provider switch discarded draft key.");
        ((Button)dialog.CancelButton).PerformClick();Require(original.GoogleKey=="test-only-google"&&dialog.Settings==null,"Cancel changed live provider settings.");
      }
      using(var dialog=new SettingsDialog(new SpeechSettings(),"",true)) {
        dialog.Show();dialog.Controls.OfType<TabControl>().Single().SelectedIndex=1;await Task.Delay(160);
        var provider=dialog.Fields<ComboBox>().Single(c=>c.AccessibleName=="Speech provider");
        var model=dialog.Fields<ComboBox>().Single(c=>c.AccessibleName=="Transcription model");
        var key=dialog.Fields<TextBox>().Single(c=>c.AccessibleName=="No API key needed for offline mode");
        Require(provider.SelectedIndex==0&&!key.Enabled&&key.Text==""&&OfflineModels.Selected(model.SelectedItem)=="offline-large-v3-turbo","Offline default or no-key state failed.");
        capture(dialog,"offline-settings-large");model.SelectedIndex=1;await Task.Delay(80);capture(dialog,"offline-settings-small");
        provider.SelectedIndex=2;provider.SelectedIndex=0;
        Require(OfflineModels.Selected(model.SelectedItem)=="offline-small","Offline model draft lost across provider switch.");
        var hold=dialog.Fields<RadioButton>().Single(c=>c.Text.StartsWith("Hold ",StringComparison.Ordinal));hold.Checked=true;
        var dictionary=dialog.Fields<TextBox>().Single(c=>c.AccessibleName=="Custom dictionary");dictionary.Text="Kubernetes, presentation";dialog.Controls.OfType<TabControl>().Single().SelectedIndex=2;capture(dialog,"settings-hold-dictionary");
        ((Button)dialog.AcceptButton).PerformClick();Require(dialog.HoldToTalk&&dialog.Vocabulary=="Kubernetes, presentation","Hold-to-talk/dictionary Save failed.");Require(dialog.Settings.IsOffline&&dialog.Settings.Model=="offline-small","Smaller offline model was not saved.");
      }
      report.Add("PASS: offline default, disabled empty key field, both native model choices, draft isolation and smaller-model Save.");
      original.Provider=SpeechProvider.Google;
      using(var dialog=new SettingsDialog(original,"Kubernetes",true)) {
        dialog.Show();await Task.Delay(80);((Button)dialog.AcceptButton).PerformClick();
        Require(dialog.Settings!=null&&dialog.Settings.IsGoogle&&dialog.Settings.GoogleKey=="test-only-google"&&dialog.Settings.OpenAiKey=="test-only","Save changed provider key isolation.");
      }
      report.Add("PASS: real native Google/OpenAI selector, masked separate key drafts, Save/Cancel behavior and Google settings capture.");
    }
  }
}
