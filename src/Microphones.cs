using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Ava {
  internal sealed class Microphone {
    internal uint Number;
    internal string Key,Name;
    public override string ToString(){return Name;}
  }
  internal static class Microphones {
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] private struct Capabilities {
      public ushort Manufacturer,Product;
      public uint Version;
      [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Name;
      public uint Formats;
      public ushort Channels,Reserved;
    }
    [DllImport("winmm.dll")] private static extern uint waveInGetNumDevs();
    [DllImport("winmm.dll",CharSet=CharSet.Unicode,EntryPoint="waveInGetDevCapsW")] private static extern uint GetCapabilities(UIntPtr device,out Capabilities value,uint size);
    internal static Microphone[] All(){
      var devices=new List<Microphone>();devices.Add(new Microphone {Number=UInt32.MaxValue,Key="",Name="Windows default"});
      uint count=waveInGetNumDevs();
      for(uint i=0;i<count;i++){
        Capabilities value;if(GetCapabilities(new UIntPtr(i),out value,(uint)Marshal.SizeOf(typeof(Capabilities)))!=0)continue;
        devices.Add(new Microphone {Number=i,Key=value.Manufacturer+":"+value.Product+":"+value.Name,Name=value.Name});
      }
      return devices.ToArray();
    }
    internal static uint Resolve(string key){
      if(String.IsNullOrEmpty(key))return UInt32.MaxValue;
      Microphone selected=null;
      foreach(var device in All())if(device.Key==key){
        if(selected!=null)throw new InvalidOperationException("Two microphones have the same name. Choose Windows default and select your microphone in Windows sound settings.");
        selected=device;
      }
      if(selected==null)throw new InvalidOperationException("Your selected microphone is unavailable. Reconnect it or choose another microphone in Settings.");
      return selected.Number;
    }
  }
}
