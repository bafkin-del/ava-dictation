using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Ava {
  internal static class ConversationSpelling {
    // Conservatively restore the Persian adverb ending only on whole tokens.
    // This subset of Hazm's words.dat is covered by docs/HAZM-LICENSE.txt.
    private const string Adverbs=
      "ابدا اتفاقا اجبارا اجمالا احتراما احتمالا احتیاطا احیانا اختصارا اختصاصا " +
      "اخلاقا اخیرا ارتجالا اساسا اشتباها اصالتا اصطلاحا اصلا اصولا اضطرارا " +
      "اعتدالا اقلا التزاما الزاما انصافا اولا اکثرا اکیدا ایضا باطنا " +
      "بدوا بعدا بعضا تحقیقا تدریجا ترجیحا تصادفا تصریحا تعمدا تفصیلا " +
      "تفضلا تقریبا تلویحا تماما توأما ثالثا ثانیا جدیدا جسما جمعا " +
      "جمیعا حتما حدودا حضورا حقیقتا خصوصا دائما دفعا دفعتا دقیقا " +
      "ذاتا ذیلا رأسا رابعا رسما زبانا سابعا سابقا سادسا سریعا " +
      "سهوا شخصا شدیدا شرعا شفاها صراحتا صرفا صریحا ضرورتا ضمنا " +
      "طبعا طبیعتا ظاهرا عامدا عجالتا علنا عمدا عمدتا عملا عموما " +
      "عمیقا غالبا غفلتا فرضا فطرتا فعلا فورا قاعدتا قبلا قطعا " +
      "قویا لزوما لطفا لفظا مؤکدا ماهیتا متعاقبا متعمدا متفقا متقابلا " +
      "متناوبا متولیا مثلا مجازا مجددا مجموعا مختصرا مخصوصا مرتبا مستدلا " +
      "مستقلا مستقیما مستمرا مسلما مشخصا مشروحا مضافا مطلقا مطمئنا معمولا " +
      "مفصلا منحصرا منطقا موقتا مکررا نتیجتا ندرتا نسبتا نفسا نقدا " +
      "نهایتا نوعا واقعا کاملا کتبا کرارا یقینا";
    private static readonly HashSet<string> Terms=new HashSet<string>(Adverbs.Split(' '),StringComparer.Ordinal);
    private static readonly Regex Token=new Regex(@"\S+",RegexOptions.Compiled);
    private static readonly char[] Opening="«“‘([{\"".ToCharArray();
    private static readonly char[] Closing="»”’)]}\"،؛؟.!?,;:…".ToCharArray();

    internal static string Apply(string text){
      if(String.IsNullOrEmpty(text))return text;
      return Token.Replace(text,m=>{
        string token=m.Value;
        if(token.Length<4||token.Length>32)return token;
        int left=0,right=token.Length;
        while(left<right&&Array.IndexOf(Opening,token[left])>=0)left++;
        while(right>left&&Array.IndexOf(Closing,token[right-1])>=0)right--;
        if(right-left<4||token[right-1]!='ا')return token;
        return Terms.Contains(token.Substring(left,right-left))?token.Insert(right,"\u064b"):token;
      });
    }
  }
}
