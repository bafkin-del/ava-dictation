using System;
using System.Collections.Generic;

namespace Ava {
  // The pending slot belongs to a recording, even when recognition fails.
  // Three parallel values are committed together, only after successful cleanup.
  internal sealed class AutoTranscript {
    private readonly List<ConfidenceText> parts=new List<ConfidenceText>();
    private readonly List<string> originals=new List<string>();
    private int slot;
    internal void BeginSegment(){slot=parts.Count;}
    internal void Accept(string original,ConfidenceText result){
      if(slot==parts.Count){parts.Add(result);originals.Add(original);}
      else{parts[slot]=result;originals[slot]=original;}
    }
    internal ConfidenceText Combined {get{return ConfidenceText.Combine(parts);}}
    internal string Original {get{return String.Join(Environment.NewLine,originals);}}
  }
}
