using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class RawPreviewRegression {
    private static PreviewForm Create(string text,string raw) {
      var constructor=typeof(PreviewForm).GetConstructor(BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(string),typeof(bool),typeof(Func<Task<bool>>),typeof(Func<Task>),typeof(string),typeof(string)},null);
      RegressionTests.Require(constructor!=null,"Preview has no original-recognition input.");
      return (PreviewForm)constructor.Invoke(new object[]{text,false,new Func<Task<bool>>(()=>Task.FromResult(false)),new Func<Task>(()=>Task.FromResult(0)),"",raw});
    }
    private static object Property(PreviewForm preview,string name) {
      var property=typeof(PreviewForm).GetProperty(name,BindingFlags.Instance|BindingFlags.NonPublic);
      RegressionTests.Require(property!=null,"Preview property is missing: "+name);
      return property.GetValue(preview,null);
    }
    private static object Call(PreviewForm preview,string name,params object[] arguments) {
      var method=RegressionTests.Method(typeof(PreviewForm),name);
      RegressionTests.Require(method!=null,"Preview action is missing: "+name);
      return method.Invoke(preview,arguments.Length==0?null:arguments);
    }
    private static bool Underlined(PreviewForm preview,int start,int length) {
      preview.Editor.Select(start,length);var font=preview.Editor.SelectionFont;
      return font!=null&&font.Underline;
    }
    internal static void Run() {
      RegressionTests.Check("original recognition is separate, read-only, and exact",()=>{
        const string raw="Original  spacing, \u0643\u0644\u0645\u0629.";
        using(var preview=Create("Cleaned wording.",raw)) {
          var original=(RichTextBox)Property(preview,"RawEditor");
          RegressionTests.Require(original.ReadOnly&&original.Text==raw&&(string)Property(preview,"RawText")==raw,"Original recognition changed or is editable.");
          RegressionTests.Require(preview.Editor.Text=="Cleaned wording.","Original recognition replaced cleaned wording without approval.");
        }
      });
      RegressionTests.Check("original view toggle preserves edited text and selection",()=>{
        using(var preview=Create("Edited English sample.","Raw sample.")) {
          preview.Show();preview.Editor.Select(7,7);int height=preview.Height;
          Call(preview,"ToggleRawView");
          RegressionTests.Require((bool)Property(preview,"RawVisible")&&preview.Height>height,"Original view did not expand.");
          RegressionTests.Require(preview.Editor.Text=="Edited English sample."&&preview.Editor.SelectionStart==7&&preview.Editor.SelectionLength==7,"Expanding original view changed text or selection.");
          Call(preview,"ToggleRawView");
          RegressionTests.Require(!(bool)Property(preview,"RawVisible")&&preview.Height==height&&preview.Editor.SelectionStart==7&&preview.Editor.SelectionLength==7,"Collapsing original view changed the editing state.");
          preview.Close();
        }
      });
      RegressionTests.Check("use original supports undo back to cleaned wording",()=>{
        using(var preview=Create("Cleaned wording.","Original wording.")) {
          preview.Show();
          RegressionTests.Require((bool)Call(preview,"UseRawTranscript")&&preview.Editor.Text=="Original wording.","Use original did not restore the captured recognition.");
          preview.UndoCorrection();
          RegressionTests.Require(preview.Editor.Text=="Cleaned wording.","Undo original did not restore cleanup.");preview.Close();
        }
      });
      RegressionTests.Check("use original never overwrites manual edits even after a suggestion",()=>{
        using(var preview=Create("metforman","Original wording.")) {
          preview.Show();preview.Editor.Select(preview.Editor.TextLength,0);preview.Editor.SelectedText=" today";
          var suggestion=new Suggestion{Start=0,Length=9,Original="metforman",Options=new[]{"metformin"}};
          RegressionTests.Require(preview.ApplySuggestion(suggestion,"metformin",(int)RegressionTests.Get(preview,"textRevision")),"Suggestion setup failed.");
          RegressionTests.Require(!(bool)Call(preview,"UseRawTranscript")&&preview.Editor.Text=="metformin today","Use original discarded manual editing after an automatic correction.");preview.Close();
        }
      });
      RegressionTests.Check("original recognition has independent English and Persian direction",()=>{
        using(var preview=Create("Cleaned wording.","\u0633\u0644\u0627\u0645")) {
          RegressionTests.Require(((RichTextBox)Property(preview,"RawEditor")).RightToLeft==RightToLeft.Yes&&preview.Editor.RightToLeft==RightToLeft.No,"Original and edited directions are coupled.");
          Call(preview,"SetRawTranscript","English original.");
          RegressionTests.Require(((RichTextBox)Property(preview,"RawEditor")).RightToLeft==RightToLeft.No,"Updated English original kept Persian direction.");
        }
      });
      RegressionTests.Check("uncertainty marks cover complete repeated words without substrings or ZWNJ compounds",()=>{
        const string text="word word sword wordX \u062f\u0627\u0631\u062f \u062f\u0627\u0631\u062f \u0646\u062f\u0627\u0631\u062f \u062f\u0627\u0631\u062f\u200c\u0647\u0627 \u0643\u0644\u0645\u0629 \u0643\u0644\u0645\u0629";
        using(var preview=Create(text,"Original.")) {
          preview.Show();preview.SetMarks(new List<string>{"word","\u062f\u0627\u0631\u062f","\u0643\u0644\u0645\u0629"});
          RegressionTests.Require(Underlined(preview,0,4)&&Underlined(preview,5,4),"Repeated English words were not both fully marked.");
          RegressionTests.Require(!Underlined(preview,text.IndexOf("sword",StringComparison.Ordinal)+1,4)&&!Underlined(preview,text.IndexOf("wordX",StringComparison.Ordinal),4),"English substrings were marked.");
          int first=text.IndexOf("\u062f\u0627\u0631\u062f",StringComparison.Ordinal);
          RegressionTests.Require(Underlined(preview,first,4)&&Underlined(preview,first+5,4),"Repeated Persian words were not fully marked.");
          RegressionTests.Require(!Underlined(preview,text.IndexOf("\u0646\u062f\u0627\u0631\u062f",StringComparison.Ordinal)+1,4)&&!Underlined(preview,text.IndexOf("\u062f\u0627\u0631\u062f\u200c",StringComparison.Ordinal),4),"Persian negation or ZWNJ compound was marked as a substring.");
          int arabic=text.IndexOf("\u0643\u0644\u0645\u0629",StringComparison.Ordinal);
          RegressionTests.Require(Underlined(preview,arabic,4)&&Underlined(preview,arabic+5,4),"Repeated Arabic words were not fully marked.");preview.Close();
        }
      });
      RegressionTests.Check("a new preview cannot inherit original recognition from a closed preview",()=>{
        using(var first=Create("Cleaned.","Previous original.")){}
        using(var second=Create("New cleaned.",null))
          RegressionTests.Require((string)Property(second,"RawText")==""&&((RichTextBox)Property(second,"RawEditor")).Text=="","Original recognition leaked into a new preview.");
      });
    }
  }
}
