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
      new OfflineModel("offline-small","Small (faster / lighter)","ggml-small-q5_1.bin")
    };
    internal static bool IsOffline(string model){return model!=null&&model.StartsWith("offline-",StringComparison.Ordinal);}
    internal static OfflineModel Find(string model){return Array.Find(All,item=>item.Id==model);}
    internal static string Selected(object model){var local=model as OfflineModel;return local==null?(string)model:local.Id;}
  }
}
