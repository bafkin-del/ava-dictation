using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Ava {
  internal static class WindowsFields {
    internal static async Task Check(Form host,Action<string> log){
      using(var field=new TextBox{ReadOnly=true,Width=300}){
        host.Controls.Add(field);field.BringToFront();field.ReadOnly=false;
        await TestDesktop.Focus(host,field);field.ReadOnly=true;field.Focus();await Task.Delay(150);
        Target current=Native.Capture();
        RegressionTests.Require(field.Focused&&current.Focus==field.Handle,"Read-only fixture lost focus.");
        RegressionTests.Require(!current.Editable,"Read-only field was accepted.");
        field.ReadOnly=false;field.UseSystemPasswordChar=true;field.Focus();await Task.Delay(150);
        current=Native.Capture();
        RegressionTests.Require(field.Focused&&current.Focus==field.Handle&&current.Password&&!current.Editable,"Password field was accepted.");
        log("PASS: native Windows read-only and password text fields refuse insertion.");
      }
      using(var first=new TextBox{Width=280})
      using(var other=new TextBox{Width=280,Top=80}){
        host.Controls.Add(first);host.Controls.Add(other);first.BringToFront();other.BringToFront();
        await TestDesktop.Focus(host,first);
        var original=Native.Capture();other.Focus();await Task.Delay(60);
        RegressionTests.Require(!await Native.Paste("wrong",original)&&first.Text==""&&other.Text=="","A changed field received text.");
        log("PASS: changing fields in the same window prevents insertion.");
        await TestDesktop.Focus(host,first);
        for(int i=0;i<15;i++){
          first.Clear();
          string sample="یادداشت "+i+" | note "+i;
          RegressionTests.Require(await Native.Paste(sample,Native.Capture())&&first.Text==sample&&other.Text=="","Bilingual insert mismatch at "+i);
        }
        log("PASS: 15 consecutive bilingual insertions into a known field with no duplicates.");
      }
      using(var browser=new WebBrowser{Dock=DockStyle.Fill,AllowWebBrowserDrop=false,ScriptErrorsSuppressed=true}){
        host.Controls.Add(browser);browser.BringToFront();browser.DocumentText="<html><body><input id='first'><input id='other'><input id='secret' type='password'></body></html>";
        for(int i=0;i<60&&browser.ReadyState!=WebBrowserReadyState.Complete;i++)await Task.Delay(50);
        browser.Focus();var doc=browser.Document;
        var first=doc.GetElementById("first");var next=doc.GetElementById("other");var password=doc.GetElementById("secret");
        first.Focus();await Task.Delay(180);var a=Native.Capture();
        next.Focus();await Task.Delay(180);var b=Native.Capture();
        password.Focus();await Task.Delay(180);var c=Native.Capture();
        RegressionTests.Require(a.Window==host.Handle&&b.Window==host.Handle&&c.Window==host.Handle&&doc.ActiveElement.Id=="secret","Browser fixture lost focus.");
        RegressionTests.Require(!Native.SameField(a,b)&&!c.Editable,"Browser element or password check failed.");
        log("PASS: embedded Windows browser refuses changed and password targets. First input eligible = "+a.Editable+".");
      }
    }
  }
}
