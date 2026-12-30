using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed partial class FloatingForm {
    internal const int BarWidth=656,BarHeight=64;
    private string lastDuration="";
    private Motion selection;
    private void PaintSelector(){
      if(primary==null||IsDisposed)return;
      var track=Rectangle.Union(languageSwitch.Bounds,englishSwitch.Bounds);
      track.Inflate(2,2);
      Invalidate(track,true);
    }
    private void SelectLanguage(bool english){
      if(selection==null)selection=new Motion(this,PaintSelector);
      selection.To(english?1:0,175);
    }
    private void FitToolbar(){
      var work=Screen.FromControl(this).WorkingArea;
      float scale;
      using(var g=CreateGraphics())scale=g.DpiX/96f;
      ClientSize=new Size(Math.Min(work.Width-12,(int)Math.Round(BarWidth*scale)),(int)Math.Round(BarHeight*scale));
      PositionToolbar();
    }
    internal static Point RibbonAnchor(Rectangle area,Rectangle anchor,Size note){
      int gap=Math.Max(4,anchor.Height/8);
      int y=anchor.Top-gap-note.Height;
      if(y<area.Top)y=anchor.Bottom+gap;
      return WindowPlacement.Clamp(area,note,new Point(anchor.Left+(anchor.Width-note.Width)/2,y));
    }
    private bool RequiresFullReview(){
      return notesMode||pendingConfidence.Spans.Count!=0
        ||OfflineModels.Mixed(speech.Model)||OfflineModels.CpuPersian(speech.Model)
        ||State==DictationState.Error||State==DictationState.Setup;
    }
    private void PositionToolbar(){
      if(primary==null||Height<2||Width<2)return;
      float scale=ClientSize.Height/(float)BarHeight;
      int w=(int)Math.Round(ClientSize.Width/scale);
      bool narrow=w<480,tiny=w<390;
      int start=narrow?102:146;
      int lang=w-(narrow?222:308);
      int end=lang-10;
      bool meter=end-start>165&&(State==DictationState.Listening||State==DictationState.Working
        ||State==DictationState.Waiting||State==DictationState.Ready&&lastDuration!=""||State==DictationState.Inserted);
      Action<Control,int,int,int,int> place=(c,x,y,width,height)=>{
        if(Ui.Persian)x=w-x-width;
        c.SetBounds((int)Math.Round(x*scale),(int)Math.Round(y*scale),
          Math.Max(1,(int)Math.Round(width*scale)),(int)Math.Round(height*scale));
      };
      SuspendLayout();
      place(record,10,10,44,44);
      expand.Visible=w>=330;
      place(expand,64,12,narrow?34:73,40);
      int label=start;
      if(meter){
        int space=Math.Max(42,end-start-(State==DictationState.Ready?80:135));
        place(signal,start,18,space,28);label+=space+9;
      }
      signal.Visible=meter;
      status.Visible=hint.Visible=!tiny;
      place(status,label,9,end-label,22);
      place(hint,label,32,end-label,21);
      if(State==DictationState.Ready&&meter)status.Text=Ui.Ltr(lastDuration);
      int unit=narrow?34:41;
      place(languageSwitch,lang,15,unit,34);
      place(englishSwitch,lang+unit+1,15,unit,34);
      int button=lang+unit*2+(narrow?6:14);
      place(primary,button,11,w-button-47,42);
      place(more,w-46,12,38,40);
      ResumeLayout(false);
      RefreshPrimary();
      Invalidate();
    }
    internal void PaintRibbon(Graphics g){
      RibbonInk.Surface(g,ClientSize,Height/2f,false);
      if(primary==null)return;
      float s=Height/(float)BarHeight;
      var group=Rectangle.Union(languageSwitch.Bounds,englishSwitch.Bounds);
      group.Inflate(2,2);
      using(var path=Ui.Round(group,group.Height/2f))
      using(var brush=new SolidBrush(Ui.Contrast?Ui.Paper:Color.FromArgb(Ui.Dark?56:15,Ui.Dark?Color.Black:Ui.Ink)))
      using(var line=new Pen(RibbonInk.Rim)){
        g.FillPath(brush,path);g.DrawPath(line,path);
        float t=selection==null?0:selection.Value;
        float start=languageSwitch.Left+(englishSwitch.Left-languageSwitch.Left)*t;
        var thumb=new RectangleF(start+.5f,languageSwitch.Top+.5f,languageSwitch.Width-1,languageSwitch.Height-1);
        RibbonInk.Pearl(g,thumb,thumb.Height/2f,0,0);
        float x=Ui.Persian?Width-59*s:59*s;
        g.DrawLine(line,x,21*s,x,43*s);
        if(signal.Visible){
          x=Ui.Persian?signal.Left-4*s:signal.Right+4*s;
          g.DrawLine(line,x,21*s,x,43*s);
        }
      }
    }
    private bool HelpNeeded {get{return State==DictationState.Setup||State==DictationState.Error;}}
    private void RefreshPrimary(){
      if(primary==null||closing||primary.IsDisposed)return;
      bool quick=preview!=null&&preview.RibbonMode;
      string field=quick?Native.DestinationName(previewTarget,QaMode):"Ava notes";
      bool narrow=primary.Width>1&&primary.Width<Height*2;
      primary.InsertAction=false;
      if(State==DictationState.Cancelling)primary.Text=Ui.T("Cancelling…","لغو…");
      else if(busy||State==DictationState.Working)primary.Text=Ui.T("Cancel","لغو");
      else if(IsRecording||State==DictationState.Listening||State==DictationState.Waiting)primary.Text=Ui.T("Stop","توقف");
      else if(HelpNeeded)primary.Text=Ui.T("Settings","تنظیمات");
      else if(quick&&!notesMode&&field!="Ava notes"){
        primary.InsertAction=true;
        string label=Ui.T("Insert into ","درج در ")+Ui.Ltr(field);
        if(TextRenderer.MeasureText(label,primary.Font).Width>primary.Width-Height/4)label=Ui.T("Insert · ","درج · ")+Ui.Ltr(field);
        primary.Text=narrow?Ui.T("Insert","درج"):label;
      }
      else if(quick)primary.Text=Ui.T("Edit note","ویرایش");
      else if(preview!=null)primary.Text=Ui.T("Collapse","بستن");
      else primary.Text=String.IsNullOrWhiteSpace(lastText)?Ui.T("Open note","یادداشت"):Ui.T("Review note","بازبینی");
      primary.RightToLeft=Ui.Persian?RightToLeft.Yes:RightToLeft.No;
      primary.AccessibleName=primary.InsertAction?Ui.T("Insert into ","درج در ")+Ui.Ltr(field):primary.Text;
      primary.Enabled=State!=DictationState.Cancelling;
      primary.Invalidate();
      tooltip.SetToolTip(primary,primary.AccessibleName);
    }
    private async Task RunPrimary(){
      if(inserting||dialogOpen||closing||State==DictationState.Cancelling)return;
      if(busy||IsRecording){await Toggle();return;}
      if(HelpNeeded){OpenSettings();return;}
      if(preview==null){TogglePreview(true);return;}
      if(!preview.RibbonMode){CollapsePreview();return;}
      if(notesMode||Native.DestinationName(previewTarget,QaMode)=="Ava notes"){preview.ExpandRibbon();return;}
      primary.Enabled=false;
      try{
        if(await InsertPreview())CollapsePreview();
        else if(preview!=null)preview.ExpandRibbon();
      }finally{RefreshPrimary();}
    }
  }
}
