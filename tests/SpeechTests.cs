using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Windows.Forms;
using System.Drawing;

namespace Ava {
  internal static class SpeechTests {
    private static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    internal static void Regression(string folder){
      RegressionTests.Check("combined review keeps English words, punctuation and numbers",()=>{
        string source="امروز برای GitHub، یک نکته دارم و ۱۲ پیام.";
        Require(CombinedSpeech.Merge(source,"امروز برای گیت هاب یک یادداشت دارم و ۱۷ پیام")=="امروز برای GitHub، یک یادداشت دارم و ۱۲ پیام.","Changed spelling or punctuation");
        Require(CombinedSpeech.Merge("دیروز یک پروژه جدید ساختم.","دیروز یک کار جدید ساختم.")=="دیروز یک کار جدید ساختم.","Missed Persian correction");
        Require(CombinedSpeech.Merge("یه بار تست کردم!","یه بار امتحان کردم.")=="یه بار امتحان کردم!","Lost original punctuation");
      });
      RegressionTests.Check("combined review avoids unrelated audio and sensitive edits",()=>{
        foreach(var x in new[]{"اینو نمیخوام امروز","امروز بدون تغییر باشه","این تست https://example.com هست","دیروز #کار کردم","امروز @github خوبه","این عدد ۴۲ بود"}){
          string alt=x.Replace("نمیخوام","میخوام").Replace("بدون","با").Replace("تست","کار").Replace("کار","خرید").Replace("خوبه","بده").Replace("۴۲","۵۲");
          Require(CombinedSpeech.Merge(x,alt)==x,"Unsafe replacement");
          Require(CombinedSpeech.Merge(x,"صحبت کاملا متفاوت")==x,"Unrelated phrase");
          Require(CombinedSpeech.Merge(x,null)==x,"Missing fallback");
        }
        Require(CombinedSpeech.Merge("یک دو سه","یک سه")=="یک دو سه","Deleted words");
        Require(CombinedSpeech.Merge("یک دو سه","یک دو و سه")=="یک دو سه","Inserted words");
        Require(CombinedSpeech.Merge("یک دو سه",new string('ت',4100))=="یک دو سه","Oversized input");
      });
      RegressionTests.Check("combined review routes language, preview and vocabulary",()=>{
        const string model="offline-combined";
        Require(OfflineModels.Mixed(model)&&!OfflineModels.CpuPersian(model)&&OfflineModels.Hints(model,"custom",false,true)=="custom","Combined routing");
        Require(OfflineTranscriber.ModelPath(model)==OfflineTranscriber.ModelPath("offline-conversation"),"Extra weights");
        Require(!DraftSession.UseLombaloPreview(model,true,false,TinySpeech.Folder),"English preview changed");
        Require(TranscriptText.ApplyForModel("لطفا",true,false,"",model)=="لطفاً"&&TranscriptText.ApplyForModel("لطفا",false,false,"",model)=="لطفا","Combined cleanup");
        Require(CombinedSpeech.Read("keep",new byte[44],CancellationToken.None).GetAwaiter().GetResult()=="keep","Invalid data reached worker");
        bool cancelled=false;
        try{CombinedSpeech.Read("keep",null,new CancellationToken(true)).GetAwaiter().GetResult();}
        catch(OperationCanceledException){cancelled=true;}
        Require(cancelled,"Cancellation ignored");
      });
      RegressionTests.Check("English spellings run only on Combined mixed notes with Tidy on",()=>{
        string source="برای meeting فیدبک بده";
        const string model="offline-combined";
        Require(TranscriptText.ApplyForModel(source,true,false,"",model)=="برای meeting feedback بده","Mixed spelling missing");
        Require(TranscriptText.ApplyForModel(source,false,false,"",model)==source,"Disabled cleanup changed text");
        Require(TranscriptText.ApplyForModel("برای جلسه فیدبک بده",true,false,"",model)=="برای جلسه فیدبک بده","Pure Persian changed");
        foreach(string other in new[]{"offline-conversation","offline-lombalo","offline-large-v3-turbo",null})
          Require(TranscriptText.ApplyForModel(source,true,false,"",other)==source,"Changed another model");
      });
      RegressionTests.Check("mixed spellings keep user replacements and handle two-word terms",()=>{
        const string model="offline-combined";
        string text="گیت هاب و فیدبک برای project";
        Require(TranscriptText.ApplyForModel(text,true,false,"فیدبک = نظر",model)=="GitHub و نظر برای project","Custom glossary lost priority");
        Require(TranscriptText.ApplyForModel(text,true,false,"فیدبک = آپدیت",model)=="GitHub و آپدیت برای project","Custom output was rewritten");
        Require(TranscriptText.ApplyForModel("جلسه فیدبک",true,false,"جلسه = meeting",model)=="meeting فیدبک","Glossary activated normalizer");
        foreach(string value in new[]{"meeting فیدبک:","meeting key:فیدبک","فیدبک بده period","newline فیدبک بده"}){
          string glossary=value.Contains(":")?"فیدبک = نظر":"";
          string prior=TranscriptText.ApplyForModel(value,true,false,glossary,"offline-conversation");
          Require(TranscriptText.ApplyForModel(value,true,false,glossary,model)==prior,"Glossary boundary or punctuation command");
        }
        Require(MixedSpellings.Apply("project گیت‌ هاب، فید\tبک و بک آپ")=="project GitHub، feedback و backup","Two-part spelling");
      });
      RegressionTests.Check("mixed spellings skip protected spans, identifiers, addresses and suffixes",()=>{
        foreach(string t in new[]{"meet فیدبک‌ها","meeting فیدبکم","meeting فیدبک۳","meeting فیدبک-۱","meet پیشفیدبک"})
          Require(MixedSpellings.Apply(t)==t,"Partial term changed");
        foreach(string t in new[]{"http://example.org/فیدبک","meet فیدبک@a.b","test فیدبک.txt","word #فیدبک","project_فیدبک","meet /فیدبک",new string('a',4096)+" فیدبک"})
          Require(!MixedSpellings.Eligible(t),"Structured input accepted");
        Require(MixedSpellings.Apply("meeting، ۵ فیدبک ندارم")=="meeting، ۵ feedback ندارم","Number or negation changed");
      });
      RegressionTests.Check("old spelling lists stay readable and enabled categories round trip",()=>{
        const string old="باجت = budget";
        var book=new SpellingBook(old);
        Require(book.Encode()==old,"Changed legacy format");
        book.Pages[1]="گیت هاب = GitHub";book.Pages[2]="پزشکی = medicine";
        book.Enabled[2]=false;
        var copy=new SpellingBook(book.Encode());
        Require(copy.Pages[0]==old&&copy.Pages[2]==book.Pages[2]&&!copy.Enabled[2],"Lost disabled spelling");
        var hits=SuggestedSpellings.Find("باجت و پزشکی و گیت هاب",copy.Encode());
        Require(hits.Count==2&&hits[1].Options[0]=="GitHub","Disabled list changed note");
        copy.Enabled[2]=true;
        Require(SuggestedSpellings.Find("پزشکی",copy.Encode()).Count==1,"Cannot enable medical group");
        copy.Pages[2]="باجت = expense";
        try{copy.Encode();throw new Exception("Duplicate source allowed");}catch(FormatException){}
      });
      RegressionTests.Check("spelling search wraps and includes disabled categories",()=>{
        var book=new SpellingBook("a = Alpha");
        book.Pages[1]="b = AlphaBeta";book.Pages[2]="c = Gamma";book.Enabled[2]=false;
        int cat,pos;
        Require(book.Search("alpha",0,6,out cat,out pos)&&cat==1&&pos==4,"No next match");
        Require(book.Search("ALPHA",1,9,out cat,out pos)&&cat==0&&pos==4,"No wrap");
        Require(book.Search("Gamma",0,0,out cat,out pos)&&cat==2,"Skipped disabled group");
        Require(!book.Search("missing",2,3,out cat,out pos),"Invented match");
        var empty=new SpellingBook("");empty.Enabled[0]=false;
        Require(empty.Encode()=="","Blank spelling file retained");
      });
      RegressionTests.Check("manual spellings preserve boundaries, repeated phrases and case",()=>{
        string source="بودجه و باجت و باجت و باجت‌ها و GitHubX";
        var hits=SuggestedSpellings.Find(source,"باجت = budget\r\ngithub = GitHub");
        Require(hits.Count==2&&hits[1].Start==source.LastIndexOf("باجت و",StringComparison.Ordinal),"Incorrect match span.");
        try{SuggestedSpellings.Read("a=b\nA=c");throw new Exception("Duplicate accepted.");}catch(FormatException){}
      });
      RegressionTests.Check("suggestions are protected separately and can be forgotten",()=>{
        var local=new LocalStore(Path.Combine(Path.GetDirectoryName(folder),"spell-"+Guid.NewGuid().ToString("N")));
        local.SaveSpellings("hello=hello world");
        Require(local.ReadSpellings()=="hello=hello world","Cannot read spellings.");
        local.SaveSpellings("");Require(local.ReadSpellings()=="","Could not forget spellings.");
      });
      RegressionTests.Check("speech comparison handles insertion, deletion and repeated words",()=>{
        foreach(var pair in new[]{new[]{"one three","one two three"},new[]{"one two three","two three"},new[]{"one two","one"},new[]{"بله بله","بله خیر"}}){
          string prefix="قبلی\n";
          var d=PreviewForm.FindDifferences(prefix+pair[0],prefix.Length,pair[1]);
          Require(d.Count==1,"Missing difference.");
          var m=d[0];
          Require((prefix+pair[0]).Remove(m.Start,m.Length).Insert(m.Start,m.Options[0])==prefix+pair[1],"Changed wrong occurrence.");
        }
      });
      RegressionTests.Check("buffer cadence is bounded and chunking preserves the final odd frame count",()=>{
        using(var rec=new Recorder()){
          foreach(var ms in new[]{100,200,500})rec.SetCadence(ms);
          try{rec.SetCadence(50);throw new Exception("Invalid cadence accepted.");}catch(InvalidOperationException){}
        }
        byte[] raw=new byte[32018];new Random(104).NextBytes(raw);
        Require(TinySpeech.Chunks(Recorder.Wrap(raw),44,3200).SelectMany(x=>x).SequenceEqual(raw),"Lost last samples.");
      });
      RegressionTests.Check("file segmentation cuts on quiet samples and preserves the tail",()=>{
        var bytes=Enumerable.Repeat((byte)60,27*32000).ToArray();
        Array.Clear(bytes,24*32000,3200);Require(AudioFiles.Cut(bytes,bytes.Length)==24*32000+1600,"Missed silence.");
        Require(AudioFiles.Cut(bytes,54)==54,"Short tail was lost.");
      });
      RegressionTests.Check("audio quality flags silence and clipping",()=>{
        var raw=new byte[160000];string quiet=AudioFiles.Quality(Recorder.Wrap(raw));
        for(int i=1;i<raw.Length;i+=2)raw[i]=127;
        for(int i=0;i<raw.Length;i+=2)raw[i]=255;
        Require(AudioFiles.Quality(Recorder.Wrap(raw))!=quiet&&quiet.Contains("-90"),"Audio level analysis failed.");
      });
      RegressionTests.Check("notes mode blocks automatic and shortcut insertion",()=>{
        using(var f=new FloatingForm(true)){
          typeof(FloatingForm).GetField("notesMode",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(f,true);
          Require(!f.InsertPreview().GetAwaiter().GetResult(),"Notes pasted.");
          f.InsertCurrent().GetAwaiter().GetResult();
        }
      });
      RegressionTests.Check("speech options open repeatedly and avoid duplicate menu commands",()=>{
        using(var f=new FloatingForm(true)){
          var refresh=typeof(FloatingForm).GetMethod("RefreshSpeechMenu",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
          var item=(ToolStripMenuItem)RegressionTests.Get(f,"speechTools");
          refresh.Invoke(f,null);int count=item.DropDownItems.Count;
          refresh.Invoke(f,null);Require(count>=10&&count==item.DropDownItems.Count,"Unexpected speech menu.");
        }
      });
      RegressionTests.Check("Persian specialist routes English to multilingual and preserves other choices",()=>{
        Require(OfflineModels.ForLanguage("offline-persian",true)=="offline-large-v3-turbo","English path changed.");
        Require(OfflineModels.ForLanguage("offline-persian",false)=="offline-persian","Persian path changed.");
        Require(OfflineModels.ForLanguage("offline-mixed",true)=="offline-large-v3-turbo","Mixed English routing changed.");
        foreach(var model in new[]{"offline-bilingual","offline-conversation","offline-combined","offline-lombalo"}){
          Require(OfflineModels.ForLanguage(model,true)=="offline-large-v3-turbo","English routing failed.");
          Require(OfflineModels.ForLanguage(model,false)==model,"Unexpected Persian replacement.");
          Require(OfflineModels.Find(model)!=null,"Model unavailable.");
        }
        Require(OfflineModels.Mixed("offline-conversation")&&OfflineModels.Hints("offline-conversation","user term",false,true)=="user term","Conversation review policy changed.");
        Require(OfflineModels.Hints("offline-bilingual","user term",false,true)=="user term","Bilingual vocabulary should use only user hints.");
        Require(OfflineModels.Hints("offline-persian","user term",false,true).Length>9,"Persian medical hints were lost.");
        Require(OfflineModels.Mixed("offline-bilingual")&&!OfflineModels.Mixed("offline-lombalo"),"Unexpected review policy.");
        Require(OfflineModels.CpuPersian("offline-lombalo")&&!OfflineModels.CpuPersian("offline-bilingual"),"Unexpected engine.");
        Require(OfflineModels.ForLanguage("offline-small",true)=="offline-small","Small overridden.");
      });
      RegressionTests.Check("notes mode excludes clipboard shortcuts in the editor",()=>{
        using(var view=new PreviewForm("sample",false,()=>System.Threading.Tasks.Task.FromResult(false),()=>System.Threading.Tasks.Task.FromResult(0))){
          view.NotesOnly(true);
          var key=typeof(PreviewForm).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
          foreach(var k in new[]{Keys.Control|Keys.C,Keys.Control|Keys.Insert,Keys.Control|Keys.X,Keys.Shift|Keys.Delete})
            Require((bool)key.Invoke(view,new object[]{new Message(),k}),"Allowed clipboard change");
        }
      });
      RegressionTests.Check("speech controls persist without changing legacy defaults",()=>{
        var old=new LocalPreferences();old.Validate();Require(!old.LiveDraft&&!old.CompareSpeech&&old.SpeechBufferMs==500,"Changed defaults.");
        var local=new LocalStore(Path.Combine(Path.GetDirectoryName(folder),"pref-"+Guid.NewGuid().ToString("N")));
        local.SavePreferences(new LocalPreferences{LiveDraft=true,CompareSpeech=true,NotesMode=true,SpeechBufferMs=100,LongerPreRoll=true,SileroAuto=true,OfflineModel="offline-persian"});
        var p=local.LoadPreferences();Require(p.LiveDraft&&p.CompareSpeech&&p.NotesMode&&p.SpeechBufferMs==100&&p.LongerPreRoll&&p.SileroAuto&&p.OfflineModel=="offline-persian","Missing settings.");
      });
    }
    [STAThread] public static int Main(string[] args){
      try{
        string root=args[0];
        var suggestions=EnglishSpellings.Find("بعد از ورک اوت و پروتین شیک","workout protein shake",CancellationToken.None);
        Require(suggestions.Count==2&&suggestions[0].Options[0]=="workout"&&suggestions[1].Options[0]=="protein shake","Phonetic spelling alignment failed.");
        Require(EnglishSpellings.Find("این تست ۱۲ نیست","this is a test",CancellationToken.None).All(v=>!v.Original.Contains("۱۲")),"Number changed.");
        using(var view=new PreviewForm("بعد از ورک اوت و پروتین شیک",false,()=>System.Threading.Tasks.Task.FromResult(false),()=>System.Threading.Tasks.Task.FromResult(0))){
          typeof(PreviewForm).GetField("spokenSuggestions",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(view,suggestions);
          int rev=(int)RegressionTests.Get(view,"textRevision");
          Require(view.ApplySuggestion(suggestions[0],"workout",rev),"Could not accept selected suggestion.");
          var remaining=(List<Suggestion>)RegressionTests.Get(view,"spokenSuggestions");
          Require(remaining.Count==1&&!view.ApplySuggestion(suggestions[1],"protein shake",rev),"Stale spelling used.");
          Require(view.ApplySuggestion(remaining[0],"protein shake",(int)RegressionTests.Get(view,"textRevision")),"Second spelling shifted.");
          Require(view.Editor.Text=="بعد از workout و protein shake","Wrong substitution.");
          view.UndoCorrection();view.UndoCorrection();
          Require(view.Editor.Text=="بعد از ورک اوت و پروتین شیک","Undo failed.");
        }
        Console.WriteLine("PASS pronunciation alignment preserves numbers and phrase boundaries, accepts one occurrence at a time and undoes both");
        using(var vad=new SileroGate()){
          byte[] voice=File.ReadAllBytes(args[2]);
          vad.Offer(new byte[16000]);
          for(int wait=0;wait<150&&vad.Speech==null;wait++)Thread.Sleep(50);
          Require(vad.Speech==false,"Silero did not identify initial silence.");
          bool found=false;
          foreach(var frame in TinySpeech.Chunks(voice,44,6400)){
            vad.Offer(frame);Thread.Sleep(75);found|=vad.Speech==true;
            if(found)break;
          }
          Require(found,"Silero did not detect the speech sample.");
          vad.Dispose();
          Require(vad.Worker.Wait(5000)&&vad.Speech==null,"Silero did not unload.");
          Console.WriteLine("PASS Silero worker detects speech after silence and releases");
        }
        byte[] faSample=File.ReadAllBytes(args[1]);
        var cpu=new Transcriber{KeepOfflineWarm=true};
        Require(OfflineTranscriber.SetupError("offline-lombalo",true)==null,"CPU model not installed.");
        bool refused=false;
        try{cpu.Run(new byte[64],"","offline-lombalo","",CancellationToken.None).GetAwaiter().GetResult();}
        catch(InvalidOperationException){refused=true;}
        Require(refused,"Invalid recording reached the worker.");
        string viaWorker=cpu.Run(faSample,"","offline-lombalo","",CancellationToken.None).GetAwaiter().GetResult();
        using(var model=new TinySpeech("lombalo")){
          var direct=model.Recognize(TinySpeech.Chunks(faSample,44,TinySpeech.LombaloFileBytes),"fa",false,null,"",CancellationToken.None);
          Require(viaWorker.Length>0&&viaWorker==SpeechWord.Render(direct),"Lombalo worker differs from benchmark. Lengths "+viaWorker.Length+"/"+SpeechWord.Render(direct).Length);
        }
        Require(WarmOffline.WorkerId==0,"CPU route launched a Whisper worker.");
        Console.WriteLine("PASS Persian CPU review agrees with direct verified Lombalo on public audio");
        Require(CombinedSpeech.Canonical(faSample),"Need canonical WAV for combined review.");
        foreach(bool warm in new[]{false,true}){
          try{
            var dual=new Transcriber(new OfflineRejectNetwork()){KeepOfflineWarm=warm};
            string original=null;
            // The preview created a Windows synchronization context above. Run the
            // async recognizers off that thread while this STA harness waits.
            string merged;
            using(var limit=new CancellationTokenSource(90000)){
              var recognition=System.Threading.Tasks.Task.Run(()=>dual.Run(faSample,"","offline-combined","",limit.Token,false,s=>original=s));
              if(!recognition.Wait(95000))throw new TimeoutException("Combined recognition took more than 95 seconds");
              merged=recognition.GetAwaiter().GetResult();
            }
            Require(!String.IsNullOrWhiteSpace(original)&&merged==CombinedSpeech.Merge(original,viaWorker),"Combined result differs from the original pair.");
            int pid=WarmOffline.WorkerId;
            if(warm){
              Require(pid!=0,"Missing warm process");
              Require(CombinedSpeech.Read(original,faSample,CancellationToken.None,true).GetAwaiter().GetResult()==merged&&WarmOffline.WorkerId==pid,"Combined review replaced warm worker");
            }
            Console.WriteLine("PASS combined Persian review preserves original and local routing, warm="+warm);
          }finally{WarmOffline.Stop();WarmOffline.Released.GetAwaiter().GetResult();}
        }
        bool useLombalo=DraftSession.UseLombaloPreview("offline-conversation",false,false,TinySpeech.Folder);
        Require(useLombalo&&!DraftSession.UseLombaloPreview("offline-conversation",false,false,Path.Combine(TinySpeech.Folder,"missing-test-folder")),"Missing preview fallback");
        Require(!DraftSession.UseLombaloPreview("offline-conversation",true,false,TinySpeech.Folder)&&
          !DraftSession.UseLombaloPreview("offline-lombalo",true,false,TinySpeech.Folder),"English preview changed");
        Require(!DraftSession.UseLombaloPreview("offline-conversation",false,true,TinySpeech.Folder)&&
          !DraftSession.UseLombaloPreview("offline-bilingual",false,false,TinySpeech.Folder)&&
          DraftSession.UseLombaloPreview("offline-lombalo",false,true,TinySpeech.Folder),"Comparison or previous model changed");
        Console.WriteLine("PASS Conversation draft selection, missing pack, comparison and English fallback");
        using(var liveCpu=new DraftSession(false,"",true,useLombalo)){
          var capture=Stopwatch.StartNew();int sent=0;bool sawDraft=false;
          foreach(var part in TinySpeech.Chunks(faSample,44,16000)){
            sent+=part.Length;
            Thread.Sleep(Math.Max(0,sent/32-(int)capture.ElapsedMilliseconds));
            liveCpu.Offer(part);
            sawDraft|=!String.IsNullOrWhiteSpace(liveCpu.Latest);
          }
          Require(sawDraft,"No Lombalo draft before Stop at 500 ms capture cadence.");
          var final=liveCpu.Finish().GetAwaiter().GetResult();
          Require(final!=null&&final.Count>0,"CPU live stream returned no words.");
        }
        Console.WriteLine("PASS Lombalo draft before Stop at 500 ms cadence and final reading");
        var pairs=new[]{new[]{"fa",args[1]},new[]{"en",args[2]}};
        foreach(var p in pairs){
          bool english=p[0]=="en";byte[] data=File.ReadAllBytes(p[1]);var watch=Stopwatch.StartNew();
          var words=DraftSession.FileResult(data,english,"",CancellationToken.None).GetAwaiter().GetResult();
          Require(words!=null&&words.Count>1,"No file words from "+p[0]);
          Console.WriteLine("PASS {0} file {1} words, {2} ms",p[0],words.Count,watch.ElapsedMilliseconds);
          using(var live=new DraftSession(english,"",true)){
            watch.Restart();int changes=0;string prev="";double first=0;int elapsed=0;
            foreach(byte[] block in TinySpeech.Chunks(data,44,6400)){
              elapsed+=block.Length/32;
              Thread.Sleep(Math.Max(0,elapsed-(int)watch.ElapsedMilliseconds));live.Offer(block);
              if(live.Latest!=prev){if(first==0)first=watch.Elapsed.TotalSeconds;prev=live.Latest;changes++;}
            }
            var result=live.Finish().GetAwaiter().GetResult();
            Require(result!=null&&result.Count>0&&result.All(w=>w.start<=w.end),"No final words.");
            Require(changes>0,"No partial updates before Stop.");
            Console.WriteLine("PASS {0} live {1} changes, first draft {2:0.00}s, finish delay {3}ms",p[0],changes,first,watch.ElapsedMilliseconds-elapsed);
          }
          using(var abort=new DraftSession(english,"",true)){
            abort.Offer(new byte[3200]);abort.Dispose();Require(abort.Finish().GetAwaiter().GetResult()==null,"Canceled result leaked.");
            Console.WriteLine("PASS {0} cancel",p[0]);
          }
        }
        foreach(string path in args.Skip(3).Take(2)){
          int total=0,pieces=0;
          AudioFiles.Decode(path,(wav,offset)=>{Require(offset==total,"Gap or overlap.");total+=wav.Length-44;pieces++;},CancellationToken.None);
          Require(pieces>=2&&Math.Abs(total-35*32000)<4096,"Unexpected decoder length.");
          Console.WriteLine("PASS {0} decoder {1} segments {2} bytes",Path.GetExtension(path),pieces,total);
        }
        Application.EnableVisualStyles();
        using(var mic=new InputCheck("missing-test-device"))Save(mic,root,"microphone");
        using(var dialog=new SpellingDialog("باجت = budget",""))Save(dialog,root,"words");
        using(var dialog=new LiveStrip(false)){dialog.Present(new Rectangle(200,100,300,65),"برای سیوینگ مانی باید یه باجت ماهانه داشته باشی");Save(dialog,root,"draft");}
        if(args.Length>5){
          try{
            using(var import=new AudioImport(args[5],"offline-large-v3-turbo",true,"","",false,false,true)){
              var watch=Stopwatch.StartNew();import.Show();Application.DoEvents();
              while(RegressionTests.Get(import,"active")!=null&&watch.ElapsedMilliseconds<90000){Application.DoEvents();Thread.Sleep(30);}
              var active=(CancellationTokenSource)RegressionTests.Get(import,"active");
              string state=((Label)RegressionTests.Get(import,"state")).Text;
              if(active!=null){
                string message="M4A import timed out after "+watch.ElapsedMilliseconds+" ms (limit 90000 ms). "+state+" Warm worker PID="+WarmOffline.WorkerId;
                active.Cancel();
                var cleanup=Stopwatch.StartNew();
                while(RegressionTests.Get(import,"active")!=null&&cleanup.ElapsedMilliseconds<3000){Application.DoEvents();Thread.Sleep(30);}
                throw new TimeoutException(message);
              }
              var field=import.Controls.OfType<RichTextBox>().Single();
              Require(field.Enabled&&field.Text.IndexOf("country",StringComparison.OrdinalIgnoreCase)>=0,"M4A failed. "+state+" length="+field.Text.Length);
              field.AppendText(" corrected");
              var edits=(List<string>)RegressionTests.Get(import,"edits");
              Require(edits[0].EndsWith(" corrected"),"Audio import did not keep edits.");
              Save(import,root,"import");
              Console.WriteLine("PASS M4A speech to editable review");
            }
          }finally{WarmOffline.Stop();WarmOffline.Released.GetAwaiter().GetResult();}
        }
        return 0;
      }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
    static void Save(Form form,string root,string name){
      form.Show();Application.DoEvents();
      using(var bitmap=new Bitmap(form.Width,form.Height)){
        form.DrawToBitmap(bitmap,new Rectangle(0,0,form.Width,form.Height));
        if(form is AudioImport&&Native.GetForegroundWindow()==form.Handle){
          using(var g=Graphics.FromImage(bitmap))g.CopyFromScreen(form.Location,Point.Empty,form.Size);
        }
        bitmap.Save(Path.Combine(root,name+".png"));
      }
      form.Close();
    }
  }
}
