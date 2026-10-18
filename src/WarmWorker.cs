using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Principal;
using System.Threading.Tasks;

namespace Ava {
  internal sealed class WarmWorker {
    internal readonly string Model;
    internal readonly Uri Address;
    internal readonly int Id;
    private readonly Process process;
    private readonly ChildProcessJob job;
    internal bool Alive {get{try{return !process.HasExited;}catch(InvalidOperationException){return false;}}}
    internal WarmWorker(string model){
      using(var identity=WindowsIdentity.GetCurrent()){
        if(new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))throw new InvalidOperationException("Keep model warm is unavailable while Ava runs as administrator. Relaunch normally or turn this option off.");
      }
      Model=model;
      int port;var socket=new TcpListener(IPAddress.Loopback,0);
      try{socket.Start();port=((IPEndPoint)socket.LocalEndpoint).Port;}finally{socket.Stop();}
      string route="/ava-"+Guid.NewGuid().ToString("N")+Guid.NewGuid().ToString("N");
      Address=new Uri("http://127.0.0.1:"+port+route+"/");
      string engine=Path.Combine(Path.GetDirectoryName(OfflineTranscriber.EnginePath),"whisper-server.exe");
      if(!File.Exists(engine))throw new InvalidOperationException("Warm offline worker is missing. Disable Keep model warm or restore the complete runtime folder.");
      var start=new ProcessStartInfo {FileName=engine,WorkingDirectory=Path.GetDirectoryName(engine),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
      start.Arguments="-m "+OfflineTranscriber.Quote(OfflineTranscriber.ModelPath(model))+" -t 4 -bo 5 -bs 5 -nlp --host 127.0.0.1 --port "+port+" --request-path "+route+" --public "+OfflineTranscriber.Quote(Path.Combine(Path.GetDirectoryName(engine),"ava-no-public-files"));
      process=new Process {StartInfo=start};
      try{
        process.Start();Id=process.Id;job=new ChildProcessJob(process);
        // Drain and discard diagnostics; never keep audio/text/prompt logs.
        process.BeginOutputReadLine();process.BeginErrorReadLine();
        try{process.PriorityClass=ProcessPriorityClass.BelowNormal;}catch(InvalidOperationException){}
      }catch{try{if(!process.HasExited)process.Kill();}catch(InvalidOperationException){}process.Dispose();if(job!=null)job.Dispose();throw;}
    }
    internal Task Stop(){
      job.Dispose();
      return Task.Run(()=>{try{process.WaitForExit(3000);}finally{process.Dispose();}});
    }
  }
}
