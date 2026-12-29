using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace Ava {
  internal static class RecorderRegression {
    private sealed class Capture : IDisposable {
      internal readonly Recorder Value=new Recorder();
      private readonly Type headerType=typeof(Recorder).GetNestedType("Header",BindingFlags.NonPublic);
      private readonly IntPtr[] headers,buffers;
      internal Capture(){
        headers=(IntPtr[])RegressionTests.Get(Value,"headers");
        buffers=(IntPtr[])RegressionTests.Get(Value,"buffers");
        RegressionTests.Set(Value,"pcm",new MemoryStream());
        RegressionTests.Set(Value,"ready",new AutoResetEvent(true));
        RegressionTests.Set(Value,"finished",true);
        for(int i=0;i<headers.Length;i++){
          buffers[i]=Marshal.AllocHGlobal(16002);headers[i]=Marshal.AllocHGlobal(Marshal.SizeOf(headerType));
          object header=Activator.CreateInstance(headerType);
          headerType.GetField("Data").SetValue(header,buffers[i]);
          headerType.GetField("Length").SetValue(header,(uint)16000);
          Marshal.StructureToPtr(header,headers[i],false);
        }
      }
      internal void Complete(int index,params short[] samples){
        byte[] bytes=new byte[samples.Length*2];Buffer.BlockCopy(samples,0,bytes,0,bytes.Length);
        Marshal.Copy(bytes,0,buffers[index],bytes.Length);
        object header=Marshal.PtrToStructure(headers[index],headerType);
        headerType.GetField("Recorded").SetValue(header,(uint)bytes.Length);
        headerType.GetField("Flags").SetValue(header,(uint)1);
        Marshal.StructureToPtr(header,headers[index],false);
      }
      internal void HeaderField(string name,object value){
        object header=Marshal.PtrToStructure(headers[0],headerType);
        headerType.GetField(name).SetValue(header,value);Marshal.StructureToPtr(header,headers[0],false);
      }
      internal IntPtr NativeBuffer(int index){return buffers[index];}
      internal void Drain(){
        ((AutoResetEvent)RegressionTests.Get(Value,"ready")).Set();
        RegressionTests.Method(typeof(Recorder),"ReadBuffers").Invoke(Value,null);
        Exception failure=(Exception)RegressionTests.Get(Value,"failure");if(failure!=null)throw failure;
      }
      internal short[] Samples(){
        byte[] wave=Value.TakeSegment();short[] samples=new short[(wave.Length-44)/2];
        Buffer.BlockCopy(wave,44,samples,0,wave.Length-44);return samples;
      }
      public void Dispose(){Value.Dispose();}
    }
    private static void Same(short[] actual,params short[] expected){
      RegressionTests.Require(actual.Length==expected.Length,"Recorded sample count differs: "+actual.Length+" instead of "+expected.Length+".");
      for(int i=0;i<expected.Length;i++)RegressionTests.Require(actual[i]==expected[i],"Sample "+i+" is "+actual[i]+" instead of "+expected[i]+"; completed capture buffers were reordered.");
    }
    private static void RejectHeader(Action<Capture> alter){
      using(var capture=new Capture()){
        capture.Complete(0,123);alter(capture);
        bool rejected=false;try{capture.Drain();}catch(InvalidOperationException){rejected=true;}
        RegressionTests.Require(rejected,"Malformed completed native header was accepted.");
        RegressionTests.Require(((MemoryStream)RegressionTests.Get(capture.Value,"pcm")).Length==0,"Malformed native buffer reached recorded PCM.");
        RegressionTests.Require((int)RegressionTests.Get(capture.Value,"nextBuffer")==0,"Malformed native buffer advanced the capture queue.");
      }
    }
    internal static void Run(){
      RegressionTests.Check("capture rejects recorded bytes exceeding its owned native buffer",()=>{
        RejectHeader(capture=>capture.HeaderField("Recorded",(uint)16002));
      });
      RegressionTests.Check("capture rejects null and foreign native buffer pointers",()=>{
        RejectHeader(capture=>{capture.HeaderField("Recorded",(uint)0);capture.HeaderField("Data",IntPtr.Zero);});
        RejectHeader(capture=>capture.HeaderField("Data",capture.NativeBuffer(1)));
        RejectHeader(capture=>capture.HeaderField("Data",IntPtr.Add(capture.NativeBuffer(0),2)));
      });
      RegressionTests.Check("capture rejects odd PCM byte counts and altered native capacity",()=>{
        RejectHeader(capture=>capture.HeaderField("Recorded",(uint)3));
        RejectHeader(capture=>capture.HeaderField("Length",(uint)15998));
        RejectHeader(capture=>capture.HeaderField("Length",(uint)16002));
      });
      RegressionTests.Check("stop releases native allocations when the final header is malformed",()=>{
        using(var capture=new Capture()){
          capture.Complete(0,123);capture.HeaderField("Recorded",(uint)3);
          bool rejected=false;try{capture.Value.Stop();}catch(InvalidOperationException){rejected=true;}
          RegressionTests.Require(rejected,"Stop accepted malformed final PCM data.");
          foreach(string field in new[]{"headers","buffers"})foreach(IntPtr pointer in (IntPtr[])RegressionTests.Get(capture.Value,field))
            RegressionTests.Require(pointer==IntPtr.Zero,"Stop leaked a native allocation after invalid final data.");
          RegressionTests.Require(RegressionTests.Get(capture.Value,"pcm")==null&&RegressionTests.Get(capture.Value,"ready")==null,"Stop retained managed capture resources after invalid final data.");
        }
      });
      RegressionTests.Check("capture buffers preserve FIFO order across ring wrap",()=>{
        using(var capture=new Capture()){
          for(int i=0;i<6;i++)capture.Complete(i,(short)i);
          capture.Drain();Same(capture.Samples(),0,1,2,3,4,5);
          capture.Complete(6,6);capture.Complete(7,7);capture.Complete(0,8);capture.Complete(1,9);
          capture.Drain();Same(capture.Samples(),6,7,8,9);
        }
      });
      RegressionTests.Check("capture never skips an incomplete earlier buffer",()=>{
        using(var capture=new Capture()){
          capture.Complete(1,2);capture.Drain();Same(capture.Samples());
          capture.Complete(0,1);capture.Drain();Same(capture.Samples(),1,2);
        }
      });
      RegressionTests.Check("stop drains final partial capture after zero-byte completion exactly once",()=>{
        using(var capture=new Capture()){
          capture.Complete(0);capture.Complete(1,123,456);
          byte[] wave=capture.Value.Stop();
          RegressionTests.Require(wave.Length==48&&BitConverter.ToInt16(wave,44)==123&&BitConverter.ToInt16(wave,46)==456,"Stop lost or duplicated the final partial native buffer.");
          RegressionTests.Require(capture.Value.Stop().Length==44,"Repeated stop returned duplicate capture data.");
        }
      });
      RegressionTests.Check("completed capture buffers are consumed only once",()=>{
        using(var capture=new Capture()){
          for(int i=0;i<8;i++)capture.Complete(i,(short)i);
          capture.Drain();Same(capture.Samples(),0,1,2,3,4,5,6,7);
          capture.Drain();Same(capture.Samples());
        }
      });
      RegressionTests.Check("recent-silence pre-roll retains the original one-second tail",()=>{
        using(var capture=new Capture()){
          RegressionTests.Require(capture.Value.PreRollBytes==Recorder.DefaultPreRollBytes,"New capture did not retain the original default pre-roll.");
          byte[] bytes=new byte[48000];for(int i=0;i<bytes.Length;i++)bytes[i]=(byte)(i%251);
          ((MemoryStream)RegressionTests.Get(capture.Value,"pcm")).Write(bytes,0,bytes.Length);
          capture.Value.KeepRecentSilence();byte[] wave=capture.Value.TakeSegment();
          RegressionTests.Require(wave.Length==32044,"Default pre-roll changed from 32000 PCM bytes.");
          for(int i=0;i<32000;i++)RegressionTests.Require(wave[i+44]==bytes[i+16000],"Pre-roll retained the wrong end of the recording.");
        }
      });
      RegressionTests.Check("experimental pre-roll retains only the selected one-and-a-half-second tail",()=>{
        using(var capture=new Capture()){
          capture.Value.PreRollBytes=Recorder.ExperimentalPreRollBytes;
          byte[] bytes=new byte[64000];for(int i=0;i<bytes.Length;i++)bytes[i]=(byte)(i%251);
          ((MemoryStream)RegressionTests.Get(capture.Value,"pcm")).Write(bytes,0,bytes.Length);
          capture.Value.KeepRecentSilence();byte[] wave=capture.Value.TakeSegment();
          RegressionTests.Require(wave.Length==48044,"Experimental pre-roll did not retain 48000 PCM bytes.");
          for(int i=0;i<48000;i++)RegressionTests.Require(wave[i+44]==bytes[i+16000],"Experimental pre-roll retained the wrong end of the recording.");
          foreach(int invalid in new[]{0,31999,64000}){
            bool rejected=false;try{capture.Value.PreRollBytes=invalid;}catch(ArgumentOutOfRangeException){rejected=true;}
            RegressionTests.Require(rejected&&capture.Value.PreRollBytes==Recorder.ExperimentalPreRollBytes,"Invalid pre-roll value was accepted or changed retention.");
          }
        }
      });
    }
  }
}
