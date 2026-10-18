using System;
using System.Threading;
using System.Windows.Forms;

namespace Ava {
  internal static class Program {
    [STAThread] private static void Main(string[] args) {
      Native.SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
      Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
      Application.ThreadException+=(s,e)=>MessageBox.Show("Ava could not complete that action. Restart if needed.\n"+e.Exception.Message,"Ava");
      if(args.Length>0 && args[0]=="--self-test"){SelfTest.Run(args.Length>1?args[1]:"qa.txt");return;}
      bool created;using(var mutex=new Mutex(true,@"Local\AvaPersianDictation",out created)) {
        if(!created){MessageBox.Show("Ava is already running. Look for its floating toolbar or tray icon.","Ava");return;}
        bool qa=args.Length>0 && args[0]=="--qa";
        Application.Run(new FloatingForm(qa,qa?new Transcriber(new TestHandler()):null));
      }
    }
  }
}
