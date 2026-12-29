using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Ava {
  internal sealed class SpeechWord {
    public string text {get;set;}
    public double start {get;set;}
    public double end {get;set;}
    public bool join {get;set;}
    internal static string Render(IEnumerable<SpeechWord> words) {
      var text=new StringBuilder();
      foreach(var word in words) {
        if(text.Length>0&&!word.join)text.Append(' ');
        text.Append(word.text);
      }
      return text.ToString();
    }
  }

  // This class runs only in the isolated worker or the offline benchmark.
  internal sealed class TinySpeech : IDisposable {
    const string Lib=@"runtime\tinyasr\tinyasr.dll";
    internal static readonly string Folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","tinyasr");
    [DllImport(Lib)] static extern uint tinyasr_version();
    [DllImport(Lib)] static extern IntPtr tinyasr_load_file(byte[] model, byte[] vad,byte[] error,UIntPtr size);
    [DllImport(Lib)] static extern void tinyasr_free(IntPtr model);
    [DllImport(Lib)] static extern void tinyasr_set_threads(IntPtr model,uint threads);
    [DllImport(Lib)] static extern IntPtr tinyasr_session_new(IntPtr model,string language,IntPtr clock,uint beam,int low,byte[] error,UIntPtr len);
    [DllImport(Lib)] static extern IntPtr tinyasr_session_push(IntPtr session,float[] samples,UIntPtr length);
    [DllImport(Lib)] static extern IntPtr tinyasr_session_finish(IntPtr session);
    [DllImport(Lib)] static extern void tinyasr_session_free(IntPtr session);
    [DllImport(Lib)] static extern IntPtr tinyasr_file_new(IntPtr model,string language,uint beam,byte[] error,UIntPtr len);
    [DllImport(Lib)] static extern void tinyasr_file_push(IntPtr file,float[] samples,UIntPtr length);
    [DllImport(Lib)] static extern void tinyasr_file_finish(IntPtr file);
    [DllImport(Lib)] static extern IntPtr tinyasr_file_next(IntPtr file);
    [DllImport(Lib)] static extern void tinyasr_file_free(IntPtr file);
    [DllImport(Lib)] static extern void tinyasr_file_set_context(IntPtr file,byte[] title,IntPtr description,IntPtr caption,float score);
    [DllImport(Lib)] static extern void tinyasr_session_set_context(IntPtr session,byte[] title,IntPtr description,IntPtr caption,float score);
    private sealed class Update {
      public string type {get;set;}
      public SpeechWord[] words {get;set;}
      public SpeechWord[] open {get;set;}
      public SpeechWord[] tail {get;set;}
    }
    private static readonly Dictionary<string,string> Hashes=new Dictionary<string,string>{
      {"cmudict.dict","81917843C7F44CE2B094AC63873C2C7A4CF802040792C455BA3CA406891C3D22"},
      {"ava-vad.exe","3EE9880DD9F4DA73E4514B6BE20AE9FE8D14DAF54E6B45F583F3DCC06173D217"},
      {"tinyasr.dll","6C7B64CACC3C195DD3564EC81109337DBE8DD8D0B313D1031262D07E604AF199"},
      {"lombalo.tzf","AB1D1A7C78EAB2C372800789CB4A2E45F0B74564E860D392CD15BC345F839731"},
      {"fa.tzf","A80A02AD9EBF8D07B44AB748F7117A76406DAB060B4DB24D919095E4AAB18D8E"},
      {"en-fa.tzf","35464D05B0F542C898A1194FB7D5ABCB99F2743760ABCF4DC48934E08A0583C8"},
      {"en-ru-uk.tzf","78AB8BFDF294829DCC804EC9403283BB9CE4E69483EA59812C49EA5934B7EE69"},
      {"silero_vad.onnx","F6F4407B41E05E277E7F5CFD9B9AE957B1DFE763C6076A934734C0B448E09B31"}
    };
    private IntPtr model;
    private readonly JavaScriptSerializer json=new JavaScriptSerializer();
    private static byte[] Utf(string s){return Encoding.UTF8.GetBytes(s+"\0");}
    internal static string Verify(string file) {
      string path=Path.Combine(Folder,file),expected;
      if(!Hashes.TryGetValue(file,out expected))throw new InvalidDataException();
      using(var stream=File.OpenRead(path))using(var sha=SHA256.Create())
        if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=expected)throw new InvalidDataException("Ava speech pack failed verification.");
      return path;
    }
    private T Read<T>(IntPtr p) {
      if(p==IntPtr.Zero)throw new InvalidDataException();
      int n=0;while(n<2097152&&Marshal.ReadByte(p,n)!=0)n++;
      if(n==2097152)throw new InvalidDataException();
      var buffer=new byte[n];Marshal.Copy(p,buffer,0,n);
      return json.Deserialize<T>(Encoding.UTF8.GetString(buffer));
    }
    // Final Persian file decoding uses larger windows. Live drafts still stream as captured.
    internal const int LombaloFileBytes=64000;
    readonly uint fileBeam;
    internal TinySpeech(string pack) {
      fileBeam=pack=="lombalo"?12u:4u;
      Verify("tinyasr.dll");
      if(tinyasr_version()!=10)throw new InvalidDataException();
      model=tinyasr_load_file(Utf(Verify(pack+".tzf")),Utf(Verify("silero_vad.onnx")),new byte[512],(UIntPtr)512);
      if(model==IntPtr.Zero)throw new InvalidDataException("Cannot load TinyASR.");
      tinyasr_set_threads(model,1);
    }
    internal List<SpeechWord> Recognize(IEnumerable<byte[]> chunks,string lang,bool live,Action<string> draft,string hint,CancellationToken cancel) {
      var words=new List<SpeechWord>();
      var err=new byte[512];
      var ptr=live?tinyasr_session_new(model,lang,IntPtr.Zero,4,1,err,(UIntPtr)512):tinyasr_file_new(model,lang,fileBeam,err,(UIntPtr)512);
      if(ptr==IntPtr.Zero)throw new InvalidDataException("Language unavailable.");
      try{
        if(!String.IsNullOrWhiteSpace(hint)){
          if(live)tinyasr_session_set_context(ptr,Utf(hint),IntPtr.Zero,IntPtr.Zero,0);
          else tinyasr_file_set_context(ptr,Utf(hint),IntPtr.Zero,IntPtr.Zero,0);
        }
        foreach(var bytes in chunks){
          cancel.ThrowIfCancellationRequested();
          if((bytes.Length&1)!=0)throw new InvalidDataException();
          float[] pcm=new float[bytes.Length/2];
          for(int i=0;i<pcm.Length;i++)pcm[i]=BitConverter.ToInt16(bytes,i*2)/32768f;
          if(live)UpdateWords(tinyasr_session_push(ptr,pcm,(UIntPtr)pcm.Length),words,draft);
          else{tinyasr_file_push(ptr,pcm,(UIntPtr)pcm.Length);Drain(ptr,words);}
        }
        cancel.ThrowIfCancellationRequested();
        if(live)UpdateWords(tinyasr_session_finish(ptr),words,null);
        else{tinyasr_file_finish(ptr);Drain(ptr,words);}
        return words;
      }finally{if(live)tinyasr_session_free(ptr);else tinyasr_file_free(ptr);}
    }
    private void Drain(IntPtr file,List<SpeechWord> words){
      IntPtr p;while((p=tinyasr_file_next(file))!=IntPtr.Zero)words.AddRange(Read<SpeechWord[]>(p));
    }
    private void UpdateWords(IntPtr p,List<SpeechWord> words,Action<string> draft){
      var events=Read<Update[]>(p);
      if(events.Length==0)return;
      var pending=new List<SpeechWord>();
      foreach(var ev in events){
        if(ev.type=="replace")words.Clear();
        if(ev.type=="replace"||ev.type=="commit"){words.AddRange(ev.words);pending.Clear();}
        if(ev.type=="partial"){pending.Clear();pending.AddRange(ev.open);pending.AddRange(ev.tail);}
      }
      if(draft!=null){
        var last=words.GetRange(Math.Max(0,words.Count-30),Math.Min(words.Count,30));
        last.AddRange(pending);
        draft(SpeechWord.Render(last));
      }
    }
    internal static IEnumerable<byte[]> Chunks(byte[] pcm,int offset,int size){
      for(int i=offset;i<pcm.Length;i+=size){
        byte[] chunk=new byte[Math.Min(size,pcm.Length-i)];Buffer.BlockCopy(pcm,i,chunk,0,chunk.Length);yield return chunk;
      }
    }
    static IEnumerable<byte[]> Feed(BinaryReader input){
      for(;;){
        int n=input.ReadInt32();if(n==0)yield break;
        if(n<0||n>64000||(n&1)!=0)throw new InvalidDataException();
        var data=input.ReadBytes(n);if(data.Length!=n)throw new EndOfStreamException();
        yield return data;
      }
    }
    internal static int Worker(string language,bool live){
      try{
        bool lombalo=language=="fa-lombalo";
        if(lombalo)language="fa";
        if(language!="fa"&&language!="en")return 2;
        using(var input=new BinaryReader(Console.OpenStandardInput()))
        using(var output=new BinaryWriter(Console.OpenStandardOutput()))
        using(var engine=new TinySpeech(lombalo?"lombalo":language=="fa"?"fa":"en-ru-uk")){
          var hint=input.ReadString();if(hint.Length>500)return 2;
          var words=engine.Recognize(Feed(input),language,live,
            text=>{output.Write(false);output.Write(text);output.Flush();},hint,CancellationToken.None);
          output.Write(true);output.Write(engine.json.Serialize(words));output.Flush();
          return 0;
        }
      }catch(Exception){return 1;}
    }
    public void Dispose(){if(model!=IntPtr.Zero)tinyasr_free(model);model=IntPtr.Zero;}
  }
}
