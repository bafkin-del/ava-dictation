using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed partial class FloatingForm : Form {
    private readonly RibbonButton record,expand,more,primary;
    private readonly Label status,hint;
    private readonly RibbonMeter signal;
    private readonly ContextMenuStrip menu;
    private readonly ToolStripMenuItem settingsItem,saveItem,languageItem,persianItem,englishItem;
    private readonly System.Windows.Forms.Timer timer;
    private readonly ToolTip tooltip=new ToolTip();
    private readonly IAudioCapture recorder;
    private readonly DictationCoordinator flow=new DictationCoordinator();
    private AutoSession auto {get{return flow.Auto;}}
    private bool recording {get{return flow.Recording;}set{flow.Recording=value;}}
    private bool busy {get{return flow.Processing;}}
    private bool inserting {get{return flow.Inserting;}set{flow.Inserting=value;}}
    private readonly NoteDraft note=new NoteDraft();
    private readonly RibbonButton languageSwitch,englishSwitch;
    private WindowPlacement toolbarPosition,miniPosition;
    private bool recoveryFailed,settingsLocked,reduceMotion;
    private DateTime confirmationUntil;
    private PreviewForm collapsed;
    private string lastText {get{return note.Text;}set{note.Text=value;}}
    private bool editedNote {get{return note.Edited;}set{note.Edited=value;}}
    private bool manualEdits {get{return note.Manual;}set{note.Manual=value;}}
    private AutoTranscript session=new AutoTranscript(),audioSession;
    private readonly Stopwatch captureClock=new Stopwatch();
    private string lastRawText {get{return note.Original;}set{note.Original=value;}}
    private bool autoNotes,autoPastedLast,disableRecovery,reviewUncertain;
    private int pauseSeconds=3,followUpSeconds=10;
    private int RecordingLimit {get{return speech.IsGoogle?420:600;}}
    private DictationState autoResult=DictationState.Idle;
    private string autoDetail="Auto session ended.";
    private readonly Transcriber transcriber;
    private readonly NotifyIcon tray;
    private readonly LocalStore store;
    private SpeechSettings speech=new SpeechSettings();
    private string vocabulary="",detail="";
    private bool autoInsert=true,closing,dialogOpen,exitPending,holdToTalk,holdingShortcut,noteDirty;
    private DateTime saveNoteAt,nextDestinationAt;
    private string microphoneKey="",destination="Ava notes";
    private Shortcut recordShortcut=Shortcuts.RecordDefault,insertShortcut=Shortcuts.InsertDefault,englishShortcut=Shortcuts.EnglishDefault;
    private int holdTicks,totalTicks;
    private bool highNoise;
    private bool englishMode,audioEnglish,workingEnglish;
    private bool keepOfflineWarm;
    private string customGlossary="";
    private ConfidenceText pendingConfidence {get{return note.Confidence;}set{note.Confidence=value;}}
    private MiniForm mini;
    private bool miniUi;
    internal MiniForm Mini{get{return mini;}}
    internal bool VoiceActive{get{return IsRecording&&recorder.Activity>=VoiceDetector.SpeechLevel;}}
    private bool tidyPersian=true,medicalEnglish=true,autoMode,checkingDestination;
    internal string Destination {get{return destination;}}
    private Target target,previewTarget;
    private byte[] audio;
    private CancellationTokenSource cancellation;
    private PreviewForm preview;
    internal readonly bool QaMode;
    internal DictationState State {get{return flow.State;}}
    internal PreviewForm Preview {get{return preview;}}
    internal ContextMenuStrip OptionsMenu {get{return menu;}}
    internal string LastText {get{return lastText;}set{lastText=value??"";if(store!=null&&!disableRecovery){noteDirty=true;saveNoteAt=DateTime.UtcNow.AddMilliseconds(500);}if(preview!=null){preview.SetTranscript(lastText);UpdateRecovery();}if(collapsed!=null&&collapsed.Editor.Text!=lastText)DiscardPreview();RefreshPrimary();}}
    internal bool IsRecording {get{return recording||auto.Active;}}
    internal bool IsBusy {get{return busy;}}
    internal bool HotkeysReady {get;private set;}
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle|=0x08000008;return cp;}}
    internal FloatingForm(bool qa=false,Transcriber service=null,SpeechSettings initial=null,LocalStore storage=null,IAudioCapture capture=null) {
      recorder=capture??new Recorder();QaMode=qa;transcriber=service??new Transcriber();store=storage??(qa?null:new LocalStore());if(initial!=null)speech=initial.Copy();
      string restored=RestoreLocalState();
      if(store==null)Ui.Configure("light",false,false);
      Native.MouseAction=id=>BeginInvoke(new Action(async()=>{if(dialogOpen)return;if(id==1)await RecordShortcut();else await InsertCurrent();}));
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;Font=new Font("Segoe UI",9);
      Text=qa?"Ava - QA simulation":"Ava - Persian and English dictation";
      ClientSize=new Size(BarWidth,BarHeight);FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=true;StartPosition=FormStartPosition.Manual;
      BackColor=Ui.Paper;ForeColor=Ui.Ink;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
      Rectangle area=Screen.PrimaryScreen.WorkingArea;Location=WindowPlacement.Restore(toolbarPosition,Size,new Point(area.Left+(area.Width-Width)/2,Math.Max(area.Top,area.Bottom-Height-40)));
      record=new RibbonButton(RibbonPart.Record,"",10);
      status=new Label {Font=Ui.Face(10,true),UseCompatibleTextRendering=true,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
      hint=new Label {Font=Ui.Face(9),UseCompatibleTextRendering=true,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
      signal=new RibbonMeter();
      expand=new RibbonButton(RibbonPart.Brand,"Ava",13);
      more=new RibbonButton(RibbonPart.Menu,"",10);
      languageSwitch=new RibbonButton(RibbonPart.Language,"FA",9.75f);
      englishSwitch=new RibbonButton(RibbonPart.Language,"EN",9.75f);
      primary=new RibbonButton(RibbonPart.Action,"",10);
      languageSwitch.Click+=(s,e)=>SetEnglishMode(false);
      englishSwitch.Click+=(s,e)=>SetEnglishMode(true);
      primary.Click+=async(s,e)=>await RunPrimary();
      Controls.AddRange(new Control[]{record,expand,status,hint,signal,languageSwitch,englishSwitch,primary,more});
      record.Click+=async(s,e)=>await Toggle();
      expand.Click+=(s,e)=>TogglePreview(!IsRecording&&State==DictationState.Ready);
      more.Click+=(s,e)=>OpenMenu();
      menu=new ContextMenuStrip {Font=new Font("Segoe UI",10)};
      settingsItem=new ToolStripMenuItem("&Settings",null,(s,e)=>OpenSettings());
      languageItem=new ToolStripMenuItem("Language: Persian (FA)");
      persianItem=new ToolStripMenuItem("Persian (FA)",null,(s,e)=>SetEnglishMode(false));
      englishItem=new ToolStripMenuItem("English (EN)",null,(s,e)=>SetEnglishMode(true));
      languageItem.DropDownItems.AddRange(new ToolStripItem[]{persianItem,englishItem});
      saveItem=new ToolStripMenuItem("Save &recording…",null,(s,e)=>SaveAudio());
      var exportItem=new ToolStripMenuItem("Export &text…",null,(s,e)=>ExportText());
      var clearItem=new ToolStripMenuItem("&Clear current note…",null,(s,e)=>ConfirmClear());
      menu.Opening+=(s,e)=>{
        bool idle=!busy&&!recording&&!auto.Active&&!dialogOpen&&!inserting;
        exportItem.Enabled=idle&&!String.IsNullOrWhiteSpace(lastText);
        clearItem.Enabled=idle&&(lastText.Length!=0||audio!=null||lastRawText.Length!=0||(store!=null&&store.HasNote));
      };
      menu.Items.AddRange(new ToolStripItem[]{languageItem,settingsItem,exportItem,saveItem,clearItem,new ToolStripSeparator(),new ToolStripMenuItem("&Hide toolbar",null,(s,e)=>{CollapsePreview();Hide();}),new ToolStripMenuItem("E&xit Ava",null,(s,e)=>Close())});
      var trayMenu=new ContextMenuStrip();trayMenu.Items.Add("Show toolbar",null,(s,e)=>SwitchMode(false));trayMenu.Items.Add("Transcript preview",null,(s,e)=>TogglePreview());trayMenu.Items.Add("Settings",null,(s,e)=>OpenSettings());trayMenu.Items.Add("Exit Ava",null,(s,e)=>Close());
      menu.Items.Insert(2,new ToolStripMenuItem("Compact microphone",null,(s,e)=>SwitchMode(true)));
      menu.Items.Insert(3,new ToolStripMenuItem("Getting started",null,(s,e)=>Welcome()));
      if(!qa&&System.IO.File.Exists(Program.ClassicPath))menu.Items.Add("Open previous version…",null,(s,e)=>SwitchToClassic());
      trayMenu.Items.Insert(2,new ToolStripMenuItem("Switch language",null,(s,e)=>SetEnglishMode(!englishMode)));
      Icon appIcon=null;try{appIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch(Exception){}
      if(appIcon!=null)Icon=appIcon;
      tray=new NotifyIcon {Icon=appIcon??SystemIcons.Application,Text="Ava - Persian + English dictation",ContextMenuStrip=trayMenu,Visible=true};tray.DoubleClick+=(s,e)=>SwitchMode(false);
      Point drag=Point.Empty,origin=Point.Empty;bool moving=false;
      MouseEventHandler down=(s,e)=>{if(e.Button==MouseButtons.Left){drag=Cursor.Position;origin=Location;moving=true;((Control)s).Capture=true;}};
      MouseEventHandler move=(s,e)=>{if(moving&&e.Button==MouseButtons.Left)Location=new Point(origin.X+Cursor.Position.X-drag.X,origin.Y+Cursor.Position.Y-drag.Y);};
      MouseEventHandler up=(s,e)=>{moving=false;((Control)s).Capture=false;FitToolbar();ConstrainToScreen();toolbarPosition=WindowPlacement.Remember(this);SavePreferences();};
      foreach(Control control in new Control[]{status,hint,signal,this}){control.MouseDown+=down;control.MouseMove+=move;control.MouseUp+=up;}
      timer=new System.Windows.Forms.Timer {Interval=150};timer.Tick+=async(s,e)=>{
        if(keepOfflineWarm&&(recording||auto.Active))WarmOffline.Touch();
        if(State==DictationState.Inserted&&!busy&&!IsRecording&&DateTime.UtcNow>=confirmationUntil)
          SetState(DictationState.Ready,Ui.T("Your note is ready.","یادداشت آماده است."));
        if(noteDirty&&DateTime.UtcNow>=saveNoteAt)SaveLastNote();
        if((Visible||preview!=null)&&!recording&&!auto.Active&&!busy&&!dialogOpen&&!checkingDestination&&DateTime.UtcNow>=nextDestinationAt){nextDestinationAt=DateTime.UtcNow.AddSeconds(1);await RefreshDestination();}
        UpdateLiveText();
        if(auto.Active){await TickAuto();return;}
        if(!recording)return;
        if(!recorder.Active){
          DropDraft();recording=holdingShortcut=false;recorder.Dispose();
          SetState(DictationState.Error,"Microphone stopped. Reconnect or choose a different input. Your previous note is kept.");return;
        }
        totalTicks++;if(IsEnglishHeld())holdTicks++;
        if(holdingShortcut&&!Shortcuts.IsDown(recordShortcut)){holdingShortcut=false;await Toggle();return;}
        int seconds=(int)captureClock.Elapsed.TotalSeconds;
        ShowTime(seconds);signal.Level=recorder.Level;
        if(seconds>=RecordingLimit)await Toggle();
      };timer.Start();
      InstallSpeechTools();ApplyShell();
      if(qa){if(initial==null)speech.Provider=SpeechProvider.OpenAI;speech.OpenAiKey="test-only";if(storage==null)LastText="لطفاً فایل presentation رو قبل از meeting بفرست.";}
      transcriber.KeepOfflineWarm=speech.IsOffline&&keepOfflineWarm;
      SetState(qa||!String.IsNullOrWhiteSpace(lastText)?DictationState.Ready:DictationState.Idle,restored??(qa?"QA simulation: sample text, not live recognition.":"Click a text field, then use "+Shortcuts.Format(recordShortcut)+" to dictate."));
      if(Handle==IntPtr.Zero){}
      if(!HotkeysReady)SetState(DictationState.Error,"A global shortcut is unavailable. Change shortcuts in Settings or use the toolbar instead.");
      else if(!qa&&SetupError()!=null)SetState(DictationState.Setup,SetupError());
      if(miniUi)SetMini(true);
    }
    internal void SetState(DictationState value,string message) {
      bool announce=State!=value;
      flow.Show(value);detail=message;
      bool active=value==DictationState.Listening||value==DictationState.Waiting,processing=value==DictationState.Working||value==DictationState.Cancelling;
      if(value==DictationState.Inserted)confirmationUntil=DateTime.UtcNow.AddSeconds(2);
      string title=StateTitle(value);
      status.Text=title;status.ForeColor=value==DictationState.Error||active?RibbonInk.Danger:value==DictationState.Inserted?RibbonInk.Confirm:RibbonInk.Ink;
      status.AccessibleName=title;
      if(announce&&IsHandleCreated)AccessibilityNotifyClients(AccessibleEvents.NameChange,Controls.IndexOf(status));
      tooltip.SetToolTip(status,Ui.Persian?VisibleMessage():message);ShowDestination();
      if(value==DictationState.Listening&&announce)signal.Reset();
      languageSwitch.Selected=!(busy?workingEnglish:englishMode);
      englishSwitch.Selected=!languageSwitch.Selected;
      SelectLanguage(englishSwitch.Selected);
      languageSwitch.Enabled=englishSwitch.Enabled=!active&&!processing;
      languageSwitch.AccessibleName=Ui.T("Dictate in Persian","گفتار فارسی");
      englishSwitch.AccessibleName=Ui.T("Dictate in English","گفتار انگلیسی");
      foreach(var button in new[]{languageSwitch,englishSwitch}){
        button.AccessibleDescription=button.Selected?Ui.T("Selected","انتخاب شده"):"";
        tooltip.SetToolTip(button,button.AccessibleName);
        button.Invalidate();
      }
      record.Live=active;record.Cancelling=processing;
      record.AccessibleName=active?Ui.T("Stop recording","توقف ضبط"):processing?Ui.T("Cancel transcription","لغو پردازش"):Ui.T("Start recording","شروع ضبط");
      RefreshPrimary();
      PositionToolbar();
      tooltip.SetToolTip(record,record.AccessibleName+" ("+Shortcuts.Format(recordShortcut)+")");record.Invalidate();
      expand.Enabled=!recording&&!auto.Active&&!busy;settingsItem.Enabled=!recording&&!auto.Active&&!busy;saveItem.Enabled=audio!=null&&!recording&&!auto.Active&&!busy;
      languageItem.Enabled=!recording&&!auto.Active&&!busy&&!dialogOpen;languageItem.Text=Ui.T("Language","زبان گفتار")+" · "+(englishMode?"EN":"FA");persianItem.Checked=!englishMode;englishItem.Checked=englishMode;
      if(preview!=null){preview.SetMessage(VisibleMessage(),value==DictationState.Error||value==DictationState.Setup);UpdateRecovery();}
    }
    private void ShowDestination(){
      string route=speech.IsOffline?Ui.T("Offline","آفلاین"):speech.IsGoogle?"Gemini":"OpenAI";
      string field=destination=="Ava notes"?Ui.T("Ava note","یادداشت آوا"):destination;
      hint.Text=Ui.Ltr(field)+" · "+route;
      if(State==DictationState.Working||State==DictationState.Cancelling)hint.Text=(auto.Active?Ui.T("Mic on","میکروفون روشن"):Ui.T("Mic off","میکروفون خاموش"))+" · "+route;
      if(State==DictationState.Ready&&lastDuration!="")hint.Text=route;
      if(State==DictationState.Error||State==DictationState.Setup)hint.Text=Ui.T("Open preview for help","پیش‌نمایش را باز کنید");
      if(recoveryFailed&&!IsRecording&&!busy)hint.Text=Ui.T("Save failed · copy note","ذخیره نشد • کپی کنید");
      hint.AccessibleName=hint.Text;tooltip.SetToolTip(hint,Ui.Persian?VisibleMessage()+Environment.NewLine+"مقصد "+Ui.Ltr(field)+"   •   "+Ui.Ltr(Shortcuts.Format(recordShortcut))+"   •   "+Ui.Ltr(Shortcuts.Format(insertShortcut)):detail+Environment.NewLine+"Destination: "+destination+Environment.NewLine+Shortcuts.Format(recordShortcut)+" to record; "+Shortcuts.Format(insertShortcut)+" to insert.");
    }
    private async Task RefreshDestination(){
      checkingDestination=true;
      try{var observed=await Task.Run(()=>Native.Capture());
        if(!closing&&!recording&&!auto.Active&&!busy&&!dialogOpen&&observed.Window==Native.GetForegroundWindow()){
          if(preview!=null&&(observed.Window==preview.Handle||observed.Window==Handle))return;
          if(preview!=null&&!Native.SameField(previewTarget,observed))InvalidateDestination();
          string next=autoInsert?Native.DestinationName(observed,QaMode):"Ava notes";
          if(destination!=next){destination=next;ShowDestination();RefreshPrimary();}
        }
      }finally{checkingDestination=false;}
    }
    private async Task TickAuto(){
      if(!recorder.Active){if(busy&&cancellation!=null)cancellation.Cancel();EndAuto(false);SetState(DictationState.Error,"Microphone stopped. Reconnect it or choose another microphone in Settings. Previous text is kept.");return;}
      TimeSpan elapsed=captureClock.Elapsed;
      AutoAction action=auto.Observe(recorder.Speech,recorder.Activity,elapsed,busy);recording=auto.Capturing;
      if(recording){totalTicks++;if(IsEnglishHeld())holdTicks++;}
      if(action==AutoAction.Expired){EndAuto(true);return;}
      signal.Level=recorder.Activity>=VoiceDetector.SpeechLevel?recorder.Level:0;signal.Invalidate();
      if(action==AutoAction.Waiting){
        recorder.KeepRecentSilence();
        if(!busy){if(State!=DictationState.Waiting)SetState(DictationState.Waiting,"Auto mode: microphone is on. Speak within "+followUpSeconds+" seconds, or press Stop to end.");status.Text=Ui.T("Mic on · ","روشن · ")+auto.Remaining(elapsed)+Ui.T(" s left"," ثانیه");}
      }else if(!busy){
        if(draftSession==null)BeginDraft();
        if(State!=DictationState.Listening)SetState(DictationState.Listening,"Auto mode: recording your next words. The original destination is retained.");
        ShowTime((int)auto.UtteranceElapsed(elapsed).TotalSeconds);
        if(action==AutoAction.Segment){auto.SegmentTaken();recording=false;await Finish(false,true,true,TakeHoldVote());}
      }
    }
    private void EndAuto(bool showResult){
      DropDraft();auto.Stop();recording=false;recorder.Dispose();
      if(showResult){SetState(autoResult,autoDetail);if(autoNotes){autoNotes=false;PresentPreview(target,audioSession==null&&audioMatchesNote&&!RequiresFullReview(),true);}}
    }
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);PaintRibbon(e.Graphics);}
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Ui.Shape(this,Height/2f);if(primary!=null)PositionToolbar();}
    protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);PositionPreview();}
    protected override void OnShown(EventArgs e){base.OnShown(e);FitToolbar();Ui.Shape(this,Height/2f);ConstrainToScreen();edges=new SmoothEdges(this,()=>Height/2f,()=>true);Native.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x53);
      if(!QaMode&&!miniUi&&store!=null&&!store.HasPreferences)BeginInvoke(new Action(Welcome));
      else if(!checkingDestination){
        nextDestinationAt=DateTime.UtcNow.AddSeconds(1);BeginInvoke(new Action(async()=>{if(!closing)await RefreshDestination();}));
      }
    }
    protected override void OnHandleCreated(EventArgs e){
      base.OnHandleCreated(e);SetupHotkeys();
    }
    internal void SetupHotkeys(){
      Native.UnregisterHotKey(Handle,1);Native.UnregisterHotKey(Handle,2);
      bool record=recordShortcut.IsMouse||Native.RegisterHotKey(Handle,1,Shortcuts.RegisterModifiers(recordShortcut.Modifiers),(uint)recordShortcut.Key);
      bool insert=insertShortcut.IsMouse||Native.RegisterHotKey(Handle,2,Shortcuts.RegisterModifiers(insertShortcut.Modifiers),(uint)insertShortcut.Key);
      HotkeysReady=record&&insert;
      Native.MouseRecord=recordShortcut;Native.MouseInsert=insertShortcut;
      if(recordShortcut.IsMouse||insertShortcut.IsMouse)HotkeysReady=Native.InstallMouseHook()&&HotkeysReady;else Native.RemoveMouseHook();
      if(!HotkeysReady&&status!=null)SetState(DictationState.Error,"A global shortcut is unavailable. Change shortcuts in Settings or use the toolbar instead.");
    }
    protected override void WndProc(ref Message message){
      if(message.Msg==0x1a&&IsHandleCreated&&!closing&&status!=null)
        BeginInvoke(new Action(RefreshSystemTheme));
      if(message.Msg==0x7e&&IsHandleCreated)BeginInvoke(new Action(()=>{FitToolbar();ConstrainToScreen();if(mini!=null&&!mini.IsDisposed)mini.Fit();PositionPreview();}));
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
    private void OpenMenu(){settingsItem.Enabled=!recording&&!auto.Active&&!busy;saveItem.Enabled=audio!=null&&!recording&&!auto.Active&&!busy;var area=Screen.FromControl(this).WorkingArea;
      bool above=Bottom+menu.GetPreferredSize(Size.Empty).Height+4>area.Bottom;
      menu.Show(this,new Point(Ui.Persian?more.Left:more.Right,above?-4:Height+4),
        Ui.Persian?(above?ToolStripDropDownDirection.AboveRight:ToolStripDropDownDirection.BelowRight):
                   (above?ToolStripDropDownDirection.AboveLeft:ToolStripDropDownDirection.BelowLeft));}
    private void ConstrainToScreen(){var area=Screen.FromControl(this).WorkingArea;Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));}
    private void PositionPreview(){
      if(preview==null||preview.IsDisposed)return;
      var anchor=miniUi&&mini!=null&&!mini.IsDisposed?mini.Bounds:Bounds;
      var area=Screen.FromRectangle(anchor).WorkingArea;
      preview.Location=preview.RibbonMode?RibbonAnchor(area,anchor,preview.Size):WindowPlacement.Anchor(area,anchor,preview.Size,8);
    }
    internal void TogglePreview(){TogglePreview(false);}
    private void TogglePreview(bool quick){
      if(recording||auto.Active||busy||dialogOpen||closing||inserting)return;
      if(preview!=null){CollapsePreview();return;}
      Target current=Native.Capture();previewTarget=current.Process!=(uint)Process.GetCurrentProcess().Id||QaMode?current:target;
      OpenPreview(previewTarget,quick);
    }
    private void OpenPreview(Target destination,bool quick=false){
      PresentPreview(destination,quick,false);
    }
    private void PresentPreview(Target destination,bool quick,bool automatic){
      if(preview!=null||recording||auto.Active||busy||dialogOpen||closing)return;previewTarget=destination;
      if(collapsed!=null&&!collapsed.IsDisposed){preview=collapsed;collapsed=null;}
      else{
        preview=new PreviewForm(lastText,audio!=null,InsertPreview,RetryAudio,KnownVocabulary(),lastRawText,medicalEnglish,note);
        AttachSpeechReview(preview);
        preview.ManualEdits=manualEdits;
        preview.SetConfidence(pendingConfidence);
        preview.ExportRequested+=ExportText;
        preview.CollapseRequested+=CollapsePreview;
        preview.ClearRequested+=ConfirmClear;
        preview.AudioRequested+=SaveAudio;
        preview.GlossaryRequested+=AddGlossary;
        preview.OpenSettingsRequested+=OpenSettings;
        preview.Copied+=()=>{recoveryFailed=false;ShowDestination();UpdateRecovery();};
        preview.LayoutChanged+=()=>{PositionPreview();RefreshPrimary();};
        var editor=preview;
        preview.TranscriptChanged+=text=>{
          if(preview!=editor)return;
          editedNote=true;manualEdits=editor.ManualEdits;LastText=text;
          if(State==DictationState.Inserted||State==DictationState.Idle)SetState(DictationState.Ready,Ui.T("Edits kept.","ویرایش‌ها حفظ شدند."));
        };
        preview.FormClosed+=(s,e)=>{if(collapsed==editor)collapsed=null;if(preview==editor){preview=null;Expanded(false);}};
      }
      preview.AutomaticReview=automatic;
      preview.SetRibbon(quick&&!miniUi&&!RequiresFullReview()&&!compareSpeech&&!recoveryFailed&&State==DictationState.Ready,Width);
      preview.SetRecording(audio!=null,audioEnglish,audioSession!=null);
      if(destination.Window!=IntPtr.Zero&&(automatic||!QaMode&&Native.GetForegroundWindow()!=Handle)&&!Native.Matches(destination))
        previewTarget=new Target();
      preview.SetDestination(Native.DestinationName(previewTarget,QaMode),Shortcuts.Format(insertShortcut));
      PositionPreview();preview.SetMessage(VisibleMessage(),State==DictationState.Error||State==DictationState.Setup);
      UpdateRecovery();preview.Show(this);preview.ResumeNote();PositionPreview();Expanded(true);
    }
    private void Expanded(bool value){
      expand.Selected=value;
      expand.AccessibleName=value?Ui.T("Collapse transcript preview","بستن یادداشت"):Ui.T("Expand transcript preview","نمایش یادداشت");
      tooltip.SetToolTip(expand,expand.AccessibleName+"   Alt+P");expand.Invalidate();
      RefreshPrimary();PositionToolbar();
    }
    private void CollapsePreview(){
      if(preview==null)return;
      collapsed=preview;preview=null;collapsed.PauseNote();collapsed.Hide();Expanded(false);
    }
    private void DiscardPreview(){if(collapsed!=null){var old=collapsed;collapsed=null;old.Close();old.Dispose();}}
    private void ClosePreview(){DiscardPreview();if(preview!=null)preview.Close();}
    private void InvalidateDestination(){
      previewTarget=new Target();
      if(preview!=null)preview.SetDestination("Ava notes",Shortcuts.Format(insertShortcut));
      RefreshPrimary();
    }
    internal async Task<bool> InsertPreview(){
      if(notesMode)return false;
      if(inserting||dialogOpen||closing||busy||IsRecording)return false;
      if(String.IsNullOrWhiteSpace(lastText)||!Native.IsWindow(previewTarget.Window)){SetState(DictationState.Ready,"Choose a text field, then press "+Shortcuts.Format(insertShortcut)+".");return false;}
      inserting=true;
      try{
        Target original=previewTarget;
        var now=Native.Capture();
        if(now.Window!=Handle&&(preview==null||now.Window!=preview.Handle)&&!Native.SameField(original,now)){
          InvalidateDestination();return false;
        }
        Native.SetForegroundWindow(original.Window);await Task.Delay(100);
        if(closing)return false;
        bool pasted=await Native.Paste(lastText,original);
        if(!pasted)InvalidateDestination();
        if(!closing)SetState(pasted?DictationState.Inserted:DictationState.Ready,pasted?"Transcript inserted without pressing Enter.":"The original field changed. Click your text field and press "+Shortcuts.Format(insertShortcut)+".");
        return pasted;
      }finally{inserting=false;}
    }
    internal async Task InsertCurrent(){
      if(notesMode)return;
      if(dialogOpen||closing||inserting||busy||IsRecording)return;
      if(String.IsNullOrWhiteSpace(lastText)){SetState(State,"No transcript is ready to insert yet.");return;}
      Target current=Native.Capture();
      if(current.Process==(uint)Process.GetCurrentProcess().Id&&!QaMode){SetState(DictationState.Ready,"Click a text field, then press "+Shortcuts.Format(insertShortcut)+".");return;}
      inserting=true;
      try{
        bool pasted=await Native.Paste(lastText,current);
        if(!pasted)InvalidateDestination();
        if(!closing)SetState(pasted?DictationState.Inserted:DictationState.Ready,pasted?"Transcript inserted without pressing Enter.":"Could not insert. Use Copy in the transcript preview, then paste manually.");
      }finally{inserting=false;}
    }
    private string RestoreLocalState(){
      if(store==null)return null;string notice=null;
      Ui.Configure("light",false,false);
      try{var settings=store.LoadPreferences();
        if(!QaMode&&!store.HasPreferences)settings.OfflineModel=OfflineModels.Installed(settings.OfflineModel).Id;
        toolbarPosition=settings.ToolbarPosition;miniPosition=settings.MiniPosition;reduceMotion=settings.ReduceMotion;
        Ui.Configure(settings.Theme,settings.PersianUi,reduceMotion);
        vocabulary=settings.Dictionary;autoInsert=settings.AutoInsert;holdToTalk=settings.HoldToTalk;microphoneKey=settings.MicrophoneKey??"";tidyPersian=settings.TidyPersian;autoMode=settings.AutoMode;medicalEnglish=settings.MedicalEnglish;recordShortcut=Shortcuts.Parse(settings.RecordShortcut,Shortcuts.RecordDefault);insertShortcut=Shortcuts.Parse(settings.InsertShortcut,Shortcuts.InsertDefault);englishShortcut=Shortcuts.Parse(settings.EnglishShortcut,Shortcuts.EnglishDefault);miniUi=settings.MiniUi;highNoise=settings.HighNoise;englishMode=settings.EnglishMode;keepOfflineWarm=settings.KeepOfflineWarm;customGlossary=settings.CustomGlossary??"";if(autoMode)holdToTalk=false;
        if(!Shortcuts.Distinct(recordShortcut,insertShortcut,englishShortcut)){
          recordShortcut=Shortcuts.RecordDefault;insertShortcut=Shortcuts.InsertDefault;englishShortcut=Shortcuts.EnglishDefault;
          notice="Duplicate shortcuts found. The defaults are active.";
        }
        liveDraft=settings.LiveDraft;compareSpeech=settings.CompareSpeech;notesMode=settings.NotesMode;bufferMs=settings.SpeechBufferMs;longPreRoll=settings.LongerPreRoll;sileroAuto=settings.SileroAuto;
        speech.OfflineModel=settings.OfflineModel;pauseSeconds=settings.PauseSeconds;followUpSeconds=settings.FollowUpSeconds;
        disableRecovery=settings.DisableRecovery;reviewUncertain=settings.ReviewUncertain;
        if(store.UsedBackup)notice="Settings recovered from the previous copy. Review them in Settings.";
      }
      catch(NotSupportedException){settingsLocked=disableRecovery=true;return "A newer version saved these settings. This session will not change them.";}
      catch(Exception error){if(!LocalStore.IsStorageError(error))throw;notice="Saved settings could not be read. Defaults are active for this session.";}
      if(disableRecovery)return notice;
      try{lastText=store.LoadNote();if(!String.IsNullOrWhiteSpace(lastText)&&notice==null)notice="Your last note was recovered. Open the preview to review or insert it.";}
      catch(Exception error){if(!LocalStore.IsStorageError(error))throw;notice="Your saved note could not be recovered. You can still record a new note.";}
      return notice;
    }
    private bool SaveLastNote(){
      if(store==null||!noteDirty||disableRecovery)return true;noteDirty=false;
      try{store.SaveNote(lastText);recoveryFailed=false;ShowDestination();UpdateRecovery();return true;}
      catch(Exception error){if(!LocalStore.IsStorageError(error))throw;noteDirty=true;recoveryFailed=true;saveNoteAt=DateTime.MaxValue;SetState(State,"Your note is still here, but could not be saved for recovery. Copy it before closing.");return false;}
    }
    private bool IsEnglishHeld(){return Shortcuts.IsDown(englishShortcut);}
    private bool TakeHoldVote(){bool english=englishMode||Shortcuts.HeldMajority(holdTicks,totalTicks);holdTicks=0;totalTicks=0;return english;}
    private bool allowShow;
    protected override void SetVisibleCore(bool value){if(value&&miniUi&&!allowShow)value=false;base.SetVisibleCore(value);}
    internal void SetMini(bool value){miniUi=value;if(mini==null)mini=new MiniForm(this);if(value){allowShow=false;Hide();mini.ShowMini();}else{mini.HideMini();allowShow=true;Show();allowShow=false;}}
    private async Task RecordShortcut(){
      if(dialogOpen||closing||inserting)return;
      if(holdToTalk&&!recording&&!busy){holdingShortcut=true;await Toggle();if(!recording)holdingShortcut=false;}
      else await Toggle();
    }
    private string SetupError(bool? language=null){return speech.IsOffline?OfflineTranscriber.SetupError(OfflineModels.ForLanguage(speech.Model,language??englishMode),keepOfflineWarm&&OfflineTranscriber.Available(OfflineTranscriber.WorkerPath)):String.IsNullOrWhiteSpace(speech.Key)?"Add your "+speech.ProviderName+" API key in Settings before transcribing.":null;}
    private bool CheckSetup(bool? language=null){string error=SetupError(language);if(error==null)return true;SetState(DictationState.Setup,error);OpenSettings();return false;}
    internal async Task Toggle(){
      var action=flow.Command(dialogOpen||closing||exitPending);
      if(action==CaptureAction.Ignore)return;
      if(action==CaptureAction.Cancel){if(auto.Active)EndAuto(false);SetState(DictationState.Cancelling,"Cancelling transcription. Your recording will stay available for retry.");cancellation.Cancel();return;}
      if(action==CaptureAction.StopAuto){bool captured=auto.Capturing;auto.Stop();if(captured)await Finish(false,true,false,TakeHoldVote());else EndAuto(true);return;}
      if(action==CaptureAction.Stop){await Finish(false,false,false,TakeHoldVote());return;}
      if(!CheckSetup())return;
      target=Native.Capture();destination=autoInsert?Native.DestinationName(target,QaMode):"Ava notes";
      CollapsePreview();
      signal.Reset();lastDuration="";
      try{
        ConfigureCapture();recorder.Start(microphoneKey);recorder.HighNoise=highNoise;holdTicks=0;totalTicks=0;
        session=new AutoTranscript();autoNotes=autoPastedLast=false;captureClock.Restart();
        flow.Started(autoMode,pauseSeconds,followUpSeconds,RecordingLimit);
        if(!autoMode)BeginDraft();
        if(autoMode){
          autoResult=String.IsNullOrWhiteSpace(lastText)?DictationState.Idle:DictationState.Ready;
          autoDetail="Auto stopped without new speech. Your previous note is unchanged.";
          SetState(DictationState.Waiting,"Microphone on. Speak within "+followUpSeconds+" seconds.");
        }else SetState(DictationState.Listening,"Listening. Press "+Shortcuts.Format(recordShortcut)+" or Stop to finish.");
      }catch(Exception error){SetState(DictationState.Error,error.Message);}
    }
    internal async Task RetryAudio(){
      if(audio==null||recording||auto.Active||busy||closing||dialogOpen||inserting)return;
      if(!CheckSetup(audioEnglish))return;
      if(editedNote){
        dialogOpen=true;
        try{
          if(MessageBox.Show((Form)preview??this,Ui.T("Retry will replace your edits if recognition succeeds. Continue?","با موفقیت پردازش مجدد، ویرایش‌ها جایگزین می‌شوند. ادامه می‌دهید؟"),"Ava",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        }finally{dialogOpen=false;}
      }
      CollapsePreview();await Finish(true);
    }
    internal static bool NeedsReview(bool enabled,ConfidenceText confidence){
      return enabled&&confidence!=null&&confidence.Spans.Count!=0;
    }
    private async Task Finish(bool retry=false,bool autoSegment=false,bool keepMicrophone=false,bool english=false){
      bool openNotes=false,recognized=false;
      if(retry)english=audioEnglish;
      else lastDuration=RecordingTime;
      workingEnglish=english;
      holdingShortcut=false;flow.Recognizing();cancellation=new CancellationTokenSource();SetState(DictationState.Working,"Transcribing "+(english?"English":"Persian")+". Keep your original text field focused for automatic insertion.");
      try{
        if(!retry){
          byte[] captured=await Task.Run(()=>keepMicrophone?recorder.TakeSegment():recorder.Stop());
          audioMatchesNote=false;audio=captured;audioEnglish=english;audioSession=autoSegment?session:null;
          if(audioSession!=null)audioSession.BeginSegment();
        }
        cancellation.Token.ThrowIfCancellationRequested();
        BeginAlternative(english,cancellation.Token);
        string chosen=OfflineModels.ForLanguage(speech.Model,english);
        string primary=null;
        string text=await transcriber.Run(audio,speech.Key,chosen,OfflineModels.Hints(chosen,vocabulary,english,medicalEnglish),cancellation.Token,english,value=>primary=value);
        cancellation.Token.ThrowIfCancellationRequested();
        if(String.IsNullOrWhiteSpace(text)){SetState(DictationState.Error,"No speech was recognized. Retry a clearer recording. Your previous text is unchanged.");return;}
        if(closing)return;
        string rawText=primary??text;
        text=TranscriptText.ApplyForModel(text,tidyPersian,medicalEnglish,customGlossary,chosen);
        if(String.IsNullOrWhiteSpace(text))throw new InvalidOperationException("Cleanup returned no words. Your previous note is unchanged.");
        ConfidenceText confidence=transcriber.LastConfidence.ForText(text);
        cancellation.Token.ThrowIfCancellationRequested();
        if(!flow.CanPublish(cancellation.IsCancellationRequested))return;
        recognized=true;audioMatchesNote=true;DiscardPreview();
        if(audioSession!=null){
          audioSession.Accept(rawText,confidence);note.Replace(audioSession.Original,audioSession.Combined);
        }else note.Replace(rawText,confidence);
        note.Glossary=!String.IsNullOrEmpty(customGlossary)&&CustomGlossary.Apply(note.Original,customGlossary)!=note.Original;
        LastText=note.Text;
        bool pasted=false;
        bool uncertain=NeedsReview(reviewUncertain,confidence);
        bool mixedReview=OfflineModels.Mixed(chosen),cpuReview=OfflineModels.CpuPersian(chosen);
        bool notesOnly=notesMode||mixedReview||cpuReview||(compareSpeech&&speech.IsOffline)||audioSession!=null&&(autoNotes||retry);
        string insertion=audioSession!=null&&!retry&&autoPastedLast?" "+text:text;
        if(flow.AllowPaste(autoInsert,uncertain,notesOnly,target.Process!=(uint)Process.GetCurrentProcess().Id||QaMode))
          pasted=await Native.Paste(insertion,target,cancellation.Token);
        if(audioSession!=null)autoPastedLast=pasted;
        flow.Result(pasted);openNotes=!pasted;if(auto.Active)autoNotes|=openNotes;
        destination=pasted?Native.DestinationName(target,QaMode):"Ava notes";
        string message=pasted?"Inserted without pressing Enter.":uncertain?"Review underlined words before inserting.":cpuReview?"Review the Persian transcript before inserting.":mixedReview?"Review mixed speech. Use Find English spellings in the note menu.":notesOnly?(audioSession!=null?"Review the complete Auto note here.":notesMode?"Notes only. Your transcript is ready to review.":"Compare the two readings before inserting."):autoInsert?"The field changed or is unavailable. Your text is in Ava notes.":"Your text is ready to edit or copy.";
        SetState(pasted?DictationState.Inserted:DictationState.Ready,(english?"English. ":"Persian. ")+message);
      }catch(OperationCanceledException){if(!closing)SetState(DictationState.Error,cancellation.IsCancellationRequested?(recognized?"Insertion cancelled. Your transcript is in Ava notes.":"Transcription cancelled. Your audio and previous text are kept for retry."):"Transcription timed out. Your recording is kept; try a shorter clip or retry.");}
      catch(Exception error){if(!closing)SetState(DictationState.Error,error is System.Net.Http.HttpRequestException?"Cannot reach "+speech.ProviderName+". Check your connection. Your recording and previous text are kept.":error.Message);}
      finally{
        if(!recognized){DropDraft();DropAlternative();}
        flow.Completed();if(auto.Active&&!recognized)EndAuto(false);
        if(auto.Active){autoResult=State;autoDetail=detail;auto.Completed(captureClock.Elapsed);recording=auto.Capturing;SetState(recording?DictationState.Listening:DictationState.Waiting,"Auto mode: microphone is on. Speak again within "+followUpSeconds+" seconds. Stop ends the session.");}
        else if(!closing)SetState(State,detail);
        cancellation.Dispose();cancellation=null;
        if(exitPending)BeginInvoke(new Action(()=>Close()));
        else if((openNotes||autoNotes)&&!auto.Active&&!closing){autoNotes=false;PresentPreview(target,audioSession==null&&audioMatchesNote&&!RequiresFullReview(),true);}
      }
    }
    private string KnownVocabulary(){return vocabulary+" "+(medicalEnglish?MedicalTerms.KnownWords()+" "+Abbreviations.KnownWords():"")+" "+CustomGlossary.KnownWords(customGlossary);}
    internal void SetEnglishMode(bool value){
      if(dialogOpen||recording||auto.Active||busy||closing||inserting)return;
      englishMode=value;string error=SavePreferences();SetState(State,error??("Dictation language: "+(value?"English":"Persian")+". Retry keeps the language of its recording."));
    }
    private string SavePreferences(){
      if(store==null)return null;
      if(settingsLocked)return "Settings belong to a newer version and were not changed.";
      try{store.SavePreferences(new LocalPreferences {Version=2,LiveDraft=liveDraft,CompareSpeech=compareSpeech,NotesMode=notesMode,SpeechBufferMs=bufferMs,LongerPreRoll=longPreRoll,SileroAuto=sileroAuto,SetupComplete=true,Theme=Ui.Theme,PersianUi=Ui.Persian,ReduceMotion=reduceMotion,ToolbarPosition=toolbarPosition,MiniPosition=miniPosition,Dictionary=vocabulary,AutoInsert=autoInsert,HoldToTalk=holdToTalk,MicrophoneKey=microphoneKey,TidyPersian=tidyPersian,AutoMode=autoMode,MedicalEnglish=medicalEnglish,RecordShortcut=Shortcuts.Format(recordShortcut),InsertShortcut=Shortcuts.Format(insertShortcut),EnglishShortcut=Shortcuts.Format(englishShortcut),MiniUi=miniUi,HighNoise=highNoise,EnglishMode=englishMode,KeepOfflineWarm=keepOfflineWarm,CustomGlossary=customGlossary,PauseSeconds=pauseSeconds,FollowUpSeconds=followUpSeconds,ReviewUncertain=reviewUncertain,DisableRecovery=disableRecovery,OfflineModel=speech.OfflineModel});return null;}
      catch(Exception failure){if(!LocalStore.IsStorageError(failure))throw;return "Settings work for this session, but could not be saved locally.";}
    }
    internal void OpenSettings(){
      if(dialogOpen||recording||auto.Active||busy||closing||inserting)return;
      dialogOpen=true;
      try{
      using(var dialog=new SettingsDialog(speech,vocabulary,autoInsert,holdToTalk,microphoneKey,tidyPersian,autoMode,medicalEnglish,Shortcuts.Format(recordShortcut),Shortcuts.Format(insertShortcut),Shortcuts.Format(englishShortcut),miniUi,highNoise,customGlossary,englishMode,keepOfflineWarm,disableRecovery,reviewUncertain,pauseSeconds,followUpSeconds,reduceMotion,liveDraft,compareSpeech,notesMode){CanReserve=CanReserve,Registered=HotkeysReady,InitialSection=!HotkeysReady?3:State==DictationState.Setup?1:0})if(dialog.ShowDialog(this)==DialogResult.OK){
        bool remove=dialog.DisableRecovery&&!disableRecovery&&store!=null&&store.HasNote;
        if(remove){
          if(MessageBox.Show(this,Ui.T("Turn off recovery and delete the saved note? Your current text stays open.","بازیابی را خاموش و یادداشت ذخیره‌شده را پاک می‌کنید؟ متن فعلی باز می‌ماند."),"Ava",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        }
        Shortcut previousRecord=recordShortcut,previousInsert=insertShortcut;
        if(!ChangeBindings(Shortcuts.Parse(dialog.RecordShortcut,Shortcuts.RecordDefault),Shortcuts.Parse(dialog.InsertShortcut,Shortcuts.InsertDefault)))return;
        if(remove&&!RemoveSavedNote()){ChangeBindings(previousRecord,previousInsert);return;}
        bool refresh=Ui.Theme!=dialog.Theme||Ui.Persian!=dialog.PersianUi;
        bool reopen=refresh&&preview!=null;
        if(refresh){CollapsePreview();DiscardPreview();}
        Ui.Configure(dialog.Theme,dialog.PersianUi,reduceMotion=dialog.ReduceMotion);
        if(dialog.DisableRecovery)recoveryFailed=noteDirty=false;
        else if(disableRecovery&&lastText.Length>0){noteDirty=true;saveNoteAt=DateTime.UtcNow;}
        disableRecovery=dialog.DisableRecovery;reviewUncertain=dialog.ReviewUncertain;
        pauseSeconds=dialog.PauseSeconds;followUpSeconds=dialog.FollowUpSeconds;
        string previousModel=speech.Model;
        liveDraft=dialog.ShowLive;compareSpeech=dialog.CompareResults;notesMode=dialog.OnlyNotes;
        speech=dialog.Settings;vocabulary=dialog.Vocabulary;autoInsert=dialog.AutoInsert;holdToTalk=dialog.HoldToTalk;microphoneKey=dialog.MicrophoneKey;tidyPersian=dialog.TidyPersian;autoMode=dialog.AutoMode;medicalEnglish=dialog.MedicalEnglish;recordShortcut=Shortcuts.Parse(dialog.RecordShortcut,Shortcuts.RecordDefault);insertShortcut=Shortcuts.Parse(dialog.InsertShortcut,Shortcuts.InsertDefault);englishShortcut=Shortcuts.Parse(dialog.EnglishShortcut,Shortcuts.EnglishDefault);miniUi=dialog.MiniUi;highNoise=dialog.HighNoise;englishMode=dialog.EnglishMode;keepOfflineWarm=dialog.KeepOfflineWarm;customGlossary=dialog.CustomGlossary;
        transcriber.KeepOfflineWarm=speech.IsOffline&&keepOfflineWarm;if(!transcriber.KeepOfflineWarm||previousModel!=speech.Model)WarmOffline.Stop();
        string storageError=SavePreferences();
        if(refresh)ApplyShell();
        var currentNote=preview??collapsed;
        if(currentNote!=null){currentNote.NotesOnly(notesMode);currentNote.VocabularyChanged(KnownVocabulary(),medicalEnglish);currentNote.SetDestination(Native.DestinationName(previewTarget,QaMode),Shortcuts.Format(insertShortcut));}
        if(miniUi!=(mini!=null&&mini.Visible))SetMini(miniUi);
        if(dialog.ClearRequested)BeginInvoke(new Action(()=>{ConfirmClear();if(reopen&&lastText.Length!=0)OpenPreview(previewTarget);}));
        else if(reopen)BeginInvoke(new Action(()=>OpenPreview(previewTarget)));
        if(!HotkeysReady)return;
        string error=SetupError();
        SetState(error!=null?DictationState.Setup:String.IsNullOrWhiteSpace(lastText)?DictationState.Idle:DictationState.Ready,error??storageError??(speech.IsOffline?"Offline mode ready. Your audio stays on this PC.":"Settings saved for this session. Your key will be checked on the next transcription."));
      }
      }finally{dialogOpen=false;SetState(State,detail);}
    }
    private bool RemoveSavedNote(){
      try{if(store!=null)store.DeleteNote();return true;}
      catch(Exception error){
        if(!LocalStore.IsStorageError(error))throw;
        SetState(DictationState.Error,"The saved note could not be removed. Check folder access and try again.");return false;
      }
    }
    private void ConfirmClear(){
      if(dialogOpen||busy||IsRecording||closing||inserting)return;
      dialogOpen=true;
      try{
        if(MessageBox.Show(this,Ui.T("Clear the note, original recognition, saved recovery copy and recording? Exported files and the clipboard are unchanged.","یادداشت، متن اصلی، نسخهٔ بازیابی و صدا پاک شود؟ فایل‌های خروجی و کلیپ‌بورد تغییری نمی‌کنند."),"Ava",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
          ClearNote();
      }finally{dialogOpen=false;SetState(State,detail);}
    }
    internal void ClearNote(){
      if(busy||IsRecording||inserting||!RemoveSavedNote())return;
      ClosePreview();
      DropDraft();DropAlternative();
      note.Replace("",new ConfidenceText(""));recoveryFailed=noteDirty=false;
      session=new AutoTranscript();audioSession=null;
      transcriber.LastConfidence=new ConfidenceText("");transcriber.LastMarks.Clear();
      if(audio!=null)Array.Clear(audio,0,audio.Length);audio=null;audioMatchesNote=false;
      target=previewTarget=new Target();signal.Reset();lastDuration="";
      SetState(DictationState.Idle,"Note and recording cleared.");
    }
    private void ExportText(){SaveFile(false);}
    private void SaveAudio(){SaveFile(true);}
    internal static void WriteText(string path,string text){
      System.IO.File.WriteAllText(path,text,new System.Text.UTF8Encoding(true));
    }
    private void SaveFile(bool recordingFile){
      if(dialogOpen||busy||IsRecording||closing||inserting||(recordingFile?audio==null:String.IsNullOrWhiteSpace(lastText)))return;
      dialogOpen=true;
      try{
        using(var file=new SaveFileDialog {Filter=recordingFile?"WAV audio|*.wav":"UTF-8 text|*.txt",FileName=recordingFile?"ava-recording.wav":"ava-note.txt",RestoreDirectory=true}){
          if(file.ShowDialog((Form)preview??this)!=DialogResult.OK)return;
          if(recordingFile)System.IO.File.WriteAllBytes(file.FileName,audio);else WriteText(file.FileName,lastText);
          SetState(State,recordingFile?"Recording saved.":"Transcript exported as UTF-8 text.");
        }
      }catch(Exception error){
        if(!LocalStore.IsStorageError(error))throw;
        SetState(DictationState.Error,"Could not save this file. Check the destination and try again.");
      }finally{dialogOpen=false;SetState(State,detail);}
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
      if(inserting){e.Cancel=true;return;}
      if(auto.Active)EndAuto(false);
      if(busy){exitPending=true;e.Cancel=true;SetState(DictationState.Cancelling,"Closing after cancellation…");cancellation.Cancel();return;}
      if(noteDirty&&!SaveLastNote()&&MessageBox.Show("Ava could not save the last note for recovery. Exit anyway?","Ava",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes){e.Cancel=true;noteDirty=true;return;}
      closing=true;DropDraft();DropAlternative();Native.RemoveMouseHook();Native.MouseAction=null;WarmOffline.Stop();if(mini!=null&&!mini.IsDisposed)mini.Close();ClosePreview();timer.Stop();timer.Dispose();recorder.Dispose();Native.UnregisterHotKey(Handle,1);Native.UnregisterHotKey(Handle,2);tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();menu.Dispose();tooltip.Dispose();base.OnFormClosing(e);
    }
  }
}
