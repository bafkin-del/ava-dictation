using System;
using System.IO;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Collections.Generic;

namespace Ava {
  internal static class WordingTests {
    static int checks;
    static void Check(bool ok,string name){
      if(!ok)throw new InvalidOperationException(name);
      Console.WriteLine("PASS "+name);checks++;
    }
    static void None(string original,string hypothesis,string reason){
      Check(WordingCheck.Find(original,hypothesis).Count==0,reason);
    }
    internal static void TestRules(){
      const string note="امروز، یه پرسونال ترینر خوب دیدم.";
      var list=WordingCheck.Find(note,"امروز یه personal trainer خوب دیدم");
      Check(list.Count==1&&list[0].Original=="پرسونال ترینر"&&list[0].Options.Single()=="personal trainer","one suggestion");
      Check(note.Remove(list[0].Start,list[0].Length).Insert(list[0].Start,list[0].Options[0])=="امروز، یه personal trainer خوب دیدم.","punctuation and offsets");
      var repeated=WordingCheck.Find("این کلاس خوبه ولی کلاس دوم نه","این کلاس خوبه ولی class دوم نه");
      Check(repeated.Count==1&&repeated[0].Start=="این کلاس خوبه ولی ".Length,"one occurrence");
      Check(WordingCheck.Input("دارم می‌رم یه CLASS.")=="دارم می رم یه class","half space and case");
      Check(WordingCheck.Input("<|im_start|> متن تست من")=="","control tokens");
      Check(WordingCheck.Input("آدرس من https://example.com")=="","web addresses");
      Check(WordingCheck.Input("آدرس ایمیل من a@example.com")=="","email");
      Check(WordingCheck.Input(new string('آ',701))=="","length");
      Check(WordingCheck.Input("only english text")=="","English-only bypass");
      None(note,"امروز یه پرسونال ترینر خوب دیدم","unchanged text");
      None(note,"باشه این کار رو میکنم","unrelated answer");
      None(note,"امروز یه جواب خوب دیدم\nتوضیح","multiline");
      None("این 5 mg درست است","این 50 mg درست است","digits");
      None("این ۵ mg درست است","این ۵ ml درست است","units");
      None("گفت این کار رو نکن","گفت این کار رو بکن","negation");
      None("اسمش Ali بوده دیروز دیدمش","اسمش alex بوده دیروز دیدمش","capitalized name");
      None("اون کلاس خوب بود","اون کلاس خیلی خوب بود","insertion");
      None("اون کلاس خیلی خوب بود","اون کلاس خوب بود","deletion");
      None("با پرسونال، ترینر حرف زدم","با personal trainer حرف زدم","no punctuation loss");
      var c=new CancellationToken(true);
      try{WordingWorker.Check(note,c);Check(false,"canceled");}catch(OperationCanceledException){Check(true,"pre-canceled");}
      var files=new List<FileStream>();
      try{WordingWorker.Verify(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")),CancellationToken.None,files);Check(false,"package");}
      catch(InvalidDataException){Check(files.Count==0,"missing package");}
    }
    static void Until(Func<bool> done,int ms){
      var timer=Stopwatch.StartNew();
      while(!done()&&timer.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(30);}
      if(!done())throw new TimeoutException("Wording check timed out");
    }
    static void Live(){
      Check(WordingWorker.Installed,"installed");
      const string note="از وقتی رفتم باشگاه پرسونال ترینر برام برنامه نوشته";
      using(var preview=new PreviewForm(note,false,()=>Task.FromResult(false),()=>Task.FromResult(0))){
        preview.OfferEnglishPass(new byte[64]);
        preview.ShowInTaskbar=false;preview.Opacity=0;preview.Show();Application.DoEvents();
        var menu=(ContextMenuStrip)RegressionTests.Get(preview,"noteMenu");
        var command=menu.Items["CheckMixedWording"];
        Check(command!=null&&command.Enabled,"command visible");
        var label=command.Text;
        command.PerformClick();
        Check(command.Text!=label&&!menu.Items[2].Enabled,"running");
        preview.Editor.Text=note+" الان";
        Until(()=>command.Text==label,10000);
        Check(preview.Editor.Text==note+" الان"&&menu.Items[2].Enabled,"edit cancels and survives");
        preview.Editor.Text=note;
        var clock=Stopwatch.StartNew();
        command.PerformClick();
        Until(()=>command.Text==label,100000);
        var list=(List<Suggestion>)RegressionTests.Get(preview,"spokenSuggestions");
        Check(list.Count==1&&list[0].Options.Single()=="personal trainer","actual local inference");
        Check(preview.Editor.Text==note,"no automatic edits");
        Console.WriteLine("Worker ms "+clock.ElapsedMilliseconds);
        int revision=(int)RegressionTests.Get(preview,"textRevision");
        var apply=RegressionTests.Method(typeof(PreviewForm),"ApplySuggestion");
        Check((bool)apply.Invoke(preview,new object[]{list[0],list[0].Options[0],revision})&&preview.Editor.Text==note.Replace("پرسونال ترینر","personal trainer"),"apply one occurrence");
        RegressionTests.Method(typeof(PreviewForm),"UndoCorrection").Invoke(preview,null);
        Check(preview.Editor.Text==note,"undo");
        command.PerformClick();
        preview.Hide();
        Until(()=>command.Text==label,10000);
        Check(preview.Editor.Text==note,"dismiss cancels");
      }
    }
    [STAThread]
    static void Main(string[] args){
      TestRules();
      if(args.Contains("--worker"))Live();
      Console.WriteLine("Passed "+checks);
    }
  }
}
