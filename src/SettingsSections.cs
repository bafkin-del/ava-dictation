using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Ava {
  internal sealed partial class SettingsDialog {
    internal Func<Shortcut,Shortcut,bool> CanReserve;
    internal int InitialSection;
    internal bool Registered,PersianUi,ReduceMotion,ClearRequested;
    internal string Theme;
    private readonly Panel navigation=new Panel{AutoScroll=true,BackColor=Ui.Canvas};
    private readonly ComboBox compactNavigation=new DialogChoice{DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly Label heading=new Label{Font=Ui.Face(16,true),TextAlign=ContentAlignment.MiddleLeft};
    private sealed class SectionPage:TabPage {
      internal SectionPage(string title):base(title){BackColor=Ui.Paper;AutoScroll=true;DoubleBuffered=true;}
      protected override void OnPaintBackground(PaintEventArgs e){
        e.Graphics.Clear(Ui.Canvas);
        float scale=e.Graphics.DpiX/96f;
        Ui.RoundedFill(e.Graphics,new RectangleF(.5f,.5f,ClientSize.Width-1,ClientSize.Height-1),17*scale,Ui.Paper,Ui.Paper,Ui.Line);
      }
    }
    private static void DivideAbove(TabPage page,Control first){
      page.Paint+=(s,e)=>{
        if(!first.Visible)return;
        float y=first.Top-7*e.Graphics.DpiX/96f;
        using(var line=new Pen(Ui.Line))e.Graphics.DrawLine(line,first.Left,y,first.Right,y);
      };
    }
    private sealed class SectionPages:TabControl {
      protected override void WndProc(ref Message m){
        // The sidebar and the compact picker replace native tab headers.
        if(m.Msg==0x1328&&!DesignMode){m.Result=IntPtr.Zero;return;}
        base.WndProc(ref m);
      }
    }
    private void BuildNavigation(){
      if(Ui.Persian){RightToLeft=RightToLeft.Yes;RightToLeftLayout=true;pages.RightToLeftLayout=true;}
      Place(this,navigation,19,17,185,489);navigation.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom;
      var title=Place(navigation,new Label{Text=Ui.T("Settings","تنظیمات"),Font=Ui.Face(14,true),ForeColor=Ui.Ink},0,7,172,36);
      Ui.DialogHeader(navigation,title,1);
      Place(this,heading,17,226,444,40);
      Place(this,compactNavigation,14,16,270,30);compactNavigation.Visible=false;compactNavigation.AccessibleName=pages.AccessibleName;
      foreach(TabPage page in pages.TabPages){
        int index=pages.TabPages.IndexOf(page);
        var button=Place(navigation,new PillButton{Nav=true,Text=page.Text,AccessibleName=page.Text,Font=Ui.Face(10,true)},55+index*48,0,184,42);
        button.TabIndex=index+1;button.Click+=(s,e)=>pages.SelectedTab=page;
        compactNavigation.Items.Add(page.Text);
      }
      Action select=()=>{
        int index=pages.SelectedIndex;if(index<0)return;
        heading.Text=pages.SelectedTab.Text;compactNavigation.SelectedIndex=index;
        int n=0;foreach(var b in navigation.Controls.OfType<PillButton>()){
          b.Selected=index==n++;b.Invalidate();
        }
      };
      pages.SelectedIndexChanged+=(s,e)=>select();
      compactNavigation.SelectedIndexChanged+=(s,e)=>{if(compactNavigation.SelectedIndex>=0)pages.SelectedIndex=compactNavigation.SelectedIndex;};
      pages.SelectedIndex=0;select();
      navigation.TabIndex=0;compactNavigation.TabIndex=0;pages.TabIndex=1;
    }
    private void FitScreen(){
      var a=Screen.FromControl(this).WorkingArea;
      float scale=pages.Width/492f;
      if(Width>a.Width-16||a.Height<485*scale){
        compactNavigation.Width=Math.Min(compactNavigation.Width,Math.Max(60,a.Width-(int)(100*scale)));
        navigation.Visible=heading.Visible=false;compactNavigation.Visible=true;
        pages.Left=(int)(16*scale);pages.Width=ClientSize.Width-2*pages.Left;
      }
      Size=new Size(Math.Min(Width,a.Width-12),Math.Min(Height,a.Height-12));
      Location=new Point(a.Left+(a.Width-Width)/2,a.Top+(a.Height-Height)/2);
    }
    private static RadioButton Mode(Control page,string text,bool value,int y,string name=null){
      return Place(page,new ModeChoice{Text=text,Checked=value,AccessibleName=name??text},y,20,440,32);
    }
    internal static string DiagnosticReport(string model,bool warm,bool registered,int inputs,out string code){
      bool[] flags;
      return DiagnosticReport(model,warm,registered,inputs,out code,out flags);
    }
    private static string DiagnosticReport(string model,bool warm,bool registered,int inputs,out string code,out bool[] flags){
      // Export only enumerated file states and counts, never free-form strings.
      bool engine=OfflineTranscriber.Available(OfflineTranscriber.EnginePath);
      bool worker=OfflineTranscriber.Available(OfflineTranscriber.WorkerPath);
      bool installed=OfflineTranscriber.Available(OfflineTranscriber.ModelPath(model));
      if(model=="offline-combined")installed=installed&&OfflineTranscriber.SetupError("offline-lombalo")==null;
      flags=new[]{engine,installed,worker,warm,inputs>0,registered};
      code=!engine?"AVA-101":!installed?"AVA-102":warm&&!worker?"AVA-103":inputs==0?"AVA-201":!registered?"AVA-301":"AVA-OK";
      return String.Join(Environment.NewLine,new[]{"Ava · "+code,"Offline engine    "+engine,"Selected model    "+installed,
        "Warm worker file    "+worker,"Keep warm    "+warm,"Input count    "+inputs,"Global shortcuts registered    "+registered});
    }
    private static string Memory(){
      int id=WarmOffline.WorkerId;
      if(id>0)try{using(var child=Process.GetProcessById(id))return Ui.T("Worker RAM   ","حافظهٔ پردازشگر   ")+Ui.Ltr((child.WorkingSet64/1048576)+" MiB");}
        catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
      return Ui.T("Worker idle","پردازشگر خاموش");
    }
    private void BuildDiagnostics(TabPage page,Func<string> model,CheckBox warm){
      var report=Place(page,new Label{Font=Ui.Face(13,true),UseMnemonic=false},15,20,440,29);
      string[] labels={
        Ui.T("Offline engine","موتور آفلاین"),Ui.T("Selected model","مدل انتخاب‌شده"),
        Ui.T("Warm worker file","فایل پردازشگر"),Ui.T("Keep warm","نگهداری در حافظه"),
        Ui.T("Input count","تعداد ورودی‌ها"),Ui.T("Global shortcuts registered","ثبت میان‌برها")
      };
      var values=new Label[labels.Length];
      for(int i=0;i<values.Length;i++){
        Place(page,new Label{Text=labels[i]},55+i*29,20,308,23);
        values[i]=Place(page,new Label{Font=Ui.Face(9.5f,true),TextAlign=ContentAlignment.TopRight,AccessibleName=labels[i]},
            55+i*29,330,130,23);
      }
      var refresh=Place(page,new DialogButton{Text=Ui.T("Run checks","بررسی محلی")},241,20,132,34);
      var copy=Place(page,new DialogButton{Text=Ui.T("Copy code","کپی کد")},241,161,135,34);
      var export=Place(page,new DialogButton{Text=Ui.T("Export report…","ذخیرهٔ گزارش…")},241,305,155,34);
      var info=Place(page,new Label{Text=Ui.T("The report contains file checks, input count and shortcut status only. It excludes names, paths, keys, notes, audio and vocabulary.","گزارش فقط شامل وضعیت فایل‌ها، تعداد ورودی‌ها و میان‌برهاست. صدا، متن، نام، مسیر، کلید و واژه‌نامه در آن ذخیره نمی‌شود."),ForeColor=Ui.Muted},296,20,440,76);
      var feedback=Place(page,new Label{ForeColor=Ui.Link},info.Bottom,20,440,60);
      string code="",result="";
      Action check=()=>{
        bool[] flags;
        int inputs=Microphones.All().Length-1;
        result=DiagnosticReport(model(),warm.Checked,Registered,inputs,out code,out flags);
        report.Text=Ui.Ltr(code);
        report.ForeColor=code=="AVA-OK"?Ui.Success:Ui.Error;
        for(int i=0;i<values.Length;i++){
          values[i].Text=i==4?inputs.ToString():flags[i]?Ui.T("Yes","بله"):Ui.T("No","خیر");
          bool optional=i==3||i==2&&!warm.Checked;
          values[i].ForeColor=optional?Ui.Muted:flags[i]?Ui.Success:Ui.Error;
        }
        feedback.Text=Memory();
      };
      pages.SelectedIndexChanged+=(s,e)=>{if(pages.SelectedTab==page)check();};
      refresh.Click+=(s,e)=>check();
      copy.Click+=(s,e)=>{try{Clipboard.SetText(code);feedback.Text=Ui.T("Copied  ","کپی شد  ")+code;}catch(System.Runtime.InteropServices.ExternalException){feedback.Text=Ui.T("Clipboard unavailable","کلیپ‌بورد در دسترس نیست");}};
      export.Click+=(s,e)=>{
        using(var file=new SaveFileDialog{FileName="Ava-diagnostics.txt",Filter="Text (*.txt)|*.txt"}){
          if(file.ShowDialog(this)!=DialogResult.OK)return;
          try{FloatingForm.WriteText(file.FileName,result);feedback.Text=Ui.T("Report saved","گزارش ذخیره شد");}
          catch(Exception error){if(!LocalStore.IsStorageError(error))throw;feedback.Text=Ui.T("Could not save this file.","ذخیرهٔ فایل ممکن نیست.");}
        }
      };
    }
  }
}
