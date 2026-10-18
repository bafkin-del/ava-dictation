using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Ava {
  internal static class GeminiTranscriber {
    internal static async Task<string> Run(HttpClient client,byte[] wav,string key,string model,string vocabulary,CancellationToken token,bool englishOnly=false) {
      if(wav.Length>14000000)throw new InvalidOperationException("Recording is too large for Google inline audio. Use a shorter clip (under 7 minutes).");
      var payload=new {
        systemInstruction=new {parts=new[]{new {text=Transcriber.Prompt(vocabulary,englishOnly)}}},
        contents=new[]{new {role="user",parts=new[]{new {inlineData=new {mimeType="audio/wav",data=Convert.ToBase64String(wav)}}}}},
        generationConfig=new {temperature=0,maxOutputTokens=8192,candidateCount=1,responseMimeType="text/plain"}
      };
      string json=new JavaScriptSerializer {MaxJsonLength=20000000}.Serialize(payload);
      if(Encoding.UTF8.GetByteCount(json)>20000000)throw new InvalidOperationException("Google audio request is too large. Use a shorter recording.");
      string address="https://generativelanguage.googleapis.com/v1beta/models/"+Uri.EscapeDataString(model)+":generateContent";
      using(var request=new HttpRequestMessage(HttpMethod.Post,address)) {
        request.Headers.Add("x-goog-api-key",key.Trim());request.Content=new StringContent(json,Encoding.UTF8,"application/json");
        using(var response=await client.SendAsync(request,token)) {
          if(!response.IsSuccessStatusCode) {
            int status=(int)response.StatusCode;
            throw new InvalidOperationException(status==401||status==403?"Google API key or permission rejected. Check your Gemini key in Settings."
              :status==429?"Google quota or rate limit reached. Wait, or check your Google AI Studio quota."
              :status==400?"Google could not process this request. Check the API key and model, or try a shorter clip."
              :status==404?"This Gemini model is unavailable. Choose another Google model in Settings."
              :"Google transcription is unavailable. Your recording is available to retry.");
          }
          GeminiResponse result;
          try{result=new JavaScriptSerializer().Deserialize<GeminiResponse>(await response.Content.ReadAsStringAsync());}
          catch(ArgumentException){throw new InvalidOperationException("Unreadable Google response. Your recording is available to retry.");}
          if(result==null||result.candidates==null||result.candidates.Length==0)throw new InvalidOperationException("Google returned no transcript. Your recording is kept; try again.");
          var candidate=result.candidates[0];
          if(candidate==null||candidate.finishReason!="STOP"||candidate.content==null||candidate.content.parts==null)throw new InvalidOperationException("Google could not finish the transcript. Retry a shorter recording.");
          var text=new StringBuilder();foreach(var part in candidate.content.parts)if(part!=null&&!part.thought&&part.text!=null)text.Append(part.text);
          return text.ToString().Trim();
        }
      }
    }
  }
  internal sealed class GeminiResponse {public GeminiCandidate[] candidates {get;set;}}
  internal sealed class GeminiCandidate {public string finishReason {get;set;}public GeminiContent content {get;set;}}
  internal sealed class GeminiContent {public GeminiPart[] parts {get;set;}}
  internal sealed class GeminiPart {public string text {get;set;}public bool thought {get;set;}}
}
