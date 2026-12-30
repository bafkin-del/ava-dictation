using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class RibbonTests {
    private static void Verify(string name,bool ok){
      RegressionTests.Check("floating ribbon · "+name,()=>RegressionTests.Require(ok,name));
    }
    private static RibbonButton Button(FloatingForm form,string name){
      return (RibbonButton)RegressionTests.Get(form,name);
    }
    private static void Shot(Control view,string dir,string name){
      using(var bitmap=new Bitmap(view.Width,view.Height)){
        view.DrawToBitmap(bitmap,new Rectangle(Point.Empty,view.Size));
        bitmap.Save(Path.Combine(dir,"ribbon-"+name+".png"),ImageFormat.Png);
      }
    }
    private static bool Disjoint(Control root){
      var seen=root.Controls.Cast<Control>().Where(c=>c.Visible).ToArray();
      return seen.All(c=>root.ClientRectangle.Contains(c.Bounds)&&seen.All(d=>d==c||!c.Bounds.IntersectsWith(d.Bounds)));
    }
    internal static async Task Run(string report){
      var dir=Path.GetDirectoryName(report);
      var text="لطفاً لینک GitHub را قبل از جلسه بفرست.";
      var area=new Rectangle(-1440,0,1440,900);
      var size=new Size(608,50);
      var low=new Rectangle(-1024,790,656,64);
      var high=new Rectangle(-1440,10,656,64);
      Verify("strip prefers above and flips at the top on a secondary display",
        FloatingForm.RibbonAnchor(area,low,size).Y+size.Height<low.Top&&FloatingForm.RibbonAnchor(area,high,size).Y>high.Bottom);
      Verify("ease stays bounded at both endpoints",Motion.Interpolate(0,1,-1)==0&&Motion.Interpolate(0,1,1.1f)==1&&Motion.Interpolate(1,0,.5f)<.5f);
      foreach(bool fa in new[]{false,true}){
        using(var app=new FloatingForm(true,new Transcriber(new RegressionHandler()),null,null,new RegressionCapture())){
          string label=fa?"fa":"en";
          Ui.Configure(fa?"dark":"light",fa,true);
          RegressionTests.Method(typeof(FloatingForm),"ApplyShell").Invoke(app,null);
          app.Show();await Task.Delay(70);
          app.LastText=text;
          RegressionTests.Set(app,"lastDuration","00:08");
          app.SetState(DictationState.Ready,"Sample");
          var signal=(RibbonMeter)RegressionTests.Get(app,"signal");
          for(int i=0;i<27;i++)signal.Level=(float)(.11+.78*Math.Pow(Math.Sin(i*.39),4)*Math.Sin(i*Math.PI/27));
          var primary=Button(app,"primary");
          Verify(label+" neutral surface and readable labels",Math.Abs(Ui.Canvas.B-Ui.Canvas.R)<12&&RibbonInk.Ink==Ui.Ink);
          Verify(label+" system transparency policy",Ui.Transparency?app.Opacity>=.90&&app.Opacity<1:app.Opacity==1);
          var same=primary.Bounds;
          var feedback=(PressFeedback)RegressionTests.Get(primary,"feedback");
          var down=typeof(Button).GetMethod("OnKeyDown",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
          var up=typeof(Button).GetMethod("OnKeyUp",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
          var key=new KeyEventArgs(Keys.Enter);
          down.Invoke(primary,new object[]{key});
          Verify(label+" reduced motion gives instant keyboard feedback",feedback.Depth==1&&same==primary.Bounds);
          up.Invoke(primary,new object[]{key});
          Verify(label+" release returns to rest",feedback.Depth==0&&same==primary.Bounds);
          if(!Ui.Contrast){
            Ui.Reduced=false;
            var slide=(Motion)RegressionTests.Get(app,"selection");
            Button(app,"englishSwitch").PerformClick();
            Verify(label+" slide starts on selection",slide.Running&&Button(app,"englishSwitch").Selected);
            await Task.Delay(45);
            Button(app,"languageSwitch").PerformClick();
            await Task.Delay(320);
            Verify(label+" slide reverses and sleeps",slide.Value==0&&!slide.Running&&Button(app,"languageSwitch").Selected);
            Ui.Reduced=true;
          }
          Button(app,"englishSwitch").PerformClick();
          Verify(label+" switches to English",Button(app,"englishSwitch").Selected&&!Button(app,"languageSwitch").Selected);
          Button(app,"languageSwitch").PerformClick();
          Verify(label+" switches back to Persian",!Button(app,"englishSwitch").Selected&&Button(app,"languageSwitch").Selected);
          primary.PerformClick();await Task.Delay(100);
          var view=app.Preview;
          Verify(label+" compact review preserves mixed text",view!=null&&view.RibbonMode&&view.Editor.Text==text);
          if(view==null){app.Close();continue;}
          Verify(label+" toolbar and strip controls are fully visible",Disjoint(app)&&Disjoint(view)&&!app.Bounds.IntersectsWith(view.Bounds));
          Shot(app,dir,label+"-bar");Shot(view,dir,label+"-strip");
          var clickable=(RibbonButton)RegressionTests.Get(view,"stripText");
          clickable.PerformClick();await Task.Delay(80);
          Verify(label+" expands into the same editor",app.Preview==view&&!view.RibbonMode&&view.Editor.Visible&&view.Editor.Text==text);
          Shot(view,dir,label+"-editor");
          view.Editor.Text="A different note";
          app.TogglePreview();app.TogglePreview();
          Verify(label+" edit is retained when reopening",app.Preview==view&&app.LastText=="A different note"&&view.Editor.Text==app.LastText);
          app.TogglePreview();
          app.LastText=new string('x',240);
          primary.PerformClick();
          Verify(label+" oversized notes open the full editor",app.Preview!=null&&!app.Preview.RibbonMode&&app.Preview.Editor.TextLength==240);
          app.TogglePreview();
          app.LastText=text;
          RegressionTests.Set(app,"notesMode",true);
          primary.PerformClick();
          Verify(label+" notes-only has no quick copy or insertion",app.Preview!=null&&!app.Preview.RibbonMode&&!primary.InsertAction);
          app.TogglePreview();
          foreach(int w in new[]{360,450,535,656}){
            app.Width=w*app.Height/64;
            Verify(label+" layout at "+w,Disjoint(app));
          }
          Ui.Configure("dark",fa,true,true);
          RegressionTests.Method(typeof(FloatingForm),"ApplyShell").Invoke(app,null);
          app.SetState(DictationState.Error,"Test error");
          Verify(label+" high contrast follows the system",RibbonInk.Ink==SystemColors.WindowText&&app.Opacity==1&&Disjoint(app));
          app.Close();
        }
      }
      foreach(bool fa in new[]{false,true}){
        Ui.Configure(fa?"dark":"light",fa,true);
        using(var dialog=new SettingsDialog(new SpeechSettings(),"",true)){
          dialog.Show();await Task.Delay(60);
          var close=dialog.Controls.OfType<CloseNoteButton>().SingleOrDefault();
          var heading=(Label)RegressionTests.Get(dialog,"heading");
          Verify((fa?"fa":"en")+" dialog close target fits the title row",Ui.Contrast?
            dialog.FormBorderStyle==FormBorderStyle.FixedDialog:
            close!=null&&close.Visible&&dialog.ClientRectangle.Contains(close.Bounds)&&!heading.Bounds.IntersectsWith(close.Bounds));
          if(close!=null)close.PerformClick();else dialog.Close();
          Verify((fa?"fa":"en")+" dialog closes without saving",!dialog.Visible&&dialog.DialogResult!=DialogResult.OK);
        }
      }
      Ui.Configure("light",false,false);
    }
  }
}
