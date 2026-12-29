using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Ava {
  internal sealed partial class FloatingForm {
    private SmoothEdges edges;
    internal bool StartClassic {get;private set;}
    private void SwitchToClassic(){
      if(QaMode||dialogOpen||!flow.CanEdit||closing)return;
      if(!Program.VerifiedClassic(Program.ClassicPath)){
        SetState(DictationState.Error,Ui.T("The previous build could not be verified.","نسخهٔ قبلی تأیید نشد."));return;
      }
      if(lastText.Length>0&&(disableRecovery||settingsLocked||!SaveLastNote()||!store.HasNote)){
        MessageBox.Show(this,Ui.T("Turn on recovery or export and clear the note before switching versions.","ابتدا یادداشت را ذخیره و بازیابی را روشن کنید."),"Ava");return;
      }
      dialogOpen=true;
      try{
        if(MessageBox.Show(this,Ui.T("Open the previous version? Only the recovered text carries over. Audio, undo history and session keys will close. Run Ava.exe to return.","نسخهٔ قبلی باز شود؟ فقط متن بازیابی می‌شود. صدا، تاریخچهٔ واگرد و کلیدهای نشست بسته می‌شوند. برای بازگشت Ava.exe را اجرا کنید."),"Ava",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
      }finally{dialogOpen=false;}
      StartClassic=true;Close();
    }
    internal string RecordingTime {get{return captureClock.Elapsed.ToString(@"mm\:ss");}}
    internal WindowPlacement MiniPosition {get{return miniPosition;}}
    internal void RememberMini(){
      if(mini==null||mini.IsDisposed)return;
      miniPosition=WindowPlacement.Remember(mini);SavePreferences();PositionPreview();
    }
    internal void SwitchMode(bool value){
      if(dialogOpen||busy||IsRecording||closing)return;
      CollapsePreview();SetMini(value);SavePreferences();
    }
    internal void SwitchLanguage(){SetEnglishMode(!englishMode);}
    private void RefreshSystemTheme(){
      if(closing||dialogOpen||IsDisposed)return;
      bool contrast=Ui.Contrast,dark=Ui.Dark;
      Ui.Configure(Ui.Theme,Ui.Persian,reduceMotion);
      if(contrast==Ui.Contrast&&dark==Ui.Dark)return;
      bool open=preview!=null;CollapsePreview();DiscardPreview();
      ApplyShell();SetState(State,detail);
      if(open)OpenPreview(previewTarget);
    }
    private void ApplyShell(){
      BackColor=Ui.Paper;ForeColor=Ui.Ink;
      foreach(Control c in Controls)c.BackColor=Ui.Paper;
      status.Font=Ui.Face(10.5f,true);hint.Font=Ui.Face(9);
      record.ForeColor=Ui.OnAccent;expand.ForeColor=more.ForeColor=languageSwitch.ForeColor=Ui.Ink;
      status.RightToLeft=hint.RightToLeft=Ui.Persian?RightToLeft.Yes:RightToLeft.No;
      hint.ForeColor=Ui.Muted;
      more.AccessibleName=Ui.T("More options","گزینه‌های بیشتر");
      Expanded(preview!=null);
      tooltip.SetToolTip(expand,Ui.T("Transcript preview","پیش‌نمایش یادداشت"));
      tooltip.SetToolTip(more,Ui.T("Settings and more","تنظیمات و گزینه‌های دیگر"));
      var persian=new[]{"زبان گفتار","تنظیمات","میکروفون کوچک","شروع کار","ذخیرهٔ متن…","ذخیرهٔ صدا…","پاک کردن یادداشت…","","پنهان کردن نوار","خروج از آوا"};
      var english=new[]{"Language","&Settings","Compact microphone","Getting started","Export &text…","Save &recording…","&Clear current note…","","&Hide toolbar","E&xit Ava"};
      for(int i=0;i<english.Length;i++)if(english[i]!="")menu.Items[i].Text=Ui.T(english[i],persian[i]);
      if(menu.Items.Count>english.Length&&menu.Items[english.Length]!=speechTools)menu.Items[english.Length].Text=Ui.T("Open previous version…","باز کردن نسخهٔ قبلی…");
      LocalizeSpeechTools();
      var trayFa=new[]{"نمایش نوار","پیش‌نمایش یادداشت","تغییر زبان","تنظیمات","خروج از آوا"};
      var trayEn=new[]{"Show toolbar","Transcript preview","Switch language","Settings","Exit Ava"};
      var tools=tray.ContextMenuStrip;
      for(int i=0;i<trayEn.Length;i++)tools.Items[i].Text=Ui.T(trayEn[i],trayFa[i]);
      persianItem.Text=Ui.T("Persian (FA)","فارسی");englishItem.Text=Ui.T("English (EN)","انگلیسی");
      Ui.Menu(menu);Ui.Menu(tools);
      if(mini!=null&&!mini.IsDisposed)mini.UpdateAppearance();
      if(edges!=null)edges.RefreshBorder();
      Invalidate(true);
    }
    private void PositionToolbar(bool meter){
      float scale=ClientSize.Width/360f;
      Action<Control,int,int,int,int> place=(c,x,y,w,h)=>{
        if(Ui.Persian)x=360-x-w;
        c.SetBounds((int)Math.Round(x*scale),(int)Math.Round(y*scale),(int)Math.Round(w*scale),(int)Math.Round(h*scale));
      };
      place(record,10,10,44,44);place(status,65,10,meter?138:160,23);place(hint,65,34,meter?138:160,21);
      place(signal,205,20,47,24);place(languageSwitch,meter?261:230,15,40,34);
      place(expand,274,14,34,36);place(more,310,14,36,36);
    }
    private string StateTitle(DictationState value){
      switch(value){
        case DictationState.Waiting:return Ui.T("Mic on","میکروفون روشن");
        case DictationState.Listening:return Ui.T("Listening","ضبط صدا");
        case DictationState.Working:return Ui.T("Transcribing…","پردازش صدا…");
        case DictationState.Cancelling:return Ui.T("Cancelling…","در حال لغو…");
        case DictationState.Inserted:return Ui.T("Text inserted","متن درج شد");
        case DictationState.Ready:return Ui.T("Ready to review","آمادهٔ بازبینی");
        case DictationState.Error:return Ui.T("Needs attention","نیاز به بررسی");
        case DictationState.Setup:return Ui.T("Check settings","بررسی تنظیمات");
        default:return Ui.T("Ready to dictate","آمادهٔ ضبط");
      }
    }
    private void ShowTime(int seconds){
      status.Text=Ui.T("Listening  ","ضبط  ")+Ui.Ltr(TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss"));
      languageSwitch.Text=englishMode||IsEnglishHeld()?"EN":"FA";
    }
    private string VisibleMessage(){
      if(State!=DictationState.Error&&State!=DictationState.Setup){
        if(note.Manual)return Ui.T("Edited by you. The original is unchanged.","ویرایش شما • متن اصلی تغییر نکرده است.");
        if(note.Glossary)return Ui.T("Glossary applied. Compare with the original.","واژه‌نامه اعمال شد. با متن اصلی مقایسه کنید.");
      }
      if(!Ui.Persian)return detail;
      if(State==DictationState.Setup)return "مدل، فایل‌های موتور یا کلید سرویس را در تنظیمات بررسی کنید.";
      if(State==DictationState.Error){
        string problem=detail.ToLowerInvariant();
        if(problem.Contains("microphone"))return "میکروفون در دسترس نیست. ورودی صدا را بررسی کنید.";
        if(problem.Contains("shortcut"))return "میان‌بر در دسترس نیست. کلید دیگری انتخاب کنید.";
        if(problem.Contains("cancel"))return "پردازش لغو شد. متن قبلی حفظ شده است.";
        if(problem.Contains("speech"))return "گفتاری تشخیص داده نشد. دوباره ضبط کنید.";
        return "پردازش کامل نشد. تنظیمات را بررسی یا دوباره تلاش کنید.";
      }
      if(State==DictationState.Inserted)return "متن بدون ارسال پیام درج شد.";
      if(note.Confidence.Spans.Count>0&&!manualEdits)return "واژه‌های علامت‌دار را بررسی کنید.";
      return "متن را ویرایش یا کپی کنید.";
    }
    private void UpdateRecovery(){
      if(preview!=null)preview.Recovery(recoveryFailed,store!=null&&!disableRecovery,noteDirty);
    }
    internal void Welcome(){
      if(!flow.CanEdit||dialogOpen||closing)return;
      dialogOpen=true;
      bool useSample=false;
      try{
        using(var setup=new WelcomeForm(speech.OfflineModel,englishMode,recordShortcut,microphoneKey)){
          setup.CanReserve=(key)=>CanReserve(key,insertShortcut)&&!key.Equals(englishShortcut);
          if(setup.ShowDialog(this)!=DialogResult.OK)return;
          if(!setup.Skipped){
            if(!ChangeBindings(setup.Shortcut,insertShortcut))return;
            speech.OfflineModel=setup.Model;englishMode=setup.English;microphoneKey=setup.Input;
            useSample=setup.Sample;
          }
          string problem=SavePreferences();
          string missing=SetupError();
          SetState(problem!=null?DictationState.Error:missing!=null?DictationState.Setup:lastText.Length==0?DictationState.Idle:DictationState.Ready,problem??missing??Ui.T("Ready to dictate.","آمادهٔ ضبط"));
        }
      }finally{dialogOpen=false;SetState(State,detail);}
      if(useSample){
        dialogOpen=true;
        try{
          using(var demo=new PreviewForm(Ui.T("Please send the presentaton file before the meeting.","لطفاً فایل presentaton را قبل از جلسه برای سارا بفرست."),false,()=>System.Threading.Tasks.Task.FromResult(false),()=>System.Threading.Tasks.Task.FromResult(0),"",Ui.T("please send the presentaton file before the meeting","لطفا فایل presentaton رو قبل از جلسه برای سارا بفرست"))){
            demo.SampleMode();demo.StartPosition=FormStartPosition.CenterScreen;demo.ShowDialog(this);
          }
        }finally{dialogOpen=false;SetState(State,detail);}
      }
    }
    private void AddGlossary(string source,string replacement){
      if(dialogOpen||!flow.CanEdit)return;
      dialogOpen=true;
      try{
        using(var editor=new GlossaryEntry(source,replacement,customGlossary)){
          if(editor.ShowDialog(preview)!=DialogResult.OK)return;
          customGlossary=editor.Value;string error=SavePreferences();
          if(preview!=null)preview.VocabularyChanged(KnownVocabulary(),medicalEnglish);
          SetState(error==null?State:DictationState.Error,error??Ui.T("Glossary updated for your next recording.","واژه‌نامه برای ضبط بعدی به‌روز شد."));
        }
      }finally{dialogOpen=false;SetState(State,detail);}
    }
    // Reserve unused combinations first. Never unregister the current bindings on a failed check.
    private bool CanReserve(Shortcut first,Shortcut second){
      if(!Shortcuts.SafeBinding(first)||!Shortcuts.SafeBinding(second)||first.Equals(second))return false;
      foreach(var key in new[]{first,second}){
        if(key.IsMouse||key.Equals(recordShortcut)||key.Equals(insertShortcut))continue;
        if(!Native.RegisterHotKey(Handle,91,Shortcuts.RegisterModifiers(key.Modifiers),(uint)key.Key))return false;
        Native.UnregisterHotKey(Handle,91);
      }
      return true;
    }
    private bool ChangeBindings(Shortcut first,Shortcut second){
      if(!CanReserve(first,second)){
        SetState(DictationState.Error,Ui.T("Shortcut unavailable. Previous shortcuts kept.","میان‌بر در دسترس نیست. میان‌برهای قبلی حفظ شدند."));return false;
      }
      if(first.Equals(recordShortcut)&&second.Equals(insertShortcut)&&HotkeysReady)return true;
      Shortcut oldRecord=recordShortcut,oldInsert=insertShortcut;
      recordShortcut=first;insertShortcut=second;SetupHotkeys();
      if(HotkeysReady)return true;
      recordShortcut=oldRecord;insertShortcut=oldInsert;SetupHotkeys();
      SetState(DictationState.Error,Ui.T("Shortcut conflict. Previous shortcuts restored.","میان‌بر قبلی بازگردانده شد."));
      return false;
    }
  }
}
