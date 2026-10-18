using System;
using System.Text.RegularExpressions;

namespace Ava {
  internal static class PersianText {
    internal static string Tidy(string text){
      if(String.IsNullOrEmpty(text))return text;
      text=text.Replace('\u064a','\u06cc').Replace('\u0643','\u06a9');
      return Regex.Replace(text,@"[^\r\n]+",line=>{
        if(!Regex.IsMatch(line.Value,@"[\u0621-\u063a\u0641-\u064a\u067e\u0686\u0698\u06a9\u06af\u06cc]"))return line.Value;
        string value=Regex.Replace(line.Value,@"[ \t]{2,}"," ");
        value=Regex.Replace(value,@"[ \t]+([،؛؟.!:;])","$1");
        return Regex.Replace(value,@"([،؛؟])(?=[^\s،؛؟)\]}»])","$1 ");
      });
    }
  }
}
