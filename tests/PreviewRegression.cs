using System;
using System.Threading.Tasks;

namespace Ava {
  internal static class PreviewRegression {
    internal static void Run() {
      RegressionTests.Check("English preview uses LTR while Persian preview retains RTL", () => {
        using (var english = new PreviewForm("English sample.", false, () => Task.FromResult(false), () => Task.FromResult(0)))
        using (var persian = new PreviewForm("\u0633\u0644\u0627\u0645", false, () => Task.FromResult(false), () => Task.FromResult(0))) {
          RegressionTests.Require(english.Editor.RightToLeft == System.Windows.Forms.RightToLeft.No, "English punctuation is displayed using RTL direction.");
          RegressionTests.Require(persian.Editor.RightToLeft == System.Windows.Forms.RightToLeft.Yes, "Persian direction was lost.");
        }
      });
      RegressionTests.Check("suggestion corrects only its selected occurrence and supports Undo fix", () => {
        const string original = "metforman metforman metformanX";
        using (var preview = new PreviewForm(original, false, () => Task.FromResult(false), () => Task.FromResult(0))) {
          preview.Show();
          var apply = RegressionTests.Method(typeof(PreviewForm), "ApplySuggestion");
          var undo = RegressionTests.Method(typeof(PreviewForm), "UndoCorrection");
          RegressionTests.Require(apply != null && undo != null, "Occurrence-specific undoable corrections are missing.");
          var suggestion = new Suggestion { Start = 10, Length = 9, Original = "metforman", Options = new[] { "metformin" } };
          int revision = (int)RegressionTests.Get(preview, "textRevision");
          bool applied = (bool)apply.Invoke(preview, new object[] { suggestion, "metformin", revision });
          RegressionTests.Require(applied && preview.Editor.Text == "metforman metformin metformanX", "Correction altered another occurrence or a substring.");
          undo.Invoke(preview, null);
          RegressionTests.Require(preview.Editor.Text == original, "Undo did not restore the selected occurrence.");
          preview.Close();
        }
      });
      RegressionTests.Check("stale suggestion cannot edit a changed note", () => {
        using (var preview = new PreviewForm("metforman", false, () => Task.FromResult(false), () => Task.FromResult(0))) {
          preview.Show();
          var apply = RegressionTests.Method(typeof(PreviewForm), "ApplySuggestion");
          RegressionTests.Require(apply != null, "Revision-checked corrections are missing.");
          int revision = (int)RegressionTests.Get(preview, "textRevision");
          var suggestion = new Suggestion { Start = 0, Length = 9, Original = "metforman", Options = new[] { "metformin" } };
          preview.Editor.Text = "new metforman";
          bool applied = (bool)apply.Invoke(preview, new object[] { suggestion, "metformin", revision });
          RegressionTests.Require(!applied && preview.Editor.Text == "new metforman", "A stale menu modified newer text.");
          preview.Close();
        }
      });
      RegressionTests.Check("correction Undo uses native history without reapplying the correction", () => {
        using (var preview = new PreviewForm("metforman", false, () => Task.FromResult(false), () => Task.FromResult(0))) {
          preview.Show(); preview.Editor.Select(preview.Editor.TextLength, 0); preview.Editor.SelectedText = " today";
          preview.SetMarks(new System.Collections.Generic.List<string> { "metforman" });
          var suggestion = new Suggestion { Start = 0, Length = 9, Original = "metforman", Options = new[] { "metformin" } };
          RegressionTests.Require(preview.ApplySuggestion(suggestion, "metformin", (int)RegressionTests.Get(preview, "textRevision")), "Marked correction did not apply.");
          preview.UndoCorrection();
          RegressionTests.Require(preview.Editor.Text == "metforman today", "Undo lost prior typing or original wording.");
          if (preview.Editor.CanUndo) preview.Editor.Undo();
          RegressionTests.Require(!preview.Editor.Text.Contains("metformin"), "Another Undo reapplied the undone correction.");
          preview.Close();
        }
      });
      RegressionTests.Check("manual editing invalidates correction history safely", () => {
        using (var preview = new PreviewForm("metforman", false, () => Task.FromResult(false), () => Task.FromResult(0))) {
          preview.Show();
          var suggestion = new Suggestion { Start = 0, Length = 9, Original = "metforman", Options = new[] { "metformin" } };
          preview.ApplySuggestion(suggestion, "metformin", (int)RegressionTests.Get(preview, "textRevision"));
          preview.Editor.Select(0,0); preview.Editor.SelectedText = "new "; preview.UndoCorrection();
          RegressionTests.Require(preview.Editor.Text == "new metformin", "Undo fix overwrote subsequent manual editing.");
          preview.Close();
        }
      });
      RegressionTests.Check("consecutive length-changing corrections undo one at a time", () => {
        using (var preview = new PreviewForm("abc def", false, () => Task.FromResult(false), () => Task.FromResult(0))) {
          preview.Show();
          var first = new Suggestion { Start = 0, Length = 3, Original = "abc", Options = new[] { "longer" } };
          var second = new Suggestion { Start = 7, Length = 3, Original = "def", Options = new[] { "x" } };
          preview.ApplySuggestion(first, "longer", (int)RegressionTests.Get(preview, "textRevision"));
          preview.ApplySuggestion(second, "x", (int)RegressionTests.Get(preview, "textRevision"));
          RegressionTests.Require(preview.Editor.Text == "longer x", "Exact correction spans were not retained.");
          preview.UndoCorrection(); RegressionTests.Require(preview.Editor.Text == "longer def", "Undo combined two correction actions.");
          preview.UndoCorrection(); RegressionTests.Require(preview.Editor.Text == "abc def", "Earlier correction did not undo correctly.");
          preview.Close();
        }
      });
    }
  }
}
