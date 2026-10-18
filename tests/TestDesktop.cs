using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class TestDesktop {
    // A long-running test may lose Windows' permission to activate a window.
    // Synthetic Alt is only used by test fixtures; production never does this.
    internal static async Task Focus(Form host,TextBox box){
      host.Activate();box.Focus();box.Clear();await Task.Delay(150);
      if(Native.GetForegroundWindow()!=host.Handle){
        var keys=new[]{Native.Key(0x12,false),Native.Key(0x12,true)};
        Native.SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(Native.Input)));
        Native.SetForegroundWindow(host.Handle);host.Activate();box.Focus();await Task.Delay(150);
      }
      RegressionTests.Require(Native.GetForegroundWindow()==host.Handle&&Native.Capture().Editable,"Isolated test field could not obtain foreground focus.");
    }
  }
}
