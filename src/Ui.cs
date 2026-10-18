using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Ava {
  internal enum DictationState { Idle, Listening, Working, Cancelling, Ready, Inserted, Error, Setup, Waiting }
  internal static class Ui {
    internal static readonly Color Paper=Color.White, Canvas=Color.FromArgb(248,249,247), Ink=Color.FromArgb(32,43,39),
      Muted=Color.FromArgb(100,113,105), Line=Color.FromArgb(220,226,219), Accent=Color.FromArgb(37,99,235),
      Hover=Color.FromArgb(29,78,216), Wash=Color.FromArgb(239,246,255), Error=Color.FromArgb(163,51,51);
    internal static GraphicsPath Round(RectangleF bounds,float radius) {
      float d=Math.Min(radius*2,Math.Min(bounds.Width,bounds.Height));var path=new GraphicsPath();
      path.AddArc(bounds.X,bounds.Y,d,d,180,90);path.AddArc(bounds.Right-d,bounds.Y,d,d,270,90);
      path.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90);path.AddArc(bounds.X,bounds.Bottom-d,d,d,90,90);path.CloseFigure();return path;
    }
    internal static void Shape(Form form,float radius) {
      if(form.Width<2||form.Height<2)return;
      using(var path=Round(new RectangleF(2,2,form.Width-4,form.Height-4),Math.Max(1,radius-2))) {
        Region previous=form.Region;form.Region=new Region(path);if(previous!=null)previous.Dispose();
      }
    }
    internal static void Surface(Graphics graphics,Size size,float radius) {
      graphics.SmoothingMode=SmoothingMode.AntiAlias;
      using(var path=Round(new RectangleF(.5f,.5f,size.Width-1,size.Height-1),radius))
      using(var pen=new Pen(Line))using(var brush=new SolidBrush(Paper)){graphics.FillPath(brush,path);graphics.DrawPath(pen,path);}
    }
    internal static PillButton Action(string text,int x,int y,int width,int height,bool primary=false) {
      return new PillButton{Text=text,Location=new Point(x,y),Size=new Size(width,height),Primary=primary};
    }
  }
  internal sealed class PillButton : Button {
    internal bool Primary, Circle, Selected;
    private bool hovered,pressed;
    internal PillButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Ui.Paper;ForeColor=Ui.Ink;Cursor=Cursors.Hand;TabStop=true;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
    protected override void OnMouseEnter(EventArgs e){hovered=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hovered=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
    protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
    protected override void OnPaint(PaintEventArgs e){
      e.Graphics.Clear(BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
      Color fill=Primary?(pressed||hovered?Ui.Hover:Ui.Accent):hovered||Selected?Ui.Wash:Ui.Paper;
      Color ink=Primary?Color.White:Ui.Ink;
      if(!Enabled){fill=Ui.Canvas;ink=Ui.Muted;}
      var bounds=new RectangleF(1,1,Width-2,Height-2);
      using(var path=Ui.Round(bounds,Circle?Height/2f:8))using(var brush=new SolidBrush(fill)){e.Graphics.FillPath(brush,path);}
      if(Focused&&ShowFocusCues)using(var path=Ui.Round(new RectangleF(3,3,Width-6,Height-6),Circle?Height/2f:6))using(var pen=new Pen(Primary?Color.White:Ui.Accent,2)){e.Graphics.DrawPath(pen,path);}
      TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(0,pressed?1:0,Width,Height),ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.HidePrefix);
    }
  }
  internal sealed class SignalView : Control {
    private float target,shown;
    private readonly Timer animation=new Timer {Interval=30};
    internal bool Processing;
    internal float Level{get{return target;}set{if(value!=target){target=value;if(!animation.Enabled)animation.Start();}}}
    internal SignalView(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);BackColor=Ui.Paper;AccessibleRole=AccessibleRole.None;TabStop=false;animation.Tick+=(s,e)=>Animate();}
    private void Animate(){
      if(IsDisposed||Disposing){animation.Stop();return;}
      float delta=target-shown;
      if(Math.Abs(delta)<0.005f){shown=target;animation.Stop();}
      else shown+=delta*(delta>0?0.5f:0.15f);
      Invalidate();
    }
    protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e){
      e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
      using(var brush=new SolidBrush(Ui.Accent)){
        if(Processing){for(int i=0;i<3;i++)e.Graphics.FillEllipse(brush,8+i*14,Height/2-2,4,4);return;}
        for(int i=0;i<9;i++){float factor=.35f+.65f*(float)Math.Pow(Math.Sin((i+1)*1.73),2);float h=3+Math.Max(0,Math.Min(1,shown))*factor*(Height-4);using(var path=Ui.Round(new RectangleF(i*6,(Height-h)/2,3,h),1.5f))e.Graphics.FillPath(brush,path);}
      }
    }
  }
}
