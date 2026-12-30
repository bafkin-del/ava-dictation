using System;
using System.Diagnostics;
using System.Windows.Forms;

namespace Ava {
  // Values are continuous when a gesture reverses. Time is measured, not counted
  // in frames. Timers exist only on controls that have actually moved.
  internal sealed class Motion : IDisposable {
    readonly Control host;
    readonly Action repaint;
    Timer timer;
    long start;
    int duration;
    float from,goal;
    internal bool Running {get{return timer!=null&&timer.Enabled;}}
    internal float Value {get;private set;}
    internal Motion(Control control,Action invalidate=null){
      host=control;repaint=invalidate??control.Invalidate;
      host.Disposed+=(s,e)=>Dispose();
      host.VisibleChanged+=(s,e)=>{if(!host.Visible&&Running)Snap(goal);};
    }
    internal static float Interpolate(float a,float b,float t){
      float r=1-Math.Max(0,Math.Min(1,t));
      return b+(a-b)*r*r*r;
    }
    internal void Snap(float value){
      if(timer!=null)timer.Stop();
      Value=goal=from=value;
    }
    internal void To(float value,int milliseconds){
      if(host.IsDisposed||host.Disposing)return;
      if(Ui.Reduced||Ui.Contrast||!host.Visible||!host.IsHandleCreated||milliseconds<=0){
        if(Value!=value||Running){Snap(value);repaint();}
        return;
      }
      if(goal==value)return;
      from=Value;goal=value;start=Stopwatch.GetTimestamp();duration=milliseconds;
      if(timer==null){timer=new Timer{Interval=15};timer.Tick+=(s,e)=>Advance();}
      if(Value==goal)timer.Stop();else timer.Start();
    }
    void Advance(){
      if(host.IsDisposed||host.Disposing){Dispose();return;}
      float t=(float)((Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency/duration);
      if(t>=1||Ui.Reduced||Ui.Contrast||!host.Visible)Snap(goal);
      else Value=Interpolate(from,goal,t);
      repaint();
    }
    public void Dispose(){if(timer!=null){timer.Dispose();timer=null;}}
  }

  // Never move the hit region, focus rectangle or neighboring controls.
  internal sealed class PressFeedback {
    readonly Motion hover,press;
    readonly Control host;
    bool held;
    internal float Hover {get{return hover.Value;}}
    internal float Depth {get{return press.Value;}}
    internal PressFeedback(Control control,Action invalidate=null){
      host=control;hover=new Motion(control,invalidate);press=new Motion(control,invalidate);
      control.MouseEnter+=(s,e)=>{if(control.Enabled)hover.To(1,105);};
      control.MouseLeave+=(s,e)=>{hover.To(0,135);Release();};
      control.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)Hold();};
      control.MouseUp+=(s,e)=>Release();
      control.MouseCaptureChanged+=(s,e)=>{if(!control.Capture)Release();};
      control.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter)Hold();};
      control.KeyUp+=(s,e)=>{if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter)Release();};
      control.LostFocus+=(s,e)=>Release();
      control.EnabledChanged+=(s,e)=>{if(!control.Enabled)Clear();};
      control.VisibleChanged+=(s,e)=>{if(!control.Visible)Clear();};
    }
    void Hold(){
      if(held||!host.Enabled)return;
      held=true;
      if(!Ui.Reduced&&!Ui.Contrast)press.Snap(Math.Max(.42f,press.Value));
      press.To(1,72);host.Invalidate();
    }
    void Release(){
      if(!held)return;
      held=false;press.To(0,165);
    }
    void Clear(){held=false;press.Snap(0);hover.Snap(0);}
  }
}
