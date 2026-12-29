using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Ava {
  internal sealed class SmoothEdges : NativeWindow, IDisposable {
    private readonly Form owner;
    private readonly Func<float> radius;
    internal SmoothEdges(Form form,Func<float> cornerRadius) {
      owner=form;radius=cornerRadius;
      CreateHandle(new CreateParams {Style=unchecked((int)0x80000000),ExStyle=0x080800a8,Parent=form.Handle});
      owner.LocationChanged+=Changed;owner.SizeChanged+=Changed;owner.VisibleChanged+=Changed;owner.FormClosed+=Closed;
      Render();
    }
    private void Changed(object sender,EventArgs e){Render();}
    private void Closed(object sender,FormClosedEventArgs e){Dispose();}
    internal void RefreshBorder(){Render();}
    private void Render() {
      if(Handle==IntPtr.Zero)return;
      if(!owner.Visible||owner.WindowState==FormWindowState.Minimized){ShowWindow(Handle,0);return;}
      using(var bitmap=CreatePerimeter(owner.Size,radius())) {
        IntPtr screen=GetDC(IntPtr.Zero),memory=CreateCompatibleDC(screen),image=bitmap.GetHbitmap(Color.FromArgb(0)),previous=IntPtr.Zero;
        try {
          previous=SelectObject(memory,image);var location=new Point(owner.Left,owner.Top);var origin=Point.Empty;var size=owner.Size;
          var blend=new Blend {Operation=0,Flags=0,Alpha=255,Format=1};
          if(!UpdateLayeredWindow(Handle,screen,ref location,ref size,memory,ref origin,0,ref blend,2))throw new Win32Exception(Marshal.GetLastWin32Error());
          Native.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x53);
        } finally {if(previous!=IntPtr.Zero)SelectObject(memory,previous);DeleteObject(image);DeleteDC(memory);ReleaseDC(IntPtr.Zero,screen);}
      }
    }
    internal static Bitmap CreatePerimeter(Size size,float radius) {
      var bitmap=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
      using(var graphics=Graphics.FromImage(bitmap)) {
        graphics.Clear(Color.Transparent);Ui.Surface(graphics,size,radius);
        graphics.CompositingMode=CompositingMode.SourceCopy;
        using(var inside=Ui.Round(new RectangleF(4,4,size.Width-8,size.Height-8),Math.Max(1,radius-4)))
        using(var clear=new SolidBrush(Color.Transparent))graphics.FillPath(clear,inside);
      }
      return bitmap;
    }
    protected override void WndProc(ref Message message) {
      if(message.Msg==0x84){message.Result=new IntPtr(-1);return;}
      if(message.Msg==0x21){message.Result=new IntPtr(3);return;}
      base.WndProc(ref message);
    }
    public void Dispose() {
      owner.LocationChanged-=Changed;owner.SizeChanged-=Changed;owner.VisibleChanged-=Changed;owner.FormClosed-=Closed;
      if(Handle!=IntPtr.Zero)DestroyHandle();
    }
    [StructLayout(LayoutKind.Sequential,Pack=1)] private struct Blend {public byte Operation,Flags,Alpha,Format;}
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("user32.dll",SetLastError=true)] private static extern bool UpdateLayeredWindow(IntPtr window,IntPtr destination,ref Point location,ref Size size,IntPtr source,ref Point origin,uint key,ref Blend blend,uint flags);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
  }
}
