using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Ava {
  internal sealed partial class PreviewForm {
    private bool compare,problem,sampleOnly,canInsert=true;
    private double density=1;
    private List<Suggestion> currentSuggestions;
    private ContextMenuStrip noteMenu;
    private ToolStripMenuItem saveAudio,settings,glossary,clear;
    private string shortcut="Alt+Insert";
    private string HintDefault {get{return Ui.T("Ctrl+S to export   ·   Esc to collapse","ذخیره با Ctrl+S   •   بستن با Esc");}}
    private string ChooseHint {get{return Ui.T("Focus your text field, then press ","کادر را انتخاب کنید و بزنید ")+Ui.Ltr(shortcut);}}
    private int Px(int units){return (int)Math.Round(units*density);}
    private static PillButton ButtonFor(string text,bool primary){
      return new PillButton{Text=text,Primary=primary,Font=Ui.Face(9.5f,true)};
    }
    private static Label Line(string value,float size,bool bold){
      return new Label{Text=value,Font=Ui.Face(size,bold),ForeColor=bold?Ui.Ink:Ui.Muted,TextAlign=ContentAlignment.MiddleLeft,
        RightToLeft=Ui.Persian?RightToLeft.Yes:RightToLeft.No,AutoEllipsis=true,UseMnemonic=false};
    }
    private static RichTextBox CreateText(bool readOnly,string text){
      return new RichTextBox{ReadOnly=readOnly,DetectUrls=false,Multiline=true,WordWrap=true,HideSelection=false,
        ShortcutsEnabled=true,ScrollBars=RichTextBoxScrollBars.Vertical,BorderStyle=BorderStyle.None,RightToLeft=TextDirection(text),
        Font=new Font("Tahoma",readOnly?11:12.75f),BackColor=Ui.Canvas,ForeColor=Ui.Ink,
        AccessibleName=readOnly?Ui.T("Original recognition","متن اصلی"):Ui.T("Editable note","ویرایش یادداشت")};
    }
    private void PanelBorder(object sender,PaintEventArgs e){
      var c=(Control)sender;
      if(c.Width<4||c.Height<4)return;
      var g=e.Graphics;g.Clear(Ui.Paper);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      using(var path=Ui.Round(new RectangleF(1,1,c.Width-2,c.Height-2),Px(13)))
      using(var fill=new SolidBrush(Ui.Canvas))
      using(var p=new Pen(c.ContainsFocus?Ui.Link:Ui.Line,Math.Max(1f,(float)density))){
        g.FillPath(fill,path);g.DrawPath(p,path);
      }
    }
    private void Collapse(){if(CollapseRequested!=null)CollapseRequested();else Close();}
    private void BuildNoteMenu(){
      noteMenu=new ContextMenuStrip();Ui.Menu(noteMenu);
      noteMenu.Items.Add(Ui.T("Compare original","نمایش متن اصلی"),null,(s,e)=>ToggleRawView());
      noteMenu.Items.Add(Ui.T("Export text…","ذخیرهٔ متن…"),null,(s,e)=>{if(ExportRequested!=null)ExportRequested();});
      noteMenu.Items.Add(retry);
      saveAudio=new ToolStripMenuItem(Ui.T("Save recording…","ذخیرهٔ صدا…"),null,(s,e)=>{if(AudioRequested!=null)AudioRequested();});
      glossary=new ToolStripMenuItem(Ui.T("Add selection to glossary…","افزودن عبارت به واژه‌نامه…"),null,(s,e)=>{if(GlossaryRequested!=null)GlossaryRequested(Editor.SelectedText,"");});
      settings=new ToolStripMenuItem(Ui.T("Settings…","تنظیمات…"),null,(s,e)=>{if(OpenSettingsRequested!=null)OpenSettingsRequested();});
      clear=new ToolStripMenuItem(Ui.T("Clear current note…","پاک کردن یادداشت…"),null,(s,e)=>{if(ClearRequested!=null)ClearRequested();});
      noteMenu.Items.AddRange(new ToolStripItem[]{saveAudio,glossary,new ToolStripSeparator(),settings,clear});
      noteMenu.Opening+=(s,e)=>{noteMenu.Items[0].Enabled=rawToggle.Enabled;noteMenu.Items[1].Enabled=Editor.TextLength>0;};
      more.Click+=(s,e)=>noteMenu.Show(more,new Point(0,more.Height));
      message.Click+=(s,e)=>{if(problem&&OpenSettingsRequested!=null)OpenSettingsRequested();};
      Editor.GotFocus+=(s,e)=>editorHost.Invalidate();Editor.LostFocus+=(s,e)=>editorHost.Invalidate();
      suggestionTips.SetToolTip(undoFix,undoFix.AccessibleName);suggestionTips.SetToolTip(rawToggle,"Ctrl+Shift+O");
    }
    internal void SetRecording(bool hasAudio,bool english,bool auto){
      retry.Enabled=saveAudio.Enabled=hasAudio;
      retry.Text=(auto?Ui.T("Retry last phrase","پردازش دوبارهٔ عبارت آخر"):Ui.T("Retry recording","پردازش دوبارهٔ ضبط"))+(hasAudio?(english?" · EN":" · FA"):"");
    }
    internal void SetDestination(string field,string key){
      if(notesOnly){NotesOnly(true);return;}
      shortcut=key;canInsert=field!="Ava notes"&&!String.IsNullOrEmpty(field);
      insert.Text=canInsert?Ui.T("Insert into ","درج در ")+Ui.Ltr(field):Ui.T("Choose a field","انتخاب کادر");
      insert.AccessibleName=insert.Text;
      hint.Text=canInsert?HintDefault:ChooseHint;
      suggestionTips.SetToolTip(insert,canInsert?insert.Text+"  Ctrl+Enter":ChooseHint);
    }
    internal void Recovery(bool failed,bool enabled,bool dirty){
      if(failed)ExpandRibbon();
      recovery.ForeColor=failed?Ui.Error:Ui.Muted;
      recovery.Text=failed?Ui.T("Save failed · copy now","ذخیره نشد • کپی کنید"):!enabled?Ui.T("Recovery off","بازیابی خاموش"):dirty?Ui.T("Saving locally…","ذخیره در رایانه…"):Ui.T("Local recovery on","بازیابی محلی روشن");
      recovery.AccessibleName=recovery.Text;
    }
    internal void SampleMode(){
      sampleOnly=true;insert.Text=Ui.T("Done","پایان");heading.Text=Ui.T("Sample","نمونه");more.Visible=false;
      message.Text=Ui.T("Practice editing. Your saved note stays unchanged.","ویرایش را تمرین کنید. یادداشت اصلی تغییر نمی‌کند.");
      hint.Text=Ui.T("Sample only · Esc to close","نمونهٔ آزمایشی • خروج با Esc");
    }
    internal void VocabularyChanged(string known,bool medical){
      search=new SuggestionSearch(known,medical);draft.Revision++;RefreshSuggestions();
    }
    [DllImport("user32.dll",EntryPoint="SendMessageW")]
    private static extern IntPtr ScrollMessage(IntPtr h,int id,IntPtr parameter,ref Point point);
    internal void PauseNote(){
      draft.Selection=Editor.SelectionStart;draft.Length=Editor.SelectionLength;
      ScrollMessage(Editor.Handle,0x04dd,IntPtr.Zero,ref draft.Scroll);
      suggestionTimer.Stop();
    }
    internal void ResumeNote(){
      if(draft.Selection<=Editor.TextLength)Editor.Select(draft.Selection,Math.Min(draft.Length,Editor.TextLength-draft.Selection));
      ScrollMessage(Editor.Handle,0x04de,IntPtr.Zero,ref draft.Scroll);
      if(currentSuggestions==null)RefreshSuggestions();
    }
    // RichEdit CHARFORMAT2W sets the underline type independently of the font.
    private static void MarkSelection(RichTextBox text){
      var data=new byte[116];
      Buffer.BlockCopy(BitConverter.GetBytes(116),0,data,0,4);
      Buffer.BlockCopy(BitConverter.GetBytes(0x00800004),0,data,4,4);
      data[8]=4;data[112]=4;
      var ptr=Marshal.AllocHGlobal(data.Length);
      try{Marshal.Copy(data,0,ptr,data.Length);Native.SendMessage(text.Handle,0x444,(IntPtr)1,ptr);}
      finally{Marshal.FreeHGlobal(ptr);}
    }
    internal static Size PanelSize(Size screen,bool comparison,double scale){
      int w=(int)(screen.Width/scale),h=(int)(screen.Height/scale);
      bool wide=comparison&&w>=664;
      return new Size(Math.Max(280,Math.Min(w-16,wide?700:540)),Math.Max(280,Math.Min(h-16,!comparison?412:wide?440:550)));
    }
    internal void ArrangeReview(){
      if(RibbonMode)return;
      using(var g=CreateGraphics())density=g.DpiX/96.0;
      var area=Screen.FromControl(this).WorkingArea;
      var logical=PanelSize(area.Size,compare,density);
      int w=logical.Width,h=logical.Height;
      bool wide=compare&&w>=640;
      bool compact=w<420;
      int pad=compact?12:20;
      int top=h<355?98:111;
      int bottom=h-123;
      int available=bottom-top;
      int textWidth=wide?(w-2*pad-12)/2:w-2*pad;
      int textHeight=compare&&!wide?(available-8)/2:available;
      SuspendLayout();
      ClientSize=new Size(Px(w),Px(h));
      Action<Control,int,int,int,int> place=(c,x,y,cw,ch)=>{
        if(Ui.Persian)x=w-x-cw;
        c.SetBounds(Px(x),Px(y),Px(cw),Px(ch));
      };
      place(heading,pad,12,compact?Math.Max(54,w-2*pad-185):140,34);
      place(rawToggle,w-pad-(compact?184:223),12,compact?111:140,34);
      place(more,w-pad-72,12,34,34);place(close,w-pad-34,12,34,34);
      count.Visible=!compact||w>=362||!nextMark.Visible;
      place(count,pad,49,compact?113:142,24);
      place(nextMark,pad+(compact?(w>=362?116:0):148),46,compact?78:100,30);
      place(recovery,w-pad-(compact?132:166),49,compact?132:166,24);
      recovery.TextAlign=ContentAlignment.MiddleRight;
      place(message,pad,76,w-pad*2,h<355?21:32);
      place(editorHost,pad,top,textWidth,textHeight);
      Editor.SetBounds(Px(12),Px(10),Px(textWidth-24),Math.Max(20,Px(textHeight-20)));
      place(rawPanel,wide?w-pad-textWidth:pad,wide?top:top+textHeight+8,textWidth,textHeight);
      rawLabel.SetBounds(Px(Ui.Persian?127:12),Px(4),Px(textWidth-139),Px(28));
      useRaw.SetBounds(Px(Ui.Persian?8:textWidth-124),Px(3),Px(116),Px(28));
      RawEditor.SetBounds(Px(12),Px(34),Px(textWidth-24),Math.Max(18,Px(textHeight-42)));
      place(chips,pad,bottom+7,w-pad*2,34);
      place(copy,pad,h-75,compact?57:74,39);
      place(undoFix,pad+(compact?59:80),h-75,compact?71:88,39);
      int bw=compact?w-2*pad-133:Math.Min(218,w-2*pad-177);
      place(insert,w-pad-bw,h-75,bw,39);
      place(hint,pad,h-32,w-pad*2,21);
      ResumeLayout(false);
      if(LayoutChanged!=null)LayoutChanged();
      else Location=WindowPlacement.Clamp(area,Size,Location);
      Invalidate();
    }
  }
}
