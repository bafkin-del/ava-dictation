using System;
using System.Drawing;
using System.Windows.Forms;

namespace Ava {
  internal sealed class SettingsDialog : Form {
    internal SpeechSettings Settings;
    internal string Vocabulary;
    internal bool AutoInsert,HoldToTalk,TidyPersian,AutoMode,MedicalEnglish;
    internal string RecordShortcut,InsertShortcut,EnglishShortcut;
    internal bool MiniUi;
    internal bool HighNoise;
    internal bool EnglishMode;
    internal bool KeepOfflineWarm;
    internal string CustomGlossary;
    internal string MicrophoneKey;
    internal SettingsDialog(SpeechSettings original,string vocabulary,bool auto,bool hold=false,string microphoneKey="",bool tidy=true,bool autoMode=false,bool medicalEnglish=true,string recordShortcut="Ctrl+Space",string insertShortcut="Alt+Insert",string englishShortcut="Alt+E",bool miniUi=false,bool highNoise=false,string customGlossary="",bool englishMode=false,bool keepOfflineWarm=false) {
      var draft=original.Copy();string draftMicrophone=microphoneKey??"";
      Text="Ava - Settings";ClientSize=new Size(480,916);AutoScroll=true;StartPosition=FormStartPosition.CenterScreen;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;TopMost=true;
      BackColor=Ui.Canvas;Font=new Font("Segoe UI",10);
      var heading=new Label {Text="Persian + English dictation",Location=new Point(24,18),Size=new Size(432,32),Font=new Font("Segoe UI",16)};
      var providerLabel=new Label {Text="&Provider",Location=new Point(24,62),Size=new Size(432,22)};
      var providers=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(24,88),Width=432,AccessibleName="Speech provider"};
      providers.Items.AddRange(new object[]{"Offline (this PC)","Google Gemini","OpenAI"});providers.SelectedIndex=(int)draft.Provider;
      var help=new Label {Location=new Point(24,124),Size=new Size(432,54),ForeColor=Ui.Muted};
      var keyLabel=new Label {Location=new Point(24,188),Size=new Size(432,22)};
      var keyBox=new TextBox {UseSystemPasswordChar=true,Location=new Point(24,214),Width=432};
      var modelLabel=new Label {Text="Model",Location=new Point(24,252),Size=new Size(432,22)};
      var models=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(24,278),Width=432,AccessibleName="Transcription model"};
      var wordsLabel=new Label {Text="Custom dictionary (names and English terms)",Location=new Point(24,316),Size=new Size(432,22)};
      var words=new TextBox {Text=vocabulary,MaxLength=500,Location=new Point(24,342),Width=432,AccessibleName="Custom dictionary"};
      var insert=new CheckBox {Text="Insert into selected field first; fall back to Ava notes",Checked=auto,Location=new Point(24,380),Size=new Size(432,30)};
      var holdMode=new CheckBox {Text="Hold the record shortcut to talk (release to finish)",Checked=hold,Location=new Point(24,416),Size=new Size(432,30)};
      var tidyText=new CheckBox {Text="Tidy Persian letters, spacing and punctuation",Checked=tidy,Location=new Point(24,452),Size=new Size(432,30),AccessibleName="Tidy Persian text"};
      var pause=new CheckBox {Text="Auto mode: 3s pause, then listen 10s more",Checked=autoMode,Location=new Point(24,488),Size=new Size(432,30),AccessibleName="Auto mode"};
      var medical=new CheckBox {Text="Medical terms in English",Checked=medicalEnglish,Location=new Point(24,524),Size=new Size(432,30),AccessibleName="Medical terms in English"};
      var recLabel=new Label {Text="Record / stop shortcut",Location=new Point(24,560),Size=new Size(266,22)};
      var recBox=new TextBox {ReadOnly=true,TabStop=true,Location=new Point(296,558),Size=new Size(160,26),AccessibleName="Record shortcut. Focus and press keys, or click a mouse side button."};
      var insLabel=new Label {Text="Insert shortcut",Location=new Point(24,596),Size=new Size(266,22)};
      var insBox=new TextBox {ReadOnly=true,TabStop=true,Location=new Point(296,594),Size=new Size(160,26),AccessibleName="Insert shortcut. Focus and press keys, or click a mouse side button."};
      var engLabel=new Label {Text="Hold-for-English shortcut",Location=new Point(24,632),Size=new Size(266,22)};
      var engBox=new TextBox {ReadOnly=true,TabStop=true,Location=new Point(296,630),Size=new Size(160,26),AccessibleName="Hold-for-English shortcut. Focus and press keys, or hold a mouse side button."};
      recBox.Tag=Shortcuts.Parse(recordShortcut,Shortcuts.RecordDefault);insBox.Tag=Shortcuts.Parse(insertShortcut,Shortcuts.InsertDefault);engBox.Tag=Shortcuts.Parse(englishShortcut,Shortcuts.EnglishDefault);
      recBox.Text=Shortcuts.Format((Shortcut)recBox.Tag);insBox.Text=Shortcuts.Format((Shortcut)insBox.Tag);engBox.Text=Shortcuts.Format((Shortcut)engBox.Tag);
      TextBox capturing=null;
      Action<TextBox> arm=box=>{capturing=box;box.Text="Press shortcut…";};
      recBox.Enter+=(s,e)=>arm(recBox);insBox.Enter+=(s,e)=>arm(insBox);engBox.Enter+=(s,e)=>arm(engBox);
      KeyEventHandler keys=(s,e)=>{
        var box=(TextBox)s;if(box!=capturing)return;
        Keys code=e.KeyCode;
        if(code==Keys.ControlKey||code==Keys.Menu||code==Keys.ShiftKey||code==Keys.LWin||code==Keys.RWin)return;
        int mods=(e.Control?1:0)|(e.Alt?2:0)|(e.Shift?4:0);int vk=(int)code;
        if(!Shortcuts.IsKey(vk)){box.Text="Key not supported";return;}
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
      var noise=new CheckBox {Text="High-noise mode for wards and cafés",Checked=highNoise,Location=new Point(24,664),Size=new Size(432,28),AccessibleName="High-noise mode"};
      var glossaryLabel=new Label {Text="My glossary (one Persian = Latin pair per line)",Location=new Point(24,772),Size=new Size(432,22)};
      var glossaryBox=new TextBox {Multiline=true,ScrollBars=ScrollBars.Vertical,Text=customGlossary,MaxLength=2000,Location=new Point(24,798),Size=new Size(432,64),AccessibleName="Custom glossary, one Persian equals Latin pair per line"};
      var mini=new CheckBox {Text="Mini circle microphone instead of toolbar",Checked=miniUi,Location=new Point(24,696),Size=new Size(432,30),AccessibleName="Mini circle microphone"};
      var languageLabel=new Label {Text="Dictation language",Location=new Point(24,736),Size=new Size(186,24)};
      var language=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(220,732),Size=new Size(236,28),AccessibleName="Dictation language"};
      language.Items.AddRange(new object[]{"Persian (FA)","English (EN)"});language.SelectedIndex=englishMode?1:0;
      if(pause.Checked)holdMode.Checked=false;
      pause.CheckedChanged+=(s,e)=>{if(pause.Checked)holdMode.Checked=false;};holdMode.CheckedChanged+=(s,e)=>{if(holdMode.Checked)pause.Checked=false;};
      var microphone=new Button {Text="Microphone and test…",Location=new Point(24,870),Size=new Size(206,34),AccessibleName="Choose and test microphone"};
      microphone.Click+=(s,e)=>{using(var audio=new MicrophoneDialog(draftMicrophone))if(audio.ShowDialog(this)==DialogResult.OK)draftMicrophone=audio.MicrophoneKey;};
      var cancel=new Button {Text="Cancel",DialogResult=DialogResult.Cancel,Location=new Point(250,870),Size=new Size(94,34)};
      var save=new Button {Text="Save",Location=new Point(358,870),Size=new Size(98,34),BackColor=Ui.Accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
      var warm=new CheckBox {Text="Keep model warm (uses GPU memory)",Checked=keepOfflineWarm,Location=new Point(24,210),Size=new Size(432,30),AccessibleName="Keep offline model warm"};
      Action showHelp=()=>{help.Text=draft.IsOffline?"Local GPU. Small: faster. Large Turbo: higher quality.\n"+(warm.Checked?"Warm on: holds GPU memory; unloads after 2 minutes idle.":"Warm off: releases GPU memory after each clip."):draft.IsGoogle?"Audio is sent to Google. Free-tier quotas apply.\nFree-tier content may be used to improve Google products.":"Audio is sent to OpenAI; API charges may apply.\nAPI usage is billed separately from ChatGPT Pro.";};
      warm.CheckedChanged+=(s,e)=>showHelp();
      Action showProvider=()=>{
        keyLabel.Text=draft.IsOffline?"Offline mode · no API key needed":draft.ProviderName+" API key (memory only)";keyBox.AccessibleName=draft.IsOffline?"No API key needed for offline mode":draft.ProviderName+" API key";keyBox.Enabled=!draft.IsOffline;keyBox.Visible=!draft.IsOffline;warm.Visible=draft.IsOffline;keyBox.Text=draft.Key;
        models.Items.Clear();models.Items.AddRange(draft.IsOffline?(object[])OfflineModels.All:draft.IsGoogle?new object[]{"gemini-3.8-flash","gemini-2.5-flash","gemini-2.5-flash-lite"}:new object[]{"gpt-transcribe","gpt-4o-transcribe","gpt-4o-mini-transcribe"});
        foreach(object item in models.Items)if(OfflineModels.Selected(item)==draft.Model)models.SelectedItem=item;if(models.SelectedIndex<0)models.SelectedIndex=0;
        modelLabel.Text=draft.IsOffline?"Model: speed / quality":"Model";showHelp();
      };
      showProvider();
      providers.SelectedIndexChanged+=(s,e)=>{draft.Key=keyBox.Text.Trim();draft.Model=OfflineModels.Selected(models.SelectedItem);draft.Provider=(SpeechProvider)providers.SelectedIndex;showProvider();};
      save.Click+=(s,e)=>{
        Shortcut recordValue=(Shortcut)recBox.Tag;Shortcut insertValue=(Shortcut)insBox.Tag;Shortcut englishValue=(Shortcut)engBox.Tag;
        if(recordValue.Equals(insertValue)||recordValue.Equals(englishValue)||insertValue.Equals(englishValue)){MessageBox.Show(this,"Use a different shortcut for each action.","Ava");return;}
        draft.Key=keyBox.Text.Trim();draft.Model=OfflineModels.Selected(models.SelectedItem);Settings=draft;Vocabulary=words.Text.Trim();AutoInsert=insert.Checked;HoldToTalk=holdMode.Checked;TidyPersian=tidyText.Checked;AutoMode=pause.Checked;MedicalEnglish=medical.Checked;RecordShortcut=Shortcuts.Format(recordValue);InsertShortcut=Shortcuts.Format(insertValue);EnglishShortcut=Shortcuts.Format(englishValue);MiniUi=mini.Checked;HighNoise=noise.Checked;EnglishMode=language.SelectedIndex==1;KeepOfflineWarm=warm.Checked;CustomGlossary=glossaryBox.Text.Trim().Length>2000?glossaryBox.Text.Trim().Substring(0,2000):glossaryBox.Text.Trim();MicrophoneKey=draftMicrophone;DialogResult=DialogResult.OK;};
      Controls.AddRange(new Control[]{heading,providerLabel,providers,help,keyLabel,keyBox,warm,modelLabel,models,wordsLabel,words,insert,holdMode,tidyText,pause,medical,recLabel,recBox,insLabel,insBox,engLabel,engBox,noise,mini,languageLabel,language,glossaryLabel,glossaryBox,microphone,cancel,save});
      AcceptButton=save;CancelButton=cancel;Shown+=(s,e)=>{var area=Screen.FromControl(this).WorkingArea;if(Height>area.Height-24){Height=area.Height-24;Top=area.Top+12;}if(draft.IsOffline)models.Focus();else{keyBox.Focus();keyBox.SelectAll();}};
    }
  }
}
