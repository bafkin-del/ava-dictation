using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace Ava {
  // Retain Conversation's formatting, English words, numbers and protected spans.
  // Align exact words first, then consider short Persian substitutions between them.
  internal static class CombinedSpeech {
    internal static bool Canonical(byte[] wav){
      return wav!=null&&wav.Length>44&&Encoding.ASCII.GetString(wav,0,4)=="RIFF"&&
        Encoding.ASCII.GetString(wav,8,8)=="WAVEfmt "&&BitConverter.ToInt32(wav,16)==16&&
        BitConverter.ToInt16(wav,20)==1&&BitConverter.ToInt16(wav,22)==1&&
        BitConverter.ToInt32(wav,24)==16000&&BitConverter.ToInt16(wav,34)==16&&(wav.Length&1)==0&&
        Encoding.ASCII.GetString(wav,36,4)=="data"&&BitConverter.ToInt32(wav,40)==wav.Length-44;
    }
    internal static async Task<string> Read(string primary,byte[] wav,CancellationToken cancel,bool required=false){
      cancel.ThrowIfCancellationRequested();
      if(String.IsNullOrWhiteSpace(primary)||!Canonical(wav)){
        if(required)throw new InvalidOperationException("Combined review needs a transcript and a canonical 16 kHz PCM WAV.");
        return primary;
      }
      var words=await DraftSession.FileResult(wav,false,"",cancel,true).ConfigureAwait(false);
      cancel.ThrowIfCancellationRequested();
      string second=words==null?null:SpeechWord.Render(words);
      if(required&&String.IsNullOrWhiteSpace(second))throw new InvalidOperationException("Lombalo pass failed.");
      return Merge(primary,second);
    }
    private static readonly Regex words=new Regex(@"[^\s\p{P}\p{S}\u200c]+",RegexOptions.CultureInvariant);
    private static readonly Regex phrase=new Regex(@"^[\u0621-\u063a\u0641-\u0655\u0670\u067e\u0686\u0698\u06a9\u06af\u06cc\u200c ]+$",RegexOptions.CultureInvariant);
    private static readonly Regex sensitive=new Regex(@"(?:https?://|www\.|\S+@\S+|[#@_\\/<>=]|[\r\n])",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    private static readonly Regex negative=new Regex(@"(?:^|[\s\u200c])(?:نه|نمی\S*|نیست\S*|نبود\S*|نشد\S*|ندار\S*|هرگز|بدون|هیچ)(?:$|[\s\u200c])");
    private sealed class Tokens {
      internal readonly string Source;
      internal readonly MatchCollection Positions;
      internal readonly string[] Key;
      internal Tokens(string input){
        Source=input;Positions=words.Matches(input);
        Key=new string[Positions.Count];
        for(int i=0;i<Key.Length;i++)
          Key[i]=Positions[i].Value.Normalize().ToLowerInvariant().Replace('ي','ی').Replace('ك','ک').Replace('ى','ی');
      }
      internal int End(int index){return Positions[index-1].Index+Positions[index-1].Length;}
      internal string Slice(int a,int b){return Source.Substring(Positions[a].Index,End(b)-Positions[a].Index);}
    }
    // Longest shared run, ties resolved by the earliest left position then right.
    private static void Anchors(string[] left,string[] right,int a,int b,int c,int d,List<Tuple<int,int>> pairs){
      if(a>=b||c>=d)return;
      int[] length=new int[d-c+1];int best=0,x=0,y=0;
      for(int i=a;i<b;i++){
        int previous=0;
        for(int j=c;j<d;j++){
          int n=j-c+1,old=length[n];
          length[n]=left[i]==right[j]?1+previous:0;previous=old;
          if(length[n]>best){best=length[n];x=i-best+1;y=j-best+1;}
        }
      }
      if(best==0)return;
      Anchors(left,right,a,x,c,y,pairs);
      for(int i=0;i<best;i++)pairs.Add(Tuple.Create(x+i,y+i));
      Anchors(left,right,x+best,b,y+best,d,pairs);
    }
    internal static string Merge(string conversation,string lombalo){
      if(String.IsNullOrWhiteSpace(conversation)||String.IsNullOrWhiteSpace(lombalo)||conversation==lombalo||
         conversation.Length>4096||lombalo.Length>4096||sensitive.IsMatch(conversation)||sensitive.IsMatch(lombalo))return conversation;
      var main=new Tokens(conversation);var fa=new Tokens(lombalo);
      if(main.Key.Length<3||fa.Key.Length<3||main.Key.Length>180||fa.Key.Length>180)return conversation;
      var pairs=new List<Tuple<int,int>>();
      Anchors(fa.Key,main.Key,0,fa.Key.Length,0,main.Key.Length,pairs);
      if(pairs.Count<2||3*pairs.Count<Math.Max(fa.Key.Length,main.Key.Length))return conversation;
      pairs.Add(Tuple.Create(fa.Key.Length,main.Key.Length));
      var result=new StringBuilder();int a=0,c=0,cursor=0;
      foreach(var pair in pairs){
        int b=pair.Item1,d=pair.Item2;
        if(a<b&&c<d&&b-a<=5&&d-c<=5){
          string alt=fa.Slice(a,b),current=main.Slice(c,d);
          if(phrase.IsMatch(current)&&phrase.IsMatch(alt)&&!negative.IsMatch(current)&&!negative.IsMatch(alt)){
            int start=main.Positions[c].Index;
            result.Append(conversation,cursor,start-cursor).Append(alt);
            cursor=main.End(d);
          }
        }
        a=b+1;c=d+1;
      }
      return result.Append(conversation,cursor,conversation.Length-cursor).ToString();
    }
  }
}
