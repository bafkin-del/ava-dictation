using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Ava {
  // Plain phrase pairs remain the default on disk. Optional headers organize
  // groups inside the existing per-user protected file. No transcript is saved.
  internal sealed class SpellingBook {
    static readonly string[] Names={"Everyday","Software","Medical"};
    internal readonly string[] Pages={"","",""};
    internal readonly bool[] Enabled={true,true,true};
    internal const int Limit=16000;
    internal SpellingBook(string value){
      if(value==null)value="";
      if(value.Length>Limit)throw new FormatException(Ui.T("Spelling list exceeds 16,000 characters.","فهرست املا بیش از ۱۶۰۰۰ نویسه است."));
      var pages=Names.Select(x=>new StringBuilder()).ToArray();
      int page=0;
      foreach(string raw in value.Split('\n')){
        string line=raw.TrimEnd('\r');
        if(line.StartsWith("[",StringComparison.Ordinal)&&line.EndsWith("]",StringComparison.Ordinal)&&!line.Contains("=")){
          string name=line.Substring(1,line.Length-2);
          bool off=name.EndsWith(":off",StringComparison.Ordinal);
          int i=Array.IndexOf(Names,off?name.Substring(0,name.Length-4):name);
          if(i>=0){page=i;Enabled[page]=!off;continue;}
        }
        pages[page].AppendLine(line);
      }
      for(int i=0;i<Pages.Length;i++)Pages[i]=pages[i].ToString().TrimEnd('\r','\n');
    }
    internal Dictionary<string,string> Active(){
      var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
      for(int i=0;i<Pages.Length;i++){
        foreach(var pair in SuggestedSpellings.ParsePage(Pages[i])){
          if(!seen.Add(pair.Key))throw new FormatException(Ui.T("Use each phrase in one category only.","هر عبارت فقط در یک دسته ثبت شود."));
          if(Enabled[i])result.Add(pair.Key,pair.Value);
        }
      }
      return result;
    }
    internal string Encode(){
      Active();
      var sections=new List<string>();
      for(int i=0;i<Pages.Length;i++){
        string text=Pages[i].Trim();
        if(text.Length==0)continue;
        string header=i==0&&Enabled[i]?"":"["+Names[i]+(Enabled[i]?"":":off")+"]"+Environment.NewLine;
        sections.Add(header+text);
      }
      string result=String.Join(Environment.NewLine,sections);
      if(result.Length>Limit)throw new FormatException(Ui.T("Spelling list exceeds 16,000 characters.","فهرست املا بیش از ۱۶۰۰۰ نویسه است."));
      return result;
    }
    internal bool Search(string term,int page,int start,out int group,out int offset){
      group=page;offset=-1;
      if(String.IsNullOrWhiteSpace(term))return false;
      for(int step=0;step<=Pages.Length;step++){
        int id=(page+step)%Pages.Length;
        int pos=Pages[id].IndexOf(term,step==0?Math.Min(start,Pages[id].Length):0,StringComparison.OrdinalIgnoreCase);
        if(pos>=0){group=id;offset=pos;return true;}
      }
      return false;
    }
  }

  internal sealed class SpellingDialog:Form {
    internal string Pairs {get;private set;}
    readonly SpellingBook book;
    readonly TextBox editor,query;
    readonly Label sample;
    readonly ComboBox group;
    readonly CheckBox enabled;
    readonly Button forget;
    int page;
    bool switching;
    internal SpellingDialog(string pairs,string selected){
      book=new SpellingBook(pairs);
      Text=Ui.T("Suggested spellings","املای پیشنهادی");BackColor=Ui.Paper;ForeColor=Ui.Ink;
      Font=Ui.Face(10);StartPosition=FormStartPosition.CenterParent;MinimizeBox=MaximizeBox=false;
      ClientSize=new Size(542,486);FormBorderStyle=FormBorderStyle.FixedDialog;KeyPreview=true;
      var title=new Label{Text=Ui.T("Suggested spellings","املای پیشنهادی"),Font=Ui.Face(15,true),Bounds=new Rectangle(22,13,498,36)};
      var help=new Label{Bounds=new Rectangle(22,57,498,43),ForeColor=Ui.Muted,Text=Ui.T("Enter one phrase = spelling per line. Ava saves the list on this PC and asks before changing a word.","هر سطر یک عبارت = املا. فهرست روی این رایانه ذخیره می‌شود. تغییر هر واژه به تأیید شما نیاز دارد.")};
      group=new DialogChoice{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(22,101,192,32),AccessibleName=Ui.T("Category","دسته")};
      group.Items.AddRange(new object[]{Ui.T("Everyday","روزمره"),Ui.T("Software","نرم‌افزار"),Ui.T("Medical","پزشکی")});
      group.SelectedIndex=0;
      enabled=new DialogSwitch{Bounds=new Rectangle(232,101,288,30),Text=Ui.T("Suggest words in this category","پیشنهاد واژه‌های این دسته")};
      query=new TextBox{Bounds=new Rectangle(22,142,350,28),AccessibleName=Ui.T("Find across categories","جستجو در همهٔ دسته‌ها")};
      var next=ButtonAt(Ui.T("Find next","بعدی"),384,138,136,false);
      editor=new TextBox{Multiline=true,MaxLength=SpellingBook.Limit,WordWrap=false,ScrollBars=ScrollBars.Both,Bounds=new Rectangle(22,182,498,184),Font=Ui.Face(11),AccessibleName=Text,HideSelection=false};
      sample=new Label{Bounds=new Rectangle(22,374,498,46),ForeColor=Ui.Link,UseMnemonic=false,AutoEllipsis=true,AccessibleName=Ui.T("Spelling preview","پیش‌نمایش املا")};
      forget=ButtonAt(Ui.T("Forget line","حذف سطر"),22,431,151,false);
      var save=ButtonAt(Ui.T("Save","ذخیره"),407,431,113,true);
      var cancel=ButtonAt(Ui.T("Cancel","لغو"),282,431,113,false);
      cancel.DialogResult=DialogResult.Cancel;
      Controls.AddRange(new Control[]{title,help,group,enabled,query,next,editor,sample,forget,cancel,save});
      if(Ui.Persian){RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;}
      Ui.DialogHeader(this,title,2);
      CancelButton=cancel;Ui.Skin(this);
      group.SelectedIndexChanged+=(s,e)=>SwitchTo(group.SelectedIndex);
      editor.TextChanged+=(s,e)=>PreviewLine();
      editor.KeyUp+=(s,e)=>PreviewLine();editor.MouseUp+=(s,e)=>PreviewLine();
      next.Click+=(s,e)=>FindNext();
      query.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;FindNext();}};
      KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.F){e.SuppressKeyPress=true;query.Focus();query.SelectAll();}};
      forget.Click+=(s,e)=>ForgetLine();
      save.Click+=(s,e)=>{
        try{Collect();Pairs=book.Encode();DialogResult=DialogResult.OK;}
        catch(FormatException ex){sample.ForeColor=Ui.Error;sample.Text=ex.Message;}
      };
      SwitchTo(0);
      if(!String.IsNullOrWhiteSpace(selected)&&selected.Length<=80&&selected.IndexOfAny(new[]{'\n','\r','='})<0){
        string append=(editor.TextLength==0?"":Environment.NewLine)+selected.Trim()+" = ";
        if(editor.TextLength+append.Length<=editor.MaxLength)editor.AppendText(append);
        PreviewLine();
      }
      ActiveControl=editor;
    }
    static Button ButtonAt(string text,int x,int y,int width,bool primary){
      return new DialogButton{Text=text,BackColor=primary?Ui.Accent:Ui.Canvas,Bounds=new Rectangle(x,y,width,36)};
    }
    void Collect(){book.Pages[page]=editor.Text;book.Enabled[page]=enabled.Checked;}
    void SwitchTo(int index){
      if(index<0)return;
      if(index!=page)Collect();
      page=index;switching=true;
      editor.Text=book.Pages[page];enabled.Checked=book.Enabled[page];
      switching=false;PreviewLine();
    }
    void FindNext(){
      Collect();int id,at;
      string term=query.Text.Trim();
      if(!book.Search(term,page,editor.SelectionStart+editor.SelectionLength,out id,out at)){
        sample.ForeColor=Ui.Muted;sample.Text=Ui.T("No match in any category.","در هیچ دسته‌ای پیدا نشد.");query.Focus();return;
      }
      group.SelectedIndex=id;editor.Focus();editor.Select(at,term.Length);editor.ScrollToCaret();PreviewLine();
    }
    void PreviewLine(){
      if(switching)return;
      int line=editor.GetLineFromCharIndex(editor.SelectionStart);
      string[] lines=editor.Lines;
      string row=line>=0&&line<lines.Length?lines[line].Trim():"";
      string[] parts=row.Split('=');
      sample.ForeColor=Ui.Link;forget.Enabled=row.Length>0;
      sample.Text=parts.Length==2&&parts.All(x=>x.Trim().Length>0)?
        parts[0].Trim()+(Ui.Persian?"  ←  ":"  →  ")+parts[1].Trim():Ui.T("Ctrl+F searches all three categories.","با Ctrl+F در هر سه دسته جستجو کنید.");
    }
    void ForgetLine(){
      int line=editor.GetLineFromCharIndex(editor.SelectionStart);
      int a=editor.GetFirstCharIndexFromLine(line);
      if(a<0)return;
      int b=editor.GetFirstCharIndexFromLine(line+1);
      editor.Select(a,(b<0?editor.TextLength:b)-a);editor.SelectedText="";
      editor.Focus();PreviewLine();
    }
  }
}
