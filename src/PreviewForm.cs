using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Correction=Ava.NoteDraft.Correction;

namespace Ava {
  internal sealed partial class PreviewForm : Form {
    internal RichTextBox Editor {get;private set;}
    internal RichTextBox RawEditor {get;private set;}
    internal string RawText {get{return rawTranscript;}}
    internal bool RawVisible {get{return rawPanel.Visible;}}
    private readonly NoteDraft draft;
    private string rawTranscript {get{return draft.Original;}set{draft.Original=value;}}
    private bool userEdited {get{return draft.Manual;}set{draft.Manual=value;}}
    private bool settingTranscript;
    internal event Action CollapseRequested,ClearRequested,AudioRequested,OpenSettingsRequested,Copied,LayoutChanged;
    internal event Action<string,string> GlossaryRequested;
    private readonly Panel rawPanel;
    private readonly PillButton rawToggle;
    internal event Action<string> TranscriptChanged;
    internal event Action ExportRequested;
    internal bool ManualEdits {get{return userEdited;}set{userEdited=value;}}
    private readonly List<ConfidenceSpan> uncertain=new List<ConfidenceSpan>();
    private readonly PillButton nextMark;
    private int markIndex=-1;
    internal int UncertainCount {get{return uncertain.Count;}}
    internal bool NextMark(bool reverse=false){
      if(uncertain.Count==0)return false;
      markIndex=reverse?(markIndex<=0?uncertain.Count-1:markIndex-1):(markIndex+1)%uncertain.Count;
      var span=uncertain[markIndex];
      Editor.Focus();Editor.Select(span.Start,span.Length);Editor.ScrollToCaret();
      hint.Text=Ui.T("Check word ","بررسی واژهٔ ")+(markIndex+1)+" / "+uncertain.Count+"   ·   F8";
      return true;
    }
    private void UpdateMarks(){
      markIndex=-1;nextMark.Visible=uncertain.Count>0;
      nextMark.Text=Ui.T("Review ","بازبینی ")+uncertain.Count;nextMark.AccessibleName=nextMark.Text+Ui.T(" uncertain words. F8 for next."," واژهٔ نامطمئن • F8");
    }
    private bool applyingMarks;
    private bool hasMarks,suggestionBusy;
    private readonly Timer suggestionTimer=new Timer {Interval=200};
    private readonly ToolTip suggestionTips=new ToolTip();
    private SuggestionSearch search;
    private ContextMenuStrip suggestionMenu;
    internal int SuggestionRuns {get;private set;}
    private bool changingCorrection;
    private int textRevision {get{return draft.Revision;}}
    private List<Correction> corrections {get{return draft.Corrections;}}
    private readonly PillButton undoFix;
    internal void SetConfidence(ConfidenceText confidence){
      if(IsDisposed||Editor==null)return;
      applyingMarks=true;int start=Editor.SelectionStart,length=Editor.SelectionLength;
      try{
        ClearMarks();if(confidence==null)return;
        // RichEdit normalizes Windows newlines to LF. Rebase spans once.
        if(Editor.Text!=confidence.Text){
          if(Editor.Text!=confidence.Text.Replace("\r\n","\n"))return;
          confidence=confidence.ForText(Editor.Text);
        }
        foreach(var span in confidence.Spans){
          if(span.Start<0||span.Length<1||span.Start>Editor.TextLength-span.Length)continue;
          Editor.Select(span.Start,span.Length);MarkSelection(Editor);
          hasMarks=true;uncertain.Add(span);
        }
        draft.Confidence=new ConfidenceText(Editor.Text,uncertain);UpdateMarks();
      }finally{Editor.Select(start,length);applyingMarks=false;}
    }
    internal void SetMarks(List<string> marks){
      if(IsDisposed||Editor==null)return;
      applyingMarks=true;
      try{
        ClearMarks();
        if(marks==null)return;
        string text=Editor.Text;
        foreach(string word in marks){
          if(String.IsNullOrEmpty(word))continue;
          string pattern=@"(?<![\p{L}\p{M}\p{N}_\u200c])"+System.Text.RegularExpressions.Regex.Escape(word)+@"(?![\p{L}\p{M}\p{N}_\u200c])";
          foreach(System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(text,pattern)){
            Editor.Select(match.Index,match.Length);
            using(var font=new Font(Editor.Font,FontStyle.Underline))Editor.SelectionFont=font;
            hasMarks=true;
          }
        }
        Editor.Select(0,0);
      }finally{applyingMarks=false;}
    }
    internal void ClearMarks(){
      if(IsDisposed||Editor==null)return;
      if(uncertain.Count>0)hint.Text=HintDefault;
      uncertain.Clear();UpdateMarks();if(!hasMarks)return;
      int start=Editor.SelectionStart,length=Editor.SelectionLength;
      Editor.SelectAll();using(var font=new Font(Editor.Font,FontStyle.Regular))Editor.SelectionFont=font;hasMarks=false;
      Editor.Select(start,length);
    }
    internal bool HasSuggestions {get;private set;}
    internal int SuggestionChipCount {get;private set;}
    private readonly Label count,message,hint;
    private readonly PillButton insert,copy,more,close,useRaw;
    private readonly Label heading,rawLabel,recovery;
    private readonly ToolStripMenuItem retry;
    private readonly Panel editorHost,chips;
    internal PreviewForm(string text,bool hasAudio,Func<Task<bool>> insertText,Func<Task> retryAudio,string vocabulary=null,string rawText=null)
      :this(text,hasAudio,insertText,retryAudio,vocabulary,rawText,true){}
    internal PreviewForm(string text,bool hasAudio,Func<Task<bool>> insertText,Func<Task> retryAudio,string vocabulary,string rawText,bool medicalEnglish,NoteDraft existing=null) {
      draft=existing??new NoteDraft{Text=text??"",Original=rawText??""};
      search=new SuggestionSearch(String.Join(" ",vocabulary??String.Empty,medicalEnglish?MedicalTerms.KnownWords():"",medicalEnglish?Abbreviations.KnownWords():""),medicalEnglish);
      suggestionTimer.Tick+=async(s,e)=>await SearchSuggestions();
      AutoScaleMode=AutoScaleMode.None;
      Font=Ui.Face(9.5f);Text=Ui.T("Ava • Your note","آوا • یادداشت شما");
      FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;BackColor=Ui.Paper;ForeColor=Ui.Ink;
      SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
      heading=Line(Ui.T("Your note","یادداشت شما"),14,true);
      count=Line("",9,false);recovery=Line("",9,false);
      nextMark=ButtonFor(Ui.T("Review","بازبینی"),false);nextMark.Visible=false;nextMark.Selected=true;
      nextMark.Click+=(s,e)=>NextMark();
      rawToggle=ButtonFor(Ui.T("Compare original","نمایش متن اصلی"),false);rawToggle.Selected=true;rawToggle.Click+=(s,e)=>ToggleRawView();
      more=ButtonFor("…",false);more.Font=new Font("Segoe UI",15);more.AccessibleName=Ui.T("Note options","گزینه‌های یادداشت");
      close=ButtonFor(Char.ConvertFromUtf32(0xe70e),false);close.Font=new Font("Segoe MDL2 Assets",10);close.AccessibleName=Ui.T("Collapse note","بستن یادداشت");close.Click+=(s,e)=>Collapse();
      message=Line("",9.5f,false);message.AutoEllipsis=true;
      editorHost=new Panel{BackColor=Ui.Canvas};editorHost.Paint+=PanelBorder;
      Editor=CreateText(false,text);editorHost.Controls.Add(Editor);Editor.Text=text??"";
      rawPanel=new Panel{BackColor=Ui.Canvas,Visible=false};rawPanel.Paint+=PanelBorder;
      rawLabel=Line(Ui.T("Original","متن اصلی"),9,true);
      useRaw=ButtonFor(Ui.T("Use original","جایگزینی"),false);useRaw.BackColor=Ui.Canvas;useRaw.Click+=(s,e)=>UseRawTranscript();
      RawEditor=CreateText(true,rawText);rawPanel.Controls.AddRange(new Control[]{rawLabel,useRaw,RawEditor});
      chips=new FlowLayoutPanel{WrapContents=false,BorderStyle=BorderStyle.None,BackColor=Ui.Paper,RightToLeft=Ui.Persian?RightToLeft.Yes:RightToLeft.No,AccessibleName=Ui.T("Spelling suggestions","پیشنهادهای املا"),Visible=false};
      undoFix=ButtonFor(Ui.T("Undo fix","واگرد"),false);undoFix.Enabled=corrections.Count>0;undoFix.AccessibleName=Ui.T("Undo correction (Ctrl+Z)","واگرد اصلاح (Ctrl+Z)");undoFix.Click+=(s,e)=>UndoCorrection();
      insert=ButtonFor(Ui.T("Insert text","درج متن"),true);
      copy=ButtonFor(Ui.T("Copy","کپی"),false);
      hint=Line(HintDefault,9,false);
      retry=new ToolStripMenuItem(Ui.T("Retry","تلاش دوباره")){Enabled=hasAudio};
      retry.Click+=async(s,e)=>await retryAudio();
      BuildNoteMenu();
      insert.Click+=async(s,e)=>{
        if(notesOnly)return;
        if(sampleOnly){Close();return;}
        if(!canInsert){hint.Text=ChooseHint;return;}
        insert.Enabled=false;
        try{
          bool success=await insertText();
          if(!IsDisposed)hint.Text=success?Ui.T("Inserted without sending Enter.","متن بدون ارسال پیام درج شد."):ChooseHint;
        }finally{if(!IsDisposed)insert.Enabled=!String.IsNullOrWhiteSpace(Editor.Text);}
      };
      copy.Click+=(s,e)=>{
        if(notesOnly)return;
        try{
          if(!String.IsNullOrWhiteSpace(Editor.Text)){
            Clipboard.SetText(Editor.Text,TextDataFormat.UnicodeText);
            if(Copied!=null)Copied();hint.Text=Ui.T("Copied to the clipboard.","در حافظهٔ موقت کپی شد.");
          }
        }catch(ExternalException){hint.Text=Ui.T("Clipboard busy. Try again.","کپی ممکن نشد. دوباره تلاش کنید.");}
      };
      Editor.TextChanged+=(s,e)=>{
        if(settingTranscript||(applyingMarks&&!changingCorrection))return;
        spokenSuggestions=new List<Suggestion>();CancelEnglishPass();
        draft.Edit(Editor.Text,!changingCorrection&&!applyingMarks);
        undoFix.Enabled=corrections.Count>0;
        if(!applyingMarks){
          ClearMarks();draft.Confidence=new ConfidenceText(Editor.Text);
        }
        RefreshText();RefreshSuggestions();
        if(!sampleOnly&&!problem&&!applyingMarks)
          SetMessage(ManualEdits?Ui.T("Edited by you. The original is unchanged.","ویرایش شما • متن اصلی تغییر نکرده است."):Ui.T("Correction applied.","اصلاح انجام شد."),false);
        if(TranscriptChanged!=null)TranscriptChanged(Editor.Text);
      };
      Controls.AddRange(new Control[]{heading,rawToggle,nextMark,more,close,count,recovery,message,editorHost,rawPanel,chips,undoFix,copy,insert,hint});
      int tab=0;
      foreach(var control in new Control[]{editorHost,nextMark,rawToggle,rawPanel,chips,undoFix,copy,insert,more,close})control.TabIndex=tab++;
      SetRawTranscript(rawText);ArrangeReview();RefreshText();RefreshSuggestions();SetMessage("",false);
    }
    private static RightToLeft TextDirection(string text){return String.IsNullOrEmpty(text)||text.Any(letter=>letter>='\u0600'&&letter<='\u06ff'&&Char.IsLetter(letter))?RightToLeft.Yes:RightToLeft.No;}
    internal void SetTranscript(string text){
      text=text??"";
      if(Editor.Text==text||Editor.Text==text.Replace("\r\n","\n"))return;
      CancelEnglishPass();spokenSuggestions=new List<Suggestion>();spellingRevision++;
      settingTranscript=true;
      try{draft.Replace("",new ConfidenceText(text));ClearMarks();Editor.RightToLeft=TextDirection(text);Editor.Text=text;Editor.ClearUndo();RefreshText();RefreshSuggestions();}
      finally{settingTranscript=false;}
    }
    internal void SetRawTranscript(string text){rawTranscript=text??"";RawEditor.RightToLeft=TextDirection(rawTranscript);RawEditor.Text=rawTranscript;rawToggle.Enabled=rawTranscript.Length>0;if(rawTranscript.Length==0&&compare)ToggleRawView();}
    internal void ToggleRawView(){
      if(rawTranscript.Length==0&&!compare)return;
      compare=!compare;rawPanel.Visible=compare;
      rawToggle.Text=compare?Ui.T("Hide original","بستن متن اصلی"):Ui.T("Compare original","نمایش متن اصلی");
      ArrangeReview();if(currentSuggestions!=null)ShowSuggestions(currentSuggestions);
    }
    internal bool UseRawTranscript(){
      if(userEdited){hint.Text=Ui.T("Manual edits kept. Copy from the original if needed.","ویرایش حفظ شد. متن اصلی را کپی کنید.");return false;}
      if(rawTranscript.Length==0||Editor.Text==rawTranscript)return false;
      string original=RawEditor.Text;
      if(Editor.Text==original)return false;
      var correction=new Correction {Start=0,Before=Editor.Text,After=original,Marked=hasMarks,Marks=uncertain.ToArray()};
      ReplaceCorrection(0,Editor.TextLength,original);corrections.Add(correction);undoFix.Enabled=true;hint.Text=Ui.T("Original restored. Use Undo fix to revert.","متن اصلی جایگزین شد. برای بازگشت واگرد را بزنید.");return true;
    }
    internal void SetMessage(string text,bool error){
      message.Text=String.IsNullOrWhiteSpace(Editor.Text)&&!error?Ui.T("Your words will appear here.","گفتار شما اینجا نوشته می‌شود."):text;
      message.ForeColor=error?Ui.Error:Ui.Muted;
      suggestionTips.SetToolTip(message,message.Text);
      problem=error;message.Cursor=error?Cursors.Hand:Cursors.Default;
      if(error){message.AccessibleDescription=Ui.T("Open settings with Alt+S","تنظیمات با Alt+S");hint.Text=message.AccessibleDescription;}
      else if(hint.Text==message.AccessibleDescription)hint.Text=canInsert?HintDefault:ChooseHint;
    }
    private void RefreshText(){
      bool any=!String.IsNullOrWhiteSpace(Editor.Text);insert.Enabled=sampleOnly||any&&!notesOnly;copy.Enabled=any&&!notesOnly;
      count.Text=(any?Editor.Text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries).Length:0)+Ui.T(" words · "," واژه · ")+Editor.TextLength+Ui.T(" chars"," نویسه");
    }
    private void RefreshSuggestions(){
      suggestionTimer.Stop();chips.Enabled=false;currentSuggestions=null;
      if(IsDisposed||String.IsNullOrWhiteSpace(Editor.Text)){ClearSuggestionControls();chips.Visible=false;return;}
      suggestionTimer.Start();
    }
    private async Task SearchSuggestions(){
      suggestionTimer.Stop();if(IsDisposed||Disposing)return;
      if(suggestionBusy){suggestionTimer.Start();return;}
      suggestionBusy=true;int revision=textRevision;string text=Editor.Text;
      try{
        SuggestionRuns++;string saved=personal;int version=spellingRevision;var spoken=spokenSuggestions;
        var merged=await Task.Run(()=>{
          var list=search.Find(text);
          list.InsertRange(0,spoken);
          list.InsertRange(0,SuggestedSpellings.Find(text,saved));
          return list;
        });
        if(version!=spellingRevision)return;
        if(IsDisposed||Disposing||revision!=textRevision)return;
        ShowSuggestions(merged);
      }catch(Exception){if(!IsDisposed&&!Disposing&&revision==textRevision){ClearSuggestionControls();chips.Visible=false;hint.Text=Ui.T("Suggestions unavailable. Your text is unchanged.","پیشنهاد در دسترس نیست. متن تغییری نکرد.");}}
      finally{suggestionBusy=false;}
    }
    private void ClearSuggestionControls(){
      if(suggestionMenu!=null){suggestionMenu.Dispose();suggestionMenu=null;}
      while(chips.Controls.Count>0){var c=chips.Controls[0];suggestionTips.SetToolTip(c,null);c.Dispose();}
      HasSuggestions=false;SuggestionChipCount=0;
    }
    private void ShowSuggestions(List<Suggestion> merged){
      currentSuggestions=merged;
      chips.SuspendLayout();ClearSuggestionControls();
      try{
        var available=merged.Where(item=>!draft.Kept.Contains(item.Start)).ToList();
        if(available.Count==0){chips.Visible=false;return;}
        int revision=textRevision;
        Suggestion first=available[0];
        int extra=available.Count-1;
        var source=ButtonFor(first.Original,false);source.AccessibleName=Ui.T("Check spelling","اصلاح املا")+" "+first.Original;
        source.Click+=(s,e)=>{if(textRevision==revision){Editor.Select(first.Start,first.Length);Editor.Focus();Editor.ScrollToCaret();}};
        var fix=ButtonFor(first.Options[0],false);fix.Selected=true;
        fix.Click+=(s,e)=>ApplySuggestion(first,first.Options[0],revision);
        var keep=ButtonFor(Ui.T("Keep","حفظ"),false);keep.Click+=(s,e)=>Keep(first,revision);
        int space=chips.ClientSize.Width;
        int pad=Px(4),action=Px(52),overflow=Px(54);
        int cell=Math.Max(Px(46),(space-action-overflow-4*pad)/2);
        foreach(var c in new[]{source,fix,keep}){
          c.Size=new Size(c==keep?action:cell,Px(32));c.Margin=new Padding(0,0,pad,0);
          suggestionTips.SetToolTip(c,c.Text);chips.Controls.Add(c);
        }
        var moreFix=ButtonFor(extra>0?"+"+extra:"…",false);
        moreFix.AccessibleName=Ui.T("More spelling corrections","اصلاح‌های بیشتر");
        moreFix.Size=new Size(overflow,Px(32));moreFix.Margin=Padding.Empty;
        moreFix.Click+=(s,e)=>SuggestionOptions(available,revision,moreFix);chips.Controls.Add(moreFix);
        HasSuggestions=true;SuggestionChipCount=available.Count;chips.Enabled=true;chips.Visible=true;
      }finally{chips.ResumeLayout();}
    }
    private void Keep(Suggestion item,int revision){
      if(textRevision!=revision||currentSuggestions==null)return;
      draft.Kept.Add(item.Start);ShowSuggestions(currentSuggestions);hint.Text=Ui.T("Kept this occurrence.","این واژه حفظ شد.");
    }
    private void SuggestionOptions(List<Suggestion> available,int revision,Control button){
      if(revision!=textRevision)return;
      if(suggestionMenu!=null)suggestionMenu.Dispose();
      var popup=new ContextMenuStrip();Ui.Menu(popup);suggestionMenu=popup;
      popup.Closed+=(s,e)=>{if(suggestionMenu==popup)suggestionMenu=null;popup.Dispose();};
      foreach(var item in available){
        var group=new ToolStripMenuItem(item.Original+"   ·   "+(item.Start+1));
        foreach(string word in item.Options)group.DropDownItems.Add(word,null,(s,e)=>ApplySuggestion(item,word,revision));
        group.DropDownItems.Add(Ui.T("Keep as written","حفظ همین واژه"),null,(s,e)=>Keep(item,revision));
        if(GlossaryRequested!=null)group.DropDownItems.Add(Ui.T("Add to glossary…","افزودن به واژه‌نامه…"),null,(s,e)=>{if(textRevision==revision)GlossaryRequested(item.Original,item.Options[0]);});
        popup.Items.Add(group);
      }
      popup.Show(button,new Point(0,button.Height));
    }
    internal bool ApplySuggestion(Suggestion suggestion,string option,int revision){
      if(IsDisposed||revision!=textRevision||String.IsNullOrEmpty(option)||suggestion.Options==null||Array.IndexOf(suggestion.Options,option)<0)return false;
      if(suggestion.Start<0||suggestion.Length<1||suggestion.Start>Editor.TextLength-suggestion.Length)return false;
      if(Editor.Text.Substring(suggestion.Start,suggestion.Length)!=suggestion.Original)return false;
      var correction=new Correction {Start=suggestion.Start,Before=suggestion.Original,After=option,Marked=hasMarks,Marks=uncertain.ToArray()};
      var proposals=spokenSuggestions;
      ReplaceCorrection(correction.Start,suggestion.Length,option);
      KeepOtherSpellings(suggestion,proposals,option.Length-suggestion.Length);
      if(correction.Marks.Length!=0){
        var remaining=new List<ConfidenceSpan>();
        foreach(var old in correction.Marks){
          if(old.Start+old.Length<=suggestion.Start)remaining.Add(old);
          else if(old.Start>=suggestion.Start+suggestion.Length)remaining.Add(new ConfidenceSpan{Start=old.Start+option.Length-suggestion.Length,Length=old.Length});
        }
        SetConfidence(new ConfidenceText(Editor.Text,remaining));
      }
      if(corrections.Count==20)corrections.RemoveAt(0);corrections.Add(correction);undoFix.Enabled=true;
      hint.Text=Ui.T("Changed one occurrence. Undo fix restores it.","فقط همین واژه اصلاح شد.");return true;
    }
    internal void UndoCorrection(){
      if(IsDisposed||corrections.Count==0)return;
      var correction=corrections[corrections.Count-1];
      if(correction.Start>Editor.TextLength-correction.After.Length||Editor.Text.Substring(correction.Start,correction.After.Length)!=correction.After){corrections.Clear();undoFix.Enabled=false;return;}
      string expected=Editor.Text.Remove(correction.Start,correction.After.Length).Insert(correction.Start,correction.Before);
      changingCorrection=true;applyingMarks=true;
      try{
        int attempts=0;while(Editor.CanUndo&&Editor.Text!=expected&&attempts++<32)Editor.Undo();
        // A theme change recreates RichEdit. The revision-checked draft still owns the correction.
        if(Editor.Text!=expected){Editor.Text=expected;Editor.ClearUndo();SetConfidence(new ConfidenceText(expected,correction.Marks==null?new List<ConfidenceSpan>():correction.Marks.ToList()));}
      }
      finally{changingCorrection=false;applyingMarks=false;}
      if(Editor.Text==expected){if(!problem)SetMessage(Ui.T("Correction undone.","اصلاح برگردانده شد."),false);corrections.RemoveAt(corrections.Count-1);hasMarks=correction.Marked;uncertain.Clear();if(correction.Marks!=null)uncertain.AddRange(correction.Marks);draft.Confidence=new ConfidenceText(Editor.Text,uncertain);UpdateMarks();Editor.Select(correction.Start,correction.Before.Length);hint.Text=Ui.T("Correction undone.","اصلاح برگردانده شد.");}
      else{corrections.Clear();hint.Text=Ui.T("Use Ctrl+Z to undo edits.","برای واگرد از Ctrl+Z استفاده کنید.");}
      undoFix.Enabled=corrections.Count>0;Editor.Focus();
    }
    private void ReplaceCorrection(int start,int length,string text){
      changingCorrection=true;
      try{Editor.Select(start,length);Editor.SelectedText=text;Editor.Select(start,text.Length);Editor.Focus();}
      finally{changingCorrection=false;}
    }
    protected override void Dispose(bool disposing){
      if(disposing){CancelEnglishPass();audioPlayer.Dispose();if(noteMenu!=null)noteMenu.Dispose();suggestionTimer.Stop();suggestionTimer.Dispose();suggestionTips.Dispose();if(suggestionMenu!=null){suggestionMenu.Dispose();suggestionMenu=null;}}
      base.Dispose(disposing);
    }
    protected override void OnShown(EventArgs e){base.OnShown(e);ArrangeReview();new SmoothEdges(this,()=>Px(12));}
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Ui.Shape(this,Px(12));}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.Clear(Ui.Paper);}
    protected override bool ProcessCmdKey(ref Message message,Keys key){
      if(notesOnly&&(key==(Keys.Control|Keys.C)||key==(Keys.Control|Keys.X)||key==(Keys.Control|Keys.Insert)||key==(Keys.Shift|Keys.Delete)))return true;
      if(key==(Keys.Control|Keys.S)){if(ExportRequested!=null)ExportRequested();return true;}
      if(key==(Keys.Control|Keys.F8))return AcceptDifference();
      if(key==Keys.F8||key==(Keys.Shift|Keys.F8))return NextDifference((key&Keys.Shift)!=0)||NextMark((key&Keys.Shift)!=0);
      if(key==Keys.Escape){Collapse();return true;}
      if(key==(Keys.Control|Keys.Enter)){insert.PerformClick();return true;}
      if(key==(Keys.Control|Keys.Shift|Keys.O)){rawToggle.PerformClick();return true;}
      if(key==(Keys.Alt|Keys.S)&&OpenSettingsRequested!=null){OpenSettingsRequested();return true;}
      if(key==(Keys.Alt|Keys.M)){more.PerformClick();return true;}if(key==(Keys.Control|Keys.Z)&&corrections.Count>0){UndoCorrection();return true;}return base.ProcessCmdKey(ref message,key);}
  }
}
