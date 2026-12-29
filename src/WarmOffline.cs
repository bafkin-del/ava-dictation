using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Ava {
  internal static class WarmOffline {
    private static readonly object Gate=new object();
    private static readonly SemaphoreSlim Serial=new SemaphoreSlim(1,1);
    private static readonly Timer Idle=new Timer(s=>ReleaseIfIdle(DateTime.UtcNow),null,Timeout.Infinite,Timeout.Infinite);
    private static WarmWorker worker;
    private static Task cleanup=Task.FromResult(0);
    private static DateTime lastUse;
    private static bool inUse;
    internal static int WorkerId {get{lock(Gate)return worker==null?0:worker.Id;}}
    internal static void Touch(){lock(Gate){if(worker!=null&&!inUse&&(DateTime.UtcNow-lastUse).TotalSeconds>=1){lastUse=DateTime.UtcNow;Idle.Change(120000,Timeout.Infinite);}}}
    internal static void Stop(){lock(Gate)StopLocked();}
    private static void StopLocked(){
      Idle.Change(Timeout.Infinite,Timeout.Infinite);
      if(worker!=null){var old=worker;worker=null;cleanup=old.Stop();}
    }
    internal static Task Released {get{lock(Gate)return cleanup;}}
    internal static void ReleaseIfIdle(DateTime now){
      lock(Gate){
        if(worker==null||inUse)return;
        double remaining=(TimeSpan.FromMinutes(2)-(now-lastUse)).TotalMilliseconds;
        if(remaining<=0)StopLocked();
        // An early one-shot callback must not leave the model loaded forever.
        else Idle.Change(Math.Max(1,(int)Math.Ceiling(remaining)),Timeout.Infinite);
      }
    }
    internal static async Task<string> Run(byte[] audio,string model,string vocabulary,CancellationToken token,bool english,List<string> marks,Action<ConfidenceText> confidence=null,OfflinePromptStyle style=OfflinePromptStyle.Current){
      string error=OfflineTranscriber.SetupError(model,true);if(error!=null)throw new InvalidOperationException(error);
      await Serial.WaitAsync(token);
      lock(Gate){inUse=true;Idle.Change(Timeout.Infinite,Timeout.Infinite);}
      Exception failure=null;
      try{
        using(token.Register(Stop)){
          WarmWorker selected;lock(Gate)selected=worker;
          if(selected==null||!selected.Alive||selected.Model!=model){
            Stop();await Released;token.ThrowIfCancellationRequested();
            selected=await Task.Run(()=>new WarmWorker(model),token);
            lock(Gate)worker=selected;
          }
          token.ThrowIfCancellationRequested();
          using(var client=new HttpClient(new HttpClientHandler {UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(120)}){
            await Ready(client,selected,token);
            using(var form=new MultipartFormDataContent()){
              var file=new ByteArrayContent(audio);file.Headers.ContentType=new MediaTypeHeaderValue("audio/wav");form.Add(file,"file","recording.wav");
              form.Add(new StringContent(english?"en":"fa"),"language");form.Add(new StringContent("false"),"detect_language");form.Add(new StringContent("false"),"translate");
              if(style!=OfflinePromptStyle.None)form.Add(new StringContent(OfflineTranscriber.Prompt(vocabulary,english,style)),"prompt");
              form.Add(new StringContent("verbose_json"),"response_format");form.Add(new StringContent("false"),"token_timestamps");form.Add(new StringContent("true"),"no_language_probabilities");
              using(var response=await client.PostAsync(new Uri(selected.Address,"inference"),form,token)){
                if(!response.IsSuccessStatusCode)throw new InvalidOperationException("Warm offline recognition failed. Retry, or disable Keep model warm.");
                var result=new JavaScriptSerializer {MaxJsonLength=4*1024*1024}.Deserialize<Dictionary<string,object>>(await response.Content.ReadAsStringAsync());
                object text;if(result==null||!result.TryGetValue("text",out text)||!(text is string))throw new InvalidOperationException("Warm offline worker returned no readable transcript.");
                token.ThrowIfCancellationRequested();AddMarks(result,marks,confidence);return ((string)text).Trim();
              }
            }
          }
        }
      }catch(Exception caught){Stop();failure=caught;}
      finally{lock(Gate){inUse=false;lastUse=DateTime.UtcNow;if(worker!=null)Idle.Change(120000,Timeout.Infinite);}Serial.Release();}
      await Released;token.ThrowIfCancellationRequested();
      System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
      throw new InvalidOperationException("Warm offline recognition failed.");
    }
    private static async Task Ready(HttpClient client,WarmWorker selected,CancellationToken token){
      var watch=Stopwatch.StartNew();
      while(watch.Elapsed<TimeSpan.FromSeconds(90)){
        token.ThrowIfCancellationRequested();if(!selected.Alive)throw new InvalidOperationException("Warm offline worker could not start. Disable Keep model warm or check free memory.");
        using(var attempt=CancellationTokenSource.CreateLinkedTokenSource(token)){
          attempt.CancelAfter(1000);
          try{using(var response=await client.GetAsync(new Uri(selected.Address,"health"),attempt.Token)){if(response.IsSuccessStatusCode&&await response.Content.ReadAsStringAsync()=="{\"status\":\"ok\"}")return;}}
          catch(HttpRequestException){}catch(OperationCanceledException){token.ThrowIfCancellationRequested();}
        }
        await Task.Delay(100,token);
      }
      throw new InvalidOperationException("Warm offline model took too long to load. Retry or use the Small model.");
    }
    internal static void AddMarks(Dictionary<string,object> result,List<string> marks,Action<ConfidenceText> confidence=null,OfflinePromptStyle style=OfflinePromptStyle.Current){
      var words=new List<ConfidenceWord>();object segments;
      if(result.TryGetValue("segments",out segments)&&segments is ArrayList){
        foreach(object value in (ArrayList)segments){
          var segment=value as Dictionary<string,object>;object tokens;
          if(segment==null||!segment.TryGetValue("words",out tokens)||!(tokens is ArrayList)){words.Clear();break;}
          OfflineTranscriber.ReadTokenWords((ArrayList)tokens,"word","probability",words);
        }
      }
      object text;string transcript=result.TryGetValue("text",out text)&&text is string?((string)text).Trim():"";
      OfflineTranscriber.PublishConfidence(transcript,words,marks,confidence);
    }
  }
}