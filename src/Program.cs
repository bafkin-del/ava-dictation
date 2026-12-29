using System;
using System.Threading;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace Ava {
  internal static class Program {
    internal static readonly string ClassicPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Ava.Classic.exe");
    internal static bool VerifiedClassic(string path){
      try{
        using(var file=File.OpenRead(path))using(var sha=SHA256.Create())
          return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")=="28495DB576FDB78CDDFED1216037DDE5DF3F5D032955FFC1375A89F262818A0F";
      }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    [STAThread] private static void Main(string[] args) {
      if(args.Length==3&&args[0]=="--speech-worker"){Environment.ExitCode=TinySpeech.Worker(args[1],args[2]=="live");return;}
      Native.SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
      Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
      Application.ThreadException+=(s,e)=>{
        if(args.Length>1&&args[0]=="--self-test-fixture"){
          System.IO.File.AppendAllText(args[1],"FAIL: "+e.Exception+Environment.NewLine);Environment.Exit(1);
        }
        MessageBox.Show("Ava could not complete that action. Restart if needed.\n"+e.Exception.Message,"Ava");};
      if(args.Length>0 && (args[0]=="--self-test"||args[0]=="--self-test-fixture")){SelfTest.Run(args.Length>1?args[1]:"qa.txt",args[0]=="--self-test-fixture");return;}
      bool created;using(var mutex=new Mutex(true,@"Local\AvaPersianDictation",out created)) {
        if(!created){MessageBox.Show("Ava is already running. Look for its floating toolbar or tray icon.","Ava");return;}
        bool qa=args.Length>0 && args[0]=="--qa";
        bool previous=false;
        using(var window=new FloatingForm(qa,qa?new Transcriber(new TestHandler()):null)){
          Application.Run(window);previous=window.StartClassic;
        }
        mutex.ReleaseMutex();
        if(previous){
          try{
            if(!VerifiedClassic(ClassicPath))throw new IOException();
            using(Process.Start(new ProcessStartInfo(ClassicPath){WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory,UseShellExecute=false})){}
          }catch(Exception error){
            if(!(error is IOException||error is System.ComponentModel.Win32Exception))throw;
            MessageBox.Show(Ui.T("The previous build could not open. Restart Ava.exe to return.","نسخهٔ قبلی باز نشد. آوا را دوباره اجرا کنید."),"Ava");
          }
        }
      }
    }
  }
}
