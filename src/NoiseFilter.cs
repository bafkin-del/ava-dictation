using System;

namespace Ava {
  // Conservative single-microphone cleanup for High-noise mode, applied to
  // the recorded WAV before transcription (level bars and the mic test stay
  // raw). It removes DC offset and low hum with a first-order high-pass,
  // dips pause-like frames by up to 6 dB against a percentile noise floor,
  // and lifts quiet clips by at most 6 dB measured only on kept frames.
  // Broadband, no sharp filters: it cannot remove nearby voices or music,
  // and it never invents signal. Worst case on pathological input (one
  // unbroken loud tone) is a mild level drop the recognizer tolerates.
  internal static class NoiseFilter {
    internal static byte[] Clean(byte[] pcm){
      if(pcm==null||pcm.Length<3200)return pcm;
      int samples=pcm.Length/2;
      double[] audio=new double[samples];
      for(int i=0;i<samples;i++){short s=(short)(pcm[i*2]|pcm[i*2+1]<<8);audio[i]=s/32768.0;}
      double state=0,previous=audio[0];
      for(int i=0;i<samples;i++){double x=audio[i];double filtered=x-previous+0.97*state;previous=x;state=filtered;audio[i]=filtered;}
      const int frame=800;
      int count=(samples+frame-1)/frame;
      double[] energy=new double[count];
      for(int f=0;f<count;f++){double sum=0;int n=0;for(int i=f*frame;i<samples&&i<(f+1)*frame;i++){sum+=audio[i]*audio[i];n++;}energy[f]=n>0?sum/n:0;}
      double[] ranked=(double[])energy.Clone();Array.Sort(ranked);
      double noise=ranked[Math.Max(0,count/4)];
      double gain=1;
      for(int f=0;f<count;f++){
        double target=energy[f]<=0?0.5:Math.Max(0.5,Math.Min(1,1-0.8*noise/Math.Max(1e-9,energy[f])));
        gain+=(target>gain?0.8:0.1)*(target-gain);
        for(int i=f*frame;i<samples&&i<(f+1)*frame;i++)audio[i]*=gain;
      }
      double peak=0;
      for(int i=0;i<samples;i++){double level=Math.Abs(audio[i]);if(level>peak)peak=level;}
      // Lift only genuinely quiet results, never beyond +6 dB.
      if(peak>0&&peak<0.5){double boost=Math.Min(2.0,0.5/peak);if(boost>1)for(int i=0;i<samples;i++)audio[i]*=boost;}
      byte[] result=new byte[samples*2];
      for(int i=0;i<samples;i++){int v=(int)Math.Round(audio[i]*32768);if(v>32767)v=32767;else if(v<-32768)v=-32768;result[i*2]=(byte)(v&255);result[i*2+1]=(byte)((v>>8)&255);}
      return result;
    }
  }
}