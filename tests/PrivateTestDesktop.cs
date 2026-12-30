#if AVA_WARM_FIXTURE
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace Ava {
  // A CPU decode can take longer than a user leaves any foreground field active.
  // Create a non-input desktop just for this test thread. Never switch desktops.
  internal static class PrivateTestDesktop {
    const uint ReadObjects=1,CreateWindow=2,WriteObjects=128;
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,uint flags,uint access,IntPtr attributes);
    [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desktop);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);

    internal static void Run(Action test){
      var desktop=CreateDesktop("AvaTests-"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,
        ReadObjects|CreateWindow|WriteObjects,IntPtr.Zero);
      if(desktop==IntPtr.Zero)throw new Win32Exception();
      try{
        Exception failure=null;
        var thread=new Thread(()=>{
          try{
            if(!SetThreadDesktop(desktop))throw new Win32Exception();
            test();
          }catch(Exception error){failure=error;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(failure!=null)throw new InvalidOperationException("Private desktop test failed.",failure);
      }finally{CloseDesktop(desktop);}
    }
  }
}
#endif
