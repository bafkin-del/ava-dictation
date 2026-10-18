using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Ava {
  // Closing this handle (including on an Ava crash) kills the owned worker.
  internal sealed class ChildProcessJob : IDisposable {
    [StructLayout(LayoutKind.Sequential)] private struct Basic {
      public long ProcessTime,JobTime;public uint Flags;public UIntPtr Minimum,Maximum;
      public uint Active;public UIntPtr Affinity;public uint Priority,Scheduling;
    }
    [StructLayout(LayoutKind.Sequential)] private struct Counters {public ulong A,B,C,D,E,F;}
    [StructLayout(LayoutKind.Sequential)] private struct Limits {
      public Basic Basic;public Counters Io;public UIntPtr ProcessMemory,JobMemory,PeakProcess,PeakJob;
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern SafeFileHandle CreateJobObject(IntPtr attributes,string name);
    [DllImport("kernel32.dll",SetLastError=true)] private static extern bool SetInformationJobObject(SafeFileHandle job,int information,ref Limits limits,uint size);
    [DllImport("kernel32.dll",SetLastError=true)] private static extern bool AssignProcessToJobObject(SafeFileHandle job,IntPtr process);
    private readonly SafeFileHandle handle;
    internal ChildProcessJob(Process process){
      handle=CreateJobObject(IntPtr.Zero,null);
      try{
        var limits=new Limits {Basic=new Basic {Flags=0x2000}};
        if(handle.IsInvalid||!SetInformationJobObject(handle,9,ref limits,(uint)Marshal.SizeOf(typeof(Limits)))||!AssignProcessToJobObject(handle,process.Handle))throw new Win32Exception(Marshal.GetLastWin32Error(),"Could not isolate the warm offline worker.");
      }catch{handle.Dispose();throw;}
    }
    public void Dispose(){handle.Dispose();}
  }
}
