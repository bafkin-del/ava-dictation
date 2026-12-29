using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal sealed partial class PreviewForm {
    void OfferWordingCheck(ToolStripMenuItem english){
      if(!WordingWorker.Installed)return;
      var command=new ToolStripMenuItem(Ui.T("Check mixed wording · offline","بررسی متن دوزبانه • آفلاین"));
      command.Name="CheckMixedWording";
      command.ToolTipText=Ui.T("Optional local AI suggestions for short Persian notes. Check every change.","پیشنهاد محلی برای یادداشت کوتاه فارسی. هر تغییر را بررسی کنید.");
      noteMenu.Items.Insert(3,command);
      command.Click+=async(s,e)=>{
        if(spellingPass!=null){CancelEnglishPass();return;}
        string text=Editor.Text,caption=command.Text;
        if(WordingCheck.Input(text)==""){
          hint.Text=Ui.T("Use 3–64 words of Persian or mixed speech without links.","متن فارسی یا دوزبانه، ۳ تا ۶۴ واژه بدون پیوند لازم است.");return;
        }
        int revision=textRevision;
        using(var cancel=new CancellationTokenSource()){
          spellingPass=cancel;english.Enabled=false;
          command.Text=Ui.T("Cancel wording check","لغو بررسی متن");
          hint.Text=Ui.T("Checking locally… Cancel in the transcript menu.","بررسی محلی… لغو از منوی متن");
          try{
            WarmOffline.Stop();await WarmOffline.Released;
            var matches=await Task.Run(()=>WordingWorker.Check(text,cancel.Token),cancel.Token);
            if(IsDisposed||Disposing||cancel.IsCancellationRequested||!Visible||revision!=textRevision||Editor.Text!=text)return;
            spokenSuggestions=matches;spellingRevision++;RefreshSuggestions();
            hint.Text=matches.Count==0?Ui.T("No wording suggestions.","پیشنهاد تازه‌ای نیست."):
              Ui.T("AI suggestions · check each against the recording","پیشنهاد هوش مصنوعی • هر مورد را با صدا بررسی کنید");
          }catch(Exception){
            if(!IsDisposed&&!Disposing&&Visible&&revision==textRevision)
              hint.Text=cancel.IsCancellationRequested?Ui.T("Check canceled","بررسی لغو شد"):
                Ui.T("Wording check unavailable. Text unchanged.","بررسی متن در دسترس نیست. متن تغییری نکرد.");
          }finally{
            spellingPass=null;
            if(!IsDisposed&&!Disposing){command.Text=caption;english.Enabled=true;}
          }
        }
      };
    }
  }
}
