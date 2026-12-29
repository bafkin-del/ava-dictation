using System;
namespace Ava {
  internal sealed class SilenceStopper {
    internal int Seconds=3;
    private bool heardSpeech;
    private TimeSpan lastSound;
    internal void Reset(){heardSpeech=false;lastSound=TimeSpan.Zero;}
    internal bool ShouldStop(float activity,TimeSpan elapsed){
      if(activity>=VoiceDetector.SpeechLevel){heardSpeech=true;lastSound=elapsed;}
      return heardSpeech&&elapsed-lastSound>=TimeSpan.FromSeconds(Seconds);
    }
  }
}
