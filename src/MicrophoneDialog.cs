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
      Text="Ava - Microphone";ClientSize=new Size(480,300);Font=new Font("Segoe UI",10);BackColor=Ui.Canvas;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;TopMost=true;
      var heading=new Label {Text="Choose your microphone",Location=new Point(24,18),Size=new Size(432,32),Font=new Font("Segoe UI",16)};
      var label=new Label {Text="Microphone",Location=new Point(24,62),Size=new Size(432,22)};
      devices=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(24,90),Width=432,AccessibleName="Recording microphone"};
      devices.Items.AddRange(Microphones.All());devices.SelectedIndex=0;bool found=String.IsNullOrEmpty(key);
      for(int i=0;i<devices.Items.Count;i++)if(((Microphone)devices.Items[i]).Key==key){devices.SelectedIndex=i;found=true;break;}
      if(!found){devices.Items.Add(new Microphone {Key=key,Name="Saved microphone (unavailable)"});devices.SelectedIndex=devices.Items.Count-1;}
      signal=new SignalView {Location=new Point(24,140),Size=new Size(54,28),BackColor=Ui.Canvas};
      status=new Label {Text="Press Test, then speak. Test audio is discarded.",Location=new Point(92,136),Size=new Size(364,56),ForeColor=Ui.Muted,AccessibleName="Microphone test status"};
      test=new Button {Text="Test microphone",Location=new Point(24,204),Size=new Size(164,34),AccessibleName="Test selected microphone"};
      var cancel=new Button {Text="Cancel",DialogResult=DialogResult.Cancel,Location=new Point(250,248),Size=new Size(94,34)};
      var use=new Button {Text="Use",Location=new Point(358,248),Size=new Size(98,34),FlatStyle=FlatStyle.Flat,BackColor=Ui.Accent,ForeColor=Color.White};
      test.Click+=(s,e)=>{if(recorder.Active){EndTest();return;}try{recorder.Start(((Microphone)devices.SelectedItem).Key);started=DateTime.UtcNow;devices.Enabled=false;test.Text="Stop test";test.AccessibleName="Stop microphone test";status.ForeColor=Ui.Muted;status.Text="Listening for up to 10 seconds. Speak to check the blue level bars.";timer.Start();}catch(InvalidOperationException error){EndTest();status.Text=error.Message;status.ForeColor=Ui.Error;}};
      timer.Tick+=(s,e)=>{signal.Level=recorder.Level;signal.Invalidate();if((DateTime.UtcNow-started).TotalSeconds>=10)EndTest();};
      use.Click+=(s,e)=>{MicrophoneKey=((Microphone)devices.SelectedItem).Key;DialogResult=DialogResult.OK;};
      Controls.AddRange(new Control[]{heading,label,devices,signal,status,test,cancel,use});AcceptButton=use;CancelButton=cancel;
    }
    private void EndTest(){timer.Stop();recorder.Dispose();devices.Enabled=true;test.Text="Test microphone";test.AccessibleName="Test selected microphone";signal.Level=0;signal.Invalidate();status.Text="Test stopped. No audio was saved or transcribed.";}
    protected override void OnFormClosing(FormClosingEventArgs e){EndTest();timer.Dispose();base.OnFormClosing(e);}
  }
}
