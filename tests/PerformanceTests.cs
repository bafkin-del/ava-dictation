using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class PerformanceTests {
    private static readonly List<string> Report=new List<string>();
    private static int failures;
    private static void Log(string text){Report.Add(text);Console.WriteLine(text);}
    private static void Check(string name,Action check){try{check();Log("PASS: "+name);}catch(Exception error){failures++;Log("FAIL: "+name+" — "+error.GetBaseException().Message);}}
    private static int Runs(PreviewForm preview){var property=typeof(PreviewForm).GetProperty("SuggestionRuns",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);return property==null?-1:(int)property.GetValue(preview,null);}
    private static async Task Preview(){
      using(var preview=new PreviewForm("metforman metforman",false,()=>Task.FromResult(false),()=>Task.FromResult(0))){
        preview.Show();await Task.Delay(450);
        var chips=(Control)RegressionTests.Get(preview,"chips");
        var old=chips.Controls.Cast<Control>().ToArray();
        int runs=Runs(preview);
        var watch=Stopwatch.StartNew();
        for(int i=0;i<12;i++)preview.Editor.Text=String.Join(" ",Enumerable.Repeat("metforman",20).ToArray())+" "+i;
        watch.Stop();Log("METRIC: 12-edit burst UI milliseconds="+watch.Elapsed.TotalMilliseconds.ToString("F2"));
        int immediate=Runs(preview);await Task.Delay(650);
        Check("edit burst is debounced into one background suggestion pass",()=>RegressionTests.Require(runs>=0&&immediate==runs&&Runs(preview)==runs+1,"Per-edit synchronous searches have not been removed."));
        Check("replaced suggestion controls are disposed",()=>RegressionTests.Require(old.Length>0&&old.All(control=>control.IsDisposed),"Removed suggestion controls were left undisposed."));
        Check("latest note still gets usable suggestions",()=>RegressionTests.Require(preview.HasSuggestions&&preview.SuggestionChipCount>0,"Debouncing lost the latest suggestion result."));
        preview.Close();
      }
    }
    private static async Task Mini(){
      using(var floating=new FloatingForm(true,new Transcriber(new RegressionHandler()),null,null,new RegressionCapture())){
        floating.Show();floating.SetMini(true);await Task.Delay(1800);
        var property=typeof(MiniForm).GetProperty("LayeredPaintCount",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int before=property==null?-1:(int)property.GetValue(floating.Mini,null);
        using(var process=Process.GetCurrentProcess()){
          TimeSpan cpu=process.TotalProcessorTime;var watch=Stopwatch.StartNew();await Task.Delay(3000);process.Refresh();watch.Stop();
          Log("METRIC: mini idle CPU milliseconds="+(process.TotalProcessorTime-cpu).TotalMilliseconds.ToString("F2")+" over "+watch.Elapsed.TotalSeconds.ToString("F2")+" seconds");
        }
        int after=property==null?-1:(int)property.GetValue(floating.Mini,null);
        Check("settled mini does not repaint on idle timer ticks",()=>RegressionTests.Require(before>=0&&after==before,"Mini still repaints without a visual change."));
        floating.SetMini(false);floating.Close();
      }
    }
    [STAThread]private static void Main(string[] args){
      Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
      var host=new Form{Text="Ava isolated performance regression"};
      host.Shown+=async(s,e)=>{
        try{
          await Preview();await Mini();
          Check("Small model is explicitly labeled faster",()=>RegressionTests.Require(OfflineModels.All.Single(model=>model.Id=="offline-small").ToString().IndexOf("faster",StringComparison.OrdinalIgnoreCase)>=0,"Small speed preset is not clearly labeled."));
          Check("warm model preference is opt-in",()=>{var property=typeof(LocalPreferences).GetProperty("KeepOfflineWarm");RegressionTests.Require(property!=null&&!(bool)property.GetValue(new LocalPreferences(),null),"Warm-worker preference is missing or enabled by default.");});
          Check("recognition hint cannot inject response-file arguments",()=>RegressionTests.Require(!OfflineTranscriber.Prompt("term\n--no-gpu\rterm",false).Contains("\n")&&!OfflineTranscriber.Prompt("term\n--no-gpu\rterm",false).Contains("\r"),"Recognition vocabulary introduced extra CLI argument lines."));
        }catch(Exception error){failures++;Log("FAIL: performance harness — "+error);}
        finally{Log("Performance regression failures: "+failures);File.WriteAllLines(args[0],Report);Environment.ExitCode=failures==0?0:1;host.Close();}
      };
      Application.Run(host);
    }
  }
}
