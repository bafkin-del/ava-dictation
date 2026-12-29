using System;
using System.Drawing;
using System.Windows.Forms;

namespace Ava {
  internal sealed class MicrophoneDialog : Form {
    internal string MicrophoneKey;
    private readonly Recorder recorder=new Recorder();
    private readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer {Interval=100};
    private readonly ComboBox devices;
    private readonly Label status;
    private readonly Button test;
    private readonly SignalView signal;
    private DateTime started;
    internal MicrophoneDialog(string key){
      Text=Ui.T("Ava · Microphone","آوا • میکروفون");AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(480,300);Font=Ui.Face(10);BackColor=Ui.Paper;ForeColor=Ui.Ink;
      if(Ui.Persian){RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;}
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;TopMost=true;
      var heading=new Label {Text=Ui.T("Choose your microphone","میکروفون را انتخاب کنید"),Location=new Point(24,18),Size=new Size(432,36),Font=Ui.Face(15,true)};
      var label=new Label {Text=Ui.T("Microphone","میکروفون"),Location=new Point(24,62),Size=new Size(432,22)};
      devices=new DialogChoice {DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(24,90),Width=432,AccessibleName=Ui.T("Recording microphone","میکروفون ضبط")};
      devices.Items.AddRange(Microphones.All());devices.SelectedIndex=0;bool found=String.IsNullOrEmpty(key);
      for(int i=0;i<devices.Items.Count;i++)if(((Microphone)devices.Items[i]).Key==key){devices.SelectedIndex=i;found=true;break;}
      if(!found){devices.Items.Add(new Microphone {Key=key,Name=Ui.T("Saved microphone (unavailable)","میکروفون قبلی در دسترس نیست")});devices.SelectedIndex=devices.Items.Count-1;}
      signal=new SignalView {Location=new Point(24,140),Size=new Size(54,28),BackColor=Ui.Paper};
      status=new Label {Text=Ui.T("Press Test, then speak. Test audio is discarded.","آزمون را بزنید و صحبت کنید. صدای آزمایشی پاک می‌شود."),Location=new Point(92,136),Size=new Size(364,56),ForeColor=Ui.Muted,AccessibleName=Ui.T("Microphone test status","وضعیت آزمون میکروفون")};
      test=new DialogButton {Text=Ui.T("Test microphone","آزمون میکروفون"),Location=new Point(24,204),Size=new Size(164,34),AccessibleName=Ui.T("Test selected microphone","آزمون میکروفون انتخابی")};
      var cancel=new DialogButton {Text=Ui.T("Cancel","لغو"),DialogResult=DialogResult.Cancel,Location=new Point(250,248),Size=new Size(94,34)};
      var use=new DialogButton {Text=Ui.T("Use","انتخاب"),Location=new Point(358,248),Size=new Size(98,34),FlatStyle=FlatStyle.Flat,BackColor=Ui.Accent,ForeColor=Color.White};
      test.Click+=(s,e)=>{if(recorder.Active){EndTest();return;}try{recorder.Start(((Microphone)devices.SelectedItem).Key);started=DateTime.UtcNow;devices.Enabled=false;test.Text=Ui.T("Stop test","توقف");test.AccessibleName=Ui.T("Stop microphone test","توقف آزمون میکروفون");status.ForeColor=Ui.Muted;status.Text=Ui.T("Listening for up to 10 seconds. Speak to check the level bars.","حداکثر ۱۰ ثانیه صحبت کنید و نشانگر سطح صدا را بررسی کنید.");timer.Start();}catch(InvalidOperationException error){EndTest();status.Text=Ui.Persian?"میکروفون در دسترس نیست. ورودی و مجوز ضبط را بررسی کنید.":error.Message;status.ForeColor=Ui.Error;}};
      timer.Tick+=(s,e)=>{signal.Level=recorder.Level;signal.Invalidate();if((DateTime.UtcNow-started).TotalSeconds>=10)EndTest();};
      use.Click+=(s,e)=>{MicrophoneKey=((Microphone)devices.SelectedItem).Key;DialogResult=DialogResult.OK;};
      Controls.AddRange(new Control[]{heading,label,devices,signal,status,test,cancel,use});Ui.DialogHeader(this,heading,0);AcceptButton=use;CancelButton=cancel;Ui.Skin(this);
    }
    private void EndTest(){timer.Stop();recorder.Dispose();devices.Enabled=true;test.Text=Ui.T("Test microphone","آزمون میکروفون");test.AccessibleName=Ui.T("Test selected microphone","آزمون میکروفون انتخابی");signal.Level=0;signal.Invalidate();status.Text=Ui.T("Test stopped. No audio was saved or transcribed.","آزمون پایان یافت. صدایی ذخیره یا به متن تبدیل نشد.");}
    protected override void OnFormClosing(FormClosingEventArgs e){EndTest();timer.Dispose();base.OnFormClosing(e);}
  }
}
