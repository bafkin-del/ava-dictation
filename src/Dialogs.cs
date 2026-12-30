using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;

namespace Ava {
  internal sealed partial class SettingsDialog : Form {
    internal SpeechSettings Settings;
    internal string Vocabulary;
    internal bool AutoInsert,HoldToTalk,TidyPersian,AutoMode,MedicalEnglish;
    internal string RecordShortcut,InsertShortcut,EnglishShortcut;
    internal bool MiniUi;
    internal bool HighNoise;
    internal bool EnglishMode;
    internal bool KeepOfflineWarm,ShowLive,CompareResults,OnlyNotes;
    internal string CustomGlossary;
    internal string MicrophoneKey;
    internal bool DisableRecovery,ReviewUncertain;
    internal int PauseSeconds,FollowUpSeconds;
    private readonly TabControl pages=new SectionPages();
    private TabPage Page(string title){
      var page=new SectionPage(title);
      pages.TabPages.Add(page);return page;
    }
    private static T Place<T>(Control parent,T control,int y,int x=20,int width=440,int height=26) where T:Control {
      control.SetBounds(x,y,width,height);
      control.TabIndex=parent.Controls.Count;
      parent.Controls.Add(control);
      return control;
    }
    private static Label Caption(Control page,string title,int y,int width=440){
      return Place(page,new Label{Text=title,ForeColor=Ui.Ink,Font=Ui.Face(9.5f,true)},y,20,width,21);
    }
    private static CheckBox Option(Control page,string text,bool value,int y,string name=null){
      return Place(page,new DialogSwitch{Text=text,Checked=value,AccessibleName=name??text},y,20,440,29);
    }
    private static ComboBox Choices(Control page,string title,int y){
      return Place(page,new DialogChoice{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=title},y);
    }
    private static TextBox Binding(Control page,string label,int y){
      Caption(page,label,y+3,247);
      return Place(page,new TextBox{ReadOnly=true,AccessibleName=label+". Focus and press keys, or click a mouse side button."},y,280,180);
    }
    internal IEnumerable<T> Fields<T>() where T:Control{
      return pages.TabPages.Cast<TabPage>().SelectMany(page=>page.Controls.OfType<T>());
    }
    internal SettingsDialog(SpeechSettings original,string vocabulary,bool auto,bool hold=false,string microphoneKey="",bool tidy=true,bool autoMode=false,bool medicalEnglish=true,string recordShortcut="Ctrl+Space",string insertShortcut="Alt+Insert",string englishShortcut="Alt+E",bool miniUi=false,bool highNoise=false,string customGlossary="",bool englishMode=false,bool keepOfflineWarm=false,bool disableRecovery=false,bool reviewUncertain=false,int pauseSeconds=3,int followUpSeconds=10,bool reduced=false,bool showLive=false,bool compareResults=false,bool onlyNotes=false) {
      var draft=original.Copy();string draftMicrophone=microphoneKey??"";
      SuspendLayout();
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
      Text=Ui.T("Ava · Settings","آوا · تنظیمات");ClientSize=new Size(734,606);StartPosition=FormStartPosition.CenterScreen;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;TopMost=true;
      BackColor=Ui.Canvas;ForeColor=Ui.Ink;Font=Ui.Face(10);
      pages.AccessibleName=Ui.T("Settings sections","بخش‌های تنظیمات");
      Place(this,pages,69,219,492,460);
      pages.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom;
      var recording=Page(Ui.T("Recording","ضبط صدا"));
      var speech=Page(Ui.T("Speech","موتور گفتار"));
      var wordsPage=Page(Ui.T("Vocabulary","واژه‌نامه"));
      var shortcuts=Page(Ui.T("Shortcuts","میان‌برها"));
      var privacy=Page(Ui.T("Notes","یادداشت‌ها"));
      var display=Page(Ui.T("Appearance","ظاهر"));
      var diagnostics=Page(Ui.T("Diagnostics","عیب‌یابی"));
      BuildNavigation();
      Caption(speech,Ui.T("&Provider","ارائه‌دهنده"),16);
      var providers=Choices(speech,Ui.T("Speech provider","موتور گفتار"),40);
      providers.Items.AddRange(new object[]{Ui.T("Offline (this PC)","آفلاین (این رایانه)"),"Google Gemini","OpenAI"});providers.SelectedIndex=(int)draft.Provider;
      var help=Place(speech,new Label{ForeColor=Ui.Muted},75,20,440,50);
      var modelLabel=Caption(speech,Ui.T("Model","مدل"),126);
      var models=Choices(speech,"Transcription model",150);
      var keyLabel=Caption(speech,"",191);
      var keyBox=Place(speech,new TextBox {UseSystemPasswordChar=true},216);
      var warm=Option(speech,Ui.T("Keep model warm for two minutes after use","نگهداری مدل در حافظه تا دو دقیقه پس از استفاده"),keepOfflineWarm,218,"Keep offline model warm");
      Caption(speech,Ui.T("Dictation language","زبان گفتار"),261,200);
      var language=Place(speech,new DialogChoice{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=Ui.T("Dictation language","زبان گفتار")},257,222,238);
      language.Items.AddRange(new object[]{Ui.T("Persian (FA)","فارسی (FA)"),Ui.T("English (EN)","انگلیسی (EN)")});language.SelectedIndex=englishMode?1:0;
      var readiness=Place(speech,new Label{ForeColor=Ui.Muted,AccessibleName="Local setup status"},299,20,440,55);
      var microphone=Place(recording,new DialogButton{Text=Ui.T("Microphone and test…","انتخاب و آزمون صدا…"),AccessibleName="Choose and test microphone"},15,20,210,35);
      var micStatus=Place(recording,new Label{ForeColor=Ui.Muted},23,244,216,30);
      Action refreshMic=()=>{
        var devices=Microphones.All();
        int matches=devices.Count(device=>device.Key==draftMicrophone);
        micStatus.AutoEllipsis=true;micStatus.Text=devices.Length<2?Ui.T("No input device found","ورودی صدا یافت نشد"):matches!=1?Ui.T("Choose an available input","ورودی را انتخاب کنید"):devices.First(x=>x.Key==draftMicrophone).Name;
        micStatus.ForeColor=devices.Length<2||matches!=1?Ui.Error:Ui.Muted;
      };
      microphone.Click+=(s,e)=>{using(var audio=new MicrophoneDialog(draftMicrophone))if(audio.ShowDialog(this)==DialogResult.OK)draftMicrophone=audio.MicrophoneKey;refreshMic();};
      pages.SelectedIndexChanged+=(s,e)=>{if(pages.SelectedTab==recording)refreshMic();};
      var noise=Option(recording,Ui.T("High-noise mode for wards and cafés","حذف نویز برای محیط‌های شلوغ"),highNoise,62,"High-noise mode");
      var modeTitle=Caption(recording,Ui.T("Recording mode","حالت ضبط"),112);
      var toggleMode=Mode(recording,Ui.T("Toggle with the same shortcut to start and stop","با فشردن میان‌بر، ضبط را شروع یا متوقف کنید"),!hold&&!autoMode,143);
      var holdMode=Mode(recording,Ui.T("Hold the shortcut to talk and release to finish","میان‌بر را نگه دارید و برای پایان رها کنید"),hold&&!autoMode,180);
      var pause=Mode(recording,Ui.T("Auto · pause between phrases","خودکار • مکث بین عبارت‌ها"),autoMode,217,"Auto mode");
      var pauseLabel=Caption(recording,Ui.T("Pause before finishing a phrase (seconds)","مکث برای پایان عبارت (ثانیه)"),222,344);
      var pauseTime=Place(recording,new NumericUpDown{Minimum=1,Maximum=8,Value=pauseSeconds,AccessibleName="Pause seconds"},218,372,88);
      var waitLabel=Caption(recording,Ui.T("Wait for more speech (seconds)","زمان انتظار برای ادامهٔ گفتار (ثانیه)"),257,344);
      var waitTime=Place(recording,new NumericUpDown{Minimum=5,Maximum=60,Value=followUpSeconds,AccessibleName="Follow-up seconds"},253,372,88);
      var explanation=Place(recording,new Label{Text=Ui.T("Auto keeps the microphone on between phrases. Stop ends the session.","در حالت خودکار میکروفون بین عبارت‌ها روشن می‌ماند. برای پایان، توقف را بزنید."),ForeColor=Ui.Muted},289,20,440,44);
      var liveChoice=Option(recording,Ui.T("Live draft while recording offline","پیش‌نویس زنده هنگام ضبط آفلاین"),showLive,343);
      var compareChoice=Option(recording,Ui.T("Compare TinyASR and Whisper before insertion","مقایسهٔ متن‌ها پیش از درج"),compareResults,377);
      var notesChoice=Option(recording,Ui.T("Notes only · disable insertion and Copy","فقط یادداشت • بدون درج و کپی"),onlyNotes,411);
      Action arrangeRecording=()=>{
        recording.SuspendLayout();
        bool timed=pause.Checked;
        int offset=recording.AutoScrollPosition.Y;
        Func<int,int> top=y=>offset+(int)Math.Round(y*liveChoice.Width/440.0);
        pauseLabel.Visible=waitLabel.Visible=pauseTime.Visible=waitTime.Visible=explanation.Visible=timed;
        modeTitle.Top=top(timed?96:112);toggleMode.Top=top(timed?117:143);
        holdMode.Top=top(timed?149:180);pause.Top=top(timed?181:217);
        liveChoice.Top=top(timed?343:270);compareChoice.Top=top(timed?377:307);notesChoice.Top=top(timed?411:344);
        recording.ResumeLayout(true);recording.Invalidate();
      };
      pause.CheckedChanged+=(s,e)=>arrangeRecording();arrangeRecording();
      refreshMic();

      var wordsLabel=Caption(wordsPage,"Custom dictionary",12);
      var words=Place(wordsPage,new TextBox{Text=vocabulary,MaxLength=500,AccessibleName="Custom dictionary"},39);
      var glossaryLabel=Caption(wordsPage,"My glossary",77);
      var glossaryBox=Place(wordsPage,new TextBox{Multiline=true,AcceptsReturn=true,ScrollBars=ScrollBars.Vertical,MaxLength=4000,Text=customGlossary,AccessibleName="Custom glossary, one Persian equals Latin pair per line"},101,20,440,80);
      var find=Place(wordsPage,new TextBox{AccessibleName=Ui.T("Search glossary","جستجو در واژه‌نامه")},368,20,196);
      var next=Place(wordsPage,new DialogButton{Text=Ui.T("Find next","جستجو")},365,224,112,34);
      var add=Place(wordsPage,new DialogButton{Text=Ui.T("Add pair…","افزودن…")},365,344,116,34);
      next.Click+=(s,e)=>{
        if(find.TextLength==0){find.Focus();return;}
        string text=glossaryBox.Text;int index=text.IndexOf(find.Text,Math.Min(text.Length,glossaryBox.SelectionStart+glossaryBox.SelectionLength),StringComparison.OrdinalIgnoreCase);
        if(index<0)index=text.IndexOf(find.Text,StringComparison.OrdinalIgnoreCase);
        if(index<0){find.ForeColor=Ui.Error;return;}
        find.ForeColor=Ui.Ink;glossaryBox.Focus();glossaryBox.Select(index,find.TextLength);glossaryBox.ScrollToCaret();
      };
      add.Click+=(s,e)=>{using(var dialog=new GlossaryEntry("","",glossaryBox.Text))if(dialog.ShowDialog(this)==DialogResult.OK)glossaryBox.Text=dialog.Value;};
      var validation=Place(wordsPage,new Label{Font=Ui.Face(9),ForeColor=Ui.Muted},187,20,440,26);
      var tidyText=Option(wordsPage,Ui.T("Tidy Persian letters, spacing and punctuation","اصلاح حروف، فاصله‌ها و نشانه‌گذاری فارسی"),tidy,215,"Tidy Persian text");
      var medical=Option(wordsPage,Ui.T("Medical terms in English","اصطلاحات پزشکی به انگلیسی"),medicalEnglish,245);
      var sample=Place(wordsPage,new TextBox{AccessibleName="Sample text",MaxLength=250,Text="سلام Ava"},284,20,301);
      var tryRules=Place(wordsPage,new DialogButton{Text=Ui.T("Try locally","آزمایش محلی"),AccessibleName="Preview cleanup locally"},281,330,130,32);
      var sampleResult=Place(wordsPage,new TextBox{ReadOnly=true,BorderStyle=BorderStyle.None,BackColor=Ui.Canvas,AccessibleName="Cleanup result"},324);
      string glossaryError=null;
      Action validate=()=>{
        int pairs=Ava.CustomGlossary.Parse(glossaryBox.Text,out glossaryError).Count;
        wordsLabel.Text=Ui.T("Dictionary hints for recognition   ·   ","واژه‌های راهنما   •   ")+words.TextLength+Ui.T(" / 500"," از ۵۰۰");
        glossaryLabel.Text=Ui.T("Glossary   ·   ","واژه‌نامه   •   ")+pairs+Ui.T(" / 30 pairs   ·   "," از ۳۰ جفت   •   ")+glossaryBox.TextLength+Ui.T(" / 4000 characters"," از ۴۰۰۰ نویسه");
        validation.Text=Ui.Persian&&glossaryError!=null?"واژه‌نامه را از نظر تکرار، اندازه و قالب بررسی کنید.":glossaryError??Ui.T("One phrase = replacement per line. Up to 60 characters per side.","در هر سطر عبارت = جایگزین بنویسید. هر طرف تا ۶۰ نویسه.");
        validation.ForeColor=glossaryError==null?Ui.Muted:Ui.Error;
        tryRules.Enabled=glossaryError==null;
        sampleResult.Clear();
      };
      words.TextChanged+=(s,e)=>validate();glossaryBox.TextChanged+=(s,e)=>validate();validate();
      sample.TextChanged+=(s,e)=>sampleResult.Clear();
      tidyText.CheckedChanged+=(s,e)=>sampleResult.Clear();medical.CheckedChanged+=(s,e)=>sampleResult.Clear();
      string regularTidyCaption=tidyText.Text;
      Func<string> sampleModel=()=>OfflineModels.ForLanguage(OfflineModels.Selected(models.SelectedItem),language.SelectedIndex==1);
      EventHandler ruleModelChanged=(s,e)=>{
        sampleResult.Clear();
        string selected=sampleModel();
        tidyText.Text=selected=="offline-combined"?Ui.T("Tidy Persian and spell English terms","پاک‌سازی فارسی و املای انگلیسی واژه‌ها"):
          OfflineModels.Conversation(selected)?Ui.T("Tidy Persian text and mark adverbs","پاک‌سازی متن فارسی و افزودن تنوین قیدها"):regularTidyCaption;
      };
      models.SelectedIndexChanged+=ruleModelChanged;language.SelectedIndexChanged+=ruleModelChanged;
      ruleModelChanged(null,EventArgs.Empty);
      tryRules.Click+=(s,e)=>{sampleResult.Text=TranscriptText.ApplyForModel(sample.Text,tidyText.Checked,medical.Checked,glossaryBox.Text,sampleModel());};

      var insert=Option(privacy,Ui.T("Automatically insert into the original text field","درج خودکار در کادر متن اولیه"),auto,15);
      var review=Option(privacy,Ui.T("Review uncertain words before automatic insertion","بازبینی واژه‌های نامطمئن پیش از درج خودکار"),reviewUncertain,51);
      insert.CheckedChanged+=(s,e)=>review.Enabled=insert.Checked;review.Enabled=insert.Checked;
      Place(privacy,new Label{Text=Ui.T("Ava holds the result for review when the engine flags a word. Some engines supply no confidence information.","اگر موتور واژه‌ای را نامطمئن علامت بزند، آوا متن را برای بازبینی نگه می‌دارد. برخی موتورها این اطلاعات را نمی‌دهند."),ForeColor=Ui.Muted},89,20,440,64);
      var recover=Option(privacy,Ui.T("Recover the latest note after restarting Ava","بازیابی آخرین یادداشت با باز کردن آوا"),!disableRecovery,162);
      Place(privacy,new Label{Text=Ui.T("The latest note is encrypted for this Windows account. Turning recovery off removes the saved note after confirmation. Audio stays in memory unless you export it.","آخرین یادداشت برای این حساب ویندوز رمزگذاری می‌شود. با خاموش کردن بازیابی و تأیید شما، نسخهٔ ذخیره‌شده پاک می‌شود. صدا فقط با انتخاب شما به صورت فایل ذخیره می‌شود."),ForeColor=Ui.Muted},199,20,440,88);
      Place(privacy,new Label{Text=Ui.T("Copy and Insert replace your clipboard. Clear current note leaves the clipboard and exported files untouched.","کپی و درج محتوای کلیپ‌بورد را تغییر می‌دهند. پاک کردن یادداشت بر کلیپ‌بورد و فایل‌های خروجی تأثیری ندارد."),ForeColor=Ui.Muted},295,20,440,62);

      var erase=Option(privacy,Ui.T("Clear this note and recording after Save…","پاک کردن یادداشت و ضبط پس از ذخیره…"),false,374);
      var recBox=Binding(shortcuts,Ui.T("Record / stop shortcut","شروع و توقف ضبط"),22);
      var insBox=Binding(shortcuts,Ui.T("Insert shortcut","درج متن"),68);
      var engBox=Binding(shortcuts,Ui.T("Hold for English","نگه داشتن برای انگلیسی"),114);
      Place(shortcuts,new Label{Text=Ui.T("Select a box and press Ctrl or Alt with a key, a function key, or a side mouse button. Use a different binding for each action.","کادر را انتخاب کنید و کلیدی را با Ctrl یا Alt، یک کلید تابع یا دکمهٔ کناری ماوس را بزنید. برای هر کار میان‌بر متفاوتی انتخاب کنید."),ForeColor=Ui.Muted},164,20,440,68);
      var defaults=Place(shortcuts,new DialogButton{Text=Ui.T("Restore shortcut defaults","بازنشانی میان‌برها")},239,20,225,34);
      defaults.Click+=(s,e)=>{
        recBox.Tag=Shortcuts.RecordDefault;insBox.Tag=Shortcuts.InsertDefault;engBox.Tag=Shortcuts.EnglishDefault;
        foreach(var box in new[]{recBox,insBox,engBox})box.Text=Shortcuts.Format((Shortcut)box.Tag);
      };
      var conflicts=Place(shortcuts,new Label{ForeColor=Ui.Error},300,20,440,70);
      Caption(display,Ui.T("Interface language","زبان برنامه"),20);
      var locale=Choices(display,Ui.T("Interface language","زبان برنامه"),50);
      locale.Items.AddRange(new object[]{"English","فارسی"});locale.SelectedIndex=Ui.Persian?1:0;
      Caption(display,Ui.T("Theme","پوسته"),106);
      var theme=Choices(display,Ui.T("Theme","پوسته"),136);string[] themes={"light","dark","system"};
      theme.Items.AddRange(new object[]{Ui.T("Light","روشن"),Ui.T("Dark","تیره"),Ui.T("Follow Windows","همگام با ویندوز")});theme.SelectedIndex=Math.Max(0,Array.IndexOf(themes,Ui.Theme));
      var motion=Option(display,Ui.T("Reduce motion","کاهش حرکت"),reduced,197);
      var mini=Option(display,Ui.T("Use the compact microphone instead of the toolbar","استفاده از میکروفون کوچک به جای نوار ابزار"),miniUi,240,"Mini circle microphone");
      Place(display,new Label{Text=Ui.T("Changing the interface language leaves your dictation language unchanged. Windows high contrast takes priority.","زبان برنامه و زبان گفتار مستقل‌اند. تنظیمات کنتراست بالای ویندوز اولویت دارد."),ForeColor=Ui.Muted},300,20,440,84);
      BuildDiagnostics(diagnostics,()=>draft.IsOffline?OfflineModels.Selected(models.SelectedItem):draft.OfflineModel,warm);
      Place(speech,new Label{Text=Ui.T("Hold ","برای گفتار انگلیسی ")+Ui.Ltr(englishShortcut)+Ui.T(" during a recording for English."," را هنگام ضبط نگه دارید."),ForeColor=Ui.Muted},353,20,440,28);
      var checkFiles=Place(speech,new DialogButton{Text=Ui.T("Check local files","بررسی فایل‌ها")},384,20,185,34);
      var memory=Place(speech,new Label{ForeColor=Ui.Muted},391,215,246,35);
      recBox.Tag=Shortcuts.Parse(recordShortcut,Shortcuts.RecordDefault);insBox.Tag=Shortcuts.Parse(insertShortcut,Shortcuts.InsertDefault);engBox.Tag=Shortcuts.Parse(englishShortcut,Shortcuts.EnglishDefault);
      recBox.Text=Shortcuts.Format((Shortcut)recBox.Tag);insBox.Text=Shortcuts.Format((Shortcut)insBox.Tag);engBox.Text=Shortcuts.Format((Shortcut)engBox.Tag);
      TextBox capturing=null;
      Action<TextBox> arm=box=>{capturing=box;box.Text=Ui.T("Press shortcut…","میان‌بر را بزنید…");};
      recBox.Enter+=(s,e)=>arm(recBox);insBox.Enter+=(s,e)=>arm(insBox);engBox.Enter+=(s,e)=>arm(engBox);
      KeyEventHandler keys=(s,e)=>{
        var box=(TextBox)s;if(box!=capturing)return;
        Keys code=e.KeyCode;
        if(code==Keys.ControlKey||code==Keys.Menu||code==Keys.ShiftKey||code==Keys.LWin||code==Keys.RWin)return;
        int mods=(e.Control?1:0)|(e.Alt?2:0)|(e.Shift?4:0);int vk=(int)code;
        if(code==Keys.Escape||code==Keys.Tab||code==Keys.Enter)return;
        if(!Shortcuts.SafeBinding(new Shortcut{Modifiers=mods,Key=vk})){e.SuppressKeyPress=true;box.Text=Ui.T("Use Ctrl, Alt or F1–F12","از Ctrl یا Alt یا F1–F12 استفاده کنید");return;}
        e.SuppressKeyPress=true;e.Handled=true;box.Tag=new Shortcut{Modifiers=mods,Key=vk};box.Text=Shortcuts.Format((Shortcut)box.Tag);capturing=null;
      };
      MouseEventHandler mice=(s,e)=>{
        var box=(TextBox)s;if(box!=capturing)return;
        if(e.Button==MouseButtons.XButton1)box.Tag=new Shortcut{Mouse=1};
        else if(e.Button==MouseButtons.XButton2)box.Tag=new Shortcut{Mouse=2};
        else return;
        box.Text=Shortcuts.Format((Shortcut)box.Tag);capturing=null;
      };
      EventHandler leave=(s,e)=>{var box=(TextBox)s;if(box==capturing){box.Text=Shortcuts.Format((Shortcut)box.Tag);capturing=null;}};
      recBox.KeyDown+=keys;insBox.KeyDown+=keys;engBox.KeyDown+=keys;
      recBox.MouseDown+=mice;insBox.MouseDown+=mice;engBox.MouseDown+=mice;
      recBox.Leave+=leave;insBox.Leave+=leave;engBox.Leave+=leave;
      var cancel=Place(this,new DialogButton{Text=Ui.T("Cancel","لغو"),DialogResult=DialogResult.Cancel},547,481,104,38);
      var save=Place(this,new DialogButton{Text=Ui.T("Save","ذخیره"),BackColor=Ui.Accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat},547,597,114,38);
      save.Anchor=cancel.Anchor=AnchorStyles.Right|AnchorStyles.Bottom;
      Action showHelp=()=>{
        help.Text=draft.IsOffline?"Audio stays on this PC. Choose Small for speed or Large Turbo for higher accuracy.":"Audio and hints go to "+draft.ProviderName+". Provider data policies, limits and charges may apply.";
        readiness.ForeColor=Ui.Muted;memory.Visible=checkFiles.Visible=draft.IsOffline;
        if(Ui.Persian)help.Text=draft.IsOffline?"صدا در رایانه می‌ماند. مدل کوچک سریع‌تر و مدل بزرگ دقیق‌تر است.":"صدا و واژه‌های راهنما به "+draft.ProviderName+" فرستاده می‌شود. ممکن است هزینه داشته باشد.";
        if(!draft.IsOffline){readiness.Text=Ui.T("Provider and key apply to this session only. Ava starts offline next time.","ارائه‌دهنده و کلید فقط برای همین نشست است. اجرای بعدی آوا آفلاین خواهد بود.");return;}
        string enName=OfflineModels.ForLanguage("offline-persian",true)=="offline-small"?"Small":"Large Turbo";
        string enHint=Ui.T(" English uses "," مدل انگلیسی ")+enName+".";
        if(OfflineModels.CpuPersian(OfflineModels.Selected(models.SelectedItem)))
          help.Text=Ui.T("Persian uses CPU review without hints.","فارسی با پردازنده و بدون واژه‌های راهنما بازبینی می‌شود.")+enHint;
        else if(OfflineModels.Selected(models.SelectedItem)=="offline-combined")
          help.Text=Ui.T("Mixed speech uses two offline readings.","گفتار ترکیبی با دو مدل آفلاین بررسی می‌شود.")+enHint;
        else if(OfflineModels.Mixed(OfflineModels.Selected(models.SelectedItem)))
          help.Text=Ui.T("Check English spellings in Review.","املای انگلیسی را بازبینی کنید.")+enHint;
        string problem=models.SelectedItem==null?null:OfflineTranscriber.SetupError(OfflineModels.Selected(models.SelectedItem),warm.Checked);
        readiness.Text=problem??"Local files found. The selected offline model is remembered.";
        if(problem!=null){
          readiness.ForeColor=Ui.Error;
          if(Ui.Persian)readiness.Text=problem.Contains("worker")?"حالت آماده را خاموش کنید یا فایل پردازشگر را بازیابی کنید.":"یک مدل موجود را انتخاب یا پوشه‌های models و runtime را بازیابی کنید.";
        }else if(models.SelectedItem!=null){
          string selected=OfflineModels.Selected(models.SelectedItem);
          long bytes=new System.IO.FileInfo(OfflineTranscriber.ModelPath(selected)).Length;
          if(selected=="offline-combined")bytes+=new System.IO.FileInfo(OfflineTranscriber.ModelPath("offline-lombalo")).Length;
          readiness.ForeColor=Ui.Success;readiness.Text=Ui.T("Installed locally   ·   ","نصب شده   •   ")+Ui.Ltr((bytes/1048576)+" MiB");
        }
        memory.Text=Memory();
      };
      checkFiles.Click+=(s,e)=>showHelp();
      warm.CheckedChanged+=(s,e)=>showHelp();models.SelectedIndexChanged+=(s,e)=>showHelp();
      Action showProvider=()=>{
        keyLabel.Text=draft.IsOffline?Ui.T("Offline mode · no API key needed","آفلاین • نیازی به کلید نیست"):draft.ProviderName+Ui.T(" API key (memory only)"," • کلید سرویس (فقط در حافظه)");keyBox.AccessibleName=draft.IsOffline?"No API key needed for offline mode":draft.ProviderName+" API key";keyBox.Enabled=!draft.IsOffline;keyBox.Visible=!draft.IsOffline;warm.Visible=draft.IsOffline;keyBox.Text=draft.Key;
        models.Items.Clear();models.Items.AddRange(draft.IsOffline?(object[])OfflineModels.All:draft.IsGoogle?new object[]{"gemini-3.8-flash","gemini-2.5-flash","gemini-2.5-flash-lite"}:new object[]{"gpt-transcribe","gpt-4o-transcribe","gpt-4o-mini-transcribe"});
        foreach(object item in models.Items)if(OfflineModels.Selected(item)==draft.Model)models.SelectedItem=item;if(models.SelectedIndex<0)models.SelectedIndex=0;
        modelLabel.Text=draft.IsOffline?Ui.T("Model: speed / quality","مدل   •   سرعت و کیفیت"):Ui.T("Model","مدل");showHelp();
      };
      showProvider();
      providers.SelectedIndexChanged+=(s,e)=>{draft.Key=keyBox.Text.Trim();draft.Model=OfflineModels.Selected(models.SelectedItem);draft.Provider=(SpeechProvider)providers.SelectedIndex;showProvider();};
      save.Click+=(s,e)=>{
        Shortcut recordValue=(Shortcut)recBox.Tag;Shortcut insertValue=(Shortcut)insBox.Tag;Shortcut englishValue=(Shortcut)engBox.Tag;
        if(glossaryError!=null){pages.SelectedTab=wordsPage;glossaryBox.Focus();return;}
        if(!Shortcuts.Distinct(recordValue,insertValue,englishValue)||(CanReserve!=null&&!CanReserve(recordValue,insertValue))){
          pages.SelectedTab=shortcuts;conflicts.Text=Ui.T("Shortcut unavailable. Choose a different shortcut for each action.","میان‌بر در دسترس نیست. برای هر کار میان‌بر جداگانه انتخاب کنید.");return;
        }
        ShowLive=liveChoice.Checked;CompareResults=compareChoice.Checked;OnlyNotes=notesChoice.Checked;
        ClearRequested=erase.Checked;PersianUi=locale.SelectedIndex==1;Theme=themes[theme.SelectedIndex];ReduceMotion=motion.Checked;
        draft.Key=keyBox.Text.Trim();draft.Model=OfflineModels.Selected(models.SelectedItem);Settings=draft;Vocabulary=words.Text.Trim();AutoInsert=insert.Checked;HoldToTalk=holdMode.Checked;TidyPersian=tidyText.Checked;AutoMode=pause.Checked;MedicalEnglish=medical.Checked;RecordShortcut=Shortcuts.Format(recordValue);InsertShortcut=Shortcuts.Format(insertValue);EnglishShortcut=Shortcuts.Format(englishValue);MiniUi=mini.Checked;HighNoise=noise.Checked;EnglishMode=language.SelectedIndex==1;KeepOfflineWarm=warm.Checked;CustomGlossary=glossaryBox.Text.Trim();
        DisableRecovery=!recover.Checked;ReviewUncertain=review.Checked;PauseSeconds=(int)pauseTime.Value;FollowUpSeconds=(int)waitTime.Value;
        MicrophoneKey=draftMicrophone;DialogResult=DialogResult.OK;};
      if(Ui.Persian){
        foreach(TabPage page in pages.TabPages)
          foreach(Control control in page.Controls)control.Left=480-control.Right;
        foreach(var binding in new[]{recBox,insBox,engBox,keyBox})binding.RightToLeft=RightToLeft.No;
      }
      Ui.Skin(this);
      Ui.FrameDialog(this,heading);
      sampleResult.BackColor=Ui.Paper;sampleResult.ForeColor=Ui.Link;
      DivideAbove(recording,liveChoice);DivideAbove(privacy,recover);DivideAbove(privacy,erase);
      DivideAbove(display,motion);DivideAbove(display,mini);
      ResumeLayout(true);
      AcceptButton=save;CancelButton=cancel;Shown+=(s,e)=>{FitScreen();pages.SelectedIndex=InitialSection;if(InitialSection==0)microphone.Focus();else if(InitialSection==1)providers.Focus();else navigation.Focus();};
    }
  }
}
