using System;
using System.Net;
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
    internal bool KeepOfflineWarm;
    internal Transcriber(HttpMessageHandler handler = null) {
      ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
      client = handler == null ? new HttpClient() : new HttpClient(handler);
      client.Timeout = TimeSpan.FromSeconds(120);
    }
    internal async Task<string> Run(byte[] wav, string key, string model, string vocabulary, CancellationToken token, bool englishOnly=false) {
      if (wav.Length <= 44) throw new InvalidOperationException("No audio captured. Check your microphone.");
      if (wav.Length > 25000000) throw new InvalidOperationException("Recording is too large. Use a shorter clip.");
      LastMarks=new List<string>();
      if(OfflineModels.IsOffline(model))return KeepOfflineWarm?await WarmOffline.Run(wav,model,vocabulary,token,englishOnly,LastMarks):await OfflineTranscriber.Run(wav,model,vocabulary,token,englishOnly,LastMarks);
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
            var data = new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(await response.Content.ReadAsStringAsync());
            object text;
            if (data == null || !data.TryGetValue("text", out text) || !(text is string)) throw new InvalidOperationException("Unreadable transcript returned. Try again.");
            return (string)text;
          }
        }
      }
    }
    internal static string[] Languages(bool englishOnly){return englishOnly?new string[]{"en"}:new string[]{"fa"};}
    internal static string Prompt(string vocabulary, bool englishOnly=false) {
      string prompt=englishOnly?"Transcribe the audio verbatim in English. Return only the transcript, without translation, summary, Markdown or commentary. If there is no speech, return an empty response.":"Transcribe the audio verbatim. Return only the transcript, without translation, summary, Markdown or commentary. Preserve Persian script and English words in Latin script, including mixed sentences. If there is no speech, return an empty response. فارسی را فارسی و English را با حروف لاتین بنویس. ترجمه نکن. پیش‌فرض فارسی است: صدای فارسی را همیشه با خط فارسی بنویس.";
      return String.IsNullOrWhiteSpace(vocabulary)?prompt:prompt+"\nVocabulary / واژگان: "+vocabulary;
    }

  }
}
