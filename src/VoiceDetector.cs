using System;

namespace Ava {
  // Adaptive voice gate for Auto mode. The onset threshold rides on the
  // learned room floor, capture opens after two consecutive speech-like
  // buffers, and the pause extends on any speech-like buffer. Speech-like
  // means loud enough, modulated within the half-second (voices always mix
  // loud and soft 50 ms frames; steady hum does not), and spread over
  // several frames (so single clicks never count). Steady room sound at any
  // level is therefore never speech and cannot hold the pause open, while
  // slow or halting speech keeps extending it. The floor follows quiet
  // quickly and absorbs only tracks flat for seconds. Limits: background
  // voices, music or TV still look like speech; very soft speech near the
  // noise floor may be missed; a sustained flat tone reads as machine sound.
  internal sealed class VoiceDetector {
    internal const float SpeechLevel=0.5f;
    private const float Base=0.06f,Cap=0.18f,Modulation=2.0f;
    private const int ActiveFrames=2;
    private float floor=0.02f,previous;
    private int confirm,steadyRun;
    private bool qualified;
    internal bool HighNoise{get;set;}
    internal bool Speech {get;private set;}
    internal bool Activity {get{return qualified;}}
    internal void Reset(){floor=0.02f;previous=0;confirm=0;steadyRun=0;qualified=false;Speech=false;}
    internal void Update(float level){Update(level,10f,10);}
    internal void Update(float level,float modulation,int active){
      steadyRun=level>=Base&&Math.Abs(level-previous)<=0.12f*level?steadyRun+1:0;
      float onset=HighNoise?Math.Max(0.10f,Math.Min(0.22f,floor*3.2f+0.04f)):Math.Max(Base,Math.Min(Cap,floor*2.6f+0.03f));
      bool loud=level>=onset;
      int need=HighNoise?3:2;
      qualified=loud&&modulation>=(HighNoise?2.5f:Modulation)&&active>=(HighNoise?3:ActiveFrames);
      if(qualified)confirm=confirm<6?confirm+1:6;else if(confirm>0)confirm--;
      Speech=qualified&&confirm>=need;
      if(!loud)floor=0.9f*floor+0.1f*level;
      else if(steadyRun>=(HighNoise?4:6))floor=Math.Min(level,0.9f*floor+0.1f*level+0.02f);
      previous=level;
    }
  }
}