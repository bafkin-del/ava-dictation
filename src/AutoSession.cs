using System;
namespace Ava {
  internal enum AutoAction { Waiting,Capturing,Segment,Expired }
  internal sealed class AutoSession {
    private readonly SilenceStopper pause=new SilenceStopper();
    private TimeSpan utteranceStarted,waitingUntil;
    internal bool Active {get;private set;}
    internal bool Capturing {get;private set;}
    internal void Start(){Active=Capturing=true;utteranceStarted=TimeSpan.Zero;waitingUntil=TimeSpan.MaxValue;pause.Reset();}
    internal void Stop(){Active=Capturing=false;}
    internal void SegmentTaken(){Capturing=false;waitingUntil=TimeSpan.MaxValue;}
    internal void Completed(TimeSpan now){waitingUntil=now+TimeSpan.FromSeconds(10);}
    internal TimeSpan UtteranceElapsed(TimeSpan now){return now-utteranceStarted;}
    internal int Remaining(TimeSpan now){return (int)Math.Max(0,Math.Ceiling((waitingUntil-now).TotalSeconds));}
    internal AutoAction Observe(float speech,float activity,TimeSpan now,bool transcribing){
      if(!Active)return AutoAction.Expired;
      if(!Capturing){
        if(speech>=VoiceDetector.SpeechLevel){Capturing=true;utteranceStarted=now;pause.Reset();}
        else return !transcribing&&now>=waitingUntil?AutoAction.Expired:AutoAction.Waiting;
      }
      bool quiet=pause.ShouldStop(activity,now-utteranceStarted);
      return !transcribing&&(quiet||now-utteranceStarted>=TimeSpan.FromMinutes(10))?AutoAction.Segment:AutoAction.Capturing;
    }
  }
}
