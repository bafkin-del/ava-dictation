using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Ava {
  internal static class ConfidenceRegression {
    private static Dictionary<string,object> Token(string text,object probability) {
      return new Dictionary<string,object>{{"text",text},{"p",probability}};
    }
    private static string Json(params object[] tokens) {
      return new JavaScriptSerializer().Serialize(new Dictionary<string,object>{{"transcription",new[]{new Dictionary<string,object>{{"tokens",tokens}}}}});
    }
    internal static void Run() {
      RegressionTests.Check("confidence combines BPE pieces into complete words",()=>{
        var marks=OfflineTranscriber.ParseMarks(Json(Token(" hyper",0.9),Token("tens",0.35),Token("ion",0.9),Token(" stable",0.9)));
        RegressionTests.Require(marks.Count==1&&marks[0]=="hypertension","Subword fragments were marked instead of their complete word.");
      });
      RegressionTests.Check("confidence ignores punctuation and whitespace probabilities",()=>{
        var marks=OfflineTranscriber.ParseMarks(Json(Token(" alpha",0.9),Token(",",0.01),Token(" ",0.01),Token("beta",0.9)));
        RegressionTests.Require(marks.Count==0,"A punctuation or whitespace probability lowered a neighboring word.");
        marks=OfflineTranscriber.ParseMarks(Json(Token("alpha",0.2),Token(",",0.9),Token("beta",0.2)));
        RegressionTests.Require(marks.Count==2&&marks[0]=="alpha"&&marks[1]=="beta","Words were joined across punctuation.");
      });
      RegressionTests.Check("confidence ignores special tokens and normalizes Persian letters",()=>{
        var marks=OfflineTranscriber.ParseMarks(Json(Token("[_BEG_]",0.01),Token(" \u0643\u064a",0.3),Token("<|endoftext|>",0.01)));
        RegressionTests.Require(marks.Count==1&&marks[0]=="\u06a9\u06cc","Special tokens or Arabic letter variants leaked into marks.");
      });
      RegressionTests.Check("confidence requires valid probabilities for every word piece",()=>{
        foreach(object invalid in new object[]{null,"0.1",-0.1,1.1}) {
          var marks=OfflineTranscriber.ParseMarks(Json(Token(" un",0.2),Token("known",invalid)));
          RegressionTests.Require(marks.Count==0,"A partial or invalid probability was presented as complete word confidence.");
        }
        RegressionTests.Require(OfflineTranscriber.ParseMarks("{\"transcription\":[{\"text\":\"word\"}]}").Count==0,"Missing CLI token data fabricated marks.");
        RegressionTests.Require(OfflineTranscriber.ParseMarks("malformed").Count==0,"Malformed optional confidence metadata broke recognition.");
      });
      RegressionTests.Check("confidence respects segment boundaries and unique word limit",()=>{
        var serializer=new JavaScriptSerializer();
        string json=serializer.Serialize(new Dictionary<string,object>{{"transcription",new[]{new Dictionary<string,object>{{"tokens",new[]{Token("first",0.2)}}},new Dictionary<string,object>{{"tokens",new[]{Token("second",0.2)}}}}}});
        var marks=OfflineTranscriber.ParseMarks(json);
        RegressionTests.Require(marks.Count==2&&marks[0]=="first"&&marks[1]=="second","Words were joined across segments.");
        var tokens=new List<object>();for(int i=0;i<20;i++)tokens.Add(Token(" word"+i,0.2));tokens.Add(Token(" word0",0.2));
        marks=OfflineTranscriber.ParseMarks(Json(tokens.ToArray()));
        RegressionTests.Require(marks.Count==12&&marks[0]=="word0"&&marks[11]=="word11","Confidence marks exceeded the unique word cap.");
      });
      RegressionTests.Check("warm confidence assembles word pieces and tolerates missing metadata",()=>{
        var tokens=new[]{new Dictionary<string,object>{{"word"," hyper"},{"probability",0.9}},new Dictionary<string,object>{{"word","tension"},{"probability",0.3}},new Dictionary<string,object>{{"word",","},{"probability",0.01}}};
        var serializer=new JavaScriptSerializer();
        string json=serializer.Serialize(new Dictionary<string,object>{{"segments",new[]{new Dictionary<string,object>{{"words",tokens}}}}});
        var marks=new List<string>{"stale"};
        WarmOffline.AddMarks(serializer.Deserialize<Dictionary<string,object>>(json),marks);
        RegressionTests.Require(marks.Count==1&&marks[0]=="hypertension","Warm confidence did not use the same complete word policy.");
        WarmOffline.AddMarks(new Dictionary<string,object>{{"text","transcript without confidence"}},marks);
        RegressionTests.Require(marks.Count==0,"Missing warm metadata fabricated or retained stale marks.");
      });
    }
  }
}
