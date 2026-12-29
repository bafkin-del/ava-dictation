using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;

namespace Ava {
  // A slow or crashed detector must never delay waveIn or hide the original detector.
  internal sealed class SileroGate : IDisposable {
    readonly BlockingCollection<byte[]> packets=new BlockingCollection<byte[]>(10);
    readonly CancellationTokenSource stop=new CancellationTokenSource();
    internal readonly Task Worker;
    volatile int state=-1;
    int ended;
    long last;
    internal bool? Speech {
      get{
        int observation=state;
        if(observation<0||stop.IsCancellationRequested||Volatile.Read(ref ended)!=0||
           Stopwatch.GetTimestamp()-Interlocked.Read(ref last)>Stopwatch.Frequency*3/4)return null;
        return observation!=0;
      }
    }
    internal SileroGate(){Worker=Task.Run((Action)Run);}
    internal void Offer(byte[] data){
      if(Volatile.Read(ref ended)!=0||stop.IsCancellationRequested)return;
      if(!packets.TryAdd(data)&&Interlocked.Exchange(ref ended,1)==0)
        ThreadPool.QueueUserWorkItem(_=>stop.Cancel());
    }
    void Run(){
      try{
        TinySpeech.Verify("silero_vad.onnx");
        string path=TinySpeech.Verify("ava-vad.exe");
        var info=new ProcessStartInfo(path){WorkingDirectory=TinySpeech.Folder,CreateNoWindow=true,UseShellExecute=false,
          RedirectStandardInput=true,RedirectStandardOutput=true};
        stop.Token.ThrowIfCancellationRequested();
        using(var process=Process.Start(info)){
          Action end=()=>{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}};
          try{
            using(var job=new ChildProcessJob(process))
            using(stop.Token.Register(end))
            using(var input=new BinaryWriter(process.StandardInput.BaseStream)){
              foreach(var pcm in packets.GetConsumingEnumerable(stop.Token)){
                input.Write(pcm.Length);input.Write(pcm);input.Flush();
                int value=process.StandardOutput.BaseStream.ReadByte();
                if(value!=0&&value!=1)return;
                Interlocked.Exchange(ref last,Stopwatch.GetTimestamp());
                state=value;
              }
            }
          }finally{end();}
        }
      }catch(Exception){/* Fall back to the in-process detector. */}
      finally{state=-1;stop.Cancel();}
    }
    public void Dispose(){Interlocked.Exchange(ref ended,1);stop.Cancel();}
  }
}
