using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ava {
  internal struct ConfidenceWord {internal string Text;internal bool Uncertain;}
  internal struct ConfidenceSpan {internal int Start,Length;}
  // A snapshot belongs to one recognition result. Changed word counts or
  // neighbors make a mark ambiguous, so cleanup drops that mark.
  internal sealed class ConfidenceText {
    internal readonly string Text;
    internal readonly List<ConfidenceSpan> Spans;
    private static readonly Regex Words=new Regex(@"[\p{L}\p{M}\p{N}_\u200c\u2019'-]+",RegexOptions.Compiled);
    internal ConfidenceText(string text,List<ConfidenceSpan> spans=null){Text=text??"";Spans=spans==null?new List<ConfidenceSpan>():new List<ConfidenceSpan>(spans);}
    private static string Canonical(string word){return word.Replace('\u064a','\u06cc').Replace('\u0649','\u06cc').Replace('\u0643','\u06a9').Trim('\'','\u2019','-','\u200c');}
    private static List<Match> Tokens(string text){return Words.Matches(text).Cast<Match>().Where(match=>Canonical(match.Value).Length>0).ToList();}
    internal static ConfidenceText FromWords(string text,List<ConfidenceWord> words){
      var result=new ConfidenceText(text);var tokens=Tokens(result.Text);
      if(tokens.Count!=words.Count)return result;
      for(int i=0;i<tokens.Count;i++)if(Canonical(tokens[i].Value)!=Canonical(words[i].Text))return result;
      var selected=new HashSet<string>();
      for(int i=0;i<tokens.Count&&result.Spans.Count<256;i++){
        string word=Canonical(words[i].Text);
        if(!words[i].Uncertain||word.Length<2||(!selected.Contains(word)&&selected.Count>=12))continue;
        selected.Add(word);result.Spans.Add(new ConfidenceSpan{Start=tokens[i].Index,Length=tokens[i].Length});
      }
      return result;
    }
    internal ConfidenceText ForText(string text){
      if(text==Text)return new ConfidenceText(Text,Spans);
      var result=new ConfidenceText(text);
      if(Spans.Count==0)return result;
      var before=Tokens(Text);var after=Tokens(result.Text);
      var oldWords=before.Select(match=>Canonical(match.Value)).ToArray();var newWords=after.Select(match=>Canonical(match.Value)).ToArray();
      var positions=Enumerable.Range(0,before.Count).ToDictionary(i=>before[i].Index);
      var oldPositions=Occurrences(oldWords);var newPositions=Occurrences(newWords);
      foreach(var span in Spans){
        int index;
        if(!positions.TryGetValue(span.Start,out index)||before[index].Length!=span.Length)continue;
        string word=oldWords[index];
        List<int> found;
        if(!newPositions.TryGetValue(word,out found)||oldPositions[word].Count!=found.Count)continue;
        int mapped=found[oldPositions[word].BinarySearch(index)];
        if((index==0?"":oldWords[index-1])!=(mapped==0?"":newWords[mapped-1])||
           (index+1==oldWords.Length?"":oldWords[index+1])!=(mapped+1==newWords.Length?"":newWords[mapped+1]))continue;
        result.Spans.Add(new ConfidenceSpan{Start=after[mapped].Index,Length=after[mapped].Length});
      }
      return result;
    }
    private static Dictionary<string,List<int>> Occurrences(string[] words){
      var positions=new Dictionary<string,List<int>>();
      for(int i=0;i<words.Length;i++){
        List<int> matches;
        if(!positions.TryGetValue(words[i],out matches))positions[words[i]]=matches=new List<int>();
        matches.Add(i);
      }
      return positions;
    }
    internal static ConfidenceText Combine(IList<ConfidenceText> parts){
      var result=new ConfidenceText(String.Join(Environment.NewLine,parts.Select(part=>part.Text)));int offset=0;
      foreach(var part in parts){foreach(var span in part.Spans)result.Spans.Add(new ConfidenceSpan{Start=offset+span.Start,Length=span.Length});offset+=part.Text.Length+Environment.NewLine.Length;}
      return result;
    }
  }
}
