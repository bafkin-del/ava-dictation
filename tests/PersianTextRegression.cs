using System;

namespace Ava {
  internal static class PersianTextRegression {
    internal static void Run() {
      RegressionTests.Check("Conversation restores common Persian adverb endings only with Tidy enabled",()=>{
        const string input="لطفا واقعا دقیقا";
        RegressionTests.Require(TranscriptText.ApplyForModel(input,true,false,"","offline-conversation")=="لطفاً واقعاً دقیقاً","Missing Persian adverb marks.");
        RegressionTests.Require(TranscriptText.ApplyForModel(input,false,false,"","offline-conversation")==input,"Ignored disabled cleanup.");
        foreach(string model in new[]{null,"offline-lombalo","offline-persian","offline-bilingual","offline-large-v3-turbo"})
          RegressionTests.Require(TranscriptText.ApplyForModel(input,true,false,"",model)==input,"Other model changed.");
      });
      RegressionTests.Check("Conversation spelling is idempotent and preserves punctuation and whitespace",()=>{
        const string input="«احتمالا»،\tحتما!\r\n  (معمولا) لطفاً";
        const string expected="«احتمالاً»،\tحتماً!\r\n  (معمولاً) لطفاً";
        RegressionTests.Require(ConversationSpelling.Apply(input)==expected&&ConversationSpelling.Apply(expected)==expected,"Incorrect punctuation, duplicated marks, or changed spacing.");
        RegressionTests.Require(ConversationSpelling.Apply(null)==null&&ConversationSpelling.Apply("")=="","Empty spelling input failed.");
      });
      RegressionTests.Check("Conversation spelling skips addresses, code, identifiers, numbers and partial matches",()=>{
        const string input="https://example.com/لطفا info@مثلا.com مثلا.txt #مثلا @حتما لطفا_دقت لطفا۵ ۳mg مثلا‌ها xمثلا نه نیست ابتدا";
        RegressionTests.Require(ConversationSpelling.Apply(input)==input,"Unexpected spelling change inside a protected token.");
      });
      RegressionTests.Check("Conversation spelling leaves user glossary output untouched",()=>{
        string value=TranscriptText.ApplyForModel("حتما لطفا عبارت",true,false,"لطفا = please\nعبارت = واقعا","offline-conversation");
        RegressionTests.Require(value=="حتماً please واقعا","Glossary replacement or literal output was lost.");
      });

      RegressionTests.Check("leading standalone suffixes preserve their text without throwing", () => {
        foreach(string text in new[]{" \u0647\u0627", " \u062a\u0631\u06cc\u0646", "\t\u0647\u0627\u06cc", "\n \u062a\u0631"})
          RegressionTests.Require(PersianText.Tidy(text)==text,"A leading suffix was changed or discarded.");
      });
      RegressionTests.Check("Persian cleanup preserves numeric separators and converts sentence commas", () => {
        RegressionTests.Require(PersianText.Tidy("\u0645\u0628\u0644\u063a 1,234 \u062a\u0648\u0645\u0627\u0646, \u062a\u0645\u0627\u0645")=="\u0645\u0628\u0644\u063a 1,234 \u062a\u0648\u0645\u0627\u0646\u060c \u062a\u0645\u0627\u0645","Numeric commas were treated as sentence punctuation.");
        RegressionTests.Require(PersianText.Tidy("\u0645\u0628\u0644\u063a \u06f1,\u06f2\u06f3\u06f4")=="\u0645\u0628\u0644\u063a \u06f1,\u06f2\u06f3\u06f4","Persian digit separators were changed.");
      });
      RegressionTests.Check("Persian cleanup preserves URL commas on mixed lines", () => {
        string links="https://a.com/x,y www.a.com/x,y HTTPS://a.com/x,y";
        RegressionTests.Require(PersianText.Tidy("\u0646\u0634\u0627\u0646\u06cc "+links)=="\u0646\u0634\u0627\u0646\u06cc "+links,"A URL comma or path was rewritten.");
      });
      RegressionTests.Check("empty hint budgets return no vocabulary", () => {
        foreach(int limit in new[]{-1,0})
          RegressionTests.Require(PersianText.BoundHint("alpha beta",limit)=="","A nonpositive budget must return an empty hint.");
      });
      RegressionTests.Check("vocabulary bounds keep whole tokens and accept exact fits", () => {
        RegressionTests.Require(PersianText.BoundHint("oversized token",3)=="","An oversized first token was split.");
        RegressionTests.Require(PersianText.BoundHint("alpha beta",5)=="alpha","An exact-fit token was dropped.");
        RegressionTests.Require(PersianText.BoundHint("alpha beta",9)=="alpha","A partial second token was kept.");
        RegressionTests.Require(PersianText.BoundHint(" alpha\tbeta\r\n gamma ",10)=="alpha beta","Whitespace changed the vocabulary budget.");
      });
      RegressionTests.Check("cloud and offline request hints stay bounded for both languages", () => {
        foreach(bool english in new[]{false,true})foreach(string vocabulary in new[]{"",new string('x',900),String.Join(" ",new string[200]).Replace(" ","alpha ")}) {
          RegressionTests.Require(OfflineTranscriber.Prompt(vocabulary,english).Length<=600,"Offline prompt exceeded its request budget.");
          RegressionTests.Require(Transcriber.Prompt(vocabulary,english).Length<=600,"Cloud prompt exceeded its request budget.");
        }
      });
      RegressionTests.Check("cleanup follows the actual transcript pipeline opt-in", () => {
        string arabic="\u0643\u062a\u0627\u0628";
        RegressionTests.Require(TranscriptText.Apply(arabic,true,false,"")=="\u06a9\u062a\u0627\u0628","Enabled cleanup was skipped.");
        RegressionTests.Require(TranscriptText.Apply(arabic,false,false,"")==arabic,"Disabled cleanup still changed Arabic code points.");
        RegressionTests.Require(TranscriptText.Apply(" \u0647\u0627",true,false,"")==" \u0647\u0627","Leading suffix failed in the completion pipeline.");
      });
      RegressionTests.Check("Persian normalization and half-space rules remain stable", () => {
        RegressionTests.Require(PersianText.CheckTidy()==null,"Existing normalization cases regressed.");
        RegressionTests.Require(PersianText.Tidy("\u0645\u06cc word \u0647\u0627\n\u06a9\u062a\u0627\u0628! \u0647\u0627")=="\u0645\u06cc word \u0647\u0627\n\u06a9\u062a\u0627\u0628! \u0647\u0627","Half-space joining crossed Latin text or punctuation.");
      });
    }
  }
}
