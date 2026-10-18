using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed class PreviewForm : Form {
    internal RichTextBox Editor {get;private set;}
    internal event Action<string> TranscriptChanged;
    private bool applyingMarks;
    private bool hasMarks,suggestionBusy;
    private readonly Timer suggestionTimer=new Timer {Interval=200};
    private readonly ToolTip suggestionTips=new ToolTip();
    private readonly SuggestionSearch search;
    private ContextMenuStrip suggestionMenu;
    internal int SuggestionRuns {get;private set;}
    private bool changingCorrection;
    private int textRevision;
    private readonly List<Correction> corrections=new List<Correction>();
    private PillButton undoFix;
    private struct Correction {internal int Start;internal string Before,After;internal bool Marked;}
    internal void SetMarks(List<string> marks){
      if(IsDisposed||Editor==null)return;
      applyingMarks=true;
      try{
        ClearMarks();
        if(marks==null)return;
        string text=Editor.Text;
        foreach(string word in marks){
          if(String.IsNullOrEmpty(word))continue;
          int index=text.IndexOf(word,StringComparison.Ordinal);
          if(index<0)continue;
          Editor.Select(index,word.Length);
          using(var font=new Font(Editor.Font,FontStyle.Underline))Editor.SelectionFont=font;
          hasMarks=true;
        }
        Editor.Select(0,0);
      }finally{applyingMarks=false;}
    }
    internal void ClearMarks(){
      if(IsDisposed||Editor==null||!hasMarks)return;
      int start=Editor.SelectionStart,length=Editor.SelectionLength;
      Editor.SelectAll();using(var font=new Font(Editor.Font,FontStyle.Regular))Editor.SelectionFont=font;hasMarks=false;
      Editor.Select(start,length);
    }
    internal bool HasSuggestions {get;private set;}
    internal int SuggestionChipCount {get;private set;}
    private readonly Label count,message,hint;
    private readonly PillButton insert,copy,retry;
    private readonly Panel editorHost,chips;
    internal PreviewForm(string text,bool hasAudio,Func<Task<bool>> insertText,Func<Task> retryAudio,string vocabulary=null) {
      search=new SuggestionSearch(String.Join(" ",vocabulary??String.Empty,MedicalTerms.KnownWords(),Abbreviations.KnownWords()));
      suggestionTimer.Tick+=async(s,e)=>await SearchSuggestions();
      AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
      Font=new Font("Segoe UI",9);Text="Ava - Transcript preview";ClientSize=new Size(388,392);
      FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;BackColor=Ui.Paper;ForeColor=Ui.Ink;
      SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
      var title=new Label {Text="Your transcript",Font=new Font("Segoe UI",12,FontStyle.Bold),Location=new Point(20,16),Size=new Size(194,26)};
      undoFix=Ui.Action("Undo fix",220,12,78,32);undoFix.Enabled=false;undoFix.AccessibleName="Undo last suggested correction (Ctrl+Z)";undoFix.Click+=(s,e)=>UndoCorrection();
      var close=Ui.Action("Collapse",304,12,68,32);close.AccessibleName="Collapse transcript preview";close.Click+=(s,e)=>Close();
      count=new Label {Location=new Point(20,45),Size=new Size(330,18),ForeColor=Ui.Muted};
      message=new Label {Location=new Point(20,66),Size=new Size(348,44),ForeColor=Ui.Muted};
      editorHost=new Panel {Location=new Point(20,116),Size=new Size(348,144),BackColor=Ui.Canvas};
      Editor=new RichTextBox {DetectUrls=false,Multiline=true,WordWrap=true,ScrollBars=RichTextBoxScrollBars.Vertical,BorderStyle=BorderStyle.None,RightToLeft=TextDirection(text),Font=new Font("Tahoma",11),BackColor=Ui.Canvas,ForeColor=Ui.Ink,Location=new Point(12,12),Size=new Size(324,120),AccessibleName="Editable Persian and English transcript"};
      editorHost.Controls.Add(Editor);Editor.Text=text;
      chips=new FlowLayoutPanel {Location=new Point(20,266),Size=new Size(348,38),BorderStyle=BorderStyle.None,BackColor=Ui.Paper,RightToLeft=RightToLeft.Yes,AccessibleName="Persian spelling suggestions",Visible=false};
      insert=Ui.Action("Insert text",20,310,134,38,true);insert.AccessibleName="Insert transcript into the previous text field";
      copy=Ui.Action("Copy",162,310,96,38);retry=Ui.Action("Retry",266,310,102,38);retry.Enabled=hasAudio;
      hint=new Label {Text="Choose a correction to change just that occurrence.",ForeColor=Ui.Muted,Location=new Point(20,356),Size=new Size(348,22)};
      insert.Click+=async(s,e)=>{insert.Enabled=false;bool success=await insertText();if(!IsDisposed){hint.Text=success?"Inserted. No Enter was sent.":"Click a text field, then use your Insert shortcut.";insert.Enabled=!String.IsNullOrWhiteSpace(Editor.Text);}};
      copy.Click+=(s,e)=>{try{if(!String.IsNullOrWhiteSpace(Editor.Text)){Clipboard.SetText(Editor.Text,TextDataFormat.UnicodeText);hint.Text="Copied. Paste it wherever you need it.";}}catch(ExternalException){hint.Text="Clipboard is busy. Try Copy again.";}};
      retry.Click+=async(s,e)=>await retryAudio();
      Editor.TextChanged+=(s,e)=>{textRevision++;if(!changingCorrection)corrections.Clear();undoFix.Enabled=corrections.Count>0;if(!applyingMarks)ClearMarks();RefreshText();RefreshSuggestions();if(TranscriptChanged!=null)TranscriptChanged(Editor.Text);};
      Controls.AddRange(new Control[]{title,undoFix,close,count,message,editorHost,chips,insert,copy,retry,hint});
      RefreshText();RefreshSuggestions();SetMessage("Edit freely. Changes stay here until Ava closes.",false);
    }
    private static RightToLeft TextDirection(string text){return String.IsNullOrEmpty(text)||text.Any(letter=>letter>='\u0600'&&letter<='\u06ff'&&Char.IsLetter(letter))?RightToLeft.Yes:RightToLeft.No;}
    internal void SetTranscript(string text){if(Editor.Text!=text){Editor.RightToLeft=TextDirection(text);Editor.Text=text;}}
    internal void SetMessage(string text,bool error){message.Text=String.IsNullOrWhiteSpace(Editor.Text)&&!error?"Your words will appear here. Record in Persian, English, or both.":text;message.ForeColor=error?Ui.Error:Ui.Muted;}
    private void RefreshText(){bool any=!String.IsNullOrWhiteSpace(Editor.Text);insert.Enabled=copy.Enabled=any;count.Text=(any?Editor.Text.Split((char[])null,StringSplitOptions.RemoveEmptyEntries).Length:0)+" words · فارسی + English";}
    private void RefreshSuggestions(){
      suggestionTimer.Stop();chips.Enabled=false;
      if(IsDisposed||String.IsNullOrWhiteSpace(Editor.Text)){ClearSuggestionControls();chips.Visible=false;return;}
      suggestionTimer.Start();
    }
    private async Task SearchSuggestions(){
      suggestionTimer.Stop();if(IsDisposed||Disposing)return;
      if(suggestionBusy){suggestionTimer.Start();return;}
      suggestionBusy=true;int revision=textRevision;string text=Editor.Text;
      try{
        SuggestionRuns++;var merged=await Task.Run(()=>search.Find(text));
        if(IsDisposed||Disposing||revision!=textRevision)return;
        ShowSuggestions(merged);
      }catch(Exception){if(!IsDisposed&&!Disposing&&revision==textRevision){ClearSuggestionControls();chips.Visible=false;hint.Text="Suggestions unavailable. Your text is unchanged.";}}
      finally{suggestionBusy=false;}
    }
    private void ClearSuggestionControls(){
      if(suggestionMenu!=null){suggestionMenu.Dispose();suggestionMenu=null;}
      suggestionTips.RemoveAll();while(chips.Controls.Count>0)chips.Controls[0].Dispose();
      HasSuggestions=false;SuggestionChipCount=0;
    }
    private void ShowSuggestions(List<Suggestion> merged){
      chips.SuspendLayout();ClearSuggestionControls();
      try{
      if(merged.Count==0){chips.Visible=false;return;}
      var show=merged.Take(8).ToList();
      chips.Controls.Add(new Label {Text="Fix",ForeColor=Ui.Muted,AutoSize=false,Size=new Size(36,28),TextAlign=ContentAlignment.MiddleLeft});
      foreach(var suggestion in show)chips.Controls.Add(Chip(suggestion));
      if(merged.Count>show.Count){var more=new Label{Text="+"+(merged.Count-show.Count)+" more",ForeColor=Ui.Muted,AutoSize=false,Size=new Size(90,28),TextAlign=ContentAlignment.MiddleLeft};chips.Controls.Add(more);}
      HasSuggestions=true;SuggestionChipCount=show.Count;chips.Enabled=true;chips.Visible=true;chips.Invalidate();
      }finally{chips.ResumeLayout();}
    }
    private PillButton Chip(Suggestion suggestion){
      int revision=textRevision;
      string label=suggestion.Original+"?";
      var chip=new PillButton {Text=label,AutoSize=false,Circle=false};
      chip.Size=new Size(Math.Min(150,TextRenderer.MeasureText(label,chip.Font).Width+22),28);
      chip.AccessibleName=suggestion.Kind+": "+suggestion.Original+" at character "+(suggestion.Start+1)+". "+suggestion.Options.Length+" suggestion"+(suggestion.Options.Length==1?"":"s")+" available.";
      suggestionTips.SetToolTip(chip,suggestion.Kind+". Suggested: "+String.Join("  |  ",suggestion.Options));
      chip.Click+=(s,e)=>{
        if(revision!=textRevision)return;
        if(suggestionMenu!=null)suggestionMenu.Dispose();
        var menu=new ContextMenuStrip {RightToLeft=RightToLeft.Yes,Font=new Font("Segoe UI",10)};
        suggestionMenu=menu;menu.Closed+=(s2,e2)=>{if(suggestionMenu==menu)suggestionMenu=null;menu.Dispose();};
        foreach(string option in suggestion.Options)menu.Items.Add(option,null,(s2,e2)=>ApplySuggestion(suggestion,option,revision));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Keep as written",null,(s2,e2)=>{});
        menu.Show(chip,new Point(chip.Width/2,chip.Height+2));
      };
      return chip;
    }
    internal bool ApplySuggestion(Suggestion suggestion,string option,int revision){
      if(IsDisposed||revision!=textRevision||String.IsNullOrEmpty(option)||suggestion.Options==null||Array.IndexOf(suggestion.Options,option)<0)return false;
      if(suggestion.Start<0||suggestion.Length<1||suggestion.Start>Editor.TextLength-suggestion.Length)return false;
      if(Editor.Text.Substring(suggestion.Start,suggestion.Length)!=suggestion.Original)return false;
      var correction=new Correction {Start=suggestion.Start,Before=suggestion.Original,After=option,Marked=hasMarks};
      ReplaceCorrection(correction.Start,suggestion.Length,option);
      if(corrections.Count==20)corrections.RemoveAt(0);corrections.Add(correction);undoFix.Enabled=true;
      hint.Text="Changed one occurrence. Undo fix restores it.";return true;
    }
    internal void UndoCorrection(){
      if(IsDisposed||corrections.Count==0)return;
      var correction=corrections[corrections.Count-1];
      if(correction.Start>Editor.TextLength-correction.After.Length||Editor.Text.Substring(correction.Start,correction.After.Length)!=correction.After){corrections.Clear();undoFix.Enabled=false;return;}
      string expected=Editor.Text.Remove(correction.Start,correction.After.Length).Insert(correction.Start,correction.Before);
      changingCorrection=true;applyingMarks=true;
      try{int attempts=0;while(Editor.CanUndo&&Editor.Text!=expected&&attempts++<32)Editor.Undo();}
      finally{changingCorrection=false;applyingMarks=false;}
      if(Editor.Text==expected){corrections.RemoveAt(corrections.Count-1);hasMarks=correction.Marked;Editor.Select(correction.Start,correction.Before.Length);hint.Text="Correction undone. Your original wording is restored.";}
      else{corrections.Clear();hint.Text="Use Ctrl+Z to continue undoing your edits.";}
      undoFix.Enabled=corrections.Count>0;Editor.Focus();
    }
    private void ReplaceCorrection(int start,int length,string text){
      changingCorrection=true;
      try{Editor.Select(start,length);Editor.SelectedText=text;Editor.Select(start,text.Length);Editor.Focus();}
      finally{changingCorrection=false;}
    }
    protected override void Dispose(bool disposing){
      if(disposing){suggestionTimer.Stop();suggestionTimer.Dispose();suggestionTips.Dispose();if(suggestionMenu!=null){suggestionMenu.Dispose();suggestionMenu=null;}}
      base.Dispose(disposing);
    }
    protected override void OnShown(EventArgs e){base.OnShown(e);new SmoothEdges(this,()=>16);}
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);Ui.Shape(this,16);}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.Clear(Ui.Paper);}
    protected override bool ProcessCmdKey(ref Message message,Keys key){if(key==Keys.Escape){Close();return true;}if(key==(Keys.Control|Keys.Z)&&corrections.Count>0){UndoCorrection();return true;}return base.ProcessCmdKey(ref message,key);}
  }
}
