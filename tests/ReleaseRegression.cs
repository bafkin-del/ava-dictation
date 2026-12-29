using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class ReleaseRegression {
    private static void Require(bool value){RegressionTests.Require(value,"Unexpected state.");}
    private static void Render(Form form,string folder,string name){
      using(var bitmap=new Bitmap(form.Width,form.Height)){
        form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.Size));
        bitmap.Save(Path.Combine(folder,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
      }
    }
    private sealed class LateHandler:HttpMessageHandler {
      internal readonly TaskCompletionSource<bool> Started=new TaskCompletionSource<bool>();
      internal readonly TaskCompletionSource<bool> Release=new TaskCompletionSource<bool>();
      protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
        Started.TrySetResult(true);await Release.Task;
        return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"text\":\"late\"}")};
      }
    }
    private static Task Segment(FloatingForm form){
      return (Task)RegressionTests.Method(typeof(FloatingForm),"Finish").Invoke(form,new object[]{false,true,false,true});
    }
    internal static async Task Run(string report){
      var folder=Path.GetDirectoryName(report);
      var late=new LateHandler();
      using(var form=new FloatingForm(true,new Transcriber(late),null,null,new RegressionCapture())){
        RegressionTests.Set(form,"autoInsert",false);form.Show();
        string before=form.LastText;var pending=Segment(form);
        await late.Started.Task;await form.Toggle();late.Release.SetResult(true);await pending;
        RegressionTests.Check("late provider completion cannot replace a cancelled note",()=>Require(!form.IsBusy&&form.LastText==before&&form.State==DictationState.Error));
        form.Close();
      }
      var handler=new RegressionHandler();
      using(var form=new FloatingForm(true,new Transcriber(handler),null,null,new RegressionCapture())){
        RegressionTests.Set(form,"autoInsert",false);form.Show();
        await Segment(form);form.Preview.Close();handler.Status=429;await Segment(form);
        handler.Status=200;await form.RetryAudio();
        RegressionTests.Check("actual Auto retry appends failed phrase and keeps first result",()=>Require(form.LastText=="hello"+Environment.NewLine+"hello"&&form.Preview!=null));
        await form.RetryAudio();
        RegressionTests.Check("second retry does not duplicate a successful Auto segment",()=>Require(form.LastText=="hello"+Environment.NewLine+"hello"));
        form.Preview.Editor.Text="Manual edit";form.Preview.Close();form.TogglePreview();
        RegressionTests.Check("collapse preserves manual edit protection",()=>Require(form.Preview.ManualEdits&&!form.Preview.UseRawTranscript()&&form.LastText=="Manual edit"));
        form.ClearNote();
        RegressionTests.Check("clear removes original, confidence, audio and retry state",()=>Require(form.LastText==""&&form.Preview==null&&RegressionTests.Get(form,"audio")==null&&RegressionTests.Get(form,"audioSession")==null&&((ConfidenceText)RegressionTests.Get(form,"pendingConfidence")).Text==""&&(string)RegressionTests.Get(form,"lastRawText")==""));
        form.Close();
      }
      var capture=new RegressionCapture();
      using(var form=new FloatingForm(true,new Transcriber(handler),null,null,capture)){
        form.Show();string old=form.LastText;
        await form.Toggle();capture.Dispose();await Task.Delay(500);
        RegressionTests.Check("manual capture detects a stopped microphone",()=>Require(!form.IsRecording&&!form.IsBusy&&form.State==DictationState.Error&&form.LastText==old));
        form.Close();
      }
      RegressionTests.Check("note recovery opt-out skips old text and future saves",()=>{
        var store=new LocalStore(Path.Combine(folder,"opt-out"));
        store.SavePreferences(new LocalPreferences{DisableRecovery=true,OfflineModel="offline-small"});
        store.SaveNote("old");
        using(var form=new FloatingForm(true,new Transcriber(handler),null,store,new RegressionCapture())){
          Require(form.LastText==""&&((SpeechSettings)RegressionTests.Get(form,"speech")).OfflineModel=="offline-small");
          form.LastText="do not persist";form.Close();
        }
        Require(store.LoadNote()=="old");store.DeleteNote();Require(!store.HasNote);
      });
      RegressionTests.Check("settings sections stay inside the client area and retain draft values",()=>{
        var draft=new SpeechSettings{OpenAiKey="test-only",GoogleKey="test-google"};
        using(var form=new SettingsDialog(draft,"sample",true,pauseSeconds:2,followUpSeconds:12,reviewUncertain:true)){
          form.Show();var pages=form.Controls.OfType<TabControl>().Single();Require(pages.TabPages.Count==7);
          foreach(TabPage page in pages.TabPages){
            pages.SelectedTab=page;form.PerformLayout();form.Refresh();
            Require(((Button)form.AcceptButton).Bottom<=form.ClientSize.Height&&page.Controls.Cast<Control>().All(c=>!c.Visible||c.Right<=page.DisplayRectangle.Width));
            Render(form,folder,"settings-"+page.Text);
          }
          var mode=form.Fields<RadioButton>().Single(x=>x.AccessibleName=="Auto mode");
          var hold=form.Fields<RadioButton>().Single(x=>x.Text.StartsWith("Hold "));
          mode.Checked=true;hold.Checked=true;Require(!mode.Checked);mode.Checked=true;Require(!hold.Checked);
          ((Button)form.AcceptButton).PerformClick();
          Require(form.PauseSeconds==2&&form.FollowUpSeconds==12&&form.ReviewUncertain&&form.AutoMode&&!form.HoldToTalk);
        }
      });
      RegressionTests.Check("glossary validation stops saving and local preview uses the draft",()=>{
        using(var form=new SettingsDialog(new SpeechSettings(),"",true)){
          form.Show();var box=form.Fields<TextBox>().Single(x=>x.AccessibleName=="Custom glossary, one Persian equals Latin pair per line");
          box.Text="x=term\r\nx=duplicate";((Button)form.AcceptButton).PerformClick();Require(form.Visible&&form.Settings==null&&box.Visible);
          box.Text="x=term";form.Fields<TextBox>().Single(x=>x.AccessibleName=="Sample text").Text="x";
          form.Fields<Button>().Single(x=>x.Text=="Try locally").PerformClick();
          Require(form.Fields<TextBox>().Single(x=>x.AccessibleName=="Cleanup result").Text=="term");
          ((Button)form.CancelButton).PerformClick();Require(form.Settings==null);
        }
      });
      RegressionTests.Check("settings save and cancel isolate masked provider keys",()=>{
        using(var form=new SettingsDialog(new SpeechSettings{Provider=SpeechProvider.Google,GoogleKey="first",OpenAiKey="second"},"",true)){
          form.Show();var provider=form.Fields<ComboBox>().Single(x=>x.AccessibleName=="Speech provider");
          var key=form.Fields<TextBox>().Single(x=>x.AccessibleName=="Google Gemini API key");
          Require(key.UseSystemPasswordChar&&key.Text=="first");key.Text="edited";
          provider.SelectedIndex=2;Require(key.Text=="second");provider.SelectedIndex=1;Require(key.Text=="edited");
          ((Button)form.CancelButton).PerformClick();Require(form.Settings==null);
        }
      });
      using(var preview=new PreviewForm("one\r\ntwo three",true,()=>Task.FromResult(false),()=>Task.FromResult(0),"","one two three")){
        preview.Show();
        var confidence=new ConfidenceText("one\r\ntwo three",new List<ConfidenceSpan>{new ConfidenceSpan{Start=5,Length=3},new ConfidenceSpan{Start=9,Length=5}});
        preview.SetConfidence(confidence);
        RegressionTests.Check("F8 review navigates multiline confidence in both directions",()=>{
          Require(preview.UncertainCount==2&&preview.NextMark()&&preview.Editor.SelectedText=="two");
          Require(preview.NextMark(true)&&preview.Editor.SelectedText=="three");
          Require(preview.NextMark()&&preview.Editor.SelectedText=="two");
          preview.Editor.Text="edited";Require(!preview.NextMark());
        });
        preview.Editor.Text=String.Join(" ",Enumerable.Repeat("metforman",15));
        await Task.Delay(650);
        var chips=(Control)RegressionTests.Get(preview,"chips");
        RegressionTests.Check("overflow corrections are accessible without a clipped second row",()=>{
          Require(chips.Controls.Cast<Control>().Any(c=>c.AccessibleName=="More spelling corrections"));
          Require(chips.Controls.Cast<Control>().All(c=>c.Bottom<=chips.Height&&c.Left>=0));
        });
        preview.ToggleRawView();Render(preview,folder,"preview-overflow");preview.Close();
      }
    }
  }
}
