using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Ava {
  internal sealed partial class PreviewForm {
    private RibbonButton stripCopy,stripText;
    private readonly Timer copiedTimer=new Timer{Interval=1500};
    private SmoothEdges frame;
    internal bool RibbonMode {get;private set;}
    // Slow recognition may finish while the user is already typing elsewhere.
    // The full automatic review must be as passive as the one-line strip.
    internal bool AutomaticReview {get;set;}
    protected override bool ShowWithoutActivation {get{return RibbonMode||AutomaticReview;}}
    // Form.TopMost calls SetWindowPos while the handle is being created,
    // before ShowWithoutActivation can protect the captured destination.
    protected override CreateParams CreateParams{
      get{var p=base.CreateParams;p.ExStyle|=0x8;return p;}
    }
    protected override void WndProc(ref Message message){
      if(RibbonMode&&message.Msg==0x21){message.Result=new IntPtr(3);return;}
      base.WndProc(ref message);
    }
    private float Corner {get{return RibbonMode?Height/2f:Px(19);}}

    // A compact view of the same draft. The editor is retained intact so that
    // opening it preserves text direction, selections, corrections and undo.
    internal void SetRibbon(bool requested,int barWidth){
      if(stripText==null){
        stripCopy=new RibbonButton(RibbonPart.Copy,"",10){AccessibleName=Ui.T("Copy note","کپی یادداشت")};
        stripText=new RibbonButton(RibbonPart.Transcript,"",12){AccessibleName=Ui.T("Edit note","ویرایش یادداشت")};
        stripText.Font=new Font("Tahoma",13f);
        stripCopy.Click+=(s,e)=>CopyNote();
        stripText.Click+=(s,e)=>ExpandRibbon();
        copiedTimer.Tick+=(s,e)=>{copiedTimer.Stop();stripCopy.Success=false;stripCopy.Invalidate();};
        suggestionTips.SetToolTip(stripCopy,stripCopy.AccessibleName);
        suggestionTips.SetToolTip(stripText,Ui.T("Open full editor","باز کردن ویرایشگر"));
        stripCopy.Visible=stripText.Visible=false;
        Controls.AddRange(new Control[]{stripCopy,stripText});
      }
      var text=Editor.Text;
      int width=barWidth-Px(48);
      bool fits=requested&&!compare&&!sampleOnly&&!notesOnly&&uncertain.Count==0&&width>Px(240)
        &&!String.IsNullOrWhiteSpace(text)&&text.Length<=180&&text.IndexOfAny(new[]{'\n','\r','\t'})<0
        &&TextRenderer.MeasureText(text,stripText.Font,Size.Empty,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine).Width<=width-Px(84);
      if(!fits&&!RibbonMode)return;
      SuspendLayout();
      RibbonMode=fits;
      Opacity=fits?RibbonInk.Opacity(true):1;
      foreach(var control in new Control[]{heading,rawToggle,more,close,count,recovery,message,editorHost,undoFix,copy,insert,hint})
        control.Visible=!fits;
      chips.Visible=!fits&&HasSuggestions;nextMark.Visible=!fits&&uncertain.Count>0;
      stripText.Visible=stripCopy.Visible=fits;
      copiedTimer.Stop();stripCopy.Success=false;
      if(fits){
        ClientSize=new Size(width,Px(50));
        stripText.RightToLeft=TextDirection(text);stripText.Text=text;
        stripText.AccessibleDescription=text;
        stripCopy.SetBounds(Ui.Persian?width-Px(51):Px(9),Px(5),Px(42),Px(40));
        stripText.SetBounds(Ui.Persian?Px(22):Px(56),Px(5),width-Px(78),Px(40));
        stripText.BringToFront();stripCopy.BringToFront();
        ActiveControl=null;
        if(LayoutChanged!=null)LayoutChanged();
      }else ArrangeReview();
      ResumeLayout(false);
      Ui.Shape(this,Corner);
      if(frame!=null)frame.RefreshBorder();
      Invalidate(true);
    }
    internal void ExpandRibbon(){
      if(!RibbonMode)return;
      SetRibbon(false,0);
      if(Visible){Activate();Editor.Focus();}
    }
    private void CopyNote(){
      if(notesOnly||String.IsNullOrWhiteSpace(Editor.Text))return;
      try{
        Clipboard.SetText(Editor.Text,TextDataFormat.UnicodeText);
        if(Copied!=null)Copied();
        hint.Text=Ui.T("Copied to the clipboard.","در حافظهٔ موقت کپی شد.");
        if(RibbonMode){stripCopy.Success=true;stripCopy.Invalidate();copiedTimer.Stop();copiedTimer.Start();}
      }catch(ExternalException){
        ExpandRibbon();
        hint.Text=Ui.T("Clipboard busy. Try again.","کپی ممکن نشد. دوباره تلاش کنید.");
      }
    }
  }
}
