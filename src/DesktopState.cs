using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Ava {
  internal enum CaptureAction {Start,Stop,StopAuto,Cancel,Ignore}
  // Pure transitions are independent of WinForms, capture devices and providers.
  internal sealed class DictationCoordinator {
    internal readonly AutoSession Auto=new AutoSession();
    internal DictationState State {get;private set;}
    internal bool Recording,Processing,Inserting,NotesOnly;
    internal bool MicrophoneOn {get{return Recording||Auto.Active;}}
    internal bool CanEdit {get{return !MicrophoneOn&&!Processing&&!Inserting;}}
    internal CaptureAction Command(bool blocked){
      if(blocked||Inserting)return CaptureAction.Ignore;
      if(Processing)return CaptureAction.Cancel;
      if(Auto.Active)return CaptureAction.StopAuto;
      return Recording?CaptureAction.Stop:CaptureAction.Start;
    }
    internal void Started(bool automatic,int pause,int wait,int limit){
      NotesOnly=false;Recording=!automatic;
      if(automatic)Auto.Start(pause,wait,limit);
      Show(automatic?DictationState.Waiting:DictationState.Listening);
    }
    internal void Recognizing(){Processing=true;Recording=false;Show(DictationState.Working);}
    internal bool CanPublish(bool cancelled){return Processing&&!cancelled&&State!=DictationState.Cancelling;}
    internal bool AllowPaste(bool enabled,bool flagged,bool retryAuto,bool targetMatches){
      return enabled&&!flagged&&!retryAuto&&!NotesOnly&&targetMatches&&State!=DictationState.Cancelling;
    }
    internal void Result(bool pasted){
      if(Auto.Active&&!pasted)NotesOnly=true;
      Show(pasted?DictationState.Inserted:DictationState.Ready);
    }
    internal void Show(DictationState next){State=next;}
    internal void Completed(){Processing=false;if(Auto.Active)Recording=Auto.Capturing;}
  }

  internal sealed class NoteDraft {
    internal string Text="",Original="";
    internal ConfidenceText Confidence=new ConfidenceText("");
    internal bool Manual,Edited,Glossary;
    internal int Revision;
    internal int Selection,Length;
    internal Point Scroll;
    internal readonly List<Correction> Corrections=new List<Correction>();
    internal readonly HashSet<int> Kept=new HashSet<int>();
    internal struct Correction {internal int Start;internal string Before,After;internal bool Marked;internal ConfidenceSpan[] Marks;}
    internal void Replace(string original,ConfidenceText result){
      Original=original??"";Text=result.Text;Confidence=result;
      Revision++;Corrections.Clear();Kept.Clear();Selection=Length=0;Scroll=Point.Empty;Glossary=Manual=Edited=false;
    }
    internal void Edit(string text,bool typing){
      Text=text;Revision++;Edited=true;Kept.Clear();
      if(typing){Manual=true;Corrections.Clear();}
    }
  }

  internal sealed class WindowPlacement {
    public string Display {get;set;}
    public int X {get;set;}
    public int Y {get;set;}
    internal static Point Clamp(Rectangle area,Size window,Point p){
      return new Point(Math.Max(area.Left,Math.Min(p.X,area.Right-window.Width)),Math.Max(area.Top,Math.Min(p.Y,area.Bottom-window.Height)));
    }
    internal static Point Anchor(Rectangle area,Rectangle anchor,Size note,int gap){
      int y=anchor.Bottom+gap;
      if(y+note.Height>area.Bottom)y=anchor.Top-gap-note.Height;
      return Clamp(area,note,new Point(anchor.Left+(anchor.Width-note.Width)/2,y));
    }
    internal static WindowPlacement Remember(Form window){
      var screen=Screen.FromControl(window);
      return new WindowPlacement{Display=screen.DeviceName,X=window.Left-screen.WorkingArea.Left,Y=window.Top-screen.WorkingArea.Top};
    }
    internal static Point Restore(WindowPlacement position,Size size,Point fallback){
      if(position!=null)foreach(var screen in Screen.AllScreens)if(screen.DeviceName==position.Display){
        var a=screen.WorkingArea;
        return Clamp(a,size,new Point(a.Left+position.X,a.Top+position.Y));
      }
      return Clamp(Screen.FromPoint(fallback).WorkingArea,size,fallback);
    }
  }
}
