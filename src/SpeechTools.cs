using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed class LiveStrip : Form {
    readonly Label caption;
    internal LiveStrip(bool english){
      FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
      StartPosition=FormStartPosition.Manual;BackColor=Ui.Contrast?Ui.Paper:Color.FromArgb(16,44,83);DoubleBuffered=true;
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
      ClientSize=new Size(410,115);
      Controls.Add(new Label{Text=Ui.T("Live draft   ·   May change","پیش‌نویس زنده   •   موقت"),ForeColor=RibbonInk.Cyan,
        Bounds=new Rectangle(Ui.Persian?18:48,10,344,23),Font=Ui.Face(9.5f,true),
        RightToLeft=Ui.Persian?RightToLeft.Yes:RightToLeft.No,TextAlign=ContentAlignment.MiddleLeft});
      caption=new Label{Bounds=new Rectangle(18,37,374,69),Font=Ui.Face(12),ForeColor=RibbonInk.Ink,UseMnemonic=false,
        RightToLeft=english?RightToLeft.No:RightToLeft.Yes,AutoEllipsis=true};
      Controls.Add(caption);Ui.Shape(this,21);
    }
    protected override void OnSizeChanged(EventArgs e){
      base.OnSizeChanged(e);
      if(Width>8&&Height>8)Ui.Shape(this,21*Width/410f);
    }
    protected override void OnPaint(PaintEventArgs e){
      base.OnPaint(e);
      float scale=Width/410f;
      Ui.RoundedFill(e.Graphics,new RectangleF(2.5f,2.5f,Width-5,Height-5),19*scale,BackColor,BackColor,Ui.Contrast?Ui.Line:Color.FromArgb(88,144,211));
      Ui.SectionIcon(e.Graphics,1,new RectangleF((Ui.Persian?370:18)*scale,10*scale,22*scale,22*scale),RibbonInk.Cyan);
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var cp=base.CreateParams;cp.ExStyle|=0x08000080;return cp;}}
    internal void Present(Rectangle anchor,string text){
      if(text.Length>92)text="…"+text.Substring(text.Length-92);
      if(caption.Text!=text)caption.Text=text;
      Location=WindowPlacement.Anchor(Screen.FromRectangle(anchor).WorkingArea,anchor,Size,7);
      if(!Visible)Show();
    }
  }

  internal sealed partial class FloatingForm {
    private bool liveDraft,compareSpeech,notesMode,longPreRoll,sileroAuto;
    private int bufferMs=500;
    private DraftSession draftSession;
    private LiveStrip strip;
    private ToolStripMenuItem speechTools;
    private CancellationTokenSource alternativeCancel;
    private Task<List<SpeechWord>> alternative;
    private void InstallSpeechTools(){
      speechTools=new ToolStripMenuItem();
      menu.Items.Add(speechTools);
      menu.Opening+=(s,e)=>{speechTools.Enabled=flow.CanEdit&&!dialogOpen&&!closing;};
      speechTools.DropDownOpening+=(s,e)=>RefreshSpeechMenu();
      LocalizeSpeechTools();
    }
    private void LocalizeSpeechTools(){
      if(speechTools==null)return;
      speechTools.Text=Ui.T("Speech tools","ابزارهای گفتار");
      if(speechTools.DropDownItems.Count==0)speechTools.DropDownItems.Add("…");
    }
    private void RefreshSpeechMenu(){
      var items=speechTools.DropDownItems;
      while(items.Count>0)items[0].Dispose();
      Action<string,bool,Action> toggle=(label,on,change)=>{
        var item=new ToolStripMenuItem(label){Checked=on};
        item.Click+=(s,e)=>{if(!flow.CanEdit||dialogOpen)return;change();var error=SavePreferences();if(error!=null)SetState(State,error);};
        items.Add(item);
      };
      toggle(Ui.T("Live draft · offline","پیش‌نویس زنده • آفلاین"),liveDraft,()=>liveDraft=!liveDraft);
      toggle(Ui.T("Compare both in Review","مقایسهٔ دو متن پیش از درج"),compareSpeech,()=>compareSpeech=!compareSpeech);
      toggle(Ui.T("Notes only · disable insertion","فقط یادداشت • بدون درج"),notesMode,()=>{notesMode=!notesMode;var editor=preview??collapsed;if(editor!=null){editor.NotesOnly(notesMode);editor.SetDestination(Native.DestinationName(previewTarget,QaMode),Shortcuts.Format(insertShortcut));}});
      items[0].Enabled=items[1].Enabled=speech.IsOffline;
      var packet=new ToolStripMenuItem(Ui.T("Audio buffer","بافر صدا"));
      foreach(int ms in new[]{100,200,500}){
        var choice=new ToolStripMenuItem(ms+" ms"){Checked=ms==bufferMs};
        choice.Click+=(s,e)=>{bufferMs=ms;SavePreferences();};
        packet.DropDownItems.Add(choice);
      }
      items.Add(packet);
      toggle(Ui.T("Auto · Silero speech detection","خودکار • تشخیص گفتار سیلرو"),sileroAuto,()=>sileroAuto=!sileroAuto);
      toggle(Ui.T("Auto · keep 1.5 s before speech","حفظ ۱٫۵ ثانیه قبل از گفتار"),longPreRoll,()=>longPreRoll=!longPreRoll);
      items.Add(new ToolStripSeparator());
      items.Add(Ui.T("Microphone check…","آزمون میکروفون…"),null,(s,e)=>TestInput());
      items.Add(Ui.T("Open audio file…","باز کردن فایل صوتی…"),null,(s,e)=>OpenAudio());
      items.Add(Ui.T("Suggested spellings…","املای پیشنهادی…"),null,(s,e)=>PreferencesForWords(""));
      string modelName=speech.IsOffline?Convert.ToString(OfflineModels.Find(OfflineModels.ForLanguage(speech.Model,englishMode))):speech.ProviderName;
      items.Add(modelName).Enabled=false;
      bool loaded=WarmOffline.WorkerId!=0;
      items.Add(loaded?Ui.T("Model loaded · Unload","مدل فعال • آزادسازی"):Ui.T("Warm model unloaded","مدل غیرفعال است"),null,(s,e)=>WarmOffline.Stop()).Enabled=loaded;
      items.Add(Ui.T("Restore Whisper defaults","بازگشت به تنظیمات ویسپر"),null,(s,e)=>{
        liveDraft=compareSpeech=longPreRoll=sileroAuto=false;bufferMs=500;
        speech.Provider=SpeechProvider.Offline;speech.OfflineModel=OfflineModels.All[0].Id;
        WarmOffline.Stop();transcriber.KeepOfflineWarm=keepOfflineWarm;DropAlternative();
        string error=SavePreferences();
        SetState(State,error??Ui.T("Whisper Large Turbo selected.","ویسپر انتخاب شد."));
      });
    }
    private void ConfigureCapture(){
      var mic=recorder as Recorder;
      if(mic==null)return;
      mic.UseSilero=autoMode&&sileroAuto;
      mic.SetCadence(bufferMs);mic.PreRollBytes=longPreRoll?Recorder.ExperimentalPreRollBytes:Recorder.DefaultPreRollBytes;
    }
    private void BeginDraft(){
      var mic=recorder as Recorder;
      if(!liveDraft||!speech.IsOffline||mic==null||draftSession!=null)return;
      bool useLombalo=DraftSession.UseLombaloPreview(speech.Model,englishMode,compareSpeech,TinySpeech.Folder);
      draftSession=new DraftSession(englishMode,vocabulary,true,useLombalo);
      mic.Listen(draftSession.Offer);
    }
    private void UpdateLiveText(){
      if(draftSession==null||busy||closing)return;
      string draft=draftSession.Failed?Ui.T("Draft unavailable. Recording continues.","ضبط ادامه دارد. پیش‌نویس در دسترس نیست."):draftSession.Latest;
      if(String.IsNullOrWhiteSpace(draft))return;
      if(strip==null)strip=new LiveStrip(draftSession.English);
      strip.Present(miniUi&&mini!=null?mini.Bounds:Bounds,draft);
    }
    private void DropDraft(){
      var mic=recorder as Recorder;
      if(mic!=null)mic.Listen(null);
      if(strip!=null){strip.Dispose();strip=null;}
      if(draftSession!=null){draftSession.Dispose();draftSession=null;}
    }
    private void DropAlternative(){
      if(alternativeCancel!=null){alternativeCancel.Cancel();alternativeCancel.Dispose();alternativeCancel=null;}
      alternative=null;
    }
    private void BeginAlternative(bool english,CancellationToken cancel){
      DropAlternative();
      var captured=draftSession;draftSession=null;DropDraft();
      if(!compareSpeech||!speech.IsOffline){if(captured!=null)captured.Dispose();return;}
      if(captured!=null&&(captured.English!=english||captured.Lombalo)){captured.Dispose();captured=null;}
      alternativeCancel=CancellationTokenSource.CreateLinkedTokenSource(cancel);
      alternative=CompleteAlternative(captured,audio,english,vocabulary,alternativeCancel.Token);
    }
    private static async Task<List<SpeechWord>> CompleteAlternative(DraftSession captured,byte[] wav,bool english,string context,CancellationToken cancel){
      try{
        if(captured!=null){
          using(captured)using(cancel.Register(captured.Dispose)){
            var words=await captured.Finish().ConfigureAwait(false);
            if(words!=null&&words.Count>0)return words;
          }
        }
        cancel.ThrowIfCancellationRequested();
        return await DraftSession.FileResult(wav,english,context,cancel).ConfigureAwait(false);
      }catch(OperationCanceledException){return null;}
    }
    private bool audioMatchesNote;
    private void AttachSpeechReview(PreviewForm editor){
      if(audioMatchesNote&&audio!=null&&!audioEnglish&&audioSession==null&&speech.IsOffline)editor.OfferEnglishPass(audio);
      editor.AttachSpeech(alternative,audio,notesMode,PreferencesForWords,LoadWords());
    }
    private string LoadWords(){
      if(store==null)return "";
      try{return store.ReadSpellings();}catch(Exception e){if(!LocalStore.IsStorageError(e))throw;return "";}
    }
    private void PreferencesForWords(string selected){
      if(store==null||dialogOpen||!flow.CanEdit||settingsLocked)return;
      dialogOpen=true;
      try{
        using(var form=new SpellingDialog(store.ReadSpellings(),selected)){
          if(form.ShowDialog((Form)preview??this)==DialogResult.OK){
            store.SaveSpellings(form.Pairs);
            if(preview!=null)preview.RefreshSpellings(form.Pairs);
          }
        }
      }catch(Exception e){if(!LocalStore.IsStorageError(e))throw;MessageBox.Show(this,e.Message,"Ava");}
      finally{dialogOpen=false;}
    }
  }
}
