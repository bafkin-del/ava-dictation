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
      Paper=Rgb(Dark?0x10223E:0xFFFFFF);Canvas=Rgb(Dark?0x09182F:0xF1F5FB);
      Ink=Rgb(Dark?0xF4F8FF:0x102444);Muted=Rgb(Dark?0xB6C7DF:0x4C607B);Line=Rgb(Dark?0x354D70:0xD5E0F0);
      Accent=Rgb(0x0561E8);OnAccent=Color.White;Hover=Rgb(0x004DBF);
      Wash=Rgb(Dark?0x1B3962:0xE4EFFF);Link=Rgb(Dark?0x8EC9FF:0x0758CB);
      Stop=Rgb(0xC12147);Error=Rgb(Dark?0xFFA8B8:0xB52042);Success=Rgb(Dark?0x6CE1CB:0x036C5B);Warning=Rgb(Dark?0xFFCE94:0x89470B);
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
        if(c is PillButton){
          if(c is DialogButton)((PillButton)c).Primary=c.BackColor==Accent;
          c.BackColor=root.BackColor;c.ForeColor=Ink;continue;
        }
        if(c is TextBox&&!Contrast&&((TextBox)c).BorderStyle!=BorderStyle.None)
          FrameText(root,(TextBox)c);
        if(c is TextBoxBase||c is ComboBox||c is NumericUpDown||c is ListBox){c.BackColor=Canvas;c.ForeColor=Ink;}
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
        bool active=e.Item.Selected&&e.Item.Enabled;
        if(!active)return;
        var rect=new RectangleF(3,1,e.Item.Width-6,e.Item.Height-2);
        if(rect.Width<2||rect.Height<2)return;
        RoundedFill(e.Graphics,rect,6,Accent,Accent,Color.Empty);
      }
      protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
        using(var line=new Pen(Line))e.Graphics.DrawLine(line,10,e.Item.Height/2,e.Item.Width-10,e.Item.Height/2);
      }
      protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e){
        e.ArrowColor=e.Item.Selected&&e.Item.Enabled?OnAccent:Muted;base.OnRenderArrow(e);
      }
      protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Enabled?(e.Item.Selected?OnAccent:Ink):Muted;base.OnRenderItemText(e);}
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
  internal class PillButton : Button {
    internal bool Primary, Selected, Nav;
    private bool hovered,pressed;
    internal PillButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Ui.Paper;ForeColor=Ui.Ink;Cursor=Cursors.Hand;TabStop=true;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
    protected override void OnMouseEnter(EventArgs e){hovered=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hovered=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
    protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
    protected override void OnPaint(PaintEventArgs e){
      if(Width<4||Height<4)return;
      var g=e.Graphics;g.Clear(BackColor);
      bool raised=this is DialogButton;
      bool active=Primary||Nav&&Selected;
      Color fill=active?(pressed||hovered?Ui.Hover:Ui.Accent):
        hovered||Selected?Ui.Wash:raised?(BackColor==Ui.Paper?Ui.Canvas:Ui.Paper):BackColor;
      Color ink=active?Ui.OnAccent:Selected||hovered?Ui.Link:Ui.Ink;
      if(!Enabled){fill=Ui.Canvas;ink=Ui.Muted;}
      float scale=g.DpiX/96f,radius=Math.Min(Height*.42f,(Nav?11:12)*scale);
      var bounds=new RectangleF(1,1,Width-2,Height-2);
      bool highlight=active&&Enabled&&!Ui.Contrast;
      Color top=highlight?Ui.Blend(fill,Color.White,0.055f):fill;
      Color bottom=highlight?Ui.Blend(fill,Color.Black,0.085f):fill;
      Ui.RoundedFill(g,bounds,radius,top,bottom,raised&&!active?Ui.Line:Color.Empty);
      if(Focused&&(ShowFocusCues||Ui.Contrast)&&Width>8&&Height>8)
        using(var path=Ui.Round(new RectangleF(3,3,Width-6,Height-6),Math.Max(1,radius-2)))
        using(var pen=new Pen(active?Ui.OnAccent:Ui.Link,2)){g.DrawPath(pen,path);}
      if(Ui.Contrast)ControlPaint.DrawBorder(g,ClientRectangle,ink,ButtonBorderStyle.Solid);
      int inset=(int)(12*scale),label=(int)(42*scale);
      if(Nav)Ui.SectionIcon(g,TabIndex-1,new RectangleF(Ui.Persian?Width-inset-19*scale:inset,(Height-19*scale)/2,19*scale,19*scale),Selected?ink:Ui.Link);
      var textBounds=Nav?new Rectangle(Ui.Persian?inset:label,0,Width-label-inset,Height):new Rectangle(2,pressed?1:0,Width-4,Height);
      var align=Nav?(Ui.Persian?TextFormatFlags.Right:TextFormatFlags.Left):TextFormatFlags.HorizontalCenter;
      if(Ui.Persian&&(raised||Nav))align|=TextFormatFlags.RightToLeft;
      TextRenderer.DrawText(g,Text,Font,textBounds,ink,align|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);
    }
  }
  internal sealed class SignalView : Control {
    private float target,shown;
    private readonly Timer animation=new Timer {Interval=30};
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
      using(var brush=new SolidBrush(Ui.Link)){
        for(int i=0;i<9;i++){float factor=.35f+.65f*(float)Math.Pow(Math.Sin((i+1)*1.73),2);float h=3+Math.Max(0,Math.Min(1,shown))*factor*(Height-4);using(var path=Ui.Round(new RectangleF(i*6,(Height-h)/2,3,h),1.5f))e.Graphics.FillPath(brush,path);}
      }
    }
  }
}
