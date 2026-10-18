using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  // Miniature of the pill toolbar: a white circle with the same blue action
  // button and glyphs as the pill record button, at 64 px. Rendered through
  // a layered window at double resolution and downscaled, so the circular
  // edge stays smooth on any background. Idle opacity is 0.6 and eases to 1
  // while voice or work is active. Click toggles recording, drag moves it,
  // right-click opens Settings / Full toolbar / Exit. Global shortcuts keep
  // working because the hidden pill still owns its handle and hotkeys.
  internal sealed class MiniForm : Form {
    [StructLayout(LayoutKind.Sequential)] private struct Point2{public int X,Y;}
    [StructLayout(LayoutKind.Sequential)] private struct Size2{public int Width,Height;}
    [StructLayout(LayoutKind.Sequential,Pack=1)] private struct Blend{public byte Op,Flags,Alpha,Format;}
    [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dcDst,ref Point2 dst,ref Size2 size,IntPtr dcSrc,ref Point2 src,int key,ref Blend blend,int flags);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    private const int ULW_ALPHA=2;
    private readonly FloatingForm owner;
    private readonly Timer refresh=new Timer {Interval=150};
    private readonly ToolTip tip=new ToolTip();
    private readonly ContextMenuStrip menu;
    private readonly Font glyph=new Font("Segoe MDL2 Assets",22);
    private readonly StringFormat centered=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
    private Point drag,origin;
    private bool moving,dragged;
    private double fade=0.7;
    private Bitmap cachedFace;
    private int paintedState=-1,paintedSide=-1,paintedAlpha=-1;
    private Point paintedLocation;
    private string previousTip;
    internal int LayeredPaintCount {get;private set;}
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x08080000;return cp;}}
    internal MiniForm(FloatingForm owner){
      this.owner=owner;
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;Font=new Font("Segoe UI",9);
      Text="Ava mini";ClientSize=new Size(76,76);MinimumSize=new Size(76,76);FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;BackColor=Ui.Paper;
      SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
      menu=new ContextMenuStrip{Font=new Font("Segoe UI",10)};
      menu.Items.Add("Settings",null,(s,e)=>owner.OpenSettings());
      menu.Items.Add("Full toolbar",null,(s,e)=>owner.SetMini(false));
      menu.Items.Add("Exit Ava",null,(s,e)=>owner.Close());
      ContextMenuStrip=menu;
      MouseDown+=DragDown;MouseMove+=DragMove;MouseUp+=DragUp;
      Click+=async(s,e)=>{if(!dragged)await owner.Toggle();};
      refresh.Tick+=(s,e)=>RefreshNow();
      SetCircleRegion();
    }
    internal void ShowMini(){
      var area=Screen.FromPoint(owner.Location).WorkingArea;
      Location=new Point(Math.Max(area.Left,Math.Min(owner.Left,area.Right-Width)),Math.Max(area.Top,Math.Min(owner.Top,area.Bottom-Height)));
      fade=0.7;Show();RefreshNow();refresh.Start();
    }
    internal void HideMini(){refresh.Stop();Hide();}
    private void SetCircleRegion(){
      float d=Math.Min(Width,Height);if(d<8)return;
      using(var path=new GraphicsPath()){path.AddEllipse(0,0,d,d);Region=new Region(path);}
    }
    private void DragDown(object s,MouseEventArgs e){if(e.Button==MouseButtons.Left){drag=Cursor.Position;origin=Location;moving=true;dragged=false;}}
    private void DragMove(object s,MouseEventArgs e){if(moving&&e.Button==MouseButtons.Left){if(Math.Abs(Cursor.Position.X-drag.X)+Math.Abs(Cursor.Position.Y-drag.Y)>4)dragged=true;Location=new Point(origin.X+Cursor.Position.X-drag.X,origin.Y+Cursor.Position.Y-drag.Y);}}
    private void DragUp(object s,MouseEventArgs e){moving=false;Constrain();}
    private void Constrain(){var area=Screen.FromControl(this).WorkingArea;Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));}
    private void RefreshNow(){
      if(IsDisposed||Disposing||owner==null||owner.IsDisposed)return;
      bool talking=owner.VoiceActive||owner.IsBusy;
      double target=talking?1.0:0.7;
      fade+=(target-fade)*0.3;if(Math.Abs(target-fade)<0.02)fade=target;
      bool recording=owner.IsRecording;
      string state=recording?(talking?"Listening to you":"Listening"):(owner.IsBusy?"Transcribing":(owner.State==DictationState.Ready||owner.State==DictationState.Inserted)?"Ready":"Click to dictate");
      if(state!=previousTip){previousTip=state;tip.SetToolTip(this,state+". Right-click for settings.");AccessibleName="Ava microphone. "+state;}
      int appearance=owner.IsBusy?2:recording?1:0,side=Math.Min(Width,Height),alpha=(int)Math.Round(fade*255);
      if(IsHandleCreated&&(appearance!=paintedState||side!=paintedSide||alpha!=paintedAlpha||Location!=paintedLocation))PaintLayered(appearance,side,alpha);
    }
    private void DrawFace(Graphics graphics){
      bool recording=owner!=null&&!owner.IsDisposed&&owner.IsRecording;
      bool busy=owner!=null&&!owner.IsDisposed&&owner.IsBusy;
      float d=Math.Min(Width,Height);
      graphics.SmoothingMode=SmoothingMode.AntiAlias;graphics.PixelOffsetMode=PixelOffsetMode.HighQuality;graphics.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
      using(var back=new SolidBrush(busy?Ui.Wash:Ui.Paper))using(var edge=new Pen(Ui.Line))using(var path=Ui.Round(new RectangleF(1.5f,1.5f,d-3,d-3),(d-3)/2f)){graphics.FillPath(back,path);graphics.DrawPath(edge,path);}
      float inner=48f,x=(Width-inner)/2f,y=(Height-inner)/2f;
      using(var fill=new SolidBrush(recording?Ui.Hover:Ui.Accent))using(var path=Ui.Round(new RectangleF(x,y,inner,inner),inner/2f))graphics.FillPath(fill,path);
      using(var ink=new SolidBrush(Color.White))graphics.DrawString(Char.ConvertFromUtf32(recording?0xe71a:busy?0xe711:0xe720),glyph,ink,new RectangleF(x,y,inner,inner),centered);
      if(recording)using(var lift=new SolidBrush(Color.FromArgb(26,255,255,255)))using(var path=Ui.Round(new RectangleF(1.5f,1.5f,d-3,d-3),(d-3)/2f))graphics.FillPath(lift,path);
    }
    private void PaintLayered(int appearance,int side,int alpha){
      if(side<8)return;
      if(cachedFace==null||appearance!=paintedState||side!=paintedSide){
        if(cachedFace!=null)cachedFace.Dispose();cachedFace=new Bitmap(side,side,PixelFormat.Format32bppArgb);
        using(var big=new Bitmap(side*3,side*3,PixelFormat.Format32bppArgb)){
          using(var bigGraphics=Graphics.FromImage(big)){bigGraphics.Clear(Color.Transparent);bigGraphics.ScaleTransform(3f,3f);DrawFace(bigGraphics);}
          using(var smallGraphics=Graphics.FromImage(cachedFace)){smallGraphics.InterpolationMode=InterpolationMode.HighQualityBicubic;smallGraphics.PixelOffsetMode=PixelOffsetMode.HighQuality;smallGraphics.Clear(Color.Transparent);smallGraphics.DrawImage(big,0,0,side,side);}
        }
      }
        IntPtr screen=GetDC(IntPtr.Zero),memory=CreateCompatibleDC(screen),bitmap=cachedFace.GetHbitmap(Color.FromArgb(0)),previous=IntPtr.Zero;
        try{
          previous=SelectObject(memory,bitmap);
          var dst=new Point2{X=Left,Y=Top};var size=new Size2{Width=side,Height=side};var src=new Point2{X=0,Y=0};var blend=new Blend{Op=0,Flags=0,Alpha=(byte)alpha,Format=1};
          if(UpdateLayeredWindow(Handle,screen,ref dst,ref size,memory,ref src,0,ref blend,ULW_ALPHA)){paintedState=appearance;paintedSide=side;paintedAlpha=alpha;paintedLocation=Location;LayeredPaintCount++;}
          SelectObject(memory,previous);
        }finally{DeleteObject(bitmap);DeleteDC(memory);ReleaseDC(IntPtr.Zero,screen);}
    }
    protected override void OnShown(EventArgs e){base.OnShown(e);SetCircleRegion();Constrain();}
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);SetCircleRegion();}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);DrawFace(e.Graphics);}
    protected override void Dispose(bool disposing){if(disposing){refresh.Dispose();glyph.Dispose();centered.Dispose();tip.Dispose();menu.Dispose();if(cachedFace!=null){cachedFace.Dispose();cachedFace=null;}}base.Dispose(disposing);}
  }
}
