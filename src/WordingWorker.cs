using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace Ava {
  // One short local-only check per click. No listener, shell, prompt file or text in argv.
  internal static class WordingWorker {
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetNamedPipeClientProcessId(SafePipeHandle handle,out uint id);
    static string DirectoryPath {
      get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvaDictation",WordingPackage.Version);}
    }
    internal static bool Installed {
      get{return File.Exists(Path.Combine(DirectoryPath,"llama-completion.exe"))&&File.Exists(Path.Combine(DirectoryPath,"qwen35.gguf"));}
    }
    internal static void Verify(string root,CancellationToken cancel,List<FileStream> locks){
      var folder=new DirectoryInfo(root);
      if(!folder.Exists||(folder.Attributes&FileAttributes.ReparsePoint)!=0||(folder.Parent.Attributes&FileAttributes.ReparsePoint)!=0||
         folder.GetFileSystemInfos().Length!=WordingPackage.Digests.Count)throw new InvalidDataException();
      var buffer=new byte[1024*1024];
      foreach(var kv in WordingPackage.Digests){
        cancel.ThrowIfCancellationRequested();
        string path=Path.Combine(root,kv.Key);
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
        var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,buffer.Length,FileOptions.SequentialScan);
        locks.Add(input);
        using(var hash=SHA256.Create()){
          int size;
          while((size=input.Read(buffer,0,buffer.Length))>0){
            cancel.ThrowIfCancellationRequested();
            hash.TransformBlock(buffer,0,size,null,0);
          }
          hash.TransformFinalBlock(buffer,0,0);
          if(!String.Equals(kv.Value,BitConverter.ToString(hash.Hash).Replace("-",""),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        }
      }
    }
    internal static List<Suggestion> Check(string text,CancellationToken token){
      token.ThrowIfCancellationRequested();
      string input=WordingCheck.Input(text);
      if(input=="")throw new ArgumentException();
      var locks=new List<FileStream>();
      try{
        string root=DirectoryPath;
        Verify(root,token,locks);
        token.ThrowIfCancellationRequested();
        string response=Infer(root,input,token);
        token.ThrowIfCancellationRequested();
        return WordingCheck.Find(text,response);
      }finally{foreach(var file in locks)file.Dispose();}
    }
    static string Infer(string root,string input,CancellationToken cancel){
      string name="ava-wording-"+Guid.NewGuid().ToString("N");
      byte[] bytes=Encoding.UTF8.GetBytes(WordingPackage.Prompt(input));
      if(bytes.Length>8192)throw new InvalidDataException();
      var psi=new ProcessStartInfo(Path.Combine(root,"llama-completion.exe")){
        Arguments=@"--offline -m qwen35.gguf -ngl 99 -t 5 -c 2048 -n "+Math.Min(220,48+6*input.Split(' ').Length)+
          @" --simple-io --no-warmup --no-escape --no-conversation --no-display-prompt --temp 0 --seed 8781 --no-perf --color off -f \\.\pipe\"+name,
        UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root,RedirectStandardInput=true,
        RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=new UTF8Encoding(false,true)
      };
      foreach(string k in psi.EnvironmentVariables.Keys.Cast<string>().ToArray())
        if(k.StartsWith("LLAMA_",StringComparison.OrdinalIgnoreCase)||k.StartsWith("GGML_",StringComparison.OrdinalIgnoreCase)||
           k.StartsWith("HF_",StringComparison.OrdinalIgnoreCase)||k.StartsWith("VK_",StringComparison.OrdinalIgnoreCase))
          psi.EnvironmentVariables.Remove(k);
      psi.EnvironmentVariables["PATH"]=Environment.SystemDirectory;
      using(var pipe=new NamedPipeServerStream(name,PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,0,16384))
      using(var process=new Process{StartInfo=psi})
      using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
        timeout.CancelAfter(90000);
        cancel.ThrowIfCancellationRequested();
        process.Start();
        try{
          using(var job=new ChildProcessJob(process))
          using(timeout.Token.Register(()=>Kill(process))){
            process.StandardInput.Close();
            var output=process.StandardOutput.ReadToEndAsync();
            process.ErrorDataReceived+=(s,e)=>{};
            process.BeginErrorReadLine();
            var wait=pipe.BeginWaitForConnection(null,null);
            using(var signal=wait.AsyncWaitHandle){
              while(!signal.WaitOne(100)){
                cancel.ThrowIfCancellationRequested();
                if(process.HasExited||timeout.IsCancellationRequested)throw new IOException();
              }
              pipe.EndWaitForConnection(wait);
            }
            uint client;
            if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out client)||client!=(uint)process.Id||process.HasExited)throw new IOException();
            pipe.Write(bytes,0,bytes.Length);
            pipe.Close();
            process.WaitForExit();
            cancel.ThrowIfCancellationRequested();
            if(process.ExitCode!=0||timeout.IsCancellationRequested)throw new IOException();
            string result=output.GetAwaiter().GetResult().Trim();
            const string stop="[end of text]";
            if(!result.EndsWith(stop,StringComparison.Ordinal))throw new InvalidDataException();
            return result.Substring(0,result.Length-stop.Length).Trim();
          }
        }finally{Kill(process);}
      }
    }
    static void Kill(Process process){
      try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
    }
  }
}
