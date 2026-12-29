using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Ava {
  // The floating controls keep their own dark surface over both light and dark
  // documents. Windows contrast colours always take precedence.
  internal static class RibbonInk {
    internal static Color Ink {get{return Ui.Contrast?Ui.Ink:Color.White;}}
    internal static Color Secondary {get{return Ui.Contrast?Ui.Ink:Color.FromArgb(188,214,245);}}
    internal static Color Cyan {get{return Ui.Contrast?Ui.Link:Color.FromArgb(124,239,255);}}
    internal static Color Danger {get{return Ui.Contrast?Ui.Ink:Color.FromArgb(255,176,185);}}
    internal static void Surface(Graphics g,Size size,float radius,bool note){
      if(Ui.Contrast){Ui.Surface(g,size,radius);return;}
      if(size.Width<2||size.Height<2)return;
      g.SmoothingMode=SmoothingMode.AntiAlias;
      var box=new RectangleF(.5f,.5f,size.Width-1,size.Height-1);
      using(var path=Ui.Round(box,radius))
      using(var fill=new LinearGradientBrush(box,note?Color.FromArgb(39,81,133):Color.FromArgb(18,53,98),
          note?Color.FromArgb(16,45,87):Color.FromArgb(5,19,44),90f))
      using(var edge=new LinearGradientBrush(box,Color.FromArgb(157,209,255),Color.FromArgb(44,81,132),90f))
      using(var pen=new Pen(edge,Math.Max(1f,size.Height/55f))){
        g.FillPath(fill,path);g.DrawPath(pen,path);
      }
    }
    internal static void Accent(Graphics g,RectangleF bounds,float radius,bool live,bool hover,bool pressed){
      using(var path=Ui.Round(bounds,radius)){
        if(Ui.Contrast){
          using(var b=new SolidBrush(Ui.Accent))g.FillPath(b,path);
          return;
        }
        var top=live?Color.FromArgb(239,58,87):Color.FromArgb(8,124,255);
        var bottom=live?Color.FromArgb(179,18,55):Color.FromArgb(3,77,222);
        using(var fill=new LinearGradientBrush(bounds,top,bottom,90f))g.FillPath(fill,path);
        if(hover||pressed)using(var wash=new SolidBrush(pressed?Color.FromArgb(55,0,8,42):Color.FromArgb(27,255,255,255)))g.FillPath(wash,path);
        using(var p=new Pen(Color.FromArgb(98,168,228,255)))g.DrawPath(p,path);
      }
    }
    internal static void Microphone(Graphics g,RectangleF bounds,bool stop,bool cancel){
      var state=g.Save();
      g.TranslateTransform(bounds.Left,bounds.Top);g.ScaleTransform(bounds.Width/44f,bounds.Height/44f);
      Color color=Ui.Contrast?Ui.OnAccent:Color.White;
      using(var pen=new Pen(color,2.1f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
        if(cancel){g.DrawLine(pen,16,16,28,28);g.DrawLine(pen,16,28,28,16);}
        else if(stop){
          using(var b=new SolidBrush(color))using(var square=Ui.Round(new RectangleF(14,14,16,16),4))g.FillPath(b,square);
        }else{
          using(var mic=Ui.Round(new RectangleF(17.5f,10,9,16),4.5f))g.DrawPath(pen,mic);
          g.DrawArc(pen,13,13,18,18,0,180);
          g.DrawLine(pen,22,31,22,35);g.DrawLine(pen,18,35,26,35);
        }
      }
      g.Restore(state);
    }
    // A small optical master for the detached wave and stem in the wordmark.
    internal static void Mark(Graphics g,RectangleF box,Color color){
      var state=g.Save();
      g.TranslateTransform(box.Left,box.Top);g.ScaleTransform(box.Width/24f,box.Height/24f);
      using(var brush=new SolidBrush(color))
      using(var path=new GraphicsPath())
      using(var stem=Ui.Round(new RectangleF(8.7f,9,6.6f,14.4f),3.3f)){
        path.AddBezier(.7f,7,9,-7,14,10,23.3f,1);
        path.AddBezier(23.3f,1,16,15,10,-.5f,.7f,7);
        g.FillPath(brush,path);g.FillPath(brush,stem);
      }
      g.Restore(state);
    }
  }

  internal enum RibbonPart {Record,Brand,Language,Action,Menu,Copy,Transcript}
  internal sealed class RibbonButton : Button {
    internal readonly RibbonPart Part;
    internal bool Selected,Live,Cancelling,Success,InsertAction;
    private bool over,down;
    private void Caption(Graphics g,Rectangle bounds,Color ink,bool rtl,bool center){
      var state=g.Save();
      g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
      using(var brush=new SolidBrush(ink))
      using(var format=new StringFormat(StringFormatFlags.NoWrap|(rtl?StringFormatFlags.DirectionRightToLeft:0))){
        format.LineAlignment=StringAlignment.Center;
        format.Alignment=center?StringAlignment.Center:StringAlignment.Near;
        format.Trimming=StringTrimming.EllipsisCharacter;
        g.DrawString(Text,Font,brush,bounds,format);
      }
      g.Restore(state);
    }
    internal RibbonButton(RibbonPart part,string text,float pts){
      Part=part;
      SetStyle(ControlStyles.UserPaint|ControlStyles.SupportsTransparentBackColor|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
      FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
      Font=new Font("Segoe UI",pts,FontStyle.Bold);BackColor=Color.Transparent;ForeColor=RibbonInk.Ink;
      Text=text;UseMnemonic=false;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.PushButton;
    }
    protected override void OnMouseEnter(EventArgs e){over=true;base.OnMouseEnter(e);Invalidate();}
    protected override void OnMouseLeave(EventArgs e){over=down=false;base.OnMouseLeave(e);Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){down=true;base.OnMouseDown(e);Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
    protected override void OnMouseCaptureChanged(EventArgs e){down=false;base.OnMouseCaptureChanged(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
      if(Width<4||Height<4)return;
      var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
      // ButtonBase suppresses WM_ERASEBKGND. Composite the exact parent
      // coordinates explicitly, including the language track behind the button.
      if(Parent!=null){
        var background=g.Save();
        g.TranslateTransform(-Left,-Top);
        var bar=Parent as FloatingForm;
        if(bar!=null)bar.PaintRibbon(g);
        else RibbonInk.Surface(g,Parent.ClientSize,Parent.Height/2f,true);
        g.Restore(background);
      }
      var box=new RectangleF(1,1,Width-2,Height-2);
      bool hover=over&&Enabled;
      bool primary=Part==RibbonPart.Record||Part==RibbonPart.Action||Part==RibbonPart.Language&&Selected;
      Color ink=primary&&Ui.Contrast?Ui.OnAccent:RibbonInk.Ink;
      var textBox=ClientRectangle;
      float s=Height/40f;
      if(primary){
        RibbonInk.Accent(g,box,Part==RibbonPart.Language?Height*.25f:Height/2f,Live,hover,down);
      }else if(hover||down){
        using(var path=Ui.Round(box,Part==RibbonPart.Language?Height*.25f:Height/2f))
        using(var brush=new SolidBrush(Ui.Contrast?Ui.Accent:Color.FromArgb(down?48:24,255,255,255)))g.FillPath(brush,path);
        if(Ui.Contrast)ink=Ui.OnAccent;
      }
      if(!Enabled&&!primary)ink=RibbonInk.Secondary;
      if(Part==RibbonPart.Record){
        RibbonInk.Microphone(g,box,Live,Cancelling);
      }else if(Part==RibbonPart.Brand){
        bool full=Width>Height*1.6f;
        RibbonInk.Mark(g,new RectangleF(full?5*s:(Width-22*s)/2,9*s,22*s,22*s),ink);
        if(full)Caption(g,new Rectangle((int)(28*s),0,Width-(int)(28*s),Height),ink,false,true);
      }else if(Part==RibbonPart.Menu){
        using(var b=new SolidBrush(ink))for(int i=-1;i<=1;i++)g.FillEllipse(b,Width/2f+(i*6.3f-1.6f)*s,Height/2f-1.6f*s,3.2f*s,3.2f*s);
      }else if(Part==RibbonPart.Copy){
        var state=g.Save();g.TranslateTransform(Width/2f,Height/2f);g.ScaleTransform(s,s);
        using(var p=new Pen(Success?RibbonInk.Cyan:ink,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
          if(Success)g.DrawLines(p,new[]{new Point(-8,0),new Point(-2,6),new Point(9,-6)});
          else{
            using(var rect=Ui.Round(new RectangleF(-3,-3,13,13),3))g.DrawPath(p,rect);
            using(var back=new GraphicsPath()){
              back.AddLine(-6,4,-7,4);back.AddArc(-10,-2,6,6,90,90);back.AddArc(-10,-10,6,6,180,90);
              back.AddArc(-2,-10,6,6,270,90);back.AddLine(4,-7,4,-6);g.DrawPath(p,back);
            }
          }
        }
        g.Restore(state);
      }else{
        bool rtl=RightToLeft==RightToLeft.Yes;
        if(Part==RibbonPart.Action)textBox.Inflate(-(int)(7*s),0);
        // Keep the full destination legible before making room for the glyph.
        if(InsertAction&&textBox.Width>130*s&&g.MeasureString(Text,Font).Width+22*s<=textBox.Width){
          var icon=g.Save();
          g.TranslateTransform(rtl?Width-21*s:21*s,Height/2f);
          g.ScaleTransform(s,s);
          using(var p=new Pen(ink,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
            g.DrawLine(p,0,-8,0,2);
            g.DrawLines(p,new[]{new Point(-4,-2),new Point(0,2),new Point(4,-2)});
            g.DrawLines(p,new[]{new Point(-8,2),new Point(-8,7),new Point(8,7),new Point(8,2)});
          }
          g.Restore(icon);
          int inset=(int)(22*s);
          if(!rtl)textBox.X+=inset;
          textBox.Width-=inset;
        }
        Caption(g,textBox,ink,rtl,Part!=RibbonPart.Transcript);
      }
      if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-6,-5),ink,Ui.Contrast?Ui.Paper:Color.Navy);
    }
  }

  // Bounded peak history. Only microphone observations enter the live trace.
  internal sealed class RibbonMeter : Control {
    private const int Bars=27;
    private readonly float[] levels=new float[Bars];
    private readonly float[] drawn=new float[Bars];
    private readonly Timer timer=new Timer{Interval=16};
    internal RibbonMeter(){
      SetStyle(ControlStyles.UserPaint|ControlStyles.SupportsTransparentBackColor|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
      BackColor=Color.Transparent;TabStop=false;AccessibleRole=AccessibleRole.None;
      timer.Tick+=(o,e)=>Step();
    }
    internal float Level { set{
      Array.Copy(levels,1,levels,0,Bars-1);
      levels[Bars-1]=Math.Min(1,Math.Max(0,value));
      if(Ui.Reduced||!Visible){Array.Copy(levels,drawn,Bars);timer.Stop();Invalidate();}
      else if(!timer.Enabled)timer.Start();
    }}
    internal void Reset(){timer.Stop();Array.Clear(levels,0,Bars);Array.Clear(drawn,0,Bars);Invalidate();}
    private void Step(){
      if(!Visible||Ui.Reduced){timer.Stop();Array.Copy(levels,drawn,Bars);Invalidate();return;}
      bool changing=false;
      for(int i=0;i<Bars;i++){
        float delta=levels[i]-drawn[i];
        if(Math.Abs(delta)<.012f)drawn[i]=levels[i];
        else{drawn[i]+=.45f*delta;changing=true;}
      }
      if(!changing)timer.Stop();
      Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
      if(Width<Bars||Height<4)return;
      var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
      float step=(float)Width/Bars;
      using(var brush=new LinearGradientBrush(ClientRectangle,Ui.Contrast?Ui.Ink:Color.FromArgb(40,138,255),RibbonInk.Cyan,0f))
      using(var pen=new Pen(brush,Math.Max(2,step*.57f)){StartCap=LineCap.Round,EndCap=LineCap.Round}){
        for(int i=0;i<Bars;i++){
          float h=Math.Max(.15f,(Height-pen.Width-2)*drawn[i]),x=step*(i+.5f);
          g.DrawLine(pen,x,(Height-h)/2f,x,(Height+h)/2f);
        }
      }
    }
    protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
  }
}
