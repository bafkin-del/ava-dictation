using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Ava {
  internal abstract class TaskDialog : Form {
    protected TaskDialog(string title,int height,int icon){
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
      Text="Ava";ClientSize=new Size(504,height);StartPosition=FormStartPosition.CenterScreen;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;TopMost=true;
      BackColor=Ui.Paper;ForeColor=Ui.Ink;Font=Ui.Face(10);
      if(Ui.Persian){RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;}
      Ui.DialogHeader(this,Add(new Label{Text=title,Font=Ui.Face(16,true)},24,18,456,38),icon);
    }
    protected T Add<T>(T c,int x,int y,int w,int h=28) where T:Control{
      c.SetBounds(x,y,w,h);c.TabIndex=Controls.Count;Controls.Add(c);return c;
    }
    protected ComboBox Choice(string label,int y,object[] options){
      Add(new Label{Text=label},24,y+5,156);
      var box=Add(new DialogChoice{DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=label},184,y,296);
      box.Items.AddRange(options);box.SelectedIndex=0;return box;
    }
    protected override void OnShown(EventArgs e){
      base.OnShown(e);var screen=Screen.FromControl(this).WorkingArea;
      if(Height>screen.Height||Width>screen.Width){
        AutoScroll=true;Size=new Size(Math.Min(Width,screen.Width),Math.Min(Height,screen.Height));
        Location=WindowPlacement.Clamp(screen,Size,Location);
      }
    }
  }

  internal sealed class WelcomeForm : TaskDialog {
    internal Func<Shortcut,bool> CanReserve;
    internal bool Skipped,Sample,English;
    internal Shortcut Shortcut;
    internal string Model,Input;
    internal WelcomeForm(string model,bool english,Shortcut record,string input)
      :base(Ui.T("Welcome to Ava","به آوا خوش آمدید"),450,1){
      Add(new Label{Text=Ui.T("Choose how you want to dictate. A sample lets you try editing without recording anything.","زبان و مدل را انتخاب کنید. برای ویرایش متن نمونه به ضبط صدا نیاز ندارید."),ForeColor=Ui.Muted},24,65,456,46);
      var models=Choice(Ui.T("Offline model","مدل آفلاین"),118,OfflineModels.All);
      models.SelectedItem=OfflineModels.Installed(model);
      var language=Choice(Ui.T("Dictate in","زبان گفتار"),160,new object[]{"فارسی","English"});language.SelectedIndex=english?1:0;
      var keys=new[]{record,Shortcuts.RecordDefault,new Shortcut{Key=0x77},new Shortcut{Modifiers=1|4,Key=0x20}}.Distinct().Select(Shortcuts.Format).ToArray();
      var key=Choice(Ui.T("Start and stop","شروع و پایان"),202,keys);
      Input=input;var test=Add(new DialogButton{Text=Ui.T("Test microphone…","آزمون میکروفون…")},24,249,180,36);
      var device=Add(new Label{AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft},214,249,266,36);
      var status=Add(new Label{ForeColor=Ui.Muted,AccessibleName=Ui.T("Setup status","وضعیت راه‌اندازی")},24,306,456,72);
      Action check=()=>{
        string problem=OfflineTranscriber.SetupError(OfflineModels.Selected(models.SelectedItem));
        status.Text=problem==null?Ui.T("Offline files are ready. Test audio stays on this PC and is discarded when the test ends.","فایل‌های آفلاین آماده‌اند. صدای آزمایشی پس از پایان آزمون پاک می‌شود."):
          Ui.Persian?"مدل موجود را انتخاب کنید یا پوشه‌های models و runtime را بازیابی کنید.":problem;
        status.ForeColor=problem==null?Ui.Muted:Ui.Error;
        var devices=Microphones.All();var item=devices.FirstOrDefault(x=>x.Key==Input);
        device.Text=devices.Length<2||item==null?Ui.T("Input unavailable","ورودی صدا در دسترس نیست"):item.Name;
      };
      check();models.SelectedIndexChanged+=(s,e)=>check();key.SelectedIndexChanged+=(s,e)=>check();
      test.Click+=(s,e)=>{using(var dialog=new MicrophoneDialog(Input))if(dialog.ShowDialog(this)==DialogResult.OK)Input=dialog.MicrophoneKey;check();};
      var skip=Add(new DialogButton{Text=Ui.T("Skip","رد کردن")},24,390,90,38);
      var demo=Add(new DialogButton{Text=Ui.T("Try a sample","متن نمونه")},174,390,150,38);
      var finish=Add(new DialogButton{Text=Ui.T("Get started","شروع"),BackColor=Ui.Accent},334,390,146,38);
      skip.Click+=(s,e)=>{Skipped=true;DialogResult=DialogResult.OK;};
      EventHandler save=(s,e)=>{
        Shortcut=Shortcuts.Parse(key.Text,record);
        if(CanReserve!=null&&!CanReserve(Shortcut)){status.Text=Ui.T("This shortcut is in use. Choose another.","این میان‌بر در حال استفاده است. میان‌بر دیگری انتخاب کنید.");status.ForeColor=Ui.Error;return;}
        Sample=s==demo;English=language.SelectedIndex==1;Model=OfflineModels.Selected(models.SelectedItem);DialogResult=DialogResult.OK;
      };
      demo.Click+=save;finish.Click+=save;AcceptButton=finish;CancelButton=skip;Ui.Skin(this);
    }
  }

  internal sealed class GlossaryEntry : TaskDialog {
    internal string Value;
    internal GlossaryEntry(string source,string replacement,string previous):base(Ui.T("Add to glossary","افزودن به واژه‌نامه"),352,2){
      Add(new Label{Text=Ui.T("Recognized phrase","عبارت تشخیص داده‌شده")},24,65,456,21);
      var from=Add(new TextBox{MaxLength=60,Text=source,AccessibleName=Ui.T("Phrase","عبارت")},24,91,456);
      Add(new Label{Text=Ui.T("Replace with","جایگزین")},24,133,456,21);
      var to=Add(new TextBox{MaxLength=60,Text=replacement,AccessibleName=Ui.T("Replacement","جایگزین")},24,159,456);
      var preview=Add(new Label{UseMnemonic=false,AutoEllipsis=true},24,202,456,74);
      var cancel=Add(new DialogButton{Text=Ui.T("Cancel","لغو"),DialogResult=DialogResult.Cancel},244,292,110,38);
      var save=Add(new DialogButton{Text=Ui.T("Save","ذخیره"),BackColor=Ui.Accent},366,292,114,38);
      string draft="";
      Action check=()=>{
        string a=CustomGlossary.Normalize(from.Text.Trim()),b=to.Text.Trim(),error;
        draft=((previous??"").Trim()+"\r\n"+a+" = "+b).Trim();
        CustomGlossary.Parse(draft,out error);
        if(a.Contains("=")||a.Contains("\n")||b.Contains("\n")||draft.Length>4000)error="Use one pair and keep your glossary below 4,000 characters.";
        save.Enabled=error==null;preview.ForeColor=save.Enabled?Ui.Link:Ui.Error;
        preview.Text=save.Enabled?a+(Ui.Persian?"  ←  ":"  →  ")+b:Ui.Persian?"عبارت و جایگزین را بررسی کنید. عبارت تکراری یا بیش از ۶۰ نویسه مجاز نیست.":error;
      };
      from.TextChanged+=(s,e)=>check();to.TextChanged+=(s,e)=>check();check();
      save.Click+=(s,e)=>{Value=draft;DialogResult=DialogResult.OK;};
      AcceptButton=save;CancelButton=cancel;Shown+=(s,e)=>{if(from.TextLength>0)to.Focus();};Ui.Skin(this);
    }
  }
}
