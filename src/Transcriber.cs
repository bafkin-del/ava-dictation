using System;
using System.Net;
using System.Text;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;

namespace Ava {
  internal sealed class Transcriber {
    private readonly HttpClient client;
    internal List<string> LastMarks=new List<string>();
    internal ConfidenceText LastConfidence=new ConfidenceText("");
    internal bool KeepOfflineWarm;
    internal Transcriber(HttpMessageHandler handler = null) {
      ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
      client = new HttpClient(handler??new HttpClientHandler {AllowAutoRedirect=false});
      client.MaxResponseContentBufferSize=4*1024*1024;
      client.Timeout = TimeSpan.FromSeconds(120);
    }
    internal async Task<string> Run(byte[] wav, string key, string model, string vocabulary, CancellationToken token, bool englishOnly=false, Action<string> original=null) {
      LastMarks=new List<string>();LastConfidence=new ConfidenceText("");
      token.ThrowIfCancellationRequested();
      if (wav==null||wav.Length <= 44) throw new InvalidOperationException("No audio captured. Check your microphone.");
      if (wav.Length > 25000000) throw new InvalidOperationException("Recording is too large. Use a shorter clip.");
      if(OfflineModels.IsOffline(model)){
        model=OfflineModels.ForLanguage(model,englishOnly);
        if(model=="offline-combined"){
          // The primary run owns confidence spans and the warm Whisper worker.
          string primary=await Run(wav,key,"offline-conversation",vocabulary,token,false).ConfigureAwait(false);
          if(original!=null)original(primary);
          return await CombinedSpeech.Read(primary,wav,token).ConfigureAwait(false);
        }
        if(OfflineModels.CpuPersian(model)){
          if(!CombinedSpeech.Canonical(wav))
            throw new InvalidOperationException("Use Open audio file to decode this recording before Persian CPU review.");
          WarmOffline.Stop();
          var words=await DraftSession.FileResult(wav,false,"",token,true).ConfigureAwait(false);
          token.ThrowIfCancellationRequested();
          if(words==null)throw new InvalidOperationException("Lombalo could not read this recording. Check its speech files or retry with Persian Turbo.");
          return SpeechWord.Render(words);
        }
        var promptStyle=OfflineModels.Mixed(model)&&!englishOnly?OfflinePromptStyle.MixedExample:OfflinePromptStyle.Current;
        if(KeepOfflineWarm&&OfflineTranscriber.Available(OfflineTranscriber.WorkerPath)){
          try{return await WarmOffline.Run(wav,model,vocabulary,token,englishOnly,LastMarks,value=>LastConfidence=value,promptStyle);}
          catch(InvalidOperationException){token.ThrowIfCancellationRequested();}
          catch(HttpRequestException){token.ThrowIfCancellationRequested();}
          catch(OutOfMemoryException){token.ThrowIfCancellationRequested();}
          WarmOffline.Stop();await WarmOffline.Released;
          LastMarks.Clear();LastConfidence=new ConfidenceText("");
        }
        token.ThrowIfCancellationRequested();
        return await OfflineTranscriber.Run(wav,model,vocabulary,token,englishOnly,LastMarks,value=>LastConfidence=value,promptStyle);
      }
      if (String.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("Add your provider API key in Settings first.");
      if(SpeechSettings.IsGoogleModel(model))return await GeminiTranscriber.Run(client,wav,key,model,vocabulary,token,englishOnly);
      using (var form = new MultipartFormDataContent()) {
        var audio = new ByteArrayContent(wav); audio.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(audio, "file", "recording.wav");
        form.Add(new StringContent(model), "model");
        form.Add(new StringContent("json"), "response_format");
        if (model == "gpt-transcribe") {
          foreach(string language in Languages(englishOnly))form.Add(new StringContent(language), "languages[]");
        }
        form.Add(new StringContent(Prompt(vocabulary,englishOnly)), "prompt");
        using (var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/audio/transcriptions")) {
          request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key.Trim()); request.Content = form;
          using (var response = await client.SendAsync(request, token)) {
            if (!response.IsSuccessStatusCode) {
              int status = (int)response.StatusCode;
              throw new InvalidOperationException(status == 401 ? "API key rejected. Update it in Settings."
                : status == 429 ? "API balance or rate limit reached. Check your OpenAI account."
                : status == 403 ? "Your account cannot access this service."
                : status == 400 ? "Audio or model could not be processed. Try another model in Settings."
                : "Transcription service unavailable. Your recording is available to retry.");
            }
            string body=await response.Content.ReadAsStringAsync();
            token.ThrowIfCancellationRequested();
            var data=ReadResponse<Dictionary<string,object>>(body);
            object text;
            if (data == null || !data.TryGetValue("text", out text) || !(text is string)) throw new InvalidOperationException("Unreadable transcript returned. Try again.");
            return (string)text;
          }
        }
      }
    }
    internal static T ReadResponse<T>(string body) where T:class {
      try{return new JavaScriptSerializer {MaxJsonLength=4*1024*1024}.Deserialize<T>(body);}
      catch(Exception error){
        if(!(error is ArgumentException||error is InvalidOperationException||error is FormatException||error is OverflowException))throw;
        throw new InvalidOperationException("Unreadable provider response. Your recording is available to retry.");
      }
    }
    internal static string[] Languages(bool englishOnly){return englishOnly?new string[]{"en"}:new string[]{"fa"};}
    // The Persian instruction closes the prompt so it stays the most recent
    // context and still names Persian script; the vocabulary hint is bounded
    // (PersianText.BoundHint) so long Latin vocabulary blocks cannot dominate
    // it and the whole prompt stays within 600 characters.
    internal static string Prompt(string vocabulary, bool englishOnly=false) {
      string instruction=englishOnly?"Transcribe the audio verbatim in English. Return only the transcript, without translation, summary, Markdown or commentary. If there is no speech, return an empty response.":"Transcribe the audio verbatim. Return only the transcript, without translation, summary, Markdown or commentary. Preserve Persian script and English words in Latin script, including mixed sentences. If there is no speech, return an empty response. فارسی را فارسی و English را با حروف لاتین بنویس. ترجمه نکن. پیش‌فرض فارسی است: صدای فارسی را همیشه با خط فارسی بنویس.";
      string hint=PersianText.BoundHint(vocabulary,englishOnly?600-instruction.Length-22:Math.Min(300,600-instruction.Length-22));
      return String.IsNullOrWhiteSpace(hint)?instruction:"Vocabulary / واژگان: "+hint+"\n"+instruction;
    }

  }
}
