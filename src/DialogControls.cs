using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Ava {
  // Dialog controls retain the native roles, key handling, selection and accessibility tree.
  internal static partial class Ui {
    internal static Color Blend(Color a,Color b,float amount){
      return Color.FromArgb((int)(a.R+(b.R-a.R)*amount),(int)(a.G+(b.G-a.G)*amount),(int)(a.B+(b.B-a.B)*amount));
    }
    internal static void RoundedFill(Graphics g,RectangleF rect,float radius,Color top,Color bottom,Color outline){
      if(rect.Width<1||rect.Height<1)return;
      SmoothingMode mode=g.SmoothingMode;
      g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var path=Round(rect,radius)){
        if(top==bottom){
          using(var fill=new SolidBrush(top))g.FillPath(fill,path);
        }else{
          using(var fill=new LinearGradientBrush(rect,top,bottom,LinearGradientMode.Vertical))g.FillPath(fill,path);
        }
        if(!outline.IsEmpty)using(var pen=new Pen(outline))g.DrawPath(pen,path);
      }
      g.SmoothingMode=mode;
    }
    // Keep Edit controls as direct children so the page's tab and scroll order stays native.
    internal static void FrameText(Control parent,TextBox field){
      field.BorderStyle=BorderStyle.None;
      field.SetBounds(field.Left+9,field.Top+3,field.Width-18,field.Multiline?field.Height-6:field.Height);
      EventHandler refresh=(s,e)=>parent.Invalidate();
      field.GotFocus+=refresh;field.LostFocus+=refresh;field.VisibleChanged+=refresh;
      parent.Paint+=(s,e)=>{
        if(!field.Visible||field.IsDisposed)return;
        float scale=e.Graphics.DpiX/96f;
        var rect=new RectangleF(field.Left-9*scale,field.Top-5*scale,field.Width+18*scale,field.Height+10*scale);
        RoundedFill(e.Graphics,rect,8*scale,Canvas,Canvas,field.Focused?Link:Line);
      };
    }
    internal static void SectionIcon(Graphics g,int index,RectangleF area,Color color){
      var state=g.Save();
      g.SmoothingMode=SmoothingMode.AntiAlias;
      g.TranslateTransform(area.Left,area.Top);g.ScaleTransform(area.Width/24,area.Height/24);
      using(var line=new Pen(color,1.9f)){
        line.StartCap=line.EndCap=LineCap.Round;line.LineJoin=LineJoin.Round;
        switch(index){
          case 0:
            using(var path=Round(new RectangleF(8,2,8,13),4))g.DrawPath(line,path);
            g.DrawArc(line,4,3,16,16,0,180);g.DrawLine(line,12,19,12,22);g.DrawLine(line,9,22,15,22);break;
          case 1:
            for(int i=0;i<5;i++){
              int h=i==2?10:i==1?7:i==3?5:3;g.DrawLine(line,3.0f+i*4.5f,12-h,3.0f+i*4.5f,12+h);
            }break;
          case 2:
            using(var path=Round(new RectangleF(4,3,16,18),3))g.DrawPath(line,path);
            g.DrawLine(line,8,4,8,20);g.DrawLine(line,12,8,16,8);g.DrawLine(line,12,12,15,12);break;
          case 3:
            using(var path=Round(new RectangleF(1.5f,5,21,14),3))g.DrawPath(line,path);
            for(int y=9;y<14;y+=3)for(int x=6;x<20;x+=4)g.DrawLine(line,x,y,x+.2f,y);
            g.DrawLine(line,9,15,15,15);break;
          case 4:
            using(var path=Round(new RectangleF(4,2,16,20),3))g.DrawPath(line,path);
            g.DrawLine(line,8,8,16,8);g.DrawLine(line,8,12,16,12);g.DrawLine(line,8,16,12,16);break;
          case 5:
            g.DrawEllipse(line,3,3,18,18);
            using(var brush=new SolidBrush(color))g.FillPie(brush,3,3,18,18,-90,180);break;
          case 6:
            g.DrawLines(line,new Point[]{new Point(2,12),new Point(6,12),new Point(9,4),new Point(14,20),new Point(17,12),new Point(22,12)});break;
        }
      }
      g.Restore(state);
    }
    internal static void DialogHeader(Control parent,Label title,int icon){
      int start=title.Left;
      bool rtlPanel=Persian&&parent is Panel;
      int iconX=rtlPanel?title.Right-36:start;
      title.SetBounds(rtlPanel?start:start+47,title.Top,title.Width-47,title.Height);
      var mark=new DialogMark(icon){BackColor=parent.BackColor,Bounds=new Rectangle(iconX,title.Top,36,36)};
      parent.Controls.Add(mark);
      title.TextAlign=ContentAlignment.MiddleLeft;
      if(parent is Form)FrameDialog((Form)parent,title);
    }
  }

  internal sealed class DialogMark:Control {
    readonly int icon;
    internal DialogMark(int index){
      icon=index;TabStop=false;AccessibleRole=AccessibleRole.Graphic;DoubleBuffered=true;
    }
    protected override void OnPaint(PaintEventArgs e){
      var rect=new RectangleF(1,1,Width-2,Height-2);
      Ui.RoundedFill(e.Graphics,rect,Width*.31f,Ui.Contrast?Ui.Accent:Color.FromArgb(25,126,255),Ui.Accent,Color.Empty);
      rect.Inflate(-Width*.18f,-Height*.18f);
      if(icon==1){
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        RibbonInk.Mark(e.Graphics,rect,Ui.OnAccent);
      }else Ui.SectionIcon(e.Graphics,icon,rect,Ui.OnAccent);
    }
  }
  internal sealed class DialogButton:PillButton {}

  internal sealed class DialogChoice:ComboBox {
    internal DialogChoice(){
      DropDownStyle=ComboBoxStyle.DropDownList;
      if(Ui.Contrast)return;
      DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=24;
      SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
    }
    protected override void OnFontChanged(EventArgs e){
      base.OnFontChanged(e);
      if(!Ui.Contrast)ItemHeight=Math.Max(24,Font.Height+6);
    }
    protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    protected override void OnDrawItem(DrawItemEventArgs e){
      if(e.Index<0||e.Index>=Items.Count)return;
      bool selected=(e.State&DrawItemState.Selected)!=0;
      using(var brush=new SolidBrush(selected?Ui.Accent:Ui.Paper))e.Graphics.FillRectangle(brush,e.Bounds);
      var rect=e.Bounds;rect.Inflate(-6,0);
      PaintLabel(e.Graphics,GetItemText(Items[e.Index]),rect,selected?Ui.OnAccent:Ui.Ink);
      base.OnDrawItem(e);
    }
    void PaintLabel(Graphics g,string item,Rectangle bounds,Color ink){
      var align=RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left;
      TextRenderer.DrawText(g,item,Font,bounds,ink,align|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
    }
    protected override void OnPaint(PaintEventArgs e){
      if(Ui.Contrast){base.OnPaint(e);return;}
      var g=e.Graphics;g.Clear(Parent==null?Ui.Paper:Parent.BackColor);
      float scale=g.DpiX/96f;
      bool rtl=RightToLeft==RightToLeft.Yes;
      Ui.RoundedFill(g,new RectangleF(.5f,.5f,Width-1,Height-1),8*scale,Ui.Canvas,Ui.Canvas,Focused?Ui.Link:Ui.Line);
      int inset=(int)(10*scale),space=(int)(30*scale);
      PaintLabel(g,Text,new Rectangle(rtl?space:inset,0,Width-inset-space,Height),Enabled?Ui.Ink:Ui.Muted);
      float x=rtl?16*scale:Width-16*scale,y=Height/2f;
      var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
      using(var pen=new Pen(Enabled?Ui.Ink:Ui.Muted,1.6f*scale)){
        pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
        for(int i=-1;i<=1;i+=2){
          float edge=y+i*2*scale;
          g.DrawLines(pen,new[]{new PointF(x-3*scale,edge),new PointF(x,y+i*5*scale),new PointF(x+3*scale,edge)});
        }
      }
      g.Restore(state);
    }
  }

  internal sealed class DialogSwitch:CheckBox {
    readonly Motion position;
    internal DialogSwitch(){
      position=new Motion(this);
      CheckedChanged+=(s,e)=>position.To(Checked?1:0,175);
      VisibleChanged+=(s,e)=>position.Snap(Checked?1:0);
      if(Ui.Contrast)return;
      SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
      Cursor=Cursors.Hand;
    }
    protected override void OnPaint(PaintEventArgs e){
      if(Ui.Contrast){base.OnPaint(e);return;}
      var g=e.Graphics;
      bool rtl=RightToLeft==RightToLeft.Yes;
      float scale=Math.Min(g.DpiX/96f,Height/23f),height=19*scale,width=33*scale;
      float start=rtl?2:Width-width-2,y=(Height-height)/2;
      Color fill=Ui.Blend(Ui.Blend(Ui.Muted,Ui.Paper,.34f),Ui.Dark?Color.FromArgb(42,114,221):Ui.Accent,position.Value);
      if(!Enabled)fill=Ui.Blend(fill,BackColor,.53f);
      Ui.RoundedFill(g,new RectangleF(start,y,width,height),height/2,fill,fill,Color.Empty);
      float diameter=height-4*scale;
      float x=start+2*scale+(width-height)*(rtl?1-position.Value:position.Value);
      Ui.RoundedFill(g,new RectangleF(x,y+2*scale,diameter,diameter),diameter/2,Color.White,Color.White,Color.Empty);
      int gap=(int)(width+12*scale);
      var flags=rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left;
      var rect=new Rectangle(rtl?gap:0,0,Width-gap,Height);
      TextRenderer.DrawText(g,Text,Font,rect,Enabled?Ui.Ink:Ui.Muted,flags|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
      if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Ui.Link,BackColor);
    }
  }
}
