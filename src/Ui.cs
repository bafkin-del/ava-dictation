using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Ava {
  internal enum DictationState { Idle, Listening, Working, Cancelling, Ready, Inserted, Error, Setup, Waiting }
  internal static partial class Ui {
    internal static bool Dark,Persian,Reduced,Contrast;
    internal static string Theme="light";
    internal static string T(string english,string persian){return Persian?persian:english;}
    internal static string Ltr(string text){return Persian?"\u200e"+text+"\u200e":text;}
    internal static Color Paper,Canvas,Ink,Muted,Line,Accent,Hover,Wash,Error,Link,OnAccent,Success,Stop,Warning;
    static Ui(){Configure("light",false,false);}
    internal static void Configure(string theme,bool persian,bool reduced,bool forceContrast=false){
      Theme=theme??"light";Persian=persian;Dark=Theme=="dark";
      if(Theme=="system"){
        try{Dark=Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;}
        catch(System.Security.SecurityException){Dark=false;}catch(UnauthorizedAccessException){Dark=false;}
      }
      Contrast=forceContrast||SystemInformation.HighContrast;
      Reduced=reduced||Contrast||!SystemInformation.IsMenuAnimationEnabled;
      Paper=Dark?Rgb(0x0F172A):Color.White;Canvas=Rgb(Dark?0x1E293B:0xF8FAFC);
      Ink=Rgb(Dark?0xF8FAFC:0x0F172A);Muted=Rgb(Dark?0xCBD5E1:0x475569);Line=Rgb(Dark?0x475569:0xCBD5E1);
      Accent=Rgb(0x2563EB);OnAccent=Color.White;Hover=Rgb(0x1D4ED8);
      Wash=Rgb(Dark?0x172D50:0xEFF6FF);Link=Rgb(Dark?0x93C5FD:0x1D4ED8);
      Stop=Rgb(0xBE123C);Error=Rgb(Dark?0xFDA4AF:0xBE123C);Success=Rgb(Dark?0x6EE7B7:0x047857);Warning=Rgb(Dark?0xFED7AA:0x92400E);
      if(Contrast){
        Canvas=Paper=Wash=SystemColors.Window;Line=Ink=Muted=Success=Error=Link=Warning=SystemColors.WindowText;
        OnAccent=SystemColors.HighlightText;Accent=Stop=Hover=SystemColors.Highlight;
      }
    }
    private static Color Rgb(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
    internal static Font Face(float points,bool bold=false){return new Font(Persian?"Tahoma":"Segoe UI",points,bold?FontStyle.Bold:FontStyle.Regular);}
    internal static void Skin(Control root){
      foreach(Control c in root.Controls){
        if(Persian&&(c is ButtonBase)&&!String.IsNullOrEmpty(c.Text))c.AccessibleName=c.Text;
        if(c is ComboBox&&Dark&&!Contrast)((ComboBox)c).FlatStyle=FlatStyle.Flat;
        if(c is PillButton){c.BackColor=root.BackColor;c.ForeColor=Ink;continue;}
        if(c is TextBoxBase||c is ComboBox||c is NumericUpDown){c.BackColor=Canvas;c.ForeColor=Ink;}
        else if(c is Button){
          var b=(Button)c;b.UseVisualStyleBackColor=false;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Line;
          bool primary=b.BackColor==Accent;b.BackColor=primary?Accent:Canvas;b.ForeColor=primary?OnAccent:Ink;
        }else if(c is TabPage){c.BackColor=Paper;c.ForeColor=Ink;}
        else if(c is CheckBox||c is RadioButton){c.BackColor=root.BackColor;c.ForeColor=Ink;}
        if(Persian&&!(c is TextBoxBase)&&!(c is NumericUpDown))c.RightToLeft=RightToLeft.Yes;
        if(c.HasChildren&&!(c is NumericUpDown))Skin(c);
      }
    }
    internal static void Menu(ContextMenuStrip menu){
      menu.RightToLeft=Persian?RightToLeft.Yes:RightToLeft.No;
      menu.BackColor=Paper;menu.ForeColor=Ink;menu.Renderer=new MenuRenderer();
    }
    private sealed class MenuRenderer:ToolStripProfessionalRenderer {
      protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Paper);}
      protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
      protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
        using(var fill=new SolidBrush(e.Item.Selected?Wash:Paper))e.Graphics.FillRectangle(fill,new Rectangle(Point.Empty,e.Item.Size));
      }
      protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Enabled?(e.Item.Selected?Link:Ink):Muted;base.OnRenderItemText(e);}
    }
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
    internal bool Primary, Circle, Selected, Live, Nav;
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
      Color fill=Live?Ui.Stop:Primary?(pressed||hovered?Ui.Hover:Ui.Accent):hovered||Selected?Ui.Wash:BackColor;
      Color ink=Primary?Ui.OnAccent:Selected||hovered?Ui.Link:Ui.Ink;
      if(!Enabled){fill=Ui.Canvas;ink=Ui.Muted;}
      var bounds=new RectangleF(1,1,Width-2,Height-2);
      using(var path=Ui.Round(bounds,Circle?Height/2f:8))using(var brush=new SolidBrush(fill)){e.Graphics.FillPath(brush,path);}
      if(Focused&&(ShowFocusCues||Ui.Contrast))using(var path=Ui.Round(new RectangleF(3,3,Width-6,Height-6),Circle?Height/2f:6))using(var pen=new Pen(Primary?Color.White:Ui.Accent,2)){e.Graphics.DrawPath(pen,path);}
      if(Ui.Contrast)ControlPaint.DrawBorder(e.Graphics,ClientRectangle,ink,ButtonBorderStyle.Solid);
      var textBounds=new Rectangle(Nav?12:2,pressed?1:0,Width-(Nav?24:4),Height);
      var align=Nav?(Ui.Persian?TextFormatFlags.Right:TextFormatFlags.Left):TextFormatFlags.HorizontalCenter;
      TextRenderer.DrawText(e.Graphics,Text,Font,textBounds,ink,align|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);
    }
  }
  internal sealed class SignalView : Control {
    private float target,shown;
    private readonly Timer animation=new Timer {Interval=30};
    internal bool Processing;
    internal float Level{get{return target;}set{if(value!=target){target=value;if(Ui.Reduced){animation.Stop();shown=target;Invalidate();}else if(!animation.Enabled&&Visible)animation.Start();}}}
    internal SignalView(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);BackColor=Ui.Paper;AccessibleRole=AccessibleRole.None;TabStop=false;animation.Tick+=(s,e)=>Animate();}
    private void Animate(){
      if(IsDisposed||Disposing){animation.Stop();return;}
      if(!Visible){animation.Stop();return;}
      float delta=target-shown;
      if(Math.Abs(delta)<0.005f){shown=target;animation.Stop();}
      else shown+=delta*(delta>0?0.5f:0.15f);
      Invalidate();
    }
    protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e){
      e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
      e.Graphics.ScaleTransform(Width/54f,1f);
      using(var brush=new SolidBrush(Processing?Ui.Link:Ui.Error)){
        if(Processing){for(int i=0;i<3;i++)e.Graphics.FillEllipse(brush,8+i*14,Height/2-2,4,4);return;}
        for(int i=0;i<9;i++){float factor=.35f+.65f*(float)Math.Pow(Math.Sin((i+1)*1.73),2);float h=3+Math.Max(0,Math.Min(1,shown))*factor*(Height-4);using(var path=Ui.Round(new RectangleF(i*6,(Height-h)/2,3,h),1.5f))e.Graphics.FillPath(brush,path);}
      }
    }
  }
}
