using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Ava {
  internal static class RedesignTests {
    private static void Require(bool ok,string detail){RegressionTests.Require(ok,detail);}
    private static void Test(string name,Action check){
      RegressionTests.Check(name,()=>{try{check();}finally{Ui.Configure("light",false,false);}});
    }
    private static T Get<T>(object instance,string field){return (T)RegressionTests.Get(instance,field);}
    private static void Key(Form form,Keys key){
      Require((bool)RegressionTests.Method(form.GetType(),"ProcessCmdKey").Invoke(form,new object[]{new Message(),key}),key.ToString());
    }
    private static void Render(Form form,string folder,string name){
      form.PerformLayout();form.Refresh();
      using(var bitmap=new Bitmap(form.Width,form.Height)){
        form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.Size));
        bitmap.Save(Path.Combine(folder,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
      }
    }
    private static double Luminance(Color color){
      Func<double,double> linear=c=>c<=0.04045?c/12.92:Math.Pow((c+0.055)/1.055,2.4);
      return .2126*linear(color.R/255d)+.7152*linear(color.G/255d)+.0722*linear(color.B/255d);
    }
    private static double Ratio(Color a,Color b){
      double x=Luminance(a)+.05,y=Luminance(b)+.05;return Math.Max(x/y,y/x);
    }
    internal static void Run(string path){
      string folder=Path.GetDirectoryName(path);
      Test("coordinator gates recording, cancellation, stale results and Auto insertion",()=>{
        var state=new DictationCoordinator();Require(state.Command(true)==CaptureAction.Ignore,"blocked");
        state.Started(false,3,10,600);Require(state.Command(false)==CaptureAction.Stop,"stop");
        state.Recognizing();Require(state.Command(false)==CaptureAction.Cancel,"cancel");state.Show(DictationState.Cancelling);
        Require(!state.CanPublish(false)&&!state.AllowPaste(true,false,false,true),"late result");
        state.Completed();state.Started(true,3,10,600);
        Require(state.Command(false)==CaptureAction.StopAuto&&state.MicrophoneOn,"Auto");
        state.Recognizing();state.Result(false);state.Completed();
        Require(!state.AllowPaste(true,false,false,true),"Auto destination changed");
        state.Auto.Stop();state.Started(false,3,10,600);Require(state.AllowPaste(true,false,false,true),"fresh capture");
      });
      Test("Windows target identity rejects password, read-only and changed browser elements",()=>{
        Target a=new Target{Window=(IntPtr)1,Focus=(IntPtr)2,Process=99,Element=new[]{3,4},Editable=true},b=a;
        Require(Native.SameField(a,b),"same");b.Password=true;Require(!Native.SameField(a,b)&&Native.DestinationName(b)=="Ava notes","password");
        b=a;b.Editable=false;Require(!Native.SameField(a,b),"readonly");
        b=a;b.Element=new[]{3,5};Require(!Native.SameField(a,b),"element changed");
        b=a;b.Element=null;Require(!Native.SameField(a,b),"element disappeared");
      });
      Test("legacy settings migrate, preserve a readable backup and reject future schemas",()=>{
        string root=Path.Combine(folder,"migration-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
        var store=new LocalStore(root);string file=Path.Combine(root,"settings.json");
        string legacy="{\"Dictionary\":\"sample\",\"AutoInsert\":false,\"EnglishMode\":true,\"HoldToTalk\":true}";
        File.WriteAllText(file,legacy);var prefs=store.LoadPreferences();
        Require(prefs.Version==2&&prefs.Dictionary=="sample"&&!prefs.AutoInsert&&prefs.EnglishMode&&prefs.HoldToTalk&&prefs.SetupComplete,"old flags");
        prefs.PersianUi=true;prefs.ReduceMotion=true;prefs.Theme="dark";prefs.MiniPosition=new WindowPlacement{X=42,Y=32};store.SavePreferences(prefs);
        Require(File.ReadAllText(file+".bak")==legacy,"backup");
        var saved=store.LoadPreferences();Require(saved.EnglishMode&&saved.PersianUi&&saved.ReduceMotion&&saved.MiniPosition.X==42&&saved.Theme=="dark","roundtrip");
        File.WriteAllText(file,"{\"Version\":77}");bool rejected=false;
        try{store.LoadPreferences();}catch(NotSupportedException){rejected=true;}
        Require(rejected,"future version");
      });
      Test("diagnostic report exports only status flags, counts and fixed codes",()=>{
        string code;string value=SettingsDialog.DiagnosticReport(@"C:\private\my-key-and-note.wav",true,false,4,out code);
        Require(!value.Contains("private")&&!value.Contains("key")&&!value.Contains("\\")&&!value.Contains(".wav")&&code.StartsWith("AVA-1")&&value.Contains("Input count    4"),"leak");
      });
      Test("first-run model, input and sample use a draft and require an available shortcut",()=>{
        using(var setup=new WelcomeForm("offline-small",true,Shortcuts.RecordDefault,"")){
          setup.CanReserve=k=>false;setup.Show();Render(setup,folder,"welcome");
          ((Button)setup.AcceptButton).PerformClick();Require(setup.Visible&&setup.Model==null,"conflict");
          setup.CanReserve=k=>true;setup.Controls.OfType<Button>().Single(b=>b.Text=="Try a sample").PerformClick();
          Require(setup.Sample&&setup.English&&Shortcuts.RecordDefault.Equals(setup.Shortcut),"sample");
        }
      });
      Test("normalized glossary entries refuse duplicates before Save",()=>{
        using(var dialog=new GlossaryEntry("كتاب","book","کتاب = volume")){
          dialog.Show();var save=(Button)dialog.AcceptButton;Require(!save.Enabled,"duplicate");
          dialog.Controls.OfType<TextBox>().First().Text="يادداشت";
          Require(save.Enabled,"valid");Render(dialog,folder,"glossary-add");save.PerformClick();
          Require(dialog.Value.Contains("یادداشت = book"),"normalization");
        }
      });
      Test("settings retain old bindings on conflict, and Cancel makes no changes",()=>{
        var original=new SpeechSettings{OpenAiKey="fake-credential"};
        using(var settings=new SettingsDialog(original,"",true)){
          settings.CanReserve=(a,b)=>false;settings.Show();((Button)settings.AcceptButton).PerformClick();
          Require(settings.Visible&&settings.Settings==null&&settings.Controls.OfType<TabControl>().Single().SelectedTab.Text=="Shortcuts","conflict");
          ((Button)settings.CancelButton).PerformClick();Require(settings.Settings==null&&original.OpenAiKey=="fake-credential","Cancel");
        }
      });
      Test("dark Persian settings mirror navigation and separate dictation from UI language",()=>{
        Ui.Configure("dark",true,true);
        using(var form=new SettingsDialog(new SpeechSettings(),"",true,autoMode:true,englishMode:true,reduced:true)){
          form.Show();var pages=form.Controls.OfType<TabControl>().Single();
          Require(form.RightToLeftLayout&&pages.TabCount==7&&form.BackColor==Ui.Canvas,"mirror");
          foreach(TabPage page in pages.TabPages){
            pages.SelectedTab=page;Render(form,folder,"fa-"+pages.SelectedIndex);
            Require(page.Controls.Cast<Control>().Where(c=>c.Visible).All(c=>c.Right<=page.DisplayRectangle.Width),"clipped "+page.Text);
          }
          ((Button)form.AcceptButton).PerformClick();
          Require(form.PersianUi&&form.EnglishMode&&form.Theme=="dark"&&form.ReduceMotion&&form.AutoMode,"saved");
        }
      });
      Test("glossary find advances and wraps without editing the draft",()=>{
        string text="one = term\r\ntwo = terms";
        using(var form=new SettingsDialog(new SpeechSettings(),"",false,customGlossary:text)){
          form.Show();form.Controls.OfType<TabControl>().Single().SelectedIndex=2;
          form.Fields<TextBox>().Single(x=>x.AccessibleName=="Search glossary").Text="term";
          var box=form.Fields<TextBox>().Single(x=>x.Multiline);var next=form.Fields<Button>().Single(x=>x.Text=="Find next");
          next.PerformClick();int first=box.SelectionStart;next.PerformClick();Require(box.SelectionStart>first&&box.SelectedText=="term","next");
          next.PerformClick();Require(box.Text==text&&box.SelectionStart==first,"wrap");
        }
      });
      Test("collapse retains selection, repeated-word correction and keyboard Undo across RTL lines",()=>{
        using(var app=new FloatingForm(true,new Transcriber(new RegressionHandler()),null,null,new RegressionCapture())){
          app.Show();app.LastText="می‌روم metforman\r\nmetforman 2.5 mg";app.TogglePreview();
          var view=app.Preview;string text=view.Editor.Text;int at=text.LastIndexOf("metforman",StringComparison.Ordinal);
          var item=new Suggestion{Start=at,Length=9,Original="metforman",Options=new[]{"metformin"}};
          int revision=Get<int>(view,"textRevision");
          Require(view.ApplySuggestion(item,"metformin",revision)&&view.Editor.Text.Contains("metforman\nmetformin"),"occurrence");
          view.Editor.Select(at,9);Key(view,Keys.Escape);Require(app.Preview==null,"collapse");app.TogglePreview();
          Require(app.Preview==view&&view.Editor.SelectionStart==at&&view.Editor.SelectedText=="metformin","selection");
          Key(view,Keys.Control|Keys.Z);Require(view.Editor.Text==text&&app.LastText==text,"undo");app.Close();
        }
      });
      Test("keyboard review cycles marks, opens comparison, exports and refuses an unknown field",()=>{
        var text="hello world";int exports=0,pastes=0;
        using(var editor=new PreviewForm(text,true,()=>{pastes++;return System.Threading.Tasks.Task.FromResult(true);},()=>System.Threading.Tasks.Task.FromResult(0),"","hello wurld")){
          editor.Show();editor.SetConfidence(new ConfidenceText(text,new List<ConfidenceSpan>{new ConfidenceSpan{Start=6,Length=5}}));
          editor.ExportRequested+=()=>exports++;editor.SetDestination("Ava notes","Ctrl+F6");
          Key(editor,Keys.F8);Require(editor.Editor.SelectedText=="world"&&editor.Editor.SelectionFont.Underline,"mark");
          Key(editor,Keys.Control|Keys.Shift|Keys.O);Key(editor,Keys.Control|Keys.S);Key(editor,Keys.Control|Keys.Enter);
          Require(editor.RawVisible&&exports==1&&pastes==0&&Get<Label>(editor,"hint").Text.Contains("Ctrl+F6"),"commands");
          editor.SetDestination("Word","Ctrl+F6");Key(editor,Keys.Control|Keys.Enter);
          Require(pastes==1&&Get<Button>(editor,"insert").AccessibilityObject.Name.Contains("Word"),"named destination");
        }
      });
      Test("correction moves later confidence spans and undo survives editor reconstruction",()=>{
        var draft=new NoteDraft();string text="medicin then medicin";
        var confidence=new ConfidenceText(text,new List<ConfidenceSpan>{new ConfidenceSpan{Start=0,Length=7},new ConfidenceSpan{Start=13,Length=7}});
        draft.Replace(text,confidence);
        using(var view=new PreviewForm(text,false,()=>System.Threading.Tasks.Task.FromResult(false),()=>System.Threading.Tasks.Task.FromResult(0),"",text,true,draft)){
          view.Show();view.SetConfidence(confidence);
          var item=new Suggestion{Start=0,Length=7,Original="medicin",Options=new[]{"medicine"}};
          Require(view.ApplySuggestion(item,"medicine",draft.Revision),"correction");
          Require(view.UncertainCount==1&&view.NextMark()&&view.Editor.SelectionStart==14&&view.Editor.SelectedText=="medicin","rebased span");
        }
        Ui.Configure("dark",true,true);
        using(var view=new PreviewForm(draft.Text,false,()=>System.Threading.Tasks.Task.FromResult(false),()=>System.Threading.Tasks.Task.FromResult(0),"",text,true,draft)){
          view.Show();view.SetConfidence(draft.Confidence);view.UndoCorrection();
          Require(draft.Text==text&&view.UncertainCount==2&&view.Editor.Text==text,"restored marks");
        }
      });
      Test("100, 125, 150 and 200 percent geometry fits laptop and negative-origin displays",()=>{
        foreach(var scale in new[]{1.0,1.25,1.5,2.0})foreach(var area in new[]{new Rectangle(0,0,1366,728),new Rectangle(-1920,-144,1920,1040),new Rectangle(0,0,1080,1800)})
          foreach(bool compare in new[]{false,true}){
            Size size=PreviewForm.PanelSize(area.Size,compare,scale);
            Size pixels=new Size((int)Math.Round(size.Width*scale),(int)Math.Round(size.Height*scale));
            var anchor=new Rectangle(area.Right-380,area.Bottom-80,360,64);
            Require(area.Contains(new Rectangle(WindowPlacement.Anchor(area,anchor,pixels,8),pixels))&&size.Height>=320,"off screen");
          }
        var p=WindowPlacement.Restore(new WindowPlacement{Display="unplugged",X=999999,Y=999999},new Size(360,64),Point.Empty);
        Require(Screen.FromPoint(p).WorkingArea.Contains(p),"unplugged");
      });
      Test("light and dark text contrast, high contrast and reduced motion",()=>{
        foreach(var theme in new[]{"light","dark"}){
          Ui.Configure(theme,false,true);
          foreach(Color color in new[]{Ui.Ink,Ui.Muted,Ui.Error,Ui.Link})Require(Ratio(Ui.Paper,color)>=4.5,"text contrast "+theme);
          Require(Ratio(Ui.Accent,Ui.OnAccent)>=4.5&&Ratio(Ui.Stop,Ui.OnAccent)>=4.5,"button contrast");
        }
        Ui.Configure("dark",false,false,true);
        Require(Ui.Reduced&&Ui.Paper==SystemColors.Window&&Ui.Accent==SystemColors.Highlight,"high contrast");
      });
      Test("recovery failure remains visible, and the previous build check fails closed",()=>{
        using(var view=new PreviewForm("sample",false,()=>System.Threading.Tasks.Task.FromResult(false),()=>System.Threading.Tasks.Task.FromResult(0))){
          view.Show();view.Recovery(true,true,true);view.SetMessage("ready",false);
          Require(Get<Label>(view,"recovery").AccessibleName.Contains("failed"),"failure message");
          Require(!Program.VerifiedClassic(Application.ExecutablePath),"untrusted binary");
        }
      });
    }
  }
}
