using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Ava {
  internal static partial class Ui {
    // Use the existing page heading for dragging, keeping the whole client area.
    // High contrast uses system captions, borders and native buttons.
    internal static void FrameDialog(Form window,Label title){
      if(Contrast||window.FormBorderStyle!=FormBorderStyle.FixedDialog)return;
      Size client=window.ClientSize;
      window.FormBorderStyle=FormBorderStyle.None;
      window.ClientSize=client;
      var close=new CloseNoteButton{
        AccessibleName=T("Close","بستن"),TabStop=true,TabIndex=1000,
        Anchor=AnchorStyles.Top|AnchorStyles.Right,BackColor=window.BackColor,
        Bounds=new Rectangle(client.Width-52,title.Top+(title.Height-32)/2,32,32)
      };
      title.Width=Math.Min(title.Width,close.Left-title.Left-8);
      title.AutoEllipsis=true;
      close.Click+=(s,e)=>window.Close();
      window.Controls.Add(close);
      close.BringToFront();
      Point mouse=Point.Empty,origin=Point.Empty;
      foreach(Control grip in new Control[]{title,window}){
        grip.MouseDown+=(s,e)=>{
          if(e.Button!=MouseButtons.Left)return;
          mouse=Cursor.Position;origin=window.Location;grip.Capture=true;
        };
        grip.MouseMove+=(s,e)=>{
          if(!grip.Capture||e.Button!=MouseButtons.Left)return;
          var p=Cursor.Position;
          window.Location=new Point(origin.X+p.X-mouse.X,origin.Y+p.Y-mouse.Y);
        };
        grip.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left)grip.Capture=false;};
      }
      window.SizeChanged+=(s,e)=>Shape(window,Math.Max(8f,window.Width*20f/client.Width));
      window.Shown+=(s,e)=>Shape(window,Math.Max(8f,window.Width*20f/client.Width));
      window.Paint+=(s,e)=>{
        float radius=Math.Max(8f,window.Width*20f/client.Width);
        var rect=new RectangleF(2.5f,2.5f,window.Width-5,window.Height-5);
        if(rect.Width<4||rect.Height<4)return;
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Round(rect,radius-2))
        using(var edge=new Pen(Line))g.DrawPath(edge,path);
      };
    }
  }

  internal sealed class CloseNoteButton : Button {
    readonly PressFeedback touch;
    internal CloseNoteButton(){
      FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
      SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
      Cursor=Cursors.Hand;touch=new PressFeedback(this);
    }
    protected override void OnPaint(PaintEventArgs e){
      var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
      float c=Width/2f,scale=Width/32f;
      float d=(12f-(Ui.Reduced?0:touch.Depth))*scale;
      using(var b=new SolidBrush(Color.FromArgb((int)(20+18*touch.Hover+20*touch.Depth),Ui.Ink)))
        g.FillEllipse(b,c-d,c-d,2*d,2*d);
      using(var p=new Pen(Ui.Ink,1.55f*scale){StartCap=LineCap.Round,EndCap=LineCap.Round}){
        float h=4*scale;g.DrawLine(p,c-h,c-h,c+h,c+h);g.DrawLine(p,c-h,c+h,c+h,c-h);
      }
      if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Ui.Ink,BackColor);
    }
  }

  internal sealed class ModeChoice : RadioButton {
    readonly Motion dot;
    internal ModeChoice(){
      dot=new Motion(this);
      if(Ui.Contrast)return;
      SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
      Cursor=Cursors.Hand;
      CheckedChanged+=(s,e)=>dot.To(Checked?1:0,130);
      VisibleChanged+=(s,e)=>dot.Snap(Checked?1:0);
    }
    protected override void OnPaint(PaintEventArgs e){
      if(Ui.Contrast){base.OnPaint(e);return;}
      var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
      bool rtl=RightToLeft==RightToLeft.Yes;
      float scale=g.DpiX/96f,r=8*scale,cx=rtl?Width-r-2:r+2,cy=Height*.5f;
      using(var p=new Pen(Enabled&&Checked?Ui.Link:Ui.Muted,1.4f*scale))
        g.DrawEllipse(p,cx-r,cy-r,r*2,r*2);
      if(dot.Value>0){
        float d=r*.64f*dot.Value;
        using(var b=new SolidBrush(Enabled?Ui.Link:Ui.Muted))g.FillEllipse(b,cx-d,cy-d,2*d,2*d);
      }
      int gap=(int)(27*scale);
      var bounds=new Rectangle(rtl?0:gap,0,Width-gap,Height);
      var flags=rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left;
      TextRenderer.DrawText(g,Text,Font,bounds,Enabled?Ui.Ink:Ui.Muted,flags|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
      if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Ui.Link,BackColor);
    }
  }
}
