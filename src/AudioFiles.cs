using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace Ava {
  internal static class AudioFiles {
    internal const int Rate=32000;
    internal static string Tool(){
      string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","ava-audio.exe");
      if(!File.Exists(path))path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvaDictation","optional","ava-audio.exe");
      if(!File.Exists(path))throw new InvalidOperationException(Ui.T(
        "File import needs the optional audio decoder. See the setup guide. Microphone dictation works without it.",
        "برای ورود فایل، رمزگشای صوتی اختیاری را طبق راهنمای نصب اضافه کنید. ضبط مستقیم همچنان در دسترس است."));
      using(var input=File.OpenRead(path))using(var sha=SHA256.Create()){
        if(BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")!="3256173F3F8BFFD7DF12227C68ADF68025EDB1832273A9530688A7BB1ED8EDEC")
          throw new InvalidDataException("Ava audio decoder failed verification.");
      }
      return path;
    }
    // Disjoint cuts retain every complete sample, including the final short tail.
    internal static int Cut(byte[] buffer,int count){
      if(count<buffer.Length)return count;
      long best=Int64.MaxValue;int at=count;
      for(int p=count-5*Rate;p<count-3200;p+=1600){
        long sum=0;
        for(int i=p;i<p+3200;i+=2){int v=BitConverter.ToInt16(buffer,i);sum+=v*v;}
        if(sum<=best){best=sum;at=p+1600;}
      }
      return at;
    }
    internal static void Decode(string path,Action<byte[],int> receive,CancellationToken cancel){
      string format=Path.GetExtension(path).ToLowerInvariant();
      if(format!=".wav"&&format!=".m4a")throw new InvalidDataException("Choose M4A or WAV.");
      path=Path.GetFullPath(path);
      if(path.StartsWith(@"\\")||new DriveInfo(Path.GetPathRoot(path)).DriveType==DriveType.Network)throw new IOException("Choose a local file.");
      var start=new ProcessStartInfo(Tool(),"-nostdin -hide_banner -loglevel error -xerror -protocol_whitelist file -f "+
        (format==".wav"?"wav":"mov -enable_drefs 0")+" -i "+OfflineTranscriber.Quote(path)+" -vn -sn -dn -ac 1 -ar 16000 -f s16le pipe:1"){
        UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
      using(var process=Process.Start(start)){
        Action kill=()=>{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}};
        try{
          using(var job=new ChildProcessJob(process))
          using(cancel.Register(kill)){
            process.BeginErrorReadLine();
            var reader=process.StandardOutput.BaseStream;
            byte[] buffer=new byte[Rate*27];int filled=0,total=0;
            while(true){
              cancel.ThrowIfCancellationRequested();
              int n=reader.Read(buffer,filled,buffer.Length-filled);filled+=n;
              if(n>0&&filled<buffer.Length)continue;
              if(filled==0)break;
              if((filled&1)!=0)throw new InvalidDataException("Truncated audio.");
              int take=Cut(buffer,filled);
              if(total+take>Rate*60*60*3)throw new InvalidDataException("Maximum duration is three hours.");
              byte[] pcm=new byte[take];Buffer.BlockCopy(buffer,0,pcm,0,take);
              receive(Recorder.Wrap(pcm),total);
              total+=take;filled-=take;Buffer.BlockCopy(buffer,take,buffer,0,filled);
              if(n==0)break;
            }
            cancel.ThrowIfCancellationRequested();
            if(!process.WaitForExit(5000)||process.ExitCode!=0||total==0)throw new InvalidDataException("Audio could not be decoded completely.");
          }
        }finally{kill();}
      }
    }
    internal static string Quality(byte[] wav){
      if(wav==null||wav.Length<=44)return Ui.T("No audio","بدون صدا");
      int clipped=0;double sum=0,room=0;
      for(int i=44;i<wav.Length;i+=2){
        int value=BitConverter.ToInt16(wav,i);if(Math.Abs(value)>32600)clipped++;
        sum+=(double)value*value;if(i<Rate+44)room+=(double)value*value;
      }
      double frames=(wav.Length-44)/2;
      double level=20*Math.Log10(Math.Max(1,Math.Sqrt(sum/frames))/32768);
      double noise=20*Math.Log10(Math.Max(1,Math.Sqrt(room/Math.Min(frames,16000)))/32768);
      string issue=clipped>frames*.001?Ui.T("Clipping · lower input gain","کاهش بلندی صدا"):
        level< -54?Ui.T("No clear signal","صدای واضحی نیست"):
        level< -37?Ui.T("Low level · move closer","کمی نزدیک‌تر شوید"):
        noise> -34?Ui.T("Loud room or early speech","صدای محیط زیاد است"):
        Ui.T("Level looks good","بلندی صدا مناسب است");
      return issue+"   ·   "+level.ToString("0")+" dBFS   ·   "+Ui.T("Room ","محیط ")+noise.ToString("0")+" dBFS";
    }
  }

  internal sealed class InputCheck : Form {
    readonly Recorder mic=new Recorder();
    readonly Playback player=new Playback();
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=100};
    readonly Stopwatch clock=new Stopwatch();
    byte[] data;
    internal InputCheck(string key){
      ClientSize=new Size(500,252);Text=Ui.T("Microphone check","آزمون میکروفون");Font=Ui.Face(10);BackColor=Ui.Paper;
      FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;StartPosition=FormStartPosition.CenterParent;
      var selected=Microphones.All().FirstOrDefault(d=>d.Key==key);
      var title=new Label{Text=selected==null?Ui.T("Device unavailable","میکروفون در دسترس نیست"):selected.Name,Bounds=new Rectangle(20,15,460,31),AutoEllipsis=true,Font=Ui.Face(12,true),ForeColor=Ui.Ink};
      var msg=new Label{Text=Ui.T("Stay quiet for one second, then speak for four. The test stays in memory until you close this window.","یک ثانیه سکوت کنید، سپس چهار ثانیه حرف بزنید. با بستن پنجره صدا پاک می‌شود."),Bounds=new Rectangle(20,57,460,63),ForeColor=Ui.Ink};
      var level=new ProgressBar{Bounds=new Rectangle(20,134,460,14),AccessibleName="Input level"};
      var start=new DialogButton{Text=Ui.T("Start test","شروع آزمون"),BackColor=Ui.Accent,Bounds=new Rectangle(20,184,148,42),Enabled=selected!=null};
      var play=new DialogButton{Text=Ui.T("Play","پخش"),Bounds=new Rectangle(182,184,138,42),Enabled=false};
      var done=new DialogButton{Text=Ui.T("Discard","پاک کردن"),Bounds=new Rectangle(334,184,146,42),DialogResult=DialogResult.Cancel};
      start.Click+=(s,e)=>{
        try{player.Dispose();mic.SetCadence(100);mic.Start(key);start.Enabled=play.Enabled=false;clock.Restart();timer.Start();}
        catch(Exception ex){msg.Text=ex.Message;}
      };
      timer.Tick+=(s,e)=>{
        level.Value=Math.Min(100,(int)(mic.Level*100));
        msg.Text=clock.ElapsedMilliseconds<1000?Ui.T("Listening to the room…","سکوت کنید…"):Ui.T("Speak now…","حرف بزنید…");
        if(clock.ElapsedMilliseconds<5000&&mic.Active)return;
        timer.Stop();start.Enabled=true;
        try{
          if(!mic.Active){mic.Dispose();msg.Text=Ui.T("Input disconnected. Reconnect and retry.","میکروفون قطع شد.");return;}
          if(data!=null)Array.Clear(data,0,data.Length);data=mic.Stop();play.Enabled=data.Length>44;msg.Text=AudioFiles.Quality(data);
        }catch(Exception ex){msg.Text=ex.Message;}
      };
      play.Click+=(s,e)=>player.Play(data);
      Controls.AddRange(new Control[]{title,msg,level,start,play,done});if(Ui.Persian){RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;}
      Ui.DialogHeader(this,title,0);CancelButton=done;Ui.Skin(this);
    }
    protected override void Dispose(bool disposing){
      if(disposing){timer.Dispose();player.Dispose();mic.Dispose();if(data!=null)Array.Clear(data,0,data.Length);}
      base.Dispose(disposing);
    }
  }

  internal sealed class AudioImport : Form {
    readonly string path,model,vocabulary,glossary;
    readonly bool english,medical,tidy,warm;
    readonly Playback player=new Playback();
    readonly ListBox parts=new ListBox();
    readonly RichTextBox text=new RichTextBox{DetectUrls=false};
    readonly List<string> edits=new List<string>();
    readonly Label state=new Label();
    readonly Button retry,play,save,cancel;
    CancellationTokenSource active;
    bool closeAfter;
    int selected=-1;
    internal AudioImport(string file,string chosen,bool en,string hint,string pairs,bool med,bool clean,bool keepWarm){
      warm=keepWarm;if(!OfflineModels.IsOffline(chosen))throw new ArgumentException("Choose an offline model.");
      path=file;model=chosen;english=en;vocabulary=hint;glossary=pairs;medical=med;tidy=clean;
      ClientSize=new Size(676,423);Text=Ui.T("Audio file · Offline review","فایل صوتی • بازبینی آفلاین");
      BackColor=Ui.Paper;Font=Ui.Face(10);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
      var label=new Label{Text=Path.GetFileName(file)+"   ·   "+(en?"EN":"FA"),AutoEllipsis=true,Font=Ui.Face(12,true),ForeColor=Ui.Ink,Bounds=new Rectangle(18,13,637,34)};
      parts.Bounds=new Rectangle(18,55,126,249);parts.AccessibleName=Ui.T("Segments","بخش‌ها");parts.IntegralHeight=false;
      text.Bounds=new Rectangle(157,55,499,249);text.Font=Ui.Face(12);text.RightToLeft=en?RightToLeft.No:RightToLeft.Yes;text.AccessibleName=Ui.T("Review segment","بازبینی بخش");
      state.Bounds=new Rectangle(18,312,640,45);state.ForeColor=Ui.Muted;
      play=Make(Ui.T("Play segment","پخش بخش"),18);retry=Make(Ui.T("Retry segment","تکرار بخش"),180);
      save=Make(Ui.T("Export all…","ذخیرهٔ همه…"),342);save.BackColor=Ui.Accent;cancel=Make(Ui.T("Cancel","لغو"),504);
      parts.SelectedIndexChanged+=(s,e)=>{selected=parts.SelectedIndex;if(selected>=0)text.Text=edits[selected];};
      text.TextChanged+=(s,e)=>{if(selected>=0)edits[selected]=text.Text;};
      play.Click+=async(s,e)=>await ProcessFile(selected,true);
      retry.Click+=async(s,e)=>{
        if(MessageBox.Show(this,Ui.T("Replace this segment after recognition succeeds?","این بخش پس از تشخیص جایگزین شود؟"),"Ava",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        await ProcessFile(selected,false);
      };
      cancel.Click+=(s,e)=>{if(active!=null)active.Cancel();else Close();};
      save.Click+=(s,e)=>{
        using(var choose=new SaveFileDialog{Filter="Text|*.txt",FileName=Path.GetFileNameWithoutExtension(path)+".txt"}){
          if(choose.ShowDialog(this)!=DialogResult.OK)return;
          if(String.Equals(choose.FileName,path,StringComparison.OrdinalIgnoreCase))return;
          try{FloatingForm.WriteText(choose.FileName,String.Join(Environment.NewLine+Environment.NewLine,edits));state.Text=Ui.T("Exported","ذخیره شد");}
          catch(Exception error){state.Text=error.Message;}
        }
      };
      Controls.AddRange(new Control[]{label,parts,text,state,play,retry,save,cancel});
      if(Ui.Persian){RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;}
      Ui.DialogHeader(this,label,1);Ui.Skin(this);
      Shown+=async(s,e)=>await ProcessFile(-1,false);
      FormClosing+=(s,e)=>{if(active!=null){e.Cancel=true;closeAfter=true;active.Cancel();}else player.Dispose();};
    }
    Button Make(string caption,int x){return new DialogButton{Text=caption,Bounds=new Rectangle(x,361,152,42)};}
    private async Task ProcessFile(int requested,bool listen){
      if(active!=null)return;
      if(requested<0&&edits.Count!=0)return;
      player.Dispose();
      active=new CancellationTokenSource();var token=active.Token;
      play.Enabled=save.Enabled=retry.Enabled=parts.Enabled=text.Enabled=false;
      cancel.Text=Ui.T("Cancel","لغو");state.Text=Ui.T("Reading audio locally…","خواندن فایل…");
      try{
        int index=0;
        var engine=new Transcriber{KeepOfflineWarm=warm};
        byte[] replay=null;
        await Task.Run(()=>{
          AudioFiles.Decode(path,(wav,position)=>{
            int current=index++;
            if(requested>=0&&current!=requested)return;
            if(listen){replay=wav;return;}
            string value=engine.Run(wav,"",model,vocabulary,token,english).GetAwaiter().GetResult();
            token.ThrowIfCancellationRequested();
            if(requested>=0&&String.IsNullOrWhiteSpace(value))throw new InvalidDataException("No speech in segment "+(current+1)+".");
            string clean=TranscriptText.ApplyForModel(value,tidy,medical,glossary,english?null:model);
            Invoke(new Action(()=>{
              if(requested<0){
                edits.Add(clean);
                parts.Items.Add(TimeSpan.FromSeconds((double)position/AudioFiles.Rate).ToString(@"hh\:mm\:ss"));
                parts.SelectedIndex=current;
              }else{edits[current]=clean;text.Text=clean;}
              state.Text=Ui.T("Processed segment ","بخش ")+(current+1);
            }));
          },token);
        });
        if(listen&&replay!=null)player.Play(replay);
        state.Text=Ui.T("Review each segment. Export to keep your edits.","برای نگه داشتن تغییرات، متن را ذخیره کنید.");
      }catch(Exception ex){state.Text=token.IsCancellationRequested?Ui.T("Canceled. Completed segments remain here.","لغو شد. بخش‌های کامل باقی مانده‌اند."):ex.Message;}
      finally{
        active.Dispose();active=null;
        play.Enabled=save.Enabled=retry.Enabled=parts.Enabled=text.Enabled=edits.Count!=0;
        cancel.Text=Ui.T("Close","بستن");if(closeAfter)Close();
      }
    }
  }

  internal sealed partial class FloatingForm {
    private void TestInput(){
      if(dialogOpen||!flow.CanEdit||QaMode)return;
      dialogOpen=true;try{using(var dialog=new InputCheck(microphoneKey))dialog.ShowDialog(this);}
      finally{dialogOpen=false;}
    }
    private void OpenAudio(){
      if(dialogOpen||!flow.CanEdit||QaMode)return;
      dialogOpen=true;
      try{
        using(var file=new OpenFileDialog{Filter="Audio|*.wav;*.m4a",CheckFileExists=true}){
          if(file.ShowDialog(this)!=DialogResult.OK)return;
          string chosen=speech.OfflineModel;
          chosen=OfflineModels.ForLanguage(chosen,englishMode);
          using(var dialog=new AudioImport(file.FileName,chosen,englishMode,vocabulary,customGlossary,medicalEnglish,tidyPersian,keepOfflineWarm))dialog.ShowDialog(this);
        }
      }finally{dialogOpen=false;if(!keepOfflineWarm)WarmOffline.Stop();}
    }
  }
}
