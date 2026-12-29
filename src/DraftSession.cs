using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace Ava {
  // A separate pipe pair per utterance makes stale events unable to reach a new draft.
  internal sealed class DraftSession : IDisposable {
    readonly BlockingCollection<byte[]> queue=new BlockingCollection<byte[]>(32);
    private int aborted;
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    readonly Task<List<SpeechWord>> completion;
    readonly string hint;
    internal readonly bool English,Lombalo;
    private volatile string latest="";
    internal string Latest {get{return latest;}}
    internal bool Failed {get{return completion.IsCompleted&&completion.Result==null;}}
    // Conversation can use the installed Persian specialist for the preview. Keep the
    // comparison route on the original engine so both review choices stay unchanged.
    internal static bool UseLombaloPreview(string model,bool english,bool compare,string packFolder){
      return !english&&(OfflineModels.CpuPersian(model)||(OfflineModels.Conversation(model)&&!compare&&
        File.Exists(Path.Combine(packFolder,"lombalo.tzf"))));
    }
    internal DraftSession(bool english,string vocabulary,bool stream,bool lombalo=false){
      Lombalo=lombalo&&!english;
      English=english;hint=vocabulary??"";if(hint.Length>500)hint=hint.Substring(0,500);
      completion=Task.Run(()=>Run(stream));
    }
    private List<SpeechWord> Run(bool stream){
      try{
        string app=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Ava.exe");
        var info=new ProcessStartInfo(app,"--speech-worker "+(English?"en":Lombalo?"fa-lombalo":"fa")+" "+(stream?"live":"file")){
          UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,
          WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory};
        stop.Token.ThrowIfCancellationRequested();
        using(var process=Process.Start(info)){
          Action kill=()=>{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}};
          try{
            using(var job=new ChildProcessJob(process))
            using(stop.Token.Register(kill))
            using(var reader=new BinaryReader(process.StandardOutput.BaseStream)){
              var send=Task.Run(()=>{
                try{
                  using(var writer=new BinaryWriter(process.StandardInput.BaseStream)){
                    writer.Write(hint);
                    foreach(var chunk in queue.GetConsumingEnumerable(stop.Token)){
                      writer.Write(chunk.Length);writer.Write(chunk);writer.Flush();
                    }
                    writer.Write(0);
                  }
                }catch(Exception){kill();}
              });
              while(!reader.ReadBoolean())latest=reader.ReadString();
              var result=new JavaScriptSerializer().Deserialize<List<SpeechWord>>(reader.ReadString());
              if(!send.Wait(3000)||!process.WaitForExit(3000)||process.ExitCode!=0)return null;
              return result;
            }
          }finally{kill();}
        }
      }catch(Exception){return null;}
      finally{stop.Cancel();}
    }
    internal void Offer(byte[] chunk){
      if(chunk.Length==0||aborted!=0||stop.IsCancellationRequested)return;
      try{if(!queue.TryAdd(chunk))Abort();}catch(InvalidOperationException){}
    }
    // Never block a capture callback, including on process teardown.
    private void Abort(){if(Interlocked.Exchange(ref aborted,1)!=0)return;ThreadPool.QueueUserWorkItem(_=>stop.Cancel());}
    internal Task<List<SpeechWord>> Finish(){
      if(!queue.IsAddingCompleted)queue.CompleteAdding();
      if(!stop.IsCancellationRequested)stop.CancelAfter(30000);
      return completion;
    }
    internal static async Task<List<SpeechWord>> FileResult(byte[] wav,bool english,string context,CancellationToken cancel,bool lombalo=false){
      using(var session=new DraftSession(english,context,false,lombalo))
      using(cancel.Register(session.Dispose)){
        return await Task.Run(async()=>{
          try{
            foreach(var chunk in TinySpeech.Chunks(wav,44,lombalo?TinySpeech.LombaloFileBytes:32000)){
              cancel.ThrowIfCancellationRequested();
              if(!session.queue.TryAdd(chunk,30000,session.stop.Token))return null;
            }
            return await session.Finish().ConfigureAwait(false);
          }catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();return null;}
        }).ConfigureAwait(false);
      }
    }
    public void Dispose(){stop.Cancel();}
  }
}
