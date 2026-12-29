using System;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace Ava {
  internal enum OfflinePromptStyle { Current,None,NeutralPersian,BilingualLatinPreserving,MixedExample }
  internal static class OfflineTranscriber {
    internal static string EnginePath {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","whisper","whisper-cli.exe");}}
    internal static string ModelPath(string model){var selected=OfflineModels.Find(model);return selected==null?null:Path.Combine(OfflineModels.CpuPersian(model)?TinySpeech.Folder:Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"models"),selected.FileName);}
    internal static string WorkerPath {get{return Path.Combine(Path.GetDirectoryName(EnginePath),"whisper-server.exe");}}
    internal static bool Available(string path){return !String.IsNullOrEmpty(path)&&File.Exists(path)&&new FileInfo(path).Length>0;}
    internal static string SetupError(string model,bool warm=false) {
      if(model=="offline-combined"){
        string missing=SetupError("offline-lombalo");if(missing!=null)return missing;
      }
      if(OfflineModels.CpuPersian(model)){
        if(!Available(ModelPath(model))||!Available(Path.Combine(TinySpeech.Folder,"tinyasr.dll"))||!Available(Path.Combine(TinySpeech.Folder,"silero_vad.onnx")))
          return "Lombalo speech files are missing. Restore runtime/tinyasr or choose another model.";
        return null;
      }
      if(warm&&!Available(WorkerPath))return "Warm worker is missing. Turn off Keep model warm or restore whisper-server.exe.";
      if(!Available(EnginePath))return "Offline engine missing. Run AvaSetup again or restore runtime/whisper.";
      string path=ModelPath(model);if(!Available(path))return "Offline model missing. Choose an installed model or run AvaSetup again.";
      return null;
    }
    internal static async Task<string> Run(byte[] wav,string model,string vocabulary,CancellationToken token,bool englishOnly=false,List<string> marks=null,Action<ConfidenceText> confidence=null,OfflinePromptStyle style=OfflinePromptStyle.Current) {
      string error=SetupError(model);if(error!=null)throw new InvalidOperationException(error);
      token.ThrowIfCancellationRequested();
      string folder=Path.Combine(Path.GetTempPath(),"Ava-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
      try {
        string input=Path.Combine(folder,"recording.wav"),output=Path.Combine(folder,"transcript");File.WriteAllBytes(input,wav);
        string prompt=Prompt(vocabulary,englishOnly,style);
        // The Windows CLI's char** argv uses the system code page. Its response
        // file reader accepts UTF-8, preserving Persian hints without ANSI loss.
        string arguments=Path.Combine(folder,"arguments.txt");
        var args=new List<string>{"-m",ModelPath(model),"-f",input,"-of",output,"-otxt","-ojf","-l",englishOnly?"en":"fa","-t","4","-np"};
        if(prompt.Length!=0){args.Add("--prompt");args.Add(prompt);}
        File.WriteAllLines(arguments,args,new UTF8Encoding(false));
        var start=new ProcessStartInfo {FileName=EnginePath,WorkingDirectory=Path.GetDirectoryName(EnginePath),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        start.Arguments=Quote("@"+arguments);
        using(var process=new Process {StartInfo=start}) {
          process.Start();
          try{process.PriorityClass=ProcessPriorityClass.BelowNormal;}catch(InvalidOperationException){}
          Task<string> stdout=process.StandardOutput.ReadToEndAsync(),stderr=process.StandardError.ReadToEndAsync();
          using(var deadline=CancellationTokenSource.CreateLinkedTokenSource(token)){
            deadline.CancelAfter(TimeSpan.FromMinutes(5));
            using(deadline.Token.Register(()=>{
              try{if(!process.HasExited)process.Kill();}
              catch(InvalidOperationException){}
              catch(System.ComponentModel.Win32Exception){}
            })){
              while(!await Task.Run(()=>process.WaitForExit(500))){
                if(deadline.IsCancellationRequested&&!await Task.Run(()=>process.WaitForExit(3000)))
                  throw new InvalidOperationException("Offline worker could not stop. Close whisper-cli before retrying.");
              }
              await Task.WhenAll(stdout,stderr);
              token.ThrowIfCancellationRequested();
              if(deadline.IsCancellationRequested)throw new TimeoutException("Offline recognition exceeded five minutes. Try Small or a shorter recording.");
            }
          }
          if(process.ExitCode!=0)throw new InvalidOperationException("Offline transcription failed. Check the local runtime/model files and available memory. Your recording is kept for retry.");
          string file=output+".txt";if(!File.Exists(file))throw new InvalidOperationException("Offline engine returned no transcript. Your recording is kept for retry.");
          string transcript=File.ReadAllText(file,Encoding.UTF8).Trim();
          var words=new List<ConfidenceWord>();
          string jsonFile=output+".json";if(File.Exists(jsonFile))words=ReadWords(File.ReadAllText(jsonFile,Encoding.UTF8));
          token.ThrowIfCancellationRequested();PublishConfidence(transcript,words,marks,confidence);
          return transcript;
        }
      } finally {Directory.Delete(folder,true);}
    }
    internal static string LanguageFlag(bool englishOnly){return englishOnly?"-l en":"-l fa";}
    // The Persian instruction closes the prompt so it stays the most recent
    // context; the vocabulary hint is bounded (PersianText.BoundHint) so the
    // long Latin medical/abbreviation blocks cannot dominate the decode and
    // the whole prompt stays within 600 characters.
    internal static string Prompt(string vocabulary,bool englishOnly){return Prompt(vocabulary,englishOnly,OfflinePromptStyle.Current);}
    internal static string Prompt(string vocabulary,bool englishOnly,OfflinePromptStyle style){
      if(style==OfflinePromptStyle.None)return "";
      string instruction=englishOnly?"Transcribe the following English audio verbatim.":"این گفتار فارسی است. آن را دقیق و کامل با خط فارسی بنویس.";
      if(!englishOnly&&style==OfflinePromptStyle.NeutralPersian)instruction="گفتار را دقیق و کامل بنویس. ترجمه نکن.";
      if(!englishOnly&&style==OfflinePromptStyle.BilingualLatinPreserving)instruction="گفتار فارسی و انگلیسی را دقیق بنویس. واژه‌های انگلیسی را با حروف لاتین حفظ کن. ترجمه نکن.";
      if(!englishOnly&&style==OfflinePromptStyle.MixedExample)instruction="برای پروژه یه meeting گذاشتم که version جدید رو با هم review کنیم. The conversation is in Persian and English. اسم فایل رو توی folder بنویس و روی save بزن.";
      string hint=PersianText.BoundHint(vocabulary,englishOnly?600-instruction.Length-9:Math.Min(300,600-instruction.Length-9));
      return String.IsNullOrWhiteSpace(hint)?instruction:"واژگان: "+hint+" "+instruction;
    }
    internal static List<string> ParseMarks(string json){return PlainMarks(ReadWords(json));}
    internal static ConfidenceText ParseConfidence(string json,string text){return ConfidenceText.FromWords(text,ReadWords(json));}
    private static List<ConfidenceWord> ReadWords(string json){
      var words=new List<ConfidenceWord>();
      try{
        var root=new JavaScriptSerializer {MaxJsonLength=4*1024*1024}.Deserialize<Dictionary<string,object>>(json);object transcription;
        if(root==null||!root.TryGetValue("transcription",out transcription)||!(transcription is ArrayList))return words;
        foreach(object segment in (ArrayList)transcription){
          var item=segment as Dictionary<string,object>;object tokens;
          if(item==null||!item.TryGetValue("tokens",out tokens)||!(tokens is ArrayList))return new List<ConfidenceWord>();
          ReadTokenWords((ArrayList)tokens,"text","p",words);
        }
      }catch(ArgumentException){words.Clear();}catch(InvalidOperationException){words.Clear();}
      return words;
    }
    private static List<string> PlainMarks(List<ConfidenceWord> words){
      var marks=new List<string>();
      foreach(var word in words)if(word.Uncertain&&word.Text.Length>=2&&marks.Count<12&&!marks.Contains(word.Text))marks.Add(word.Text);
      return marks;
    }
    internal static void PublishConfidence(string text,List<ConfidenceWord> words,List<string> marks,Action<ConfidenceText> confidence){
      if(marks!=null){marks.Clear();marks.AddRange(PlainMarks(words));}
      if(confidence!=null)confidence(ConfidenceText.FromWords(text,words));
    }
    internal static void AddTokenMarks(ArrayList tokens,string textKey,string probabilityKey,List<string> marks){
      var words=new List<ConfidenceWord>();ReadTokenWords(tokens,textKey,probabilityKey,words);
      foreach(string word in PlainMarks(words))if(marks.Count<12&&!marks.Contains(word))marks.Add(word);
    }
    internal static void ReadTokenWords(ArrayList tokens,string textKey,string probabilityKey,List<ConfidenceWord> words){
      var word=new StringBuilder();double minimum=1;bool reliable=true;
      Action flush=()=>{
        string value=PersianText.Tidy(word.ToString()).Trim('\'','\u2019','-','\u200c');
        if(value.Length>0)words.Add(new ConfidenceWord{Text=value,Uncertain=reliable&&minimum<0.6});
        word.Clear();minimum=1;reliable=true;
      };
      foreach(object token in tokens){
        var entry=token as Dictionary<string,object>;object text,probability;
        if(entry==null||!entry.TryGetValue(textKey,out text)||!(text is string)){flush();continue;}
        string raw=(string)text;
        if(raw.StartsWith("[_",StringComparison.Ordinal)||raw.StartsWith("<|",StringComparison.Ordinal)){flush();continue;}
        double p=1;bool known=entry.TryGetValue(probabilityKey,out probability)&&TryProbability(probability,out p);
        foreach(char character in raw){
          UnicodeCategory category=Char.GetUnicodeCategory(character);
          bool lexical=Char.IsLetterOrDigit(character)||category==UnicodeCategory.NonSpacingMark||category==UnicodeCategory.SpacingCombiningMark||character=='_';
          if(lexical){word.Append(character);minimum=Math.Min(minimum,p);reliable&=known;}
          else if(character=='\u200c'||character=='\''||character=='\u2019'||character=='-'){if(word.Length>0)word.Append(character);}
          else flush();
        }
      }
      flush();
    }
    private static bool TryProbability(object value,out double probability){
      probability=1;
      if(!(value is double||value is decimal||value is int||value is long))return false;
      probability=Convert.ToDouble(value,CultureInfo.InvariantCulture);
      return !Double.IsNaN(probability)&&!Double.IsInfinity(probability)&&probability>=0&&probability<=1;
    }
    internal static string Quote(string value) {
      const char slash=(char)92,quote=(char)34;var text=new StringBuilder();text.Append(quote);int slashes=0;
      foreach(char character in value) {
        if(character==slash){slashes++;continue;}
        if(character==quote){text.Append(slash,slashes*2+1);text.Append(character);slashes=0;continue;}
        text.Append(slash,slashes);slashes=0;text.Append(character);
      }
      text.Append(slash,slashes*2);return text.Append(quote).ToString();
    }
  }
}
