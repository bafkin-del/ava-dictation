using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  // Runs with public clips and an isolated settings directory. No microphone, clipboard or cloud.
  internal static class InteractionBenchmark {
    private static double Ms(Stopwatch w){return Math.Round(w.Elapsed.TotalMilliseconds,2);}
    private static async Task Measure(string samples,string folder,bool warm){
      var handler=new OfflineRejectNetwork();
      var capture=new OfflineSampleCapture();
      var store=new LocalStore(Path.Combine(folder,Guid.NewGuid().ToString("N")));
      store.SavePreferences(new LocalPreferences{AutoInsert=false,DisableRecovery=true,KeepOfflineWarm=warm});
      using(var app=new FloatingForm(true,new Transcriber(handler),new SpeechSettings(),store,capture)){
        app.Show();await Task.Delay(150);
        for(int i=0;i<6;i++){
          bool english=i%2==0;app.SetEnglishMode(english);
          capture.Audio=File.ReadAllBytes(Path.Combine(samples,english?"jfk.wav":"persian-english.mp3"));
          var watch=Stopwatch.StartNew();
          await app.Toggle();app.Refresh();Native.DwmFlush();
          double ack=Ms(watch);if(!app.IsRecording)throw new Exception("Capture not live.");
          watch.Restart();await app.Toggle();
          if(app.Preview==null||app.Preview.Editor.TextLength==0||app.State!=DictationState.Ready)throw new Exception("No review.");
          app.Preview.Refresh();Native.DwmFlush();double review=Ms(watch);
          var view=app.Preview;view.Editor.Text="metforman metforman";
          var item=new Suggestion{Start=10,Length=9,Original="metforman",Options=new[]{"metformin"}};
          int revision=(int)RegressionTests.Get(view,"textRevision");
          watch.Restart();if(!view.ApplySuggestion(item,"metformin",revision)||view.Editor.Text!="metforman metformin")throw new Exception("Correction failed.");
          view.Refresh();Native.DwmFlush();
          Console.WriteLine("{0},{1},{2},{3},{4}",warm?(i==0?"startup":"reuse"):"cold",english?"en":"fa",ack,review,Ms(watch));
          app.TogglePreview();await Task.Delay(100);
        }
        app.SetMini(true);await Task.Delay(1700);
        using(var process=Process.GetCurrentProcess()){
          int paints=app.Mini.LayeredPaintCount;var start=process.TotalProcessorTime;
          await Task.Delay(3000);process.Refresh();
          Console.Error.WriteLine("Idle 3s: CPU ms="+(process.TotalProcessorTime-start).TotalMilliseconds+" paints="+(app.Mini.LayeredPaintCount-paints));
        }
        app.Close();
      }
      await WarmOffline.Released;
      if(handler.Calls!=0)throw new Exception("Unexpected network request.");
    }
    [STAThread]private static void Main(string[] args){
      System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
      Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
      var host=new Form{Text="Ava local interaction benchmark"};
      host.Shown+=async(s,e)=>{
        try{
          Console.WriteLine("phase,language,ack_ms,review_ms,correction_ms");
          await Measure(args[0],args[1],false);await Measure(args[0],args[1],true);
        }catch(Exception error){Console.Error.WriteLine(error);Environment.ExitCode=1;}
        finally{host.Close();}
      };
      Application.Run(host);
    }
  }
}
