using System;

namespace Ava {
  internal sealed class OfflineModel {
    internal readonly string Id,FileName;
    private readonly string label;
    internal OfflineModel(string id,string name,string file){Id=id;label=name;FileName=file;}
    public override string ToString(){return label;}
  }
  internal static class OfflineModels {
    internal static readonly OfflineModel[] All={
      new OfflineModel("offline-large-v3-turbo","Large Turbo (higher quality)","ggml-large-v3-turbo-q5_0.bin"),
      new OfflineModel("offline-small","Small (faster / lighter)","ggml-small-q5_1.bin"),
#if ACCURACY_BENCHMARK
      new OfflineModel("offline-adapted","Candidate (benchmark only)","ggml-adapted.bin"),
#endif
      new OfflineModel("offline-persian","Persian Turbo (experimental)","ggml-persian-v3-turbo.bin"),
      new OfflineModel("offline-mixed","Persian Turbo · FA + EN review","ggml-persian-v3-turbo.bin"),
      new OfflineModel("offline-bilingual","Ava Bilingual · FA + EN review","ggml-ava-bilingual.bin"),
      new OfflineModel("offline-conversation","Ava Conversation \u00b7 FA + EN review","ggml-ava-conversation.bin"),
      new OfflineModel("offline-combined","Ava Combined \u00b7 FA + EN review","ggml-ava-conversation.bin"),
      new OfflineModel("offline-lombalo","Lombalo · Persian CPU review","lombalo.tzf")
    };
    // A Small-only install must be usable even when the welcome screen is skipped.
    internal static OfflineModel FirstAvailable(string preferred,Func<string,bool> ready){
      var selected=Find(preferred);
      if(selected!=null&&ready(selected.Id))return selected;
      return Array.Find(All,model=>ready(model.Id))??All[0];
    }
    internal static OfflineModel Installed(string preferred){
      return FirstAvailable(preferred,id=>OfflineTranscriber.SetupError(id)==null);
    }
    internal static bool Conversation(string model){return model=="offline-conversation"||model=="offline-combined";}
    internal static bool Mixed(string model){return model=="offline-mixed"||model=="offline-bilingual"||Conversation(model);}
    internal static bool CpuPersian(string model){return model=="offline-lombalo";}
    internal static string EnglishModel(Func<string,bool> installed){
      return !installed(All[0].Id)&&installed(All[1].Id)?All[1].Id:All[0].Id;
    }
    internal static string ForLanguage(string model,bool english){
      if(!english||!(model=="offline-persian"||Mixed(model)||CpuPersian(model)))return model;
      return EnglishModel(id=>OfflineTranscriber.Available(OfflineTranscriber.ModelPath(id)));
    }
    internal static string Hints(string model,string vocabulary,bool english,bool medical){
      // Use the same user vocabulary as file import for the adapted bilingual model.
      // Generic clinical examples reduced recognition of everyday English words.
      if(!medical||(model=="offline-bilingual"||Conversation(model))&&!english||CpuPersian(model))return vocabulary;
      return Abbreviations.Hint(english?vocabulary:MedicalTerms.Vocabulary(vocabulary));
    }
    internal static bool IsOffline(string model){return model!=null&&model.StartsWith("offline-",StringComparison.Ordinal);}
    internal static OfflineModel Find(string model){return Array.Find(All,item=>item.Id==model);}
    internal static string Selected(object model){var local=model as OfflineModel;return local==null?(string)model:local.Id;}
  }
}
