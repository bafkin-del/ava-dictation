using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Ava {
  internal interface IAudioCapture : IDisposable {
    float Level {get;}
    float Speech {get;}
    float Activity {get;}
    bool HighNoise {get;set;}
    bool Active {get;}
    void Start(string microphoneKey="");
    byte[] Stop();
    byte[] TakeSegment();
    void KeepRecentSilence();
  }
  internal sealed class Recorder : IAudioCapture {
    private int CaptureBufferBytes=16000;
    private readonly byte[] window=new byte[16000];
    private int filled;
    private Action<byte[]> tap;
    internal bool UseSilero;
    private SileroGate gate;
    internal void SetCadence(int milliseconds){
      if(running||!(milliseconds==100||milliseconds==200||milliseconds==500))throw new InvalidOperationException();
      CaptureBufferBytes=milliseconds*32;
    }
    internal void Listen(Action<byte[]> sink){
      lock(pcmLock){
        tap=sink;
        if(tap!=null&&pcm!=null)foreach(var bytes in TinySpeech.Chunks(pcm.ToArray(),0,16000))tap(bytes);
      }
    }
    // Preserve the original half-second detector window regardless of the driver packet size.
    private void AccumulateLevel(byte[] part){
      int offset=0;
      while(offset<part.Length){
        int count=Math.Min(window.Length-filled,part.Length-offset);
        Buffer.BlockCopy(part,offset,window,filled,count);offset+=count;filled+=count;
        if(filled==window.Length){AnalyzeWindow(window);filled=0;}
      }
    }
    private void AnalyzeWindow(byte[] bytes){
            double squares=0;
            double[] frames=new double[10];int[] counts=new int[10];
            for(int j=0;j+1<bytes.Length;j+=2) { short sample=(short)(bytes[j] | bytes[j+1]<<8); double square=(double)sample*sample; squares+=square; int frame=(j/2)/800; if(frame>9)frame=9; frames[frame]+=square; counts[frame]++; }
            double raw=Math.Sqrt(squares/Math.Max(1,bytes.Length/2));
            Level = (float)Math.Min(1, raw/32768*6);
            double peak=0,valley=double.MaxValue,limit=Math.Max(273.0,raw*0.5);int active=0;
            for(int f=0;f<10;f++){double energy=counts[f]>0?Math.Sqrt(frames[f]/counts[f]):0;if(energy>peak)peak=energy;if(energy<valley)valley=energy;if(energy>=limit)active++;}
            float modulation=(float)(peak/Math.Max(40.0,valley));
            lock(voiceLock)voice.Update(Level,modulation,active);
    }
    internal const int DefaultPreRollBytes=32000,ExperimentalPreRollBytes=48000;
    private int preRollBytes=DefaultPreRollBytes;
    internal int PreRollBytes {
      get{return preRollBytes;}
      set{if(value!=DefaultPreRollBytes&&value!=ExperimentalPreRollBytes)throw new ArgumentOutOfRangeException("value");preRollBytes=value;}
    }
    [StructLayout(LayoutKind.Sequential, Pack=2)] private struct Format {
      public ushort Tag,Channels; public uint Samples,Average; public ushort Align,Bits,Extra;
    }
    [StructLayout(LayoutKind.Sequential)] private struct Header {
      public IntPtr Data; public uint Length,Recorded; public UIntPtr User; public uint Flags,Loops; public IntPtr Next; public UIntPtr Reserved;
    }
    [DllImport("winmm.dll")] private static extern uint waveInOpen(out IntPtr handle, uint device, ref Format format, IntPtr callback, IntPtr instance, uint flags);
    [DllImport("winmm.dll")] private static extern uint waveInPrepareHeader(IntPtr handle, IntPtr header, uint size);
    [DllImport("winmm.dll")] private static extern uint waveInUnprepareHeader(IntPtr handle, IntPtr header, uint size);
    [DllImport("winmm.dll")] private static extern uint waveInAddBuffer(IntPtr handle, IntPtr header, uint size);
    [DllImport("winmm.dll")] private static extern uint waveInStart(IntPtr handle);
    [DllImport("winmm.dll")] private static extern uint waveInReset(IntPtr handle);
    [DllImport("winmm.dll")] private static extern uint waveInClose(IntPtr handle);
    private IntPtr handle;
    private readonly IntPtr[] headers = new IntPtr[8], buffers = new IntPtr[8];
    private readonly bool[] prepared = new bool[8];
    private AutoResetEvent ready;
    private Thread worker;
    private MemoryStream pcm;
    private readonly object pcmLock=new object();
    private readonly object captureLock=new object();
    private int nextBuffer;
    private volatile bool running, finished;
    private Exception failure;
    private readonly uint headerSize = (uint)Marshal.SizeOf(typeof(Header));
    private readonly VoiceDetector voice=new VoiceDetector();
    private readonly object voiceLock=new object();
    private volatile bool highNoise;
    public float Level { get; private set; }
    public float Speech { get { var current=gate;lock(voiceLock)return (current==null?voice.Speech:current.Speech??voice.Speech)?VoiceDetector.SpeechLevel:0f; } }
    public float Activity { get { var current=gate;lock(voiceLock)return (current==null?voice.Activity:current.Speech??voice.Activity)?VoiceDetector.SpeechLevel:0f; } }
    public bool HighNoise { get { return highNoise; } set { highNoise=value; lock(voiceLock)voice.HighNoise=value; } }
    public bool Active { get { return running; } }
    private static void Check(uint result) {
      if (result != 0) throw new InvalidOperationException("Microphone unavailable (Windows audio code " + result + "). Check the selected microphone and desktop-app microphone access.");
    }
    public void Start(string microphoneKey="") {
      if (running) return;
      uint device=Microphones.Resolve(microphoneKey);
      filled=0;pcm = new MemoryStream(); ready = new AutoResetEvent(false); failure = null; finished = false; nextBuffer=0; lock(voiceLock)voice.Reset();
      Format format = new Format { Tag=1, Channels=1, Samples=16000, Average=32000, Align=2, Bits=16 };
      try {
        Check(waveInOpen(out handle, device, ref format, ready.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x00050000));
        for (int i=0; i<8; i++) {
          buffers[i] = Marshal.AllocHGlobal(CaptureBufferBytes); headers[i] = Marshal.AllocHGlobal((int)headerSize);
          Header header = new Header { Data=buffers[i], Length=(uint)CaptureBufferBytes };
          Marshal.StructureToPtr(header, headers[i], false);
          Check(waveInPrepareHeader(handle, headers[i], headerSize)); prepared[i] = true;
          Check(waveInAddBuffer(handle, headers[i], headerSize));
        }
        if(UseSilero)gate=new SileroGate();
        running = true;
        worker = new Thread(ReadBuffers); worker.IsBackground=true; worker.Start();
        Check(waveInStart(handle));
      } catch { Dispose(); throw; }
    }
    private void ReadBuffers() {
      try {
        while (true) {
          ready.WaitOne(200);
          lock(captureLock)DrainReadyBuffers();
          if (finished) break;
        }
      } catch (Exception error) { failure=error; running=false; }
    }
    private void DrainReadyBuffers(){
      for(int count=0;count<headers.Length;count++){
        int i=nextBuffer;
        if(headers[i]==IntPtr.Zero)break;
        Header header=(Header)Marshal.PtrToStructure(headers[i],typeof(Header));
        if((header.Flags&1)==0)break;
        if(header.Data==IntPtr.Zero||header.Data!=buffers[i]||header.Length!=CaptureBufferBytes||header.Recorded>header.Length||(header.Recorded&1)!=0)
          throw new InvalidOperationException("The microphone returned an invalid audio buffer. Try recording again.");
        if(header.Recorded>0){
            byte[] bytes = new byte[header.Recorded]; Marshal.Copy(header.Data, bytes, 0, bytes.Length);
            lock(pcmLock){pcm.Write(bytes,0,bytes.Length);if(tap!=null)tap(bytes);}
            AccumulateLevel(bytes);if(gate!=null)gate.Offer(bytes);
        }
        header.Recorded=0;header.Flags&=~1u;Marshal.StructureToPtr(header,headers[i],false);
        nextBuffer=(i+1)%headers.Length;
        if(running)Check(waveInAddBuffer(handle,headers[i],headerSize));
      }
    }
    private void StopCapture(){
      // Reset and requeue must not overlap: reset returns the final partial
      // buffer and every queued empty buffer before the last ordered drain.
      lock(captureLock){
        running=false;
        if(handle!=IntPtr.Zero)waveInReset(handle);
        finished=true;if(ready!=null)ready.Set();
      }
      if(worker!=null&&worker.IsAlive)worker.Join();
    }
    public byte[] Stop() {
      try{
        StopCapture();
        lock(captureLock)DrainReadyBuffers();
        byte[] audio;lock(pcmLock)audio=pcm==null ? new byte[0] : pcm.ToArray();
        if(failure!=null) throw failure;
        return Wave(audio);
      }finally{Release();Level=0;}
    }
    public byte[] TakeSegment(){
      byte[] audio;lock(pcmLock){tap=null;audio=pcm==null?new byte[0]:pcm.ToArray();if(pcm!=null){pcm.SetLength(0);pcm.Position=0;}}
      return Wave(audio);
    }
    public void KeepRecentSilence(){
      lock(pcmLock)if(pcm!=null&&pcm.Length>preRollBytes){byte[] bytes=pcm.ToArray();pcm.SetLength(0);pcm.Position=0;pcm.Write(bytes,bytes.Length-preRollBytes,preRollBytes);}
    }
    private byte[] Wave(byte[] audio){
      if(highNoise)audio=NoiseFilter.Clean(audio);
      return Wrap(audio);
    }
    internal static byte[] Wrap(byte[] audio){
      using(var result=new MemoryStream()) using(var writer=new BinaryWriter(result)) {
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36+audio.Length);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
        writer.Write((ushort)1); writer.Write((ushort)1); writer.Write(16000); writer.Write(32000); writer.Write((ushort)2); writer.Write((ushort)16);
        writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(audio.Length); writer.Write(audio); return result.ToArray();
      }
    }
    private void Release() {
      if(gate!=null){gate.Dispose();gate=null;}
      Array.Clear(window,0,window.Length);filled=0;lock(pcmLock)tap=null;
      for(int i=0;i<8;i++) {
        if(prepared[i] && handle!=IntPtr.Zero) waveInUnprepareHeader(handle,headers[i],headerSize);
        if(headers[i]!=IntPtr.Zero) Marshal.FreeHGlobal(headers[i]);
        if(buffers[i]!=IntPtr.Zero) Marshal.FreeHGlobal(buffers[i]);
        headers[i]=buffers[i]=IntPtr.Zero; prepared[i]=false;
      }
      if(handle!=IntPtr.Zero) waveInClose(handle); handle=IntPtr.Zero;
      if(ready!=null) ready.Dispose(); ready=null;
      lock(pcmLock){if(pcm!=null) pcm.Dispose();pcm=null;}worker=null;
    }
    public void Dispose() {
      StopCapture();
      Release();
    }
  }
}
