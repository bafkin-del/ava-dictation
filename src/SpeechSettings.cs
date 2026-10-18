using System;

namespace Ava {
  internal enum SpeechProvider {Offline,Google,OpenAI}
  internal sealed class SpeechSettings {
    internal SpeechProvider Provider=SpeechProvider.Offline;
    internal bool IsOffline {get{return Provider==SpeechProvider.Offline;}}
    internal bool IsGoogle {get{return Provider==SpeechProvider.Google;}}
    internal string OpenAiKey=Environment.GetEnvironmentVariable("OPENAI_API_KEY")??"";
    internal string GoogleKey=Environment.GetEnvironmentVariable("GEMINI_API_KEY")??Environment.GetEnvironmentVariable("GOOGLE_API_KEY")??"";
    internal string OpenAiModel="gpt-transcribe",GoogleModel="gemini-3.8-flash",OfflineModel="offline-large-v3-turbo";
    internal string Key {get{return IsOffline?"":IsGoogle?GoogleKey:OpenAiKey;}set{if(IsGoogle)GoogleKey=value;else if(!IsOffline)OpenAiKey=value;}}
    internal string Model {get{return IsOffline?OfflineModel:IsGoogle?GoogleModel:OpenAiModel;}set{if(IsOffline)OfflineModel=value;else if(IsGoogle)GoogleModel=value;else OpenAiModel=value;}}
    internal string ProviderName {get{return IsOffline?"Offline":IsGoogle?"Google Gemini":"OpenAI";}}
    internal SpeechSettings Copy(){return (SpeechSettings)MemberwiseClone();}
    internal static bool IsGoogleModel(string model){return model!=null&&model.StartsWith("gemini-",StringComparison.Ordinal);}
  }
}
