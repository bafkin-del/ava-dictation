using System;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Ava {
  internal static class OfflineTranscriber {
    internal static string EnginePath {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","whisper","whisper-cli.exe");}}
    internal static string ModelPath(string model){var selected=OfflineModels.Find(model);return selected==null?null:Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"models",selected.FileName);}
    internal static string SetupError(string model) {
      if(!File.Exists(EnginePath))return "Offline engine is missing. Extract the complete Ava folder, including runtime and models.";
      string path=ModelPath(model);if(path==null||!File.Exists(path))return "Offline model is missing. Choose an installed model or restore the models folder.";
      return null;
    }
    internal static async Task<string> Run(byte[] wav,string model,string vocabulary,CancellationToken token,bool englishOnly=false,List<string> marks=null) {
      string error=SetupError(model);if(error!=null)throw new InvalidOperationException(error);
      token.ThrowIfCancellationRequested();
      string folder=Path.Combine(Path.GetTempPath(),"Ava-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
      try {
        string input=Path.Combine(folder,"recording.wav"),output=Path.Combine(folder,"transcript");File.WriteAllBytes(input,wav);
        string prompt=Prompt(vocabulary,englishOnly);
        // The Windows CLI's char** argv uses the system code page. Its response
        // file reader accepts UTF-8, preserving Persian hints without ANSI loss.
        string arguments=Path.Combine(folder,"arguments.txt");
        File.WriteAllLines(arguments,new[]{"-m",ModelPath(model),"-f",input,"-of",output,"-otxt","-oj","-l",englishOnly?"en":"fa","-t","4","-np","--prompt",prompt},new UTF8Encoding(false));
        var start=new ProcessStartInfo {FileName=EnginePath,WorkingDirectory=Path.GetDirectoryName(EnginePath),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        start.Arguments=Quote("@"+arguments);
        using(var process=new Process {StartInfo=start}) {
          process.Start();
          try{process.PriorityClass=ProcessPriorityClass.BelowNormal;}catch(InvalidOperationException){}
          Task<string> stdout=process.StandardOutput.ReadToEndAsync(),stderr=process.StandardError.ReadToEndAsync();
          using(token.Register(()=>{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}})) {
            await Task.Run(()=>process.WaitForExit());await Task.WhenAll(stdout,stderr);token.ThrowIfCancellationRequested();
          }
          if(process.ExitCode!=0)throw new InvalidOperationException("Offline transcription failed. Check the local runtime/model files and available GPU memory. Your recording is kept for retry.");
          string file=output+".txt";if(!File.Exists(file))throw new InvalidOperationException("Offline engine returned no transcript. Your recording is kept for retry.");
          string transcript=File.ReadAllText(file,Encoding.UTF8).Trim();
          if(marks!=null){marks.Clear();try{string jsonFile=output+".json";if(File.Exists(jsonFile))marks.AddRange(ParseMarks(File.ReadAllText(jsonFile,Encoding.UTF8)));}catch(Exception){marks.Clear();}}
          return transcript;
        }
      } finally {Directory.Delete(folder,true);}
    }
    internal static string LanguageFlag(bool englishOnly){return englishOnly?"-l en":"-l fa";}
    internal static string Prompt(string vocabulary,bool englishOnly){
      string prompt=englishOnly?"Transcribe the following English audio verbatim.":"این گفتار فارسی است. آن را دقیق و کامل با خط فارسی بنویس.";
      return String.IsNullOrWhiteSpace(vocabulary)?prompt:prompt+" واژگان: "+vocabulary.Replace('\r',' ').Replace('\n',' ');
    }
    internal static List<string> ParseMarks(string json){
      var marks=new List<string>();
      try{
        var root=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json);
        object transcription;
        if(root==null||!root.TryGetValue("transcription",out transcription)||!(transcription is ArrayList))return marks;
        foreach(object segment in (ArrayList)transcription){
          var item=segment as Dictionary<string,object>;if(item==null)continue;
          object tokens;if(!item.TryGetValue("tokens",out tokens)||!(tokens is ArrayList))continue;
          foreach(object token in (ArrayList)tokens){
            var entry=token as Dictionary<string,object>;if(entry==null)continue;
            object text,prob;if(!entry.TryGetValue("text",out text)||!(text is string))continue;
            string word=((string)text).Trim();
            double p=1;if(entry.TryGetValue("p",out prob)){try{p=Convert.ToDouble(prob);}catch(Exception){p=1;}}
            if(word.Length>=2&&p<0.6&&marks.Count<12&&!marks.Contains(word))marks.Add(word);
          }
        }
      }catch(Exception){}
      return marks;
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
