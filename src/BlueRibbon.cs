using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Ava {
  // The desktop compositor blends the compact windows. The editor stays opaque.
  internal static class RibbonInk {
    internal static Color Ink {get{return Ui.Ink;}}
    internal static Color Secondary {get{return Ui.Muted;}}
    internal static Color Confirm {get{return Ui.Success;}}
    internal static Color Danger {get{return Ui.Error;}}
    internal static Color Rim {get{return Ui.Contrast?Ui.Line:Color.FromArgb(Ui.Dark?46:27,Ink);}}
    internal static double Opacity(bool note){
      if(Ui.Contrast||!Ui.Transparency)return 1;
      return note?.955:Ui.Dark?.93:.91;
    }
    internal static void Surface(Graphics g,Size size,float radius,bool note){
      if(Ui.Contrast){Ui.Surface(g,size,radius);return;}
      if(size.Width<2||size.Height<2)return;
      g.SmoothingMode=SmoothingMode.AntiAlias;
      var box=new RectangleF(.5f,.5f,size.Width-1,size.Height-1);
      Color top=Ui.Dark?Color.FromArgb(63,64,70):Color.White;
      Color bottom=Ui.Dark?Color.FromArgb(33,34,39):Color.FromArgb(233,234,240);
      if(note)bottom=Ui.Blend(bottom,Ui.Paper,.48f);
      using(var path=Ui.Round(box,radius))
      using(var fill=new LinearGradientBrush(box,top,bottom,90f))
      using(var edge=new LinearGradientBrush(box,Color.FromArgb(Ui.Dark?145:255,Color.White),
        Ui.Dark?Color.FromArgb(90,158,159,168):Color.FromArgb(105,158,158,167),90f))
      using(var pen=new Pen(edge,Math.Max(1f,size.Height/55f))){
        g.FillPath(fill,path);
        // A broad, oblique reflection inside the rim. Use parent coordinates
        // for every child so no seams move while the controls animate.
        using(var sheen=new LinearGradientBrush(box,Color.Transparent,Color.White,28f)){
          var clear=Color.FromArgb(0,Color.White);
          sheen.InterpolationColors=new ColorBlend{
            Positions=new[]{0f,.19f,.44f,.83f,1f},
            Colors=new[]{clear,Color.FromArgb(Ui.Dark?15:65,Color.White),clear,Color.FromArgb(Ui.Dark?11:72,Color.White),clear}};
          g.FillPath(sheen,path);
        }
        g.DrawPath(pen,path);
      }
    }
    internal static void Accent(Graphics g,RectangleF bounds,float radius,bool live,float hover,float depth){
      if(Ui.Contrast){Ui.RoundedFill(g,bounds,radius,Ui.Accent,Ui.Accent,Ui.Line);return;}
      Color face=live?Ui.Stop:Ui.Ink;
      face=Ui.Blend(face,Ui.Paper,.085f*hover+.095f*depth);
      Ui.RoundedFill(g,bounds,radius,Ui.Blend(face,Color.White,.09f),face,Color.FromArgb(40,Color.White));
    }
    internal static void Pearl(Graphics g,RectangleF bounds,float radius,float hover,float depth){
      if(Ui.Contrast){Ui.RoundedFill(g,bounds,radius,Ui.Accent,Ui.Accent,Ui.Line);return;}
      Color face=Ui.Dark?Color.FromArgb(81,82,89):Color.White;
      face=Ui.Blend(face,Ink,.065f*hover+.11f*depth);
      var shadow=bounds;shadow.Offset(0,1.15f*(1-depth));
      Ui.RoundedFill(g,shadow,radius,Color.FromArgb(27,0,0,0),Color.FromArgb(27,0,0,0),Color.Empty);
      Ui.RoundedFill(g,bounds,radius,Ui.Blend(face,Color.White,Ui.Dark?.08f:0),face,
        Ui.Dark?Color.FromArgb(50,Color.White):Color.FromArgb(220,Color.White));
    }
    internal static void Microphone(Graphics g,RectangleF bounds,bool stop,bool cancel,float morph=0){
      var state=g.Save();
      g.TranslateTransform(bounds.Left,bounds.Top);g.ScaleTransform(bounds.Width/44f,bounds.Height/44f);
      Color color=Ui.Contrast||stop?Ui.OnAccent:Ui.Link;
      using(var pen=new Pen(color,2.1f){StartCap=LineCap.Round,EndCap=LineCap.Round}){
        if(cancel){g.DrawLine(pen,16,16,28,28);g.DrawLine(pen,16,28,28,16);}
        else{
          float t=Ui.Reduced||Ui.Contrast?(stop?1:0):morph;
          float w=9+6*t,h=17-2*t;
          using(var mic=Ui.Round(new RectangleF(22-w/2f,10+4.5f*t,w,h),4.5f-1.6f*t)){
            using(var solid=new SolidBrush(Color.FromArgb((int)(255*t),color)))g.FillPath(solid,mic);
            g.DrawPath(pen,mic);
          }
          if(t<1){
            pen.Color=Color.FromArgb((int)(255*(1-t)),color);
            g.DrawArc(pen,13,13,18,18,90*t,180*(1-t));
            g.DrawLine(pen,22,31,22,35-4*t);g.DrawLine(pen,18+4*t,35,26-4*t,35);
          }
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
    internal bool Selected,Cancelling,Success,InsertAction;
    readonly PressFeedback feedback;
    readonly Motion glyph;
    bool live;
    internal bool Live {
      get{return live;}
      set{live=value;glyph.To(value?1:0,155);}
    }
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
      Part=part;feedback=new PressFeedback(this);glyph=new Motion(this);
      SetStyle(ControlStyles.UserPaint|ControlStyles.SupportsTransparentBackColor|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
      FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;
      Font=new Font("Segoe UI Semibold",pts,FontStyle.Regular);BackColor=Color.Transparent;ForeColor=RibbonInk.Ink;
      Text=text;UseMnemonic=false;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.PushButton;
    }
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
      float hover=feedback.Hover,depth=feedback.Depth;
      float s=Height/40f;
      float press=Ui.Reduced?0:depth*s;
      float dx=Math.Min(Width*.04f,2.4f*s)*(Ui.Reduced?0:depth);
      var box=new RectangleF(1+dx,1+1.6f*press,Width-2-2*dx,Height-2-2.2f*press);
      Color ink=RibbonInk.Ink;
      var textBox=ClientRectangle;
      if(press>.5f)textBox.Y++;
      if(Part==RibbonPart.Record){
        if(Live)RibbonInk.Accent(g,box,Height/2f,true,hover,depth);
        else RibbonInk.Pearl(g,box,Height/2f,hover,depth);
      }else if(Part==RibbonPart.Action){
        if(InsertAction||Ui.Contrast){
          RibbonInk.Accent(g,box,Height/2f,false,hover,depth);
          ink=Ui.Contrast?Ui.OnAccent:Ui.Paper;
        }else RibbonInk.Pearl(g,box,Height/2f,hover,depth);
      }else if(hover>0||depth>0){
        using(var path=Ui.Round(box,Part==RibbonPart.Language?Height*.4f:Height/2f))
        using(var brush=new SolidBrush(Ui.Contrast?Ui.Accent:Color.FromArgb((int)(16*hover+20*depth),ink)))g.FillPath(brush,path);
        if(Ui.Contrast)ink=Ui.OnAccent;
      }
      if(Part==RibbonPart.Language){
        if(Ui.Contrast&&Selected)ink=Ui.OnAccent;
        else if(!Selected)ink=Ui.Muted;
      }
      if(!Enabled&&!Ui.Contrast)ink=RibbonInk.Secondary;
      if(Part==RibbonPart.Record){
        RibbonInk.Microphone(g,box,Live,Cancelling,glyph.Value);
      }else if(Part==RibbonPart.Brand){
        bool full=Width>Height*1.6f;
        RibbonInk.Mark(g,new RectangleF(full?5*s:(Width-22*s)/2,9*s+press,22*s,22*s),Ui.Contrast?ink:Ui.Link);
        if(full)Caption(g,new Rectangle((int)(28*s),0,Width-(int)(28*s),Height),ink,false,true);
      }else if(Part==RibbonPart.Menu){
        using(var b=new SolidBrush(ink))for(int i=-1;i<=1;i++)g.FillEllipse(b,Width/2f+(i*6.3f-1.6f)*s,Height/2f-1.6f*s+press,3.2f*s,3.2f*s);
      }else if(Part==RibbonPart.Copy){
        var state=g.Save();g.TranslateTransform(Width/2f,Height/2f+press);g.ScaleTransform(s-press*.06f,s-press*.06f);
        using(var p=new Pen(Success?RibbonInk.Confirm:ink,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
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
      if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-6,-5),ink,Ui.Paper);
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
      using(var brush=new LinearGradientBrush(ClientRectangle,Ui.Link,Ui.Contrast?Ui.Ink:Ui.Dark?Color.FromArgb(193,189,251):Color.FromArgb(97,87,177),0f))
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
