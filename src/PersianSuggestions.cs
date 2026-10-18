using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ava {
  internal struct Suggestion {
    internal int Start,Length;
    internal string Original,Kind;
    internal string[] Options;
  }
  // Deterministic Persian inspection for the transcript preview. A suspect
  // token is a Persian-only word absent from the built-in frequency list, the
  // user's custom dictionary and the known medical/abbreviation words. Options
  // come from same-length homophone letter groups first (the letters speech
  // recognition confuses), then single edits, then distance-two homophones,
  // plus half-space joins for می/نمی prefixes and ها/های/تر/ترین suffixes
  // left split by spaces. Where no candidate exists, no option is shown.
  // The preview applies options only after the user chooses one; this engine
  // never rewrites the note by itself. Test sample strings live here because
  // this file is compiled as UTF-8 with a byte order mark.
  internal static class PersianSuggestions {
    private static readonly string[] Words={
      "و","در","به","از","این","که","را","با","برای","است","هست","نیست","تا","آن","آنها","من","تو","ما","شما","او","یعنی","یا","هم","ولی","اگر","باید","طبق","مثل","خیلی","زیاد","کم","خوب","بد","بهتر","بهترین","عالی","درست","بالا","پایین",
      "لطفا","سلام","درود","مرسی","ممنون","خداحافظ","احتمالا","همیشه","همه","چیز","چیزی","چند","کدام","کجاست","اینجا","آنجا","خودش","خودم","بگذار","بیا","برو","برویم","بردار","بگذارید","شروع","تمام","پایان","آزمون",
      "امروز","فردا","دیروز","پریروز","صبح","ظهر","عصر","شب","نیمه","ساعت","دقیقه","ثانیه","روز","هفته","ماه","سال","تاریخ","الان","بعد","قبل","حالا","هنوز","دیر","زود","هرگز","گاهی","دوباره","بیشتر","کمتر",
      "صفر","یک","دو","سه","چهار","پنج","شش","هفت","هشت","نه","ده","یازده","دوازده","سیزده","چهارده","پانزده","شانزده","بیست","سی","چهل","پنجاه","صد","دویست","سیصد","چهارصد","پانصد","هزار","میلیون","میلیارد","درصد",
      "بیمار","مریض","پزشک","دکتر","پرستار","کلینیک","بیمارستان","درمانگاه","بخش","اتاق","ویزیت","معاینه","نسخه","دارو","قرص","شربت","آمپول","سرم","پماد","بستری","ترخیص","تشخیص","درمان","دوز","مصرف","عوارض","حساسیت",
      "تب","درد","سردرد","سرفه","خستگی","ضعف","وزن","قد","فشار","ضربان","تنفس","قند","چربی","هموگلوبین","پلاکت","کراتینین","سدیم","پتاسیم","کلسیم","سرما","کنترل","گزارش","دستور","اولویت","مهم","فوری","قلب","ریه","معده","کبد","کلیه","مغز","استخوان","عضله","پوست","چشم","گوش","دندان",
      "آزمایش","نتیجه","نمونه","خون","ادر","حال","شکایت","علامت","پاسخ","سوال","جواب","توضیح","فایل","متن","جمله","کلمه","حرف","فکر","ایده","کار","پروژه","ایمیل","سایت","لینک","پیوست","تماس","شماره","پیام","گفتگو","قرار","وقت","زمان","ملاقات","تصمیم","نظر","موافقم","مشکل","راه","وضعیت","شرایط","توافق","ارائه",
      "داد","دهد","گفت","گوید","گفتم","دید","دیدم","شنید","شنیدم","خواست","خواستم","دارد","دارم","داری","دارند","داشته","رفتم","رفته","آمد","آمدیم","خورد","خوردم","نوشت","نوشتم","فهمیدم","فهمید","بفرست","فرستادن",
      "می‌شود","نمی‌شود","می‌کند","نمی‌کند","می‌کنم","می‌کنیم","می‌کنند","می‌خواهم","نمی‌خواهم","می‌خواهد","می‌روم","می‌رود","می‌آید","نمی‌آید","می‌گوید","نمی‌گوید","می‌گویم","می‌دانم","نمی‌دانم","می‌توانم","نمی‌توانم","می‌خورم","می‌پرسد","می‌شنوم","می‌بینم","می‌دهم","نمی‌دهم",
      "ها","تر","ترین","های","می","نمی","بله","نه","خیر","آره","چطور","چگونه","خوبی","هستم","هستید","کجا","چه","چرا","کی","شاید","سپاس","خواهش","میلی‌گرم","میلی‌لیتر","شنبه","جمعه","دانشجو","دانشگاه",
      "نیز","همچنین","بلکه","زیرا","چون","اگرچه","هرچند","هنگامی","علیه","بدون","میان","سپس","اما","مثلا","تقریبا","حدودا","کاملا","اصلا","حتما","اتفاقا","ناگهان","آرام","فعلا","معمولا","اغلب","باز","واقع","مورد","درباره","راجع","اساس","خلاف","دلیل","علت","خاطر","توجه","طور","خصوص","ویژه",
      "همان","همین","چنین","چنان","هرکدام","هیچکس","کسی","جایی","البته","توی","واسه","رو",
      "خانه","خانواده","پدر","مادر","برادر","خواهر","پسر","دختر","بچه","نوزاد","مرد","زن","مردم","دوست","همکار","همسایه","مهمان","مسافر","راننده","معلم","کارمند","مدیر","شرکت","اداره","مغازه","بازار","فروشگاه",
      "پول","قیمت","هزینه","حقوق","حساب","بانک","کارت","بیمه","ماشین","خودرو","جاده","خیابان","ترافیک","تصادف","هواپیما","پرواز","فرودگاه","قطار","اتوبوس","تاکسی","سفر","هتل","رستوران",
      "غذا","آب","نان","میوه","گوشت","برنج","چای","قهوه","شیر","شکر","نمک","روغن",
      "بینی","دهان","زبان","گلو","گردن","شانه","دست","انگشت","پا","زانو","کمر","شکم","مو","ناخن","سر",
      "کتاب","دفتر","قلم","خودکار","مداد","کاغذ","نامه","پاکت","عکس","فیلم","موسیقی","آهنگ","تلفن","موبایل","گوشی","کامپیوتر","اینترنت","کلید","کیف","کفش","لباس","پیراهن","شلوار","عینک","طلا",
      "آسمان","زمین","خورشید","ستاره","ابر","باران","برف","باد","طوفان","سیل","زلزله","دریا","رودخانه","کوه","جنگل","گل","درخت","حیوان","پرنده","سگ","گربه","اسب",
      "عشق","شادی","غم","ترس","درس","امید","آرزو","خواب","رویا","خاطره","یاد","مسئله","موضوع","هدف","برنامه","نقشه","قانون","حق","عدالت","آزادی","امنیت","خطر","حادثه","اتفاق","شانس",
      "شهر","روستا","کشور","استان","محله","ساختمان","آپارتمان","آشپزخانه","حمام","حیاط","باغ","پارک","مدرسه","کتابخانه",
      "لحظه","مدت","دوره","نوبت","دفعه","بار","مرتبه","پارسال","امسال","امشب",
      "شرح","سابقه","علائم","پیشگیری","واکسن","رژیم","ورزش","پیاده‌روی","استراحت","اشتها","عیادت","پرونده","پذیرش","تزریق","عمل",
      "اطلاع","صبور","غلط","خلط","رسید","رسیده","بلیط","بلیت","صورت","صدا","نور","قول","وعده",
      "بزرگ","کوچک","بلند","کوتاه","چاق","لاغر","زیبا","زشت","تمیز","کثیف","جدید","نو","قدیمی","سرد","گرم","روشن","تاریک","ساکت","شلوغ","راحت","آسان","سخت","سریع","آهسته","قوی","ضعیف","سالم","زنده","مرده","فقیر","گران","ارزان","رایگان","لازم","عجیب","طبیعی","واقعی","ممکن","آماده","خسته","گرسنه","تشنه","عصبانی","ناراحت","خوشحال","نگران","مطمئن","ممنوع",
      "قرمز","آبی","سبز","زرد","سفید","سیاه","مشکی","قهوه‌ای","صورتی","بنفش","نارنجی","خاکستری",
      "بود","بودند","باشد","باشم","باشی","باشیم","باشید","باشند","باش","باشه","چشم",
      "شدم","شدی","شد","شدیم","شدید","شدند","بشوم","بشوی","بشود","بشویم","بشوید","بشوند","بشه","نشه","شده","می‌شوند",
      "کردم","کردی","کرد","کردیم","کردید","کردند","بکنم","بکنی","بکند","بکنیم","بکنید","بکنند","بکن","نکن","نکنید","نکرد","نکرده","کرده","کنم","کنی","کند","کنیم","کنید","کنند","می‌کنی","می‌کنید",
      "گفتی","گفتیم","گفتید","گفتند","بگویم","بگویی","بگوید","بگوییم","بگویید","بگویند","بگو","نگو","می‌گویی","می‌گوییم","می‌گویید","می‌گویند",
      "دیدی","دیدیم","دیدید","دیدند","ببینم","ببینی","ببیند","ببینیم","ببینید","ببینند","ببین","می‌بینی","می‌بیند","می‌بینیم","می‌بینید","می‌بینند",
      "شنیدی","شنیدیم","شنیدند","بشنو","بشنوید","می‌شنوی","می‌شنود",
      "خواستی","خواستیم","خواستند","بخواهم","بخواهی","بخواهد","بخواهیم","بخواهید","بخواهند","بخواه","می‌خواهی","می‌خواهیم","می‌خواهند",
      "داشت","داشتند","نداشته",
      "رفتی","رفت","رفتیم","رفتند","بروم","بروی","برود","برویم","بروید","بروند","می‌روی","می‌رویم","می‌روید","می‌روند","نرو",
      "آمدم","آمدند","بیایم","بیایی","بیاید","بیاییم","بیایید","بیایند","می‌آیم","می‌آیی","می‌آییم","می‌آیند",
      "دادم","دادی","دادند","بدهم","بدهی","بدهد","بدهیم","بدهید","بدهند","بده","داده","نداده","می‌دهی","می‌دهد","می‌دهیم","می‌دهند",
      "گرفتم","گرفت","گرفته","بگیرم","بگیری","بگیر","می‌گیرم","می‌گیرد",
      "زدم","زد","زده","بزن","بزنید","می‌زنم","می‌زند",
      "بردم","برد","برده","ببر","ببرید","می‌برد",
      "آوردم","آورد","آورده","بیاور","بیاورید","می‌آورد",
      "گذاشتم","گذاشت","گذاشته","می‌گذارم","می‌گذارد",
      "فرستادم","فرستاد","فرستاده","پرسیدم","پرسید","پرسیده","بپرس","بپرسید","می‌پرسم",
      "خواندم","خواند","خوانده","بخوان","بخوانید","می‌خوانم","می‌خواند",
      "خوابیدم","خوابید","می‌خوابم","نشستم","نشست","نشسته","بنشین","بنشینید","می‌نشیند",
      "ایستاد","ایستاده","بایست","بایستید","ماندم","ماند","مانده","بمان","بمانید","می‌ماند",
      "می‌دانی","می‌داند","می‌دانیم","می‌دانند","بدانم","بتوانم","می‌توانی","می‌تواند","می‌توانیم","می‌توانند",
      "بخورم","بخوری","بخورد","بخور","نخور","می‌خوری","می‌خورد","فهمیدی","بفهمم","می‌فهمم",
      "نوشتی","نوشتند","بنویسم","بنویسی","بنویسد","بنویس","می‌نویسم","می‌نویسد",
      "می‌رسد","برسد",
      "می‌رم","می‌ری","می‌ره","می‌ریم","می‌رن","می‌شه","نمی‌شه","می‌خوام","می‌خوای","می‌خواد","می‌خوایم","می‌خوان","بذار","بذارید",
      "اورژانس","ارجانس","آمبولانس",
      "پرزنتیشن","میتینگ","چت","آنلاین","اپ","اپلیکیشن","دانلود","آپلود","پسورد","لایک","کامنت","استوری","ویدیو","کلیپ","پادکست","نوتیفیکیشن","اسکرین","شارژ","وای‌فای","بلوتوث","اسپیکر","مانیتور","کیبورد","موس","پرینتر","فولدر","دسکتاپ","لپ‌تاپ","تبلت","آیفون","سامسونگ","اندروید","ویندوز","مک","گوگل","کروم","تلگرام","واتساپ","اینستاگرام","یوتیوب","توییتر","جیمیل","درایو","کلاد","هوش","مصنوعی","پست",
    };
    private static readonly string[] Prefixes={"می","نمی"};
    private static readonly string[] Suffixes={"ها","های","تر","ترین"};
    private static readonly Regex Token=new Regex(@"\S+",RegexOptions.Compiled);
    private static readonly Regex Splitter=new Regex(@"[\s،,\|\r\n]+",RegexOptions.Compiled);
    private static readonly Regex Mixed=new Regex(@"[0-9A-Za-z\u06f0-\u06f9@._:/\\-]",RegexOptions.Compiled);
    internal const string SampleNote="سلاط لطفاً کتاب ها را بفرست.";
    internal const string SampleKnown="سلام این جمله عالی است.";
    internal const string SampleExtra="اتلاع سبور قلط به خونه رسید.";
    internal static int WordCount{get{return Words.Length;}}
    internal static string CheckExtra(){
      var found=Find(SampleExtra,"");
      if(found.Count!=4)return "count "+found.Count;
      string[] want={"اطلاع","صبور","غلط","خانه"};
      for(int i=0;i<4;i++){bool ok=false;foreach(string option in found[i].Options)if(option==want[i])ok=true;if(!ok)return "missing "+want[i];}
      return null;
    }
    internal static string Key(string token){
      string key=token.Replace('\u064a','\u06cc').Replace('\u0643','\u06a9');
      return new string(key.Where(c=>!(c>='\u064b'&&c<='\u0652')&&c!='\u0640').ToArray());
    }
    internal static List<Suggestion> Find(string text,string knownExtra,Dictionary<string,string[]> cache=null){
      if(String.IsNullOrEmpty(text))return new List<Suggestion>();
      var known=new HashSet<string>(Words.Where(w=>w.Length>=2).Select(Key),StringComparer.Ordinal);
      if(!String.IsNullOrEmpty(knownExtra))foreach(string word in Splitter.Split(knownExtra))if(word.Length>0)known.Add(Key(word));
      var spans=(from Match match in Token.Matches(text) select new{match.Index,match.Value}).ToList();
      var occupied=new HashSet<int>();
      var candidates=new List<Suggestion>();
      for(int i=0;i<spans.Count;i++){
        string token=spans[i].Value;
        if(IsPrefixJoin(token)&&i+1<spans.Count&&Persian(spans[i+1].Value[0])){
          int start=spans[i].Index,end=spans[i+1].Index+spans[i+1].Value.Length;
          candidates.Add(new Suggestion{Start=start,Length=end-start,Original=text.Substring(start,end-start),Kind="Half-space join",Options=new[]{token+"\u200c"+spans[i+1].Value}});
          occupied.Add(i);occupied.Add(i+1);
        }else if(IsSuffixJoin(token)&&i>0&&Persian(spans[i-1].Value[0])&&spans[i-1].Value.Length>=2&&!Mixed.IsMatch(spans[i-1].Value)){
          int start=spans[i-1].Index,end=spans[i].Index+token.Length;
          candidates.Add(new Suggestion{Start=start,Length=end-start,Original=text.Substring(start,end-start),Kind="Half-space join",Options=new[]{spans[i-1].Value+"\u200c"+token}});
          occupied.Add(i);occupied.Add(i-1);
        }
      }
      for(int i=0;i<spans.Count;i++){
        if(occupied.Contains(i))continue;
        string token=spans[i].Value,key=Key(token);
        if(!Supported(token)||known.Contains(key))continue;
        string[] options;
        if(cache==null||!cache.TryGetValue(key,out options)){
          options=Candidates(key).Take(3).ToArray();
          if(cache!=null){if(cache.Count>=256)cache.Clear();cache[key]=options;}
        }
        if(options.Length>0)candidates.Add(new Suggestion{Start=spans[i].Index,Length=token.Length,Original=token,Kind="Possible Persian typo",Options=options});
      }
      candidates.Sort((left,right)=>left.Start.CompareTo(right.Start));
      return candidates;
    }
    private static bool IsPrefixJoin(string token){return Array.IndexOf(Prefixes,token)>=0;}
    private static bool IsSuffixJoin(string token){return Array.IndexOf(Suffixes,token)>=0;}
    private static bool Supported(string token){
      if(token.Length<3||token.Length>24||Mixed.IsMatch(token))return false;
      return token.Count(Persian)>=2;
    }
    private static bool Persian(char letter){
      return (letter>='\u0621'&&letter<='\u064a')||letter=='\u067e'||letter=='\u0686'||letter=='\u0698'||letter=='\u06a9'||letter=='\u06af'||letter=='\u06cc';
    }
    private static List<string> Candidates(string key){
      List<string> strong=new List<string>(),moderate=new List<string>();
      foreach(string word in Words){
        string known=Key(word);
        int distance=Distance(known,key);
        if(distance==0||distance>2)continue;
        if(distance==1){if(HomophoneOnly(key,known))strong.Add(word);else moderate.Add(word);}
        else if(HomophoneOnly(key,known))moderate.Add(word);
      }
      var options=new List<string>(strong);options.AddRange(moderate);
      return options.Distinct().ToList();
    }
    private static bool HomophoneOnly(string first,string other){
      if(first.Length!=other.Length)return false;
      bool differs=false;
      for(int i=0;i<first.Length;i++){
        if(first[i]==other[i])continue;
        differs=true;
        int group=Group(first[i]);
        if(group<0||group!=Group(other[i]))return false;
      }
      return differs;
    }
    private static int Group(char letter){
      for(int i=0;i<Groups.Length;i++)if(Array.IndexOf(Groups[i],letter)>=0)return i;
      return -1;
    }
    private static readonly char[][] Groups={
      new[]{'\u062a','\u0637'},
      new[]{'\u0633','\u0635','\u062b'},
      new[]{'\u0632','\u0630','\u0636','\u0638'},
      new[]{'\u062f','\u0630'},
      new[]{'\u0642','\u063a'},
      new[]{'\u062e','\u062d'}
    };
    private static int Distance(string known,string input){
      if(known==input)return 0;
      int rows=known.Length,columns=input.Length;
      if(Math.Abs(rows-columns)>2)return 3;
      var previous=new int[columns+1];
      for(int j=0;j<=columns;j++)previous[j]=j;
      for(int i=1;i<=rows;i++){
        var current=new int[columns+1];current[0]=i;int lowest=current[0];
        for(int j=1;j<=columns;j++){
          int cost=known[i-1]==input[j-1]?0:1;
          current[j]=Math.Min(Math.Min(current[j-1]+1,previous[j]+1),previous[j-1]+cost);
          if(current[j]<lowest)lowest=current[j];
        }
        if(lowest>2)return 3;
        previous=current;
      }
      return previous[columns];
    }
  }
}
