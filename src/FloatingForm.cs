using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed class FloatingForm : Form {
    private readonly PillButton record,expand,more;
    private readonly Label status,hint;
    private readonly SignalView signal;
    private readonly ContextMenuStrip menu;
    private readonly ToolStripMenuItem settingsItem,saveItem,languageItem,persianItem,englishItem;
    private readonly System.Windows.Forms.Timer timer;
    private readonly ToolTip tooltip=new ToolTip();
    private readonly IAudioCapture recorder;
    private readonly AutoSession auto=new AutoSession();
    private readonly List<string> autoParts=new List<string>();
    private DateTime autoStarted;
    private bool audioIsAuto,autoNotes,autoPastedLast;
    private DictationState autoResult=DictationState.Idle;
    private string autoDetail="Auto session ended.";
    private readonly Transcriber transcriber;
    private readonly NotifyIcon tray;
    private readonly LocalStore store;
    private SpeechSettings speech=new SpeechSettings();
    private string vocabulary="",lastText="",detail="";
    private bool autoInsert=true,recording,busy,closing,dialogOpen,exitPending,holdToTalk,holdingShortcut,noteDirty;
    private DateTime saveNoteAt,nextDestinationAt;
    private string microphoneKey="",destination="Ava notes";
    private Shortcut recordShortcut=Shortcuts.RecordDefault,insertShortcut=Shortcuts.InsertDefault,englishShortcut=Shortcuts.EnglishDefault;
    private int holdTicks,totalTicks;
    private bool highNoise;
    private bool englishMode,audioEnglish,workingEnglish;
    private bool keepOfflineWarm;
    private string customGlossary="";
    private List<string> pendingMarks=new List<string>();
    private MiniForm mini;
    private bool miniUi;
    internal MiniForm Mini{get{return mini;}}
    internal bool VoiceActive{get{return IsRecording&&recorder.Activity>=VoiceDetector.SpeechLevel;}}
    private bool tidyPersian=true,medicalEnglish=true,autoMode,checkingDestination;
    internal string Destination {get{return destination;}}
    private Target target,previewTarget;
    private DateTime started;
    private byte[] audio;
    private CancellationTokenSource cancellation;
    private PreviewForm preview;
    internal readonly bool QaMode;
    internal DictationState State {get;private set;}
    internal PreviewForm Preview {get{return preview;}}
    internal ContextMenuStrip OptionsMenu {get{return menu;}}
    internal string LastText {get{return lastText;}set{lastText=value??"";if(store!=null){noteDirty=true;saveNoteAt=DateTime.UtcNow.AddMilliseconds(500);}if(preview!=null)preview.SetTranscript(lastText);}}
    internal bool IsRecording {get{return recording||auto.Active;}}
    internal bool IsBusy {get{return busy;}}
    internal bool HotkeysReady {get;private set;}
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle|=0x08000008;return cp;}}
    internal FloatingForm(bool qa=false,Transcriber service=null,SpeechSettings initial=null,LocalStore storage=null,IAudioCapture capture=null) {
      recorder=capture??new Recorder();QaMode=qa;transcriber=service??new Transcriber();store=storage??(qa?null:new LocalStore());if(initial!=null)speech=initial.Copy();
      Native.MouseAction=id=>BeginInvoke(new Action(async()=>{if(dialogOpen)return;if(id==1)await RecordShortcut();else await InsertCurrent();}));
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;Font=new Font("Segoe UI",9);
      Text=qa?"Ava - QA simulation":"Ava - Persian and English dictation";
      ClientSize=new Size(388,68);FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=true;StartPosition=FormStartPosition.Manual;
      BackColor=Ui.Paper;ForeColor=Ui.Ink;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
      Rectangle area=Screen.PrimaryScreen.WorkingArea;Location=new Point(Math.Max(area.Left,area.Right-Width-24),area.Top+24);
      record=Ui.Action(Char.ConvertFromUtf32(0xe720),12,12,44,44,true);record.Circle=true;record.Font=new Font("Segoe MDL2 Assets",16);
      status=new Label {Location=new Point(70,11),Size=new Size(204,24),Font=new Font("Segoe UI",11,FontStyle.Bold),AutoEllipsis=true};
      hint=new Label {Location=new Point(70,36),Size=new Size(204,20),ForeColor=Ui.Muted,Font=new Font("Segoe UI",8.5f),AutoEllipsis=true};
      signal=new SignalView {Location=new Point(210,21),Size=new Size(54,26),Visible=false};
      expand=Ui.Action(Char.ConvertFromUtf32(0xe70d),282,16,36,36);expand.Font=new Font("Segoe MDL2 Assets",11);expand.AccessibleName="Expand transcript preview";
      more=Ui.Action(Char.ConvertFromUtf32(0xe712),330,16,36,36);more.Font=new Font("Segoe MDL2 Assets",14);more.AccessibleName="More options";
      Controls.AddRange(new Control[]{record,status,hint,signal,expand,more});
      record.Click+=async(s,e)=>await Toggle();expand.Click+=(s,e)=>TogglePreview();more.Click+=(s,e)=>OpenMenu();
      tooltip.SetToolTip(expand,"Transcript preview (Alt+P)");tooltip.SetToolTip(more,"Settings and more (Alt+M)");
      menu=new ContextMenuStrip {Font=new Font("Segoe UI",10)};
      settingsItem=new ToolStripMenuItem("&Settings",null,(s,e)=>OpenSettings());
      languageItem=new ToolStripMenuItem("Language: Persian (FA)");
      persianItem=new ToolStripMenuItem("Persian (FA)",null,(s,e)=>SetEnglishMode(false));
      englishItem=new ToolStripMenuItem("English (EN)",null,(s,e)=>SetEnglishMode(true));
      languageItem.DropDownItems.AddRange(new ToolStripItem[]{persianItem,englishItem});
      saveItem=new ToolStripMenuItem("Save &recording…",null,(s,e)=>SaveAudio());
      menu.Items.AddRange(new ToolStripItem[]{languageItem,settingsItem,saveItem,new ToolStripSeparator(),new ToolStripMenuItem("&Hide toolbar",null,(s,e)=>{ClosePreview();Hide();}),new ToolStripMenuItem("E&xit Ava",null,(s,e)=>Close())});
      var trayMenu=new ContextMenuStrip();trayMenu.Items.Add("Show toolbar",null,(s,e)=>Show());trayMenu.Items.Add("Settings",null,(s,e)=>OpenSettings());trayMenu.Items.Add("Exit Ava",null,(s,e)=>Close());
      Icon appIcon=null;try{appIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch(Exception){}
      if(appIcon!=null)Icon=appIcon;
      tray=new NotifyIcon {Icon=appIcon??SystemIcons.Application,Text="Ava - Persian + English dictation",ContextMenuStrip=trayMenu,Visible=true};tray.DoubleClick+=(s,e)=>Show();
      Point drag=Point.Empty,origin=Point.Empty;bool moving=false;
      MouseEventHandler down=(s,e)=>{if(e.Button==MouseButtons.Left){drag=Cursor.Position;origin=Location;moving=true;((Control)s).Capture=true;}};
      MouseEventHandler move=(s,e)=>{if(moving&&e.Button==MouseButtons.Left)Location=new Point(origin.X+Cursor.Position.X-drag.X,origin.Y+Cursor.Position.Y-drag.Y);};
      MouseEventHandler up=(s,e)=>{moving=false;((Control)s).Capture=false;ConstrainToScreen();};
      foreach(Control control in new Control[]{status,hint,this}){control.MouseDown+=down;control.MouseMove+=move;control.MouseUp+=up;}
      timer=new System.Windows.Forms.Timer {Interval=150};timer.Tick+=async(s,e)=>{
        if(keepOfflineWarm&&(recording||auto.Active))WarmOffline.Touch();
        if(noteDirty&&DateTime.UtcNow>=saveNoteAt)SaveLastNote();
        if(!recording&&!auto.Active&&!busy&&!dialogOpen&&!checkingDestination&&DateTime.UtcNow>=nextDestinationAt){nextDestinationAt=DateTime.UtcNow.AddSeconds(1);await RefreshDestination();}
        if(auto.Active){await TickAuto();return;}
        if(!recording)return;
        totalTicks++;if(IsEnglishHeld())holdTicks++;
        if(holdingShortcut&&!Shortcuts.IsDown(recordShortcut)){holdingShortcut=false;await Toggle();return;}
        int seconds=(int)(DateTime.UtcNow-started).TotalSeconds;
        hint.Text=TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss")+" · "+destination+(englishMode||IsEnglishHeld()?" · EN":" · FA")+(highNoise?" · NOISE":"");signal.Level=recorder.Level;signal.Invalidate();
        if(seconds>=600)await Toggle();
      };timer.Start();
      string restored=RestoreLocalState();
      if(qa){if(initial==null)speech.Provider=SpeechProvider.OpenAI;speech.OpenAiKey="test-only";if(storage==null)LastText="لطفاً فایل presentation رو قبل از meeting بفرست.";}
      transcriber.KeepOfflineWarm=speech.IsOffline&&keepOfflineWarm;
      SetState(qa||!String.IsNullOrWhiteSpace(lastText)?DictationState.Ready:DictationState.Idle,restored??(qa?"QA simulation: sample text, not live recognition.":"Click a text field, then use "+Shortcuts.Format(recordShortcut)+" to dictate."));
      if(Handle==IntPtr.Zero){}if(miniUi)SetMini(true);
    }
    internal void SetState(DictationState value,string message) {
      State=value;detail=message;
      string title,sub;
      switch(value){
        case DictationState.Waiting:title="Auto listening";sub="Mic on · 10s";break;
        case DictationState.Listening:title="Listening";sub="00:00 · "+destination;break;
        case DictationState.Working:title="Transcribing";sub=(auto.Active?"Mic on · ":"To: ")+destination;break;
        case DictationState.Cancelling:title="Cancelling";sub="Your audio will stay here";break;
        case DictationState.Ready:title="Ready to insert";sub=Shortcuts.Format(insertShortcut)+" to insert";break;
        case DictationState.Inserted:title="Text inserted";sub="Ctrl+Alt+Space for more";break;
        case DictationState.Error:title="Needs attention";sub="Open preview for details";break;
        case DictationState.Setup:title=speech.IsOffline?"Offline setup":"Add your API key";sub="Open Settings to continue";break;
        default:title="Ready to dictate";sub=(speech.IsOffline?"Offline":"FA + EN")+" · "+(holdToTalk?"Hold ":"")+"Ctrl+Alt+Space";break;
      }
      string language=(busy?workingEnglish:englishMode)?"EN":"FA";
      status.Text=title+" · "+language;status.ForeColor=value==DictationState.Error?Ui.Error:Ui.Ink;status.AccessibleName=title+". Language: "+(language=="EN"?"English":"Persian")+". "+message;
      hint.Text=sub;tooltip.SetToolTip(status,message);tooltip.SetToolTip(hint,message);ShowDestination();
      bool active=value==DictationState.Listening||value==DictationState.Waiting,processing=value==DictationState.Working||value==DictationState.Cancelling;
      signal.Visible=active||processing;signal.Processing=processing;signal.Invalidate();
      status.Width=(int)Math.Round((signal.Visible?138:204)*ClientSize.Width/388f);hint.Width=status.Width;
      record.Text=Char.ConvertFromUtf32(active?0xe71a:processing?0xe711:0xe720);
      record.AccessibleName=auto.Active?(processing?"Cancel and stop listening":"Stop auto session"):active?"Stop recording":processing?"Cancel transcription":"Start recording";
      tooltip.SetToolTip(record,record.AccessibleName+" ("+Shortcuts.Format(recordShortcut)+")");record.Invalidate();
      expand.Enabled=!recording&&!auto.Active&&!busy;settingsItem.Enabled=!recording&&!auto.Active&&!busy;saveItem.Enabled=audio!=null&&!recording&&!auto.Active&&!busy;
      languageItem.Enabled=!recording&&!auto.Active&&!busy&&!dialogOpen;languageItem.Text="Language: "+(englishMode?"English (EN)":"Persian (FA)");persianItem.Checked=!englishMode;englishItem.Checked=englishMode;
      if(preview!=null)preview.SetMessage(detail,value==DictationState.Error||value==DictationState.Setup);
    }
    private void ShowDestination(){
      if(State==DictationState.Idle||State==DictationState.Ready||State==DictationState.Inserted)hint.Text="To: "+destination;
      hint.AccessibleName=hint.Text;tooltip.SetToolTip(hint,detail+Environment.NewLine+"Destination: "+destination+Environment.NewLine+Shortcuts.Format(recordShortcut)+" to record; "+Shortcuts.Format(insertShortcut)+" to insert.");
    }
    private async Task RefreshDestination(){
      checkingDestination=true;
      try{var observed=await Task.Run(()=>Native.Capture());
        if(!closing&&!recording&&!auto.Active&&!busy&&!dialogOpen&&observed.Window==Native.GetForegroundWindow()){
          destination=autoInsert?Native.DestinationName(observed,QaMode):"Ava notes";ShowDestination();
        }
      }finally{checkingDestination=false;}
    }
    private async Task TickAuto(){
      if(!recorder.Active){EndAuto(false);SetState(DictationState.Error,"Microphone stopped. Reconnect it or choose another microphone in Settings. Previous text is kept.");return;}
      TimeSpan elapsed=DateTime.UtcNow-autoStarted;
      AutoAction action=auto.Observe(recorder.Speech,recorder.Activity,elapsed,busy);recording=auto.Capturing;
      if(recording){totalTicks++;if(IsEnglishHeld())holdTicks++;}
      if(action==AutoAction.Expired){EndAuto(true);return;}
      signal.Level=recorder.Activity>=VoiceDetector.SpeechLevel?recorder.Level:0;signal.Invalidate();
      if(action==AutoAction.Waiting){
        recorder.KeepRecentSilence();
        if(!busy){if(State!=DictationState.Waiting)SetState(DictationState.Waiting,"Auto mode: microphone is on. Speak within 10 seconds, or press Stop to end.");hint.Text=auto.Remaining(elapsed)+"s · "+destination;hint.AccessibleName=hint.Text;}
      }else if(!busy){
        if(State!=DictationState.Listening)SetState(DictationState.Listening,"Auto mode: recording your next words. The original destination is retained.");
        int seconds=(int)auto.UtteranceElapsed(elapsed).TotalSeconds;hint.Text=String.Format("{0:00}:{1:00} · {2}",seconds/60,seconds%60,destination)+(englishMode||IsEnglishHeld()?" · EN":" · FA")+(highNoise?" · NOISE":"");hint.AccessibleName=hint.Text;
        if(action==AutoAction.Segment){auto.SegmentTaken();recording=false;await Finish(false,true,true,TakeHoldVote());}
      }
    }
    private void EndAuto(bool showResult){
      auto.Stop();recording=false;recorder.Dispose();
      if(showResult){SetState(autoResult,autoDetail);if(autoNotes){autoNotes=false;OpenPreview(target);}}
    }
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.Clear(Ui.Paper);}
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Ui.Shape(this,Height/2f);}
    protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);PositionPreview();}
    protected override void OnShown(EventArgs e){base.OnShown(e);Ui.Shape(this,Height/2f);ConstrainToScreen();new SmoothEdges(this,()=>Height/2f);Native.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x53);}
    protected override void OnHandleCreated(EventArgs e){
      base.OnHandleCreated(e);SetupHotkeys();
    }
    internal void SetupHotkeys(){
      Native.UnregisterHotKey(Handle,1);Native.UnregisterHotKey(Handle,2);
      bool record=recordShortcut.IsMouse||Native.RegisterHotKey(Handle,1,Shortcuts.RegisterModifiers(recordShortcut.Modifiers),(uint)recordShortcut.Key);
      bool insert=insertShortcut.IsMouse||Native.RegisterHotKey(Handle,2,Shortcuts.RegisterModifiers(insertShortcut.Modifiers),(uint)insertShortcut.Key);
      HotkeysReady=record&&insert;
      Native.MouseRecord=recordShortcut;Native.MouseInsert=insertShortcut;
      if(recordShortcut.IsMouse||insertShortcut.IsMouse)Native.InstallMouseHook();else Native.RemoveMouseHook();
      if(!HotkeysReady&&status!=null)SetState(DictationState.Error,"A global shortcut is in use by another app. Change shortcuts in Settings or use the microphone button instead.");
    }
    protected override void WndProc(ref Message message){
      if(message.Msg==0x21){message.Result=new IntPtr(3);return;}
      if(message.Msg==0x0312){if(!dialogOpen){if(message.WParam.ToInt32()==1)BeginInvoke(new Action(async()=>await RecordShortcut()));else BeginInvoke(new Action(async()=>await InsertCurrent()));}return;}
      base.WndProc(ref message);
    }
    protected override bool ProcessCmdKey(ref Message message,Keys keys){
      if(keys==(Keys.Alt|Keys.M)){OpenMenu();return true;}
      if(keys==(Keys.Alt|Keys.P)){TogglePreview();return true;}
      if(keys==(Keys.Alt|Keys.S)){OpenSettings();return true;}
      return base.ProcessCmdKey(ref message,keys);
    }
    private void OpenMenu(){settingsItem.Enabled=!recording&&!auto.Active&&!busy;saveItem.Enabled=audio!=null&&!recording&&!auto.Active&&!busy;menu.Show(this,new Point(more.Left,Height+4));}
    private void ConstrainToScreen(){var area=Screen.FromControl(this).WorkingArea;Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));}
    private void PositionPreview(){
      if(preview==null||preview.IsDisposed)return;
      int anchorLeft=Left,anchorTop=Top,anchorBottom=Bottom;
      if(miniUi&&mini!=null&&!mini.IsDisposed){anchorLeft=mini.Left;anchorTop=mini.Top;anchorBottom=mini.Bottom;}
      var area=Screen.FromPoint(new Point(anchorLeft,anchorTop)).WorkingArea;
      int x=Math.Max(area.Left,Math.Min(anchorLeft,area.Right-preview.Width));int y=anchorBottom+8;
      if(y+preview.Height>area.Bottom)y=Math.Max(area.Top,anchorTop-preview.Height-8);
      preview.Location=new Point(x,y);
    }
    internal void TogglePreview(){
      if(recording||auto.Active||busy||dialogOpen)return;
      if(preview!=null){ClosePreview();return;}
      Target current=Native.Capture();previewTarget=current.Process!=(uint)Process.GetCurrentProcess().Id||QaMode?current:target;
      OpenPreview(previewTarget);
    }
    private void OpenPreview(Target destination){
      if(preview!=null||recording||auto.Active||busy||dialogOpen||closing)return;previewTarget=destination;
      preview=new PreviewForm(lastText,audio!=null,InsertPreview,RetryAudio,KnownVocabulary());
      preview.SetMarks(pendingMarks);
      preview.TranscriptChanged+=text=>{LastText=text;if(State==DictationState.Inserted||State==DictationState.Idle)SetState(DictationState.Ready,"Edits kept. Click your text field and press "+Shortcuts.Format(insertShortcut)+" to insert them.");};
      preview.FormClosed+=(s,e)=>{preview=null;expand.Selected=false;expand.Text=Char.ConvertFromUtf32(0xe70d);expand.AccessibleName="Expand transcript preview";expand.Invalidate();};
      PositionPreview();preview.SetMessage(detail,State==DictationState.Error||State==DictationState.Setup);preview.Show(this);PositionPreview();
      expand.Selected=true;expand.Text=Char.ConvertFromUtf32(0xe70e);expand.AccessibleName="Collapse transcript preview";expand.Invalidate();
    }
    private void ClosePreview(){if(preview!=null)preview.Close();}
    internal async Task<bool> InsertPreview(){
      if(String.IsNullOrWhiteSpace(lastText)||!Native.IsWindow(previewTarget.Window)){SetState(DictationState.Ready,"Choose a text field, then press "+Shortcuts.Format(insertShortcut)+".");return false;}
      Native.SetForegroundWindow(previewTarget.Window);await Task.Delay(100);
      bool pasted=await Native.Paste(lastText,previewTarget);SetState(pasted?DictationState.Inserted:DictationState.Ready,pasted?"Transcript inserted without pressing Enter.":"The original field changed. Click your text field and press "+Shortcuts.Format(insertShortcut)+".");return pasted;
    }
    internal async Task InsertCurrent(){
      if(dialogOpen||closing)return;
      if(busy||recording||auto.Active||String.IsNullOrWhiteSpace(lastText)){SetState(State,"No transcript is ready to insert yet.");return;}
      Target current=Native.Capture();
      if(current.Process==(uint)Process.GetCurrentProcess().Id&&!QaMode){SetState(DictationState.Ready,"Click a text field, then press "+Shortcuts.Format(insertShortcut)+".");return;}
      bool pasted=await Native.Paste(lastText,current);SetState(pasted?DictationState.Inserted:DictationState.Ready,pasted?"Transcript inserted without pressing Enter.":"Could not insert. Use Copy in the transcript preview, then paste manually.");
    }
    private string RestoreLocalState(){
      if(store==null)return null;string notice=null;
      try{var settings=store.LoadPreferences();vocabulary=settings.Dictionary;autoInsert=settings.AutoInsert;holdToTalk=settings.HoldToTalk;microphoneKey=settings.MicrophoneKey??"";tidyPersian=settings.TidyPersian;autoMode=settings.AutoMode;medicalEnglish=settings.MedicalEnglish;recordShortcut=Shortcuts.Parse(settings.RecordShortcut,Shortcuts.RecordDefault);insertShortcut=Shortcuts.Parse(settings.InsertShortcut,Shortcuts.InsertDefault);englishShortcut=Shortcuts.Parse(settings.EnglishShortcut,Shortcuts.EnglishDefault);miniUi=settings.MiniUi;highNoise=settings.HighNoise;englishMode=settings.EnglishMode;keepOfflineWarm=settings.KeepOfflineWarm;customGlossary=settings.CustomGlossary??"";if(customGlossary.Length>4000)customGlossary="";if(autoMode)holdToTalk=false;}
      catch(Exception error){if(!LocalStore.IsStorageError(error))throw;notice="Saved settings could not be read. Defaults are active for this session.";}
      try{lastText=store.LoadNote();if(!String.IsNullOrWhiteSpace(lastText)&&notice==null)notice="Your last note was recovered. Open the preview to review or insert it.";}
      catch(Exception error){if(!LocalStore.IsStorageError(error))throw;notice="Your saved note could not be recovered. You can still record a new note.";}
      return notice;
    }
    private bool SaveLastNote(){
      if(store==null||!noteDirty)return true;noteDirty=false;
      try{store.SaveNote(lastText);return true;}
      catch(Exception error){if(!LocalStore.IsStorageError(error))throw;noteDirty=true;saveNoteAt=DateTime.MaxValue;SetState(State,"Your note is still here, but could not be saved for recovery. Copy it before closing.");return false;}
    }
    private bool IsEnglishHeld(){return Shortcuts.IsDown(englishShortcut);}
    private bool TakeHoldVote(){bool english=englishMode||Shortcuts.HeldMajority(holdTicks,totalTicks);holdTicks=0;totalTicks=0;return english;}
    private bool allowShow;
    protected override void SetVisibleCore(bool value){if(value&&miniUi&&!allowShow)value=false;base.SetVisibleCore(value);}
    internal void SetMini(bool value){miniUi=value;if(mini==null)mini=new MiniForm(this);if(value){allowShow=false;Hide();mini.ShowMini();}else{mini.HideMini();allowShow=true;Show();allowShow=false;}}
    private async Task RecordShortcut(){
      if(dialogOpen||closing)return;
      if(holdToTalk&&!recording&&!busy){holdingShortcut=true;await Toggle();if(!recording)holdingShortcut=false;}
      else await Toggle();
    }
    private string SetupError(){return speech.IsOffline?OfflineTranscriber.SetupError(speech.Model):String.IsNullOrWhiteSpace(speech.Key)?"Add your "+speech.ProviderName+" API key in Settings before transcribing.":null;}
    private bool CheckSetup(){string error=SetupError();if(error==null)return true;SetState(DictationState.Setup,error);OpenSettings();return false;}
    internal async Task Toggle(){
      if(dialogOpen||closing)return;
      if(busy){if(auto.Active)EndAuto(false);SetState(DictationState.Cancelling,"Cancelling transcription. Your recording will stay available for retry.");cancellation.Cancel();return;}
      if(auto.Active){bool captured=recording;auto.Stop();if(captured)await Finish(false,true,false,TakeHoldVote());else EndAuto(true);return;}
      if(recording){await Finish(false,false,false,TakeHoldVote());return;}
      if(!CheckSetup())return;
      target=Native.Capture();destination=autoInsert?Native.DestinationName(target,QaMode):"Ava notes";
      ClosePreview();
      try{recorder.Start(microphoneKey);recorder.HighNoise=highNoise;holdTicks=0;totalTicks=0;autoParts.Clear();audioIsAuto=false;autoNotes=false;autoPastedLast=false;recording=true;started=DateTime.UtcNow;if(autoMode){auto.Start();autoStarted=started;}SetState(DictationState.Listening,"Listening to your microphone. Press "+Shortcuts.Format(recordShortcut)+" or the stop button to finish.");}
      catch(Exception error){SetState(DictationState.Error,error.Message);}
    }
    internal async Task RetryAudio(){
      if(audio==null||recording||auto.Active||busy)return;
      if(!CheckSetup())return;
      ClosePreview();await Finish(true);
    }
    private async Task Finish(bool retry=false,bool autoSegment=false,bool keepMicrophone=false,bool english=false){
      bool openNotes=false,recognized=false;
      if(retry)english=audioEnglish;workingEnglish=english;
      holdingShortcut=false;recording=false;busy=true;cancellation=new CancellationTokenSource();SetState(DictationState.Working,"Transcribing "+(english?"English":"Persian")+". Keep your original text field focused for automatic insertion.");
      try{
        if(!retry){byte[] captured=await Task.Run(()=>keepMicrophone?recorder.TakeSegment():recorder.Stop());audio=captured;audioEnglish=english;audioIsAuto=autoSegment;}
        string text=await transcriber.Run(audio,speech.Key,speech.Model,medicalEnglish?Abbreviations.Hint(MedicalTerms.Vocabulary(vocabulary)):vocabulary,cancellation.Token,english);
        if(String.IsNullOrWhiteSpace(text)){SetState(DictationState.Error,"No speech was recognized. Retry a clearer recording. Your previous text is unchanged.");return;}
        if(closing)return;
        text=TranscriptText.Apply(text,tidyPersian,medicalEnglish,customGlossary);
        recognized=true;
        string modeNote=english?"Transcribed in English. ":"Transcribed in Persian. ";
        if(audioIsAuto){if(retry&&autoParts.Count>0)autoParts[autoParts.Count-1]=text;else autoParts.Add(text);LastText=String.Join(Environment.NewLine,autoParts);}else LastText=text;pendingMarks=new List<string>(transcriber.LastMarks);if(preview!=null)preview.SetMarks(pendingMarks);bool pasted=false;
        string insertion=audioIsAuto&&!retry&&autoPastedLast?" "+text:text;
        if(autoInsert&&(target.Process!=(uint)Process.GetCurrentProcess().Id||QaMode)&&Native.Matches(target))pasted=await Native.Paste(insertion,target);
        if(audioIsAuto)autoPastedLast=pasted;
        openNotes=!pasted;if(auto.Active)autoNotes|=openNotes;destination=pasted?Native.DestinationName(target,QaMode):"Ava notes";
        SetState(pasted?DictationState.Inserted:DictationState.Ready,pasted?modeNote+"Transcript inserted without pressing Enter. Open preview to review or edit it.":autoInsert?modeNote+"Your selected field changed or is not available. Your text is kept in Ava notes.":modeNote+"Your text is ready in Ava notes. Edit or copy it here.");
      }catch(OperationCanceledException){if(!closing)SetState(DictationState.Error,cancellation.IsCancellationRequested?"Transcription cancelled. Your audio and previous text are kept for retry.":"Transcription timed out. Your recording is kept; try a shorter clip or retry.");}
      catch(Exception error){if(!closing)SetState(DictationState.Error,error is System.Net.Http.HttpRequestException?"Cannot reach "+speech.ProviderName+". Check your connection. Your recording and previous text are kept.":error.Message);}
      finally{
        busy=false;if(auto.Active&&!recognized)EndAuto(false);
        if(auto.Active){autoResult=State;autoDetail=detail;auto.Completed(DateTime.UtcNow-autoStarted);recording=auto.Capturing;SetState(recording?DictationState.Listening:DictationState.Waiting,"Auto mode: microphone is on. Speak again within 10 seconds; Stop ends the session.");}
        else if(!closing)SetState(State,detail);cancellation.Dispose();cancellation=null;
        if(exitPending)BeginInvoke(new Action(()=>Close()));
        else if((openNotes||autoNotes)&&!auto.Active&&!closing){autoNotes=false;OpenPreview(target);}
      }
    }
    private string KnownVocabulary(){return vocabulary+" "+MedicalTerms.KnownWords()+" "+Abbreviations.KnownWords()+" "+CustomGlossary.Keys(customGlossary);}
    internal void SetEnglishMode(bool value){
      if(dialogOpen||recording||auto.Active||busy||closing)return;
      englishMode=value;string error=SavePreferences();SetState(State,error??("Dictation language: "+(value?"English":"Persian")+". Retry keeps the language of its recording."));
    }
    private string SavePreferences(){
      if(store==null)return null;
      try{store.SavePreferences(new LocalPreferences {Dictionary=vocabulary,AutoInsert=autoInsert,HoldToTalk=holdToTalk,MicrophoneKey=microphoneKey,TidyPersian=tidyPersian,AutoMode=autoMode,MedicalEnglish=medicalEnglish,RecordShortcut=Shortcuts.Format(recordShortcut),InsertShortcut=Shortcuts.Format(insertShortcut),EnglishShortcut=Shortcuts.Format(englishShortcut),MiniUi=miniUi,HighNoise=highNoise,EnglishMode=englishMode,KeepOfflineWarm=keepOfflineWarm,CustomGlossary=customGlossary});return null;}
      catch(Exception failure){if(!LocalStore.IsStorageError(failure))throw;return "Settings work for this session, but could not be saved locally.";}
    }
    internal void OpenSettings(){
      if(dialogOpen||recording||auto.Active||busy||closing)return;dialogOpen=true;
      try{
      using(var dialog=new SettingsDialog(speech,vocabulary,autoInsert,holdToTalk,microphoneKey,tidyPersian,autoMode,medicalEnglish,Shortcuts.Format(recordShortcut),Shortcuts.Format(insertShortcut),Shortcuts.Format(englishShortcut),miniUi,highNoise,customGlossary,englishMode,keepOfflineWarm))if(dialog.ShowDialog(this)==DialogResult.OK){
        string previousModel=speech.Model;
        speech=dialog.Settings;vocabulary=dialog.Vocabulary;autoInsert=dialog.AutoInsert;holdToTalk=dialog.HoldToTalk;microphoneKey=dialog.MicrophoneKey;tidyPersian=dialog.TidyPersian;autoMode=dialog.AutoMode;medicalEnglish=dialog.MedicalEnglish;recordShortcut=Shortcuts.Parse(dialog.RecordShortcut,Shortcuts.RecordDefault);insertShortcut=Shortcuts.Parse(dialog.InsertShortcut,Shortcuts.InsertDefault);englishShortcut=Shortcuts.Parse(dialog.EnglishShortcut,Shortcuts.EnglishDefault);miniUi=dialog.MiniUi;highNoise=dialog.HighNoise;englishMode=dialog.EnglishMode;keepOfflineWarm=dialog.KeepOfflineWarm;customGlossary=dialog.CustomGlossary;
        transcriber.KeepOfflineWarm=speech.IsOffline&&keepOfflineWarm;if(!transcriber.KeepOfflineWarm||previousModel!=speech.Model)WarmOffline.Stop();
        string storageError=SavePreferences();
        SetupHotkeys();if(miniUi!=(mini!=null&&mini.Visible))SetMini(miniUi);
        string error=SetupError();
        SetState(error!=null?DictationState.Setup:String.IsNullOrWhiteSpace(lastText)?DictationState.Idle:DictationState.Ready,error??storageError??(speech.IsOffline?"Offline mode ready. Your audio stays on this PC.":"Settings saved for this session. Your key will be checked on the next transcription."));
      }
      }finally{dialogOpen=false;SetState(State,detail);}
    }
    private void SaveAudio(){
      if(audio==null||busy||recording||auto.Active)return;dialogOpen=true;
      using(var file=new SaveFileDialog {Filter="WAV audio|*.wav",FileName="ava-recording.wav"})if(file.ShowDialog(this)==DialogResult.OK){try{System.IO.File.WriteAllBytes(file.FileName,audio);}catch(Exception error){SetState(DictationState.Error,"Could not save the recording. "+error.Message);}}
      dialogOpen=false;
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
      if(auto.Active)EndAuto(false);
      if(busy){exitPending=true;e.Cancel=true;SetState(DictationState.Cancelling,"Closing after cancellation…");cancellation.Cancel();return;}
      if(noteDirty&&!SaveLastNote()&&MessageBox.Show("Ava could not save the last note for recovery. Exit anyway?","Ava",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes){e.Cancel=true;noteDirty=true;return;}
      closing=true;WarmOffline.Stop();if(mini!=null&&!mini.IsDisposed)mini.Close();ClosePreview();timer.Stop();timer.Dispose();recorder.Dispose();Native.UnregisterHotKey(Handle,1);Native.UnregisterHotKey(Handle,2);tray.Visible=false;tray.Dispose();menu.Dispose();tooltip.Dispose();base.OnFormClosing(e);
    }
  }
}
