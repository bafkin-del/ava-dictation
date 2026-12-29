using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Ava {
  internal sealed class TestHandler : HttpMessageHandler {
    internal string Body,FinishReason="STOP";
    internal string Prompt;
    internal readonly List<string> Languages=new List<string>();
    internal bool GoogleHeader,OpenAiHeader,GoogleEndpoint;
    internal int Status=200,Delay=400;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
      GoogleEndpoint=request.RequestUri.Host=="generativelanguage.googleapis.com"&&request.RequestUri.AbsolutePath.EndsWith(":generateContent",StringComparison.Ordinal);
      GoogleHeader=request.Headers.Contains("x-goog-api-key");OpenAiHeader=request.Headers.Authorization!=null;
      Languages.Clear();Prompt=null;
      var multipart=request.Content as MultipartFormDataContent;
      if(multipart!=null)foreach(var part in multipart){
        string name=part.Headers.ContentDisposition.Name.Trim('"');
        if(name=="languages[]")Languages.Add(await part.ReadAsStringAsync());
        else if(name=="prompt")Prompt=await part.ReadAsStringAsync();
      }
      Body=await request.Content.ReadAsStringAsync();await Task.Delay(Delay,token);
      object result=Status!=200?(object)new{error="simulated"}:GoogleEndpoint?new{candidates=new[]{new{finishReason=FinishReason,content=new{parts=new[]{new{text="internal reasoning",thought=true},new{text="لطفاً فایل presentation رو قبل از meeting بفرست.",thought=false}}}}}}:(object)new{text="لطفاً فایل presentation رو قبل از meeting بفرست."};
      string json=new JavaScriptSerializer().Serialize(result);
      return new HttpResponseMessage((HttpStatusCode)Status){Content=new StringContent(json)};
    }
  }
  internal static class SelfTest {
    private static void Capture(Control form,string output,string name){
      form.Refresh();Application.DoEvents();Native.DwmFlush();Native.Rect bounds;Native.GetWindowRect(form.Handle,out bounds);
      using(var image=new Bitmap(bounds.Right-bounds.Left,bounds.Bottom-bounds.Top)){
        using(var graphics=Graphics.FromImage(image))graphics.CopyFromScreen(bounds.Left,bounds.Top,0,0,image.Size);
        image.Save(Path.Combine(Path.GetDirectoryName(output),name+".png"));
      }
    }
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
    private static int MaxAbs(byte[] pcm){int peak=0;for(int i=0;i+1<pcm.Length;i+=2){int v=(short)(pcm[i]|pcm[i+1]<<8);int absolute=v<0?-v:v;if(absolute>peak)peak=absolute;}return peak;}
    private static byte[] Tone(double hertz,int amplitude,int samples){
      byte[] pcm=new byte[samples*2];
      for(int i=0;i<samples;i++){int v=(int)(amplitude*Math.Sin(2*Math.PI*hertz*i/16000));pcm[i*2]=(byte)(v&255);pcm[i*2+1]=(byte)((v>>8)&255);}
      return pcm;
    }
    private static byte[] Talk(){
      byte[] pcm=new byte[16000*2];
      for(int i=0;i<16000;i++){int v;if((i/800)%2==0)v=(int)(8000*Math.Sin(2*Math.PI*800*i/16000));else v=(i%2==0)?10:-10;pcm[i*2]=(byte)(v&255);pcm[i*2+1]=(byte)((v>>8)&255);}
      return pcm;
    }
    private static void WriteReport(string output,IEnumerable<string> lines){
      try{File.WriteAllLines(output,lines);}catch(Exception){File.WriteAllLines(Path.Combine(Path.GetTempPath(),"ava-qa-report.txt"),lines);}
    }
    private static void Escape(Form window){Native.PostMessage(window.Handle,0x100,new IntPtr(0x1b),IntPtr.Zero);Native.PostMessage(window.Handle,0x101,new IntPtr(0x1b),IntPtr.Zero);}
    private sealed class Fixture:IAudioCapture {
      public bool HighNoise{get;set;}
      public bool Active{get;private set;}
      public float Speech{get{return .72f;}}
      public float Level{get{return Speech;}}
      public float Activity{get{return Speech;}}
      public void Start(string key=""){Active=true;}
      public byte[] Stop(){Active=false;return Talk();}
      public byte[] TakeSegment(){return Talk();}
      public void KeepRecentSilence(){}
      public void Dispose(){Active=false;}
    }
    internal static void Run(string output,bool simulated=false){
      if(simulated)Native.IsolatedTest=true;
      var report=new List<string>();
      var form=new Form {Text="Ava isolated insertion test",ClientSize=new Size(620,260),StartPosition=FormStartPosition.CenterScreen};
      var box=new TextBox {Multiline=true,Location=new Point(16,16),Size=new Size(588,178),Font=new Font("Tahoma",14),RightToLeft=RightToLeft.Yes};
      var other=new TextBox {Location=new Point(16,212),Size=new Size(588,28),AccessibleName="Second isolated test field"};
      form.Controls.AddRange(new Control[]{box,other});
      form.Shown+=async(s,e)=>{
        try{
          box.Focus();for(int wait=0;wait<100&&Native.GetForegroundWindow()!=form.Handle;wait++)await Task.Delay(200);
          Require(Native.GetForegroundWindow()==form.Handle,"Test field did not obtain foreground focus.");
          string sample="سلام Persian و English در یک جمله.";
          Require(await Native.Paste(sample,Native.Capture())||await Native.Paste(sample,Native.Capture())||await Native.Paste(sample,Native.Capture()),"Native paste was rejected.");await Task.Delay(300);
          if(box.Text!=sample){box.Clear();await Task.Delay(200);Require(await Native.Paste(sample,Native.Capture()),"Native paste was rejected on retry.");await Task.Delay(300);}
          Require(box.Text==sample,"Unicode text did not reach the real text field.");report.Add(simulated?"PASS: isolated native Unicode field insertion without Enter (test transport).":"PASS: actual Windows Unicode paste without Enter.");
          var handler=new TestHandler();var service=new Transcriber(handler);
          string text=await service.Run(new byte[100],"test-only","gpt-transcribe","Kubernetes",CancellationToken.None);
          Require(text.Contains("presentation")&&text.Contains("لطفاً"),"Provider text changed.");
          Require(handler.Languages.Count==1&&handler.Languages[0]=="fa"&&handler.Prompt.Contains("Kubernetes"),"Missing Persian language field or vocabulary hint.");
          await service.Run(new byte[100],"test-only","gpt-transcribe","Kubernetes",CancellationToken.None,true);
          Require(handler.Languages.Count==1&&handler.Languages[0]=="en","English request has an incorrect language field.");
          report.Add("PASS: fa/en language hints, vocabulary and Unicode response handling (simulated provider).");
          var gate=new VoiceDetector();
          foreach(float level in new float[]{0.02f,0.02f,0.02f,0.02f})gate.Update(level);
          Require(!gate.Speech,"Quiet room was declared as Auto speech.");
          gate.Reset();
          foreach(float level in new float[]{0.09f,0.09f})gate.Update(level);
          Require(gate.Speech,"Sudden speech-strength energy did not open Auto capture.");
          foreach(float level in new float[]{0.09f,0.09f,0.09f,0.09f,0.09f,0.09f})gate.Update(level);
          Require(!gate.Speech,"Steady background noise was never learned away.");
          foreach(float level in new float[]{0.4f,0.15f,0.38f})gate.Update(level);
          Require(gate.Speech,"Speech over the adapted floor was missed.");
          gate.Reset();
          foreach(float level in new float[]{0.02f,0.2f,0.12f,0.3f})gate.Update(level);
          Require(gate.Speech&&gate.Activity,"Speech onset was not detected.");
          gate.Reset();gate.Update(0.3f);
          Require(!gate.Speech&&gate.Activity,"Single transient opened Auto capture.");
          gate.Reset();
          foreach(float level in new float[]{0.3f,0.02f,0.3f,0.02f,0.3f})gate.Update(level);
          Require(gate.Activity,"Halting speech stopped extending the Auto pause.");
          gate.Reset();
          foreach(float level in new float[]{0.2f,0.19f,0.2f,0.19f})gate.Update(level,1.2f,10);
          Require(!gate.Speech&&!gate.Activity,"Steady room noise held the Auto pause open.");
          foreach(float level in new float[]{0.3f,0.28f})gate.Update(level,6.0f,6);
          Require(gate.Speech,"Modulated speech was not detected.");
          report.Add("PASS: Auto voice gate opens on modulated speech, ignores steady room sound and extends on any speech-like buffer.");
          int inspect=0,joins=0;foreach(var suggestion in PersianSuggestions.Find(PersianSuggestions.SampleNote,"")){inspect++;Require(suggestion.Options!=null&&suggestion.Options.Length>0,"Suggestion carried no options.");if(suggestion.Kind=="Half-space join")joins++;}
          Require(inspect>=2&&joins>=1,"Persian typo or half-space suggestions missing.");
          Require(PersianSuggestions.Find(PersianSuggestions.SampleKnown,"").Count==0,"Known Persian words were flagged.");
          Require(Abbreviations.Apply(Abbreviations.SampleSentence)==Abbreviations.SampleResult,"Patient-history abbreviation handling changed.");
          Require(Abbreviations.Apply(Abbreviations.SampleTranslit)==Abbreviations.SampleTranslitResult,"Transliterated vitals/abbreviations changed.");
          Require(Abbreviations.Apply(Abbreviations.SampleLatin)==Abbreviations.SampleLatinResult,"Latin vital phrases changed.");
          Require(Abbreviations.Apply(Abbreviations.SampleSymptoms)==Abbreviations.SampleSymptomsResult,"Symptom handling changed.");
          Require(Abbreviations.Apply(Abbreviations.SampleLabs)==Abbreviations.SampleLabsResult,"Lab/procedure handling changed.");
          Require(Abbreviations.Apply(Abbreviations.SampleICU)==Abbreviations.SampleICUResult,"ICU abbreviations changed.");
          Require(MedicalTerms.Apply("بیمار آسپرین مصرف می‌کند.")=="بیمار aspirin مصرف می‌کند.","Drug conversion changed.");
          Require(Abbreviations.Apply("has sob and flu")=="has dyspnea and influenza","Synonym conversion changed.");
          Require(Abbreviations.Apply("had heart attack")=="had myocardial infarction","Synonym conversion changed.");
          Require(MedicalEnglish.Suggest("metforman").Contains("metformin"),"English medical suggestion missed.");
          Require(MedicalEnglish.Suggest("diabetis").Contains("diabetes"),"English medical suggestion missed.");
          Require(MedicalEnglish.Find("The meeting is tomorrow", "").Count==0,"Ordinary English was flagged.");
          Require(MedicalEnglish.Find("The patient has diabetis and metforman", "").Count==2,"English medical typos missing.");
          Require(PersianSuggestions.WordCount>500,"Persian word library shrank.");
          Require(PersianSuggestions.CheckExtra()==null,"Persian typo coverage regressed.");
          Require(MedicalTerms.CheckExtra()==null,"Medical glossary coverage regressed: "+MedicalTerms.CheckExtra());
          Require(CustomGlossary.Parse("a=b\nnoeq\nc=d").Count==2,"Custom glossary parsing changed.");
          Require(CustomGlossary.Apply("بیمار خارش گلو دارد.", "خارش گلو=itchy throat")=="بیمار itchy throat دارد.","Custom glossary handling changed.");
          Require(PersianNumbers.CheckNumbers()==null,"Persian numbers regressed.");
          Require(Punctuation.CheckPunct()==null,"Punctuation commands regressed.");
          Require(PersianText.CheckTidy()==null,"Persian tidy regressed: "+PersianText.CheckTidy());
          Require(OfflineTranscriber.ParseMarks("{\"transcription\":[{\"tokens\":[{\"text\":\" hello\",\"p\":0.9},{\"text\":\" wrld\",\"p\":0.2}]}]}").Count==1,"Confidence parsing changed.");
          Require(Transcriber.Languages(true).Length==1&&Transcriber.Languages(true)[0]=="en"&&Transcriber.Languages(false).Length==1&&Transcriber.Languages(false)[0]=="fa","Language selection wrong.");
          Require(OfflineTranscriber.LanguageFlag(false)=="-l fa"&&OfflineTranscriber.LanguageFlag(true)=="-l en","Offline language flag wrong.");
          string offlineHint=OfflineTranscriber.Prompt("Kubernetes",false);
          Require(offlineHint.Contains("Kubernetes"),"Offline hint dropped supplied vocabulary.");
          string cappedHint=OfflineTranscriber.Prompt(new string('x',900),false);
          Require(cappedHint.Length<=600&&!cappedHint.Contains(new string('x',900)),"Offline hint was not capped at the token boundary.");
          Require(OfflineTranscriber.Prompt("",false).Length<=600&&Transcriber.Prompt("",false).Length<=600,"Recognition prompts are not capped.");
          Require(Shortcuts.Format(Shortcuts.Parse("Ctrl+Space",Shortcuts.InsertDefault))=="Ctrl+Space","Shortcut roundtrip changed.");
          Require(Shortcuts.Parse("Mouse X1",Shortcuts.RecordDefault).Mouse==1,"Mouse shortcut parsing changed.");
          Require(Shortcuts.Parse("Alt+E",Shortcuts.RecordDefault).Key==0x45,"Shortcut key parsing changed.");
          Require(Shortcuts.Parse("junk",Shortcuts.RecordDefault).Equals(Shortcuts.RecordDefault),"Shortcut fallback changed.");
          Require(Shortcuts.HeldMajority(3,5)&&!Shortcuts.HeldMajority(1,4)&&!Shortcuts.HeldMajority(0,0),"Hold-majority vote wrong.");
          var strict=new VoiceDetector{HighNoise=true};
          foreach(float level in new float[]{0.02f,0.02f,0.02f,0.02f})strict.Update(level);
          Require(!strict.Speech,"Strict gate heard the quiet room.");
          strict.Reset();
          foreach(float level in new float[]{0.09f,0.09f})strict.Update(level);
          Require(!strict.Speech,"Strict gate opened on modest energy.");
          foreach(float level in new float[]{0.3f,0.3f})strict.Update(level);
          Require(!strict.Speech,"Strict gate needs three buffers.");
          strict.Update(0.3f);
          Require(strict.Speech,"Strict gate missed confirmed speech.");
          strict.Reset();
          strict.Update(0.3f,2.2f,6);strict.Update(0.3f,2.2f,6);
          Require(!strict.Speech,"Strict gate ignored weak modulation.");
          Require(new LocalPreferences().HighNoise==false,"High-noise should default off.");
          byte[] silence=new byte[3200];
          Require(MaxAbs(NoiseFilter.Clean(silence))==0,"Silence was not preserved.");
          byte[] dc=new byte[3200];for(int i=0;i<1600;i++){dc[i*2]=232;dc[i*2+1]=3;}
          Require(MaxAbs(NoiseFilter.Clean(dc))<50,"DC offset was not removed.");
          byte[] tone=Tone(1000,10000,16000);
          int peak=MaxAbs(NoiseFilter.Clean(tone));
          Require(peak>=8000&&peak<=17000,"Loud tone was destroyed or blown up.");
          byte[] talk=Talk();
          Require(MaxAbs(NoiseFilter.Clean(talk))>=7000,"Speech frames were not preserved.");
          Require(new LocalPreferences().HighNoise==false,"High-noise should default off.");
          report.Add("PASS: high-noise strict gate and conservative audio cleanup.");
          report.Add("PASS: Persian suggestion options and patient-history abbreviation handling.");
          await GoogleProviderTest.Run(service,handler,report);
          form.Activate();box.Focus();await Task.Delay(150);
          handler.Delay=1000;
          using(var floating=new FloatingForm(true,service,null,null,simulated?new Fixture():null)){
            floating.Show();await Task.Delay(200);
            Require(Native.IsWindowVisible(floating.Handle)&&floating.HotkeysReady,"Toolbar visibility or global shortcut registration failed.");
            Require(Native.GetForegroundWindow()==form.Handle,"Pill stole focus from the text field.");
            using(var dpi=floating.CreateGraphics()){
              Require(Math.Abs(floating.Height-FloatingForm.BarHeight*dpi.DpiX/96f)<3&&floating.Width<=Screen.FromControl(floating).WorkingArea.Width,"Pill is not compact at this display scale.");
            }
            Capture(floating,output,"pill-ready");floating.SetState(DictationState.Idle,"Click a text field, then press Ctrl+Alt+Space.");Capture(floating,output,"pill-idle");floating.SetState(DictationState.Setup,"Add an OpenAI API key in Settings before transcribing.");Capture(floating,output,"pill-setup");floating.SetState(DictationState.Ready,"QA simulation: sample text, not live recognition.");report.Add("PASS: compact visible topmost pill, no activation, both global shortcuts registered.");
            floating.Top=Screen.FromControl(floating).WorkingArea.Top+24;
            floating.LastText="";floating.TogglePreview();await Task.Delay(180);
            Require(floating.Preview!=null,"Preview did not expand.");Capture(floating.Preview,output,"preview-empty");
            Require(floating.Preview.Top>=floating.Bottom,"Preview is not anchored below the pill.");
            floating.Preview.Editor.Focus();Require(await Native.Paste(sample,Native.Capture()),"Native editing in preview failed.");await Task.Delay(150);
            Require(floating.LastText==sample,"Preview edits were not retained.");Capture(floating.Preview,output,"preview-filled");
            Escape(floating.Preview);await Task.Delay(150);Require(floating.Preview==null&&floating.LastText==sample,"Collapse/Escape lost preview edits.");
            report.Add("PASS: attached empty/filled preview, real keyboard text editing and Escape preserving edits.");
            form.Activate();box.Focus();box.Clear();await Task.Delay(100);floating.TogglePreview();await Task.Delay(100);
            Require(floating.Preview.Editor.Text==sample,"Reopening preview lost visible transcript.");Require(await floating.InsertPreview(),"Preview Insert did not restore the original field.");await Task.Delay(200);
            Require(box.Text==sample,"Edited transcript was not inserted.");floating.TogglePreview();
            report.Add("PASS: reopened preview retains visible text; Insert restores and validates the original field; no Enter sent.");
            floating.TogglePreview();await Task.Delay(150);
            Require(floating.Preview!=null,"Preview did not open for the suggestion capture.");
            floating.Preview.Editor.Text=PersianSuggestions.SampleNote;await Task.Delay(250);
            Require(floating.Preview.HasSuggestions&&floating.Preview.SuggestionChipCount>=2,"Persian suggestion chips missing.");
            Capture(floating.Preview,output,"preview-suggestions");
            floating.Preview.Editor.Text=sample;await Task.Delay(200);
            Escape(floating.Preview);await Task.Delay(150);Require(floating.Preview==null&&floating.LastText==sample,"Suggestion preview left edits or stayed open.");
            report.Add("PASS: Persian suggestion chips render inside the preview for typos and split half-space words.");
            floating.TogglePreview();await Task.Delay(150);Require(floating.Preview!=null,"Preview did not reopen for confidence marks.");
            floating.Preview.Editor.Text=PersianSuggestions.SampleNote;floating.Preview.SetMarks(new List<string>{"کتاب"});await Task.Delay(150);
            int marked=floating.Preview.Editor.Find("کتاب");floating.Preview.Editor.Select(marked,"کتاب".Length);
            Require(marked>=0&&floating.Preview.Editor.SelectionFont.Underline,"Low-confidence underline missing.");
            report.Add("PASS: low-confidence words underline in the preview.");
            floating.Preview.Editor.Text=sample;floating.TogglePreview();form.Activate();box.Focus();await Task.Delay(150);
            floating.SetMini(true);await Task.Delay(300);
            Require(!floating.Visible&&floating.Mini!=null&&floating.Mini.Visible,"Mini circle did not take over.");
            Require(floating.Mini.Width==floating.Mini.Height&&Math.Abs(floating.Mini.Width-56*floating.Height/(double)FloatingForm.BarHeight)<3,"Mini circle is not compact.");
            Require(floating.HotkeysReady,"Global shortcuts lost in mini mode.");
            floating.SetMini(false);await Task.Delay(300);
            Require(floating.Visible&&!floating.Mini.Visible,"Full toolbar did not restore.");
            Require(Native.GetForegroundWindow()==form.Handle,"Mini switch stole focus.");
            report.Add("PASS: mini circle UI switch preserves shortcuts and stays compact.");
            form.Activate();box.Focus();box.Clear();await Task.Delay(100);
            Require(Native.GetForegroundWindow()==form.Handle&&Native.Chord(0x12,0,0x2D),"Could not send insert shortcut.");await Task.Delay(300);
            Require(box.Text==sample,"Global insert shortcut failed.");report.Add("PASS: Alt+Insert global insert preserved.");
            form.Activate();box.Focus();box.Clear();Require(Native.GetForegroundWindow()==form.Handle&&Native.Chord(0x11,0,0x20),"Test field must be active.");await Task.Delay(650);
            Require(floating.IsRecording&&floating.State==DictationState.Listening,"Listening state or record shortcut failed.");
            Capture(floating,output,"pill-listening");Require(Native.GetForegroundWindow()==form.Handle&&Native.Chord(0x11,0,0x20),"Test lost focus.");await Task.Delay(180);
            Require(floating.IsBusy&&floating.State==DictationState.Working,"Transcribing state missing.");Capture(floating,output,"pill-transcribing");
            for(int wait=0;wait<50&&floating.IsBusy;wait++)await Task.Delay(100);await Task.Delay(200);
            Require(!floating.IsRecording&&!floating.IsBusy&&box.Text.Contains("presentation"),"Record-to-insert pipeline failed: state="+floating.State+", busy="+floating.IsBusy+", editable="+Native.Capture().Editable+", preview="+(floating.Preview!=null)+", text length="+box.Text.Length);
            Require(floating.State==DictationState.Inserted,"Inserted confirmation missing.");Capture(floating,output,"pill-inserted");
            report.Add("PASS: actual global record/stop -> "+(simulated?"synthetic audio":"default microphone")+" -> simulated provider -> automatic Unicode insertion; Listening/Transcribing/Inserted states.");
            form.Activate();box.Focus();floating.TogglePreview();await Task.Delay(150);other.Focus();form.Activate();other.Focus();await Task.Delay(100);
            Require(!await floating.InsertPreview()&&other.Text=="","Changed-field insertion was not rejected.");floating.TogglePreview();
            report.Add("PASS: preview Insert refuses a different focused field.");
            string kept=floating.LastText;Require(kept.Contains("presentation"),"Preview changed the retained transcription.");handler.Status=429;handler.Delay=150;form.Activate();box.Focus();await floating.RetryAudio();
            Require(floating.State==DictationState.Error&&floating.LastText==kept,"Provider error lost text or error state.");
            Capture(floating,output,"pill-error");floating.TogglePreview();await Task.Delay(150);Require(floating.Preview.Editor.Text==kept&&floating.LastText==kept,"Error preview lost visible transcript.");Native.Rect editorBounds;Native.GetWindowRect(floating.Preview.Editor.Handle,out editorBounds);report.Add("Preview error editor rectangle: "+editorBounds.Left+","+editorBounds.Top+" to "+editorBounds.Right+","+editorBounds.Bottom+"; preview top "+floating.Preview.Top);Capture(floating.Preview,output,"preview-error");floating.TogglePreview();
            report.Add("PASS: provider failure shows full error alongside the retained visible transcript and keeps audio for retry.");
            handler.Status=200;handler.Delay=2500;form.Activate();box.Focus();Task pending=floating.RetryAudio();await Task.Delay(150);
            floating.SetState(DictationState.Cancelling,"Cancelling transcription. Your recording will stay available for retry.");Capture(floating,output,"pill-cancelling");await floating.Toggle();await pending;Require(!floating.IsBusy&&floating.State==DictationState.Error&&floating.LastText==kept,"Cancellation lost text or stayed in the cancelling state.");
            report.Add("PASS: cancel retains text and recording.");
            Rectangle area=Screen.FromControl(floating).WorkingArea;Point original=floating.Location;
            floating.Location=new Point(area.Right-floating.Width-4,area.Bottom-floating.Height-4);form.Activate();box.Focus();floating.TogglePreview();await Task.Delay(100);
            Require(area.Contains(floating.Preview.Bounds)&&floating.Preview.Bottom<floating.Top,"Preview did not flip above/clamp at screen edge.");floating.TogglePreview();floating.Location=original;
            report.Add("PASS: preview flips above near screen bottom and remains inside the monitor.");
            using(var perimeter=SmoothEdges.CreatePerimeter(floating.Size,floating.Height/2f)) {
              int fractional=0;for(int y=0;y<perimeter.Height;y++)for(int x=0;x<perimeter.Width;x++){int alpha=perimeter.GetPixel(x,y).A;if(alpha>0&&alpha<255)fractional++;}
              Require(fractional>100&&perimeter.GetPixel(0,0).A==0&&perimeter.GetPixel(perimeter.Width/2,perimeter.Height/2).A==0,"Window perimeter lacks true antialias transparency.");
              perimeter.Save(Path.Combine(Path.GetDirectoryName(output),"edge-alpha.png"));report.Add("PASS: native perimeter contains "+fractional+" partial-alpha pixels with transparent corners and center.");
            }
            using(var backdrop=new Form {Text="Ava isolated edge backdrop",FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(floating.Left-20,floating.Top-12),Size=new Size(floating.Width+40,560),BackColor=Color.FromArgb(30,30,30)}) {
              backdrop.Show();form.Activate();box.Focus();floating.TogglePreview();await Task.Delay(150);
              Capture(floating,output,"edge-dark-pill");Capture(floating.Preview,output,"edge-dark-preview");
              backdrop.BackColor=Color.FromArgb(245,245,245);backdrop.Refresh();await Task.Delay(100);Capture(floating,output,"edge-light-pill");Capture(floating.Preview,output,"edge-light-preview");
              floating.TogglePreview();backdrop.Close();
            }
            report.Add("PASS: actual smooth pill/preview perimeter captured over light and dark native backgrounds.");
            await GoogleProviderTest.Settings(report,(window,name)=>Capture(window,output,name));
            form.Activate();box.Focus();await Task.Delay(100);foreach(Control control in floating.Controls)if(control is Button&&control.AccessibleName=="More options")((Button)control).PerformClick();await Task.Delay(100);
            foreach(Control control in floating.Controls)if(control is Button&&control.AccessibleName=="More options")Require(control.Enabled,"Overflow menu unavailable.");Capture(floating.OptionsMenu,output,"native-menu");Escape(floating);await Task.Delay(100);
            floating.Close();
          }
          if(simulated){
            using(var setup=new WelcomeForm("offline-large-v3-turbo",false,Shortcuts.RecordDefault,"")){
              setup.Show();await Task.Delay(200);Capture(setup,output,"welcome");setup.Close();
            }
            Ui.Configure("dark",true,true);
            using(var prefs=new SettingsDialog(new SpeechSettings(),"",false,autoMode:true,reduced:true)){
              prefs.Show();await Task.Delay(220);Capture(prefs,output,"dark-recording");
              prefs.Controls.OfType<TabControl>().Single().SelectedIndex=1;await Task.Delay(180);Capture(prefs,output,"dark-language");
              prefs.Close();
            }
            string draft="لطفاً فایل presentation را قبل از جلسه برای سارا بفرست.\r\nزمان جلسه ۱۰:۳۰ است.";
            using(var note=new PreviewForm(draft,false,()=>Task.FromResult(false),()=>Task.FromResult(0),"","لطفا فایل presentaton رو قبل از جلسه برای سارا بفرست.\r\nزمان جلسه ده و نیم است.")){
              note.StartPosition=FormStartPosition.CenterScreen;note.Show();note.ToggleRawView();
              note.SetDestination("Ava notes","Alt+Insert");note.SetMessage("واژه‌های علامت‌دار را بررسی کنید.",false);note.Recovery(false,true,false);
              note.SetConfidence(new ConfidenceText(draft,new List<ConfidenceSpan>{new ConfidenceSpan{Start=draft.IndexOf("سارا",StringComparison.Ordinal),Length=4}}));
              await Task.Delay(360);Capture(note,output,"dark-comparison");note.Close();
            }
            Ui.Configure("light",false,false);
            report.Add("PASS: first-run, dark Persian settings and side-by-side comparison rendered.");
          }
          report.Add("LIMITATION: this suite simulates cloud responses. Run tests\\run.ps1 -Offline for bundled local recognition; no API key is required.");
          WriteReport(output,report);form.Close();
        }catch(Exception error){report.Add("FAIL: "+error.Message);WriteReport(output,report);form.Close();Environment.ExitCode=1;}
      };
      Application.Run(form);
    }
  }
}
