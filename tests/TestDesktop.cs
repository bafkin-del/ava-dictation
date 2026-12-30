using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  // Only for the in-process transport. Do not accept unrelated interactive
  // typing, IME composition or clipboard content during a long public-audio run.
  // Normal desktop tests still use a standard TextBox.
  internal sealed class IsolatedDestination : TextBox {
    internal IsolatedDestination(){ShortcutsEnabled=false;ImeMode=ImeMode.Disable;}
    protected override void OnKeyDown(KeyEventArgs e){e.SuppressKeyPress=true;}
    protected override void OnKeyPress(KeyPressEventArgs e){e.Handled=true;}
    protected override void WndProc(ref Message m){
      if(m.Msg==0x0302||m.Msg==0x0300||m.Msg==0x0303||m.Msg==0x0304)return;
      base.WndProc(ref m);
    }
  }

  internal static class TestDesktop {
    // A long-running test may lose Windows' permission to activate a window.
    // Synthetic Alt is only used by test fixtures; production never does this.
    internal static async Task Focus(Form host,TextBox box){
      host.Activate();box.Focus();box.Clear();await Task.Delay(150);
      if(!Native.IsolatedTest&&Native.GetForegroundWindow()!=host.Handle){
        var keys=new[]{Native.Key(0x12,false),Native.Key(0x12,true)};
        Native.SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(Native.Input)));
        Native.SetForegroundWindow(host.Handle);host.Activate();box.Focus();await Task.Delay(150);
      }
      // Two consistent snapshots of the intended control, not just any editable field.
      for(int i=0;i<20;i++){
        var a=Native.Capture();await Task.Delay(40);
        if(a.Window==host.Handle&&a.Focus==box.Handle&&box.Focused&&Native.Matches(a))return;
      }
      throw new InvalidOperationException("Test field could not obtain stable foreground focus.");
    }
  }
}
