using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Ava {
  internal static class AccuracyBenchmark {
    internal sealed class Sample {
      public string Audio {get;set;}
      public string Reference {get;set;}
      public string Language {get;set;}
      public string Critical {get;set;}
    }
    private sealed class Measurement {
      internal string Text="";
      internal double FirstDraft;
      internal double Seconds;
      internal long? WorkerPeak;
    }
    private sealed class Score {
      internal int Words,Characters,WordEdits,CharacterEdits;
      internal bool FirstDeleted,LastDeleted;
    }
    private static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
    private static string Number(double value){return value.ToString("0.######",Invariant);}
    private static string Csv(object value){return "\""+Convert.ToString(value,Invariant).Replace("\"","\"\"")+"\"";}
    internal static string Normalize(string value,bool lexical){
      var text=new StringBuilder();
      foreach(char original in value.Normalize(NormalizationForm.FormC).ToLowerInvariant()){
        char c=original=='ي'||original=='ى'?'ی':original=='ك'?'ک':original;
        if(c>='۰'&&c<='۹')c=(char)('0'+c-'۰');
        if(c>='٠'&&c<='٩')c=(char)('0'+c-'٠');
        if(Char.IsPunctuation(c)||Char.IsSymbol(c)){text.Append(' ');continue;}
        text.Append(c=='\u200c'&&lexical?' ':c);
      }
      return Regex.Replace(text.ToString(),@"\s+"," ").Trim();
    }
    private static int Distance<T>(T[] reference,T[] actual){
      int[] previous=Enumerable.Range(0,actual.Length+1).ToArray(),current=new int[actual.Length+1];
      for(int r=1;r<=reference.Length;r++){
        current[0]=r;
        for(int a=1;a<=actual.Length;a++)current[a]=Math.Min(previous[a]+1,Math.Min(current[a-1]+1,previous[a-1]+(EqualityComparer<T>.Default.Equals(reference[r-1],actual[a-1])?0:1)));
        var swap=previous;previous=current;current=swap;
      }
      return previous[actual.Length];
    }
    private static string[] Words(string text){return text.Length==0?new string[0]:text.Split(' ');}
    private static Score Measure(string reference,string actual,bool lexical){
      string normalizedReference=Normalize(reference,lexical),normalizedActual=Normalize(actual,lexical);
      string[] expected=Words(normalizedReference),recognized=Words(normalizedActual);
      var score=new Score {Words=expected.Length,Characters=normalizedReference.Length,WordEdits=Distance(expected,recognized),CharacterEdits=Distance(normalizedReference.ToCharArray(),normalizedActual.ToCharArray())};
      // Backtrace distinguishes a deletion from a substituted boundary token.
      int[,] d=new int[expected.Length+1,recognized.Length+1];
      for(int r=0;r<=expected.Length;r++)d[r,0]=r;
      for(int a=0;a<=recognized.Length;a++)d[0,a]=a;
      for(int r=1;r<=expected.Length;r++)for(int a=1;a<=recognized.Length;a++)d[r,a]=Math.Min(d[r-1,a]+1,Math.Min(d[r,a-1]+1,d[r-1,a-1]+(expected[r-1]==recognized[a-1]?0:1)));
      int row=expected.Length,column=recognized.Length;
      while(row>0||column>0){
        if(row>0&&column>0&&d[row,column]==d[row-1,column-1]+(expected[row-1]==recognized[column-1]?0:1)){row--;column--;}
        else if(row>0&&d[row,column]==d[row-1,column]+1){if(row==1)score.FirstDeleted=true;if(row==expected.Length)score.LastDeleted=true;row--;}
        else column--;
      }
      return score;
    }
    private static Dictionary<char,int> Punctuation(string text){
      var counts=new Dictionary<char,int>();
      foreach(char c in text.Where(Char.IsPunctuation)){int count;counts.TryGetValue(c,out count);counts[c]=count+1;}
      return counts;
    }
    private static string PunctuationF1(string reference,string actual){
      var expected=Punctuation(reference);var recognized=Punctuation(actual);
      int total=expected.Values.Sum()+recognized.Values.Sum(),matched=0;
      if(total==0)return "";
      foreach(var pair in expected){int count;if(recognized.TryGetValue(pair.Key,out count))matched+=Math.Min(pair.Value,count);}
      return Number(2.0*matched/total);
    }
    private static int Occurrences(string[] words,string[] phrase){
      int count=0;
      for(int i=0;i+phrase.Length<=words.Length;i++){bool same=true;for(int j=0;j<phrase.Length;j++)if(words[i+j]!=phrase[j]){same=false;break;}if(same)count++;}
      return count;
    }
    private static string CriticalAgreement(string reference,string actual,string critical){
      if(String.IsNullOrWhiteSpace(critical))return "";
      var expected=CriticalWords(reference);var recognized=CriticalWords(actual);
      int total=0,matched=0;
      foreach(string term in critical.Split('|')){
        string[] phrase=CriticalWords(term);if(phrase.Length==0)throw new InvalidOperationException("Empty critical phrase.");
        int count=Occurrences(expected,phrase);if(count==0)throw new InvalidOperationException("A critical phrase is absent from its reference.");
        total+=count;matched+=Math.Min(count,Occurrences(recognized,phrase));
      }
      return Number((double)matched/total);
    }
    private static string[] CriticalWords(string value){
      var canonical=new StringBuilder();
      foreach(char original in value.Normalize(NormalizationForm.FormC)){
        char c=original=='ي'||original=='ى'?'ی':original=='ك'?'ک':original;
        if(c>='۰'&&c<='۹')c=(char)('0'+c-'۰');if(c>='٠'&&c<='٩')c=(char)('0'+c-'٠');
        canonical.Append(c=='−'?'-':c=='٪'?'%':c=='٫'?'.':c=='٬'?',':c);
      }
      return Regex.Matches(canonical.ToString(),@"[-+]?\d+(?:[.,]\d+)*|[\p{L}\p{M}]+|[%°/]").Cast<Match>().Select(match=>match.Value).ToArray();
    }
    private static double Duration(string path){
      using(var stream=File.OpenRead(path))using(var reader=new BinaryReader(stream)){
        if(new string(reader.ReadChars(4))!="RIFF")throw new InvalidOperationException("Audio must be a PCM WAV file.");
        reader.ReadUInt32();if(new string(reader.ReadChars(4))!="WAVE")throw new InvalidOperationException("Invalid WAV header.");
        int bytesPerSecond=0;long dataBytes=0;
        while(stream.Position+8<=stream.Length){
          string id=new string(reader.ReadChars(4));uint size=reader.ReadUInt32();long end=stream.Position+size;
          if(end>stream.Length)throw new InvalidOperationException("Truncated WAV chunk.");
          if(id=="fmt "){
            if(size<16||reader.ReadUInt16()!=1||reader.ReadUInt16()!=1||reader.ReadInt32()!=16000)throw new InvalidOperationException("Use 16 kHz mono PCM WAV recordings for comparable results.");
            bytesPerSecond=reader.ReadInt32();reader.ReadUInt16();if(reader.ReadUInt16()!=16)throw new InvalidOperationException("Use 16-bit PCM WAV recordings.");
          }else if(id=="data")dataBytes+=size;
          stream.Position=end+(size%2);
        }
        if(bytesPerSecond!=32000||dataBytes==0)throw new InvalidOperationException("WAV audio has no valid PCM data.");
        return (double)dataBytes/bytesPerSecond;
      }
    }
    private static long? Peak(Process process){try{process.Refresh();long value=process.PeakWorkingSet64;return value>0?(long?)value:null;}catch(InvalidOperationException){return null;}catch(System.ComponentModel.Win32Exception){return null;}}
    private static async Task<Measurement> Cold(Sample sample,string model,string config,string folder,CancellationToken token){
      string output=Path.Combine(folder,Guid.NewGuid().ToString("N")),response=output+".args";
      bool greedy=config.StartsWith("cli-greedy",StringComparison.Ordinal),prompt=config.EndsWith("-prompt",StringComparison.Ordinal)||config=="cli-beam5-neutral"||config=="cli-beam5-bilingual";
      var args=new List<string>{"-m",OfflineTranscriber.ModelPath(model),"-f",sample.Audio,"-of",output,"-otxt","-l",sample.Language,"-t","4","-bs",greedy?"1":"5","-bo",greedy?"1":"5","-tp","0","-nf","-np"};
      if(prompt){args.Add("--prompt");args.Add(OfflineTranscriber.Prompt("",sample.Language=="en",config=="cli-beam5-neutral"?OfflinePromptStyle.NeutralPersian:config=="cli-beam5-bilingual"?OfflinePromptStyle.BilingualLatinPreserving:OfflinePromptStyle.Current));}
      File.WriteAllLines(response,args,new UTF8Encoding(false));
      var start=new ProcessStartInfo {FileName=OfflineTranscriber.EnginePath,Arguments=OfflineTranscriber.Quote("@"+response),WorkingDirectory=Path.GetDirectoryName(OfflineTranscriber.EnginePath),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
      try{using(var process=new Process {StartInfo=start}){
        var watch=Stopwatch.StartNew();process.Start();
        Task<string> stdout=process.StandardOutput.ReadToEndAsync(),stderr=process.StandardError.ReadToEndAsync();long? peak=null;
        try{
          while(!process.WaitForExit(25)){token.ThrowIfCancellationRequested();long? current=Peak(process);if(current.HasValue)peak=Math.Max(peak??0,current.Value);}
          long? final=Peak(process);if(final.HasValue)peak=Math.Max(peak??0,final.Value);
          await Task.WhenAll(stdout,stderr);token.ThrowIfCancellationRequested();watch.Stop();
          if(process.ExitCode!=0||!File.Exists(output+".txt"))throw new InvalidOperationException("Local CLI recognition failed; no transcript was accepted.");
          return new Measurement {Text=File.ReadAllText(output+".txt",Encoding.UTF8).Trim(),Seconds=watch.Elapsed.TotalSeconds,WorkerPeak=peak};
        }finally{
          if(!process.HasExited){process.Kill();process.WaitForExit();}Task.WhenAll(stdout,stderr).GetAwaiter().GetResult();
        }
      }}finally{if(File.Exists(response))File.Delete(response);if(File.Exists(output+".txt"))File.Delete(output+".txt");}
    }
    private static async Task<Measurement> Warm(Sample sample,string model,string config,CancellationToken token){
      var prompt=config=="warm-example"?OfflinePromptStyle.MixedExample:config=="warm-none"?OfflinePromptStyle.None:config=="warm-bilingual"?OfflinePromptStyle.BilingualLatinPreserving:config=="warm-neutral"?OfflinePromptStyle.NeutralPersian:OfflinePromptStyle.Current;
      var watch=Stopwatch.StartNew();
      byte[] wav=File.ReadAllBytes(sample.Audio);
      bool combined=model=="offline-combined";
      string text=await WarmOffline.Run(wav,combined?"offline-conversation":model,"",token,sample.Language=="en",new List<string>(),null,prompt);
      if(combined)text=await CombinedSpeech.Read(text,wav,token,true);
      watch.Stop();
      long? peak=null;int worker=WarmOffline.WorkerId;
      if(worker!=0){try{using(var process=Process.GetProcessById(worker))peak=Peak(process);}catch(ArgumentException){}}
      return new Measurement {Text=text,Seconds=watch.Elapsed.TotalSeconds,WorkerPeak=peak};
    }
    private static string Rate(int edits,int count){return count==0?"":Number((double)edits/count);}
    private static void Write(StreamWriter writer,Sample sample,string model,string config,int repetition,string phase,double duration,string reference,Measurement result){
      string processed=TranscriptText.ApplyForModel(result.Text,true,false,"",model);
      string medical=TranscriptText.ApplyForModel(result.Text,true,true,"",model);
      var latin=new Regex("[a-z]+",RegexOptions.CultureInvariant);
      string[] expected=latin.Matches(Normalize(reference,true)).Cast<Match>().Select(m=>m.Value).ToArray();
      string[] got=latin.Matches(Normalize(processed,true)).Cast<Match>().Select(m=>m.Value).ToArray();
      int overlap=expected.GroupBy(w=>w).Sum(g=>Math.Min(g.Count(),got.Count(w=>w==g.Key)));
      Score raw=Measure(reference,result.Text,true),clean=Measure(reference,processed,true),orthographic=Measure(reference,processed,false);
      object[] fields={Path.GetFileName(sample.Audio),sample.Language,model,config,repetition,phase,Number(duration),Number(result.Seconds),Number(result.Seconds/duration),result.WorkerPeak.HasValue?Number(result.WorkerPeak.Value/1048576.0):"",Number(Process.GetCurrentProcess().PeakWorkingSet64/1048576.0),raw.Words,raw.Characters,raw.WordEdits,raw.CharacterEdits,Rate(raw.WordEdits,raw.Words),Rate(raw.CharacterEdits,raw.Characters),clean.WordEdits,clean.CharacterEdits,Rate(clean.WordEdits,clean.Words),Rate(clean.CharacterEdits,clean.Characters),Rate(orthographic.WordEdits,orthographic.Words),Rate(orthographic.CharacterEdits,orthographic.Characters),PunctuationF1(reference,processed),CriticalAgreement(reference,result.Text,sample.Critical),CriticalAgreement(reference,processed,sample.Critical),raw.FirstDeleted?"1":"0",raw.LastDeleted?"1":"0",expected.Length,got.Length,overlap,Measure(reference,medical,true).WordEdits,Number(result.FirstDraft)};
      writer.WriteLine(String.Join(",",fields.Select(Csv)));writer.Flush();
    }
    // TinySpeech emits draft callbacks only during push. Finish can revise the entire utterance.
    private sealed class DraftTrace {
      internal string Visible="";
      internal double First,Last;
      internal void Observe(string value,double seconds){
        if(String.IsNullOrWhiteSpace(value))return;
        if(Visible.Length==0)First=seconds;
        Visible=value;Last=seconds;
      }
    }
    private static async Task Run(string[] args,CancellationToken cancellation){
      if(args.Length!=7&&args.Length!=9)throw new ArgumentException("Expected manifest JSON, output directory, comma-separated model IDs, configurations, repeat count, timeout seconds and mode.");
      string folder=Path.GetFullPath(args[1]);Directory.CreateDirectory(folder);
      var samples=new JavaScriptSerializer().Deserialize<Sample[]>(File.ReadAllText(args[0],Encoding.UTF8));
      if(samples==null||samples.Length==0)throw new InvalidOperationException("Manifest is empty.");
      string[] models=args[2].Split(','),configs=args[3].Split(',');int repeats=Int32.Parse(args[4],Invariant),timeout=Int32.Parse(args[5],Invariant);
      int streamMs=args.Length==9?Int32.Parse(args[7],Invariant):100;
      bool measureDraft=args.Length==9&&args[8]=="both";
      if(args.Length==9&&!measureDraft&&args[8]!="final")throw new ArgumentException("Expected final or both.");
      if(streamMs!=100&&streamMs!=200&&streamMs!=500)throw new ArgumentException("Expected 100, 200 or 500 ms.");
      if((measureDraft||streamMs!=100)&&!configs.Contains("tiny-stream"))
        throw new ArgumentException("Draft measurement and stream cadence require tiny-stream.");
      if(repeats<1||timeout<1)throw new ArgumentException("Repeat count and timeout must be positive.");
      var allowed=new HashSet<string>(new[]{"tiny-stream","tiny-file","cli-greedy","cli-greedy-prompt","cli-beam5","cli-beam5-prompt","cli-beam5-neutral","cli-beam5-bilingual","warm-beam5","warm-none","warm-bilingual","warm-neutral","warm-example","warm-review"});
      foreach(string config in configs)if(!allowed.Contains(config))throw new ArgumentException("Unknown benchmark configuration.");
      foreach(string model in models){
        if(configs.Any(c=>c.StartsWith("tiny-")!=model.StartsWith("tiny")))throw new InvalidOperationException("Run TinyASR and Whisper matrices separately.");
        if(model=="offline-combined"){
          Require(configs.All(c=>c=="warm-example")&&samples.All(s=>s.Language=="fa"),"Combined requires warm-example and Persian input.");
          TinySpeech.Verify("lombalo.tzf");
        }
        if(model=="tiny-lombalo"){
          Require(samples.All(s=>s.Language=="fa"),"Lombalo is for Persian audio.");
          TinySpeech.Verify("lombalo.tzf");continue;
        }
        if(model=="tiny"||model=="tiny-pair")continue;
        string error=OfflineTranscriber.SetupError(model);if(error!=null)throw new InvalidOperationException(error);}
      foreach(var sample in samples){
        if(sample.Language!="fa"&&sample.Language!="en")throw new InvalidOperationException("Language must explicitly be fa or en.");
        if(!File.Exists(sample.Audio)||!File.Exists(sample.Reference))throw new FileNotFoundException("Manifest audio or reference is missing.");
        Duration(sample.Audio);string reference=File.ReadAllText(sample.Reference,Encoding.UTF8);
        if(Normalize(reference,true).Length==0)throw new InvalidOperationException("Reference must contain words.");
        CriticalAgreement(reference,reference,sample.Critical);
      }
      if(configs.Contains("warm-review")){
        Require(samples.All(s=>s.Language=="fa"&&Duration(s.Audio)<=45),"Use short Persian-led recordings for review.");
        Require(models.All(m=>m=="offline-persian"||m=="offline-bilingual"||m=="offline-conversation"),"Use a Persian or bilingual Whisper model for review.");
        TinySpeech.Verify("cmudict.dict");
        Require(OfflineTranscriber.SetupError(OfflineModels.All[0].Id,true)==null,"Install Large Turbo and its worker.");
      }
      if(args[6]=="validate"){Console.WriteLine("PASS: manifest, WAV formats, references, critical phrases and installed models validated. No recognition ran.");return;}
      if(args[6]!="run")throw new ArgumentException("Unknown benchmark mode.");
      string results=Path.Combine(folder,"accuracy.csv");if(File.Exists(results))throw new IOException("Choose a new output directory; accuracy.csv already exists.");
      using(var writer=new StreamWriter(results,false,new UTF8Encoding(true))){
        writer.WriteLine("sample,language,model,configuration,repetition,phase,audio_seconds,latency_seconds,rtf,worker_lifetime_peak_mib,benchmark_host_lifetime_peak_mib,reference_words,reference_characters,raw_word_edits,raw_character_edits,raw_wer,raw_cer,processed_word_edits,processed_character_edits,processed_wer,processed_cer,processed_orthographic_wer,processed_orthographic_cer,punctuation_bag_f1,raw_critical_recall,processed_critical_recall,first_reference_token_deleted,last_reference_token_deleted,latin_reference,latin_recognized,latin_shared,medical_word_edits,first_draft_compute_seconds");
        foreach(string model in models)foreach(string config in configs){
          WarmOffline.Stop();await WarmOffline.Released;
          if(config=="warm-review"){
            for(int rep=1;rep<=repeats;rep++){
              var first=new List<Measurement>();
              foreach(var item in samples){
                using(var limit=CancellationTokenSource.CreateLinkedTokenSource(cancellation)){
                  limit.CancelAfter(TimeSpan.FromSeconds(timeout));
                  first.Add(await Warm(item,model,"warm-example",limit.Token));
                }
              }
              WarmOffline.Stop();await WarmOffline.Released;
              for(int i=0;i<samples.Length;i++){
                var item=samples[i];var measured=first[i];
                using(var limit=CancellationTokenSource.CreateLinkedTokenSource(cancellation)){
                  limit.CancelAfter(TimeSpan.FromSeconds(timeout));
                  var aux=await Warm(new Sample{Audio=item.Audio,Language="en"},OfflineModels.All[0].Id,"warm-none",limit.Token);
                  string text=Normalize(measured.Text,true);
                  var matches=EnglishSpellings.Find(text,Normalize(aux.Text,true),limit.Token);
                  foreach(var m in matches.OrderByDescending(c=>c.Start))
                    text=text.Remove(m.Start,m.Length).Insert(m.Start,m.Options[0]);
                  measured.Text=text;measured.Seconds+=aux.Seconds;
                  Write(writer,item,model,config,rep,"simulation-accept-all",Duration(item.Audio),File.ReadAllText(item.Reference,Encoding.UTF8),measured);
                }
              }
            }
            continue;
          }
          using(var engine=model.StartsWith("tiny")?new TinySpeech(model=="tiny-lombalo"?"lombalo":model=="tiny-pair"?"en-fa":samples[0].Language=="en"?"en-ru-uk":"fa"):null){
          if(model=="tiny"&&samples.Any(s=>s.Language!=samples[0].Language))throw new InvalidOperationException("Run the dedicated packs by language.");
          int call=0;
          foreach(var sample in samples){string reference=File.ReadAllText(sample.Reference,Encoding.UTF8);double duration=Duration(sample.Audio);
            for(int repetition=1;repetition<=repeats;repetition++){
              cancellation.ThrowIfCancellationRequested();
              using(var timeoutToken=CancellationTokenSource.CreateLinkedTokenSource(cancellation)){
                timeoutToken.CancelAfter(TimeSpan.FromSeconds(timeout));
                bool warm=config.StartsWith("warm-",StringComparison.Ordinal);
                Measurement measured;
                if(engine!=null){
                  byte[] audio=File.ReadAllBytes(sample.Audio);
                  if(Encoding.ASCII.GetString(audio,36,4)!="data"||BitConverter.ToInt32(audio,40)!=audio.Length-44)throw new InvalidDataException("Use canonical PCM16 WAV for TinyASR.");
                  var trace=new DraftTrace();
                  int size=config=="tiny-stream"?streamMs*32:model=="tiny-lombalo"?TinySpeech.LombaloFileBytes:3200;
                  var clock=Stopwatch.StartNew();
                  var words=engine.Recognize(TinySpeech.Chunks(audio,44,size),sample.Language,config=="tiny-stream",
                    draft=>trace.Observe(draft,clock.Elapsed.TotalSeconds),"",timeoutToken.Token);
                  measured=new Measurement{Text=SpeechWord.Render(words),FirstDraft=trace.First,Seconds=clock.Elapsed.TotalSeconds};
                  if(measureDraft&&config=="tiny-stream")
                    Write(writer,sample,model,"tiny-draft",repetition,"before-finish-"+streamMs+"ms",duration,reference,
                      new Measurement{Text=trace.Visible,FirstDraft=trace.First,Seconds=trace.Last});
                }else measured=warm?await Warm(sample,model,config,timeoutToken.Token):await Cold(sample,model,config,folder,timeoutToken.Token);
                Write(writer,sample,model,config,repetition,engine!=null?(config=="tiny-stream"&&streamMs!=100?"native-reuse-"+streamMs+"ms":"native-reuse"):warm?(call==0?"warm-startup":"warm-reuse"):"fresh-cli-process",duration,reference,measured);call++;
                Console.WriteLine("Completed {0} / {1} / sample {2} / repeat {3}",model,config,call,repetition);
              }
            }
          }
        }
      }
      }
      Console.WriteLine("Metrics written: "+results);
    }
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    public static int Main(string[] args){
      using(var cancellation=new CancellationTokenSource()){
        ConsoleCancelEventHandler cancel=(sender,eventArgs)=>{eventArgs.Cancel=true;cancellation.Cancel();};Console.CancelKeyPress+=cancel;
        try{
          if(args.Length==1&&args[0]=="--self-test"){
            bool rejected=false;try{CriticalAgreement("15 mg","15 mg","5");}catch(InvalidOperationException){rejected=true;}Require(rejected,"Critical whole-token validation");
            MetricSelfTest();Console.WriteLine("PASS: benchmark metric and validation self-tests.");
          }else Run(args,cancellation.Token).GetAwaiter().GetResult();
          return 0;
        }catch(OperationCanceledException){Console.Error.WriteLine("Benchmark cancelled or timed out; completed rows remain in accuracy.csv.");return 2;}
        catch(Exception error){Console.Error.WriteLine("Benchmark failed: "+error.Message);return 1;}
        finally{Console.CancelKeyPress-=cancel;WarmOffline.Stop();WarmOffline.Released.GetAwaiter().GetResult();}
      }
    }
    private static void MetricSelfTest(){
      var draft=new DraftTrace();
      draft.Observe(" ",.1);
      Require(draft.First==0&&draft.Last==0&&draft.Visible==""&&Measure("one two","",true).WordEdits==2,"No visible words count as omissions");
      draft.Observe("one",.2);draft.Observe("one two",.5);draft.Observe("",.6);
      Require(draft.First==.2&&draft.Last==.5&&draft.Visible=="one two","First draft time and last nonempty preview");
      draft.Observe("سلام",.7);
      Require(draft.First==.2&&draft.Last==.7&&draft.Visible=="سلام","Revised draft replaces previous text");
      Require(Normalize("ي ك ۱۲٣، می‌روم",true)=="ی ک 123 می روم","Unicode normalization");
      Require(Normalize("می‌روم",false)!="می روم","Orthographic ZWNJ distinction");
      var missing=Measure("one two three","two three",true);Require(missing.WordEdits==1&&missing.FirstDeleted&&!missing.LastDeleted,"First token deletion alignment");
      var replaced=Measure("one two three","four two three",true);Require(replaced.WordEdits==1&&!replaced.FirstDeleted,"Substitution is not deletion");
      Require(Measure("one two three","one two",true).LastDeleted,"Last token deletion alignment");
      Require(Measure("a b","a x b",true).WordEdits==1,"Insertion edit count");
      Require(PunctuationF1("سلام، خوب؟","سلام، خوب")=="0.666667","Punctuation bag F1");
      Require(PunctuationF1("hello","hello")=="","No-punctuation is unmeasured");
      Require(CriticalAgreement("تب ندارد و تب ندارد","تب ندارد","ندارد")=="0.5","Repeated critical token count");
      Require(CriticalAgreement("1.5 mg","15 mg","1.5 mg")=="0","Decimal value preservation");
      Require(CriticalAgreement("-5 mg","5 mg","-5 mg")=="0","Signed value preservation");
      Require(CriticalAgreement("5%","5","5%")=="0","Percent preservation");
      Require(CriticalAgreement("15 mL","15 ml","15 mL")=="0","Critical unit case preservation");
    }
  }
}
