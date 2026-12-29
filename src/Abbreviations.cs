using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ava {
  // Latin patient-history abbreviations for concepts dictated in Persian.
  // Like the medical glossary this runs only when Medical terms in English is
  // on: recognized spoken phrases become the Latin abbreviation, so history
  // notes keep HR, BP, RR, SpO2 and friends in English letters instead of
  // Persian transliterations. This covers three heard forms: the Persian
  // concept (ضربان قلب), the English word in Persian script as the local
  // recognizer writes it (هارت ریت), and letter-by-letter spelling (سی بی سی
  // for CBC), plus Latin multi-word phrases (heart rate) that should become
  // abbreviations. Longer phrases win. This file is compiled as UTF-8 with a
  // byte order mark, like PersianSuggestions.
  internal static class Abbreviations {
    private static readonly Dictionary<string,string> Abbrevs=new Dictionary<string,string>(StringComparer.Ordinal){
      {"ضربان قلب","HR"},{"ضربان نامنظم","irregular HR"},{"ضربان","HR"},{"نبض","PR"},
      {"فشار خون سیستولیک","SBP"},{"فشار خون دیاستولیک","DBP"},{"فشار خون بالا","HTN"},{"فشار بالا","HTN"},{"فشار خون پایین","hypotension"},{"فشار خون","BP"},
      {"تعداد تنفس","RR"},{"ریتم تنفس","respiratory rhythm"},{"اشباع اکسیژن","SpO2"},{"اکسیژن خون","SpO2"},{"دمای بدن","Temp"},{"دما بدن","Temp"},{"درجه تب","Temp"},
      {"شمارش کامل خون","CBC"},{"شمارش سلول خون","CBC"},{"گلبان سفید","WBC"},{"گلبان قرمز","RBC"},{"پلاکت","PLT"},{"هموگلوبین","Hb"},{"کراتینین","Cr"},{"اوره","BUN"},
      {"سدیم خون","Na"},{"پتاسیم خون","K"},{"کلسیم خون","Ca"},{"سدیم","Na"},{"پتاسیم","K"},{"کلسیم","Ca"},
      {"قند ناشتا","FBS"},{"قند تصادفی","RBS"},{"قند خون","BS"},
      {"نوار قلب","ECG"},{"رادیوگرافی قفسه سینه","CXR"},{"عکس قفسه سینه","CXR"},{"سی تی اسکن","CT scan"},{"ام آر آی","MRI"},
      {"کشت خون","blood cultures"},{"کشت ادرار","urine cultures"},
      {"دو بار در روز","BID"},{"سه بار در روز","TID"},{"چهار بار در روز","QID"},{"شش ساعت یک بار","q6h"},{"هشت ساعت یک بار","q8h"},{"در صورت لزوم","PRN"},
      {"از راه دهان","PO"},{"تزریق وریدی","IV"},{"تزریق عضلانی","IM"},{"تزریق زیرجلدی","SC"},
      {"سرم نرمال سالین","NS"},{"سرم فیزیولوژی","NS"},{"سرم قندی","DS"},
      {"سابقه سیگار","smoking history"},{"سابقه اعتیاد","substance history"},{"سابقه عمل","surgical history"},{"سابقه دیابت","diabetes history"},
      {"لوله معده","NG tube"},{"کاتتر مرکزی","central line"},{"سوند ادراری","urinary catheter"},{"سوند","catheter"},
      {"هارت ریت","HR"},{"هارتریت","HR"},{"هرت ریت","HR"},{"بلاد پرشر","BP"},{"بلادپرشر","BP"},{"پالس","PR"},
      {"ریسپایرتوری ریت","RR"},{"ریسپایرتوری","respiratory"},{"سچوریشن","SpO2"},{"ساتوریشن","SpO2"},{"پالس اکسیمتری","SpO2"},
      {"اچ آر","HR"},{"بی پی","BP"},{"اچ تی ان","HTN"},{"آر آر","RR"},{"اس پی او تو","SpO2"},{"پی آر","PR"},
      {"سی بی سی","CBC"},{"دبلیو بی سی","WBC"},{"آر بی سی","RBC"},{"اچ بی","Hb"},{"پی ال تی","PLT"},{"سی آر","Cr"},{"بی یو ان","BUN"},
      {"اف بی اس","FBS"},{"آر بی اس","RBS"},{"بی اس","BS"},{"ای سی جی","ECG"},{"سی ایکس آر","CXR"},{"سی تی","CT"},
      {"آی وی","IV"},{"آی ام","IM"},{"اس سی","SC"},{"پی او","PO"},{"بی آی دی","BID"},{"تی آی دی","TID"},{"کیو آی دی","QID"},{"پی آر ان","PRN"},{"ان اس","NS"},{"دی اس","DS"},
      {"ان جی تیوب","NG tube"},{"انجی تیوب","NG tube"},{"دی وی تی","DVT"},{"پی ای","PE"},{"سوند فولی","Foley catheter"},{"فولی","Foley"},
      {"تب","fever"},{"لرز","chills"},{"سرفه","cough"},{"تهوع","nausea"},{"استفراغ","vomiting"},{"اسهال","diarrhea"},{"یبوست","constipation"},
      {"سرگیجه","dizziness"},{"تنگی نفس","dyspnea"},{"درد قفسه سینه","chest pain"},{"درد شکم","abdominal pain"},{"سردرد","headache"},
      {"تاکی پنه","tachypnea"},{"تاکیپنه","tachypnea"},{"برادی پنه","bradypnea"},
      {"ادم","edema"},{"افوژن","effusion"},{"سیانوز","cyanosis"},{"ایسکمی","ischemia"},{"هموراژی","hemorrhage"},
      {"تروما","trauma"},{"فرکچر","fracture"},{"دیابت","diabetes"},{"آسم","asthma"},{"تشنج","seizure"},
      {"نرمال","normal"},
      {"heart rate","HR"},{"blood pressure","BP"},{"high blood pressure","HTN"},{"respiratory rate","RR"},{"oxygen saturation","SpO2"},{"pulse rate","PR"},{"تعداد ضربان","HR"},{"ریتم سینوسی","sinus rhythm"},{"درجه حرارت","Temp"},{"وی بی جی","VBG"},{"پی اچ","pH"},{"پی ای او تو","PaO2"},{"پی ای سی او تو","PaCO2"},{"تی فور","T4"},{"تی تری","T3"},{"ای سی تی اچ","ACTH"},{"پرولاکتین","prolactin"},{"پی اس ای","PSA"},{"بتا اچ سی جی","beta-hCG"},{"ام سی وی","MCV"},{"ام سی اچ","MCH"},{"پروتئینوری","proteinuria"},{"هماچوری","hematuria"},{"پیوری","pyuria"},{"باکتریوری","bacteriuria"},{"کتونوری","ketonuria"},{"گلیکوزوری","glycosuria"},{"آنیون گپ","anion gap"},{"آمی‌لاز","amylase"},{"لیپاز","lipase"},{"سی کا ام بی","CKMB"},{"گلاسکو","GCS"},{"احیا قلبی ریوی","CPR"},{"سی او پی دی","COPD"},{"سی اچ اف","CHF"},{"سی کی دی","CKD"},{"ای کی آی","AKI"},{"سی ای پی","CAP"},{"ای آر دی اس","ARDS"},{"دی کی ای","DKA"},{"shortness of breath","dyspnea"},{"short of breath","dyspnea"},{"sob","dyspnea"},{"doe","exertional dyspnea"},{"o2 sat","SpO2"},{"throwing up","vomiting"},{"loose stools","diarrhea"},{"stomach ache","abdominal pain"},{"belly pain","abdominal pain"},{"stomachache","abdominal pain"},{"bellyache","abdominal pain"},{"flu","influenza"},{"fainting","syncope"},{"broken bone","fracture"},{"heart attack","myocardial infarction"},{"low blood pressure","hypotension"},{"stuffy nose","nasal congestion"},{"blocked nose","nasal congestion"},{"sore throat","pharyngitis"},{"earache","ear pain"},{"double vision","diplopia"},{"blurry vision","blurred vision"},{"ringing in ears","tinnitus"},{"ringing in the ears","tinnitus"},{"pins and needles","paresthesia"},{"frequent urination","urinary frequency"},{"bloody urine","hematuria"},{"blood in urine","hematuria"},{"excessive thirst","polydipsia"},{"losing weight","weight loss"},{"gaining weight","weight gain"},{"no appetite","anorexia"},{"loss of appetite","anorexia"},{"poor appetite","anorexia"},{"can't sleep","insomnia"},{"tired","fatigue"},{"ekg","ECG"},{"a1c","HbA1c"},{"hba1c","HbA1c"},{"temp","Temp"},{"body temperature","Temp"},{"chest x-ray","CXR"},{"chest xray","CXR"},{"c section","C-section"},{"cesarean","C-section"},{"cesarean section","C-section"},{"vaginal delivery","NVD"},{"normal delivery","NVD"},{"rales","crackles"},{"copd","COPD"},{"chf","CHF"},{"ckd","CKD"},{"aki","AKI"},{"ards","ARDS"},{"dka","DKA"},{"ابدامینل پین","abdominal pain"},{"ابدومینال پین","abdominal pain"},{"چست پین","chest pain"},{"هدک","headache"},{"عفونت ادراری","UTI"},{"عفونت ادرار","UTI"},{"یورینری انفکشن","UTI"},{"یو تی آی","UTI"},
      {"تی اس اچ","TSH"},{"سی آر پی","CRP"},{"ای اس آر","ESR"},{"پی تی","PT"},{"آی ان آر","INR"},{"پی تی تی","PTT"},{"ای بی جی","ABG"},
      {"ال دی اچ","LDH"},{"سی کا","CK"},{"تروپونین","troponin"},{"بی ان پی","BNP"},{"دی دایمر","D-dimer"},
      {"جی سی اس","GCS"},{"مپ","MAP"},{"بی ام آی","BMI"},{"اچ بی ای وان سی","HbA1c"},{"ای ال تی","ALT"},{"ای اس تی","AST"},
      {"بیلی روبین","bilirubin"},{"آلبومین","albumin"},{"لاکتات","lactate"},{"منیزیم","Mg"},{"فسفر","Phos"},{"کلر","Cl"},
      {"استات","stat"},{"استت","stat"},{"اچ اس","hs"},{"کیو اچ اس","qhs"},{"ای سی","ac"},{"پی سی","pc"},{"پی سی آر","PCR"},
      {"اکو","echo"},{"آنجیو","angiography"},{"استنت","stent"},{"عمل بای پس","CABG"},{"بای پس","bypass"},
      {"دیالیز","dialysis"},{"شیمی درمانی","chemotherapy"},{"رادیوتراپی","radiotherapy"},
      {"بیهوشی عمومی","general anesthesia"},{"بیهوشی","anesthesia"},{"اپیدورال","epidural"},
      {"سزارین","C-section"},{"زایمان طبیعی","NVD"}
    };
    internal const string SampleSentence="ضربان قلب 80 و فشار خون بالا دارد.";
    internal const string SampleResult="HR 80 و HTN دارد.";
    internal const string SampleTranslit="مریض با هارت ریت 155 و ابدامینل پین و یورینری انفکشن به اورژانس مراجعه کرد.";
    internal const string SampleTranslitResult="مریض با HR 155 و abdominal pain و UTI به اورژانس مراجعه کرد.";
    internal const string SampleLatin="heart rate 80";
    internal const string SampleLatinResult="HR 80";
    internal const string SampleSymptoms="تب و سرفه و تنگی نفس دارد.";
    internal const string SampleSymptomsResult="fever و cough و dyspnea دارد.";
    internal const string SampleLabs="اکو و تروپونین و سی تی نرمال است.";
    internal const string SampleLabsResult="echo و troponin و CT normal است.";
    internal const string SampleICU="تعداد ضربان و گلاسکو و پی اچ";
    internal const string SampleICUResult="HR و GCS و pH";
    private static string Key(string text){return Regex.Replace(text.Replace('\u064a','\u06cc').Replace('\u0643','\u06a9'),"[ \t\u200c]+"," ");}
    private static readonly Dictionary<string,string> Lookup=Abbrevs.GroupBy(pair=>Key(pair.Key)).ToDictionary(group=>group.Key,group=>group.First().Value,StringComparer.OrdinalIgnoreCase);
    private static readonly Regex Matcher=new Regex(@"https?://[^\s]+|www\.[^\s]+|[^\s@]+@[^\s@]+\.[^\s@]+|(?<term>(?<![\p{L}\p{M}\p{N}_\u200c/:@.\-])(?:"+String.Join("|",Lookup.Keys.OrderByDescending(key=>key.Length).Select(key=>Regex.Escape(key).Replace("ی","[یي]").Replace("ک","[کك]").Replace(@"\ ",@"[ \t\u200c]+")))+@")(?!(?:[\p{L}\p{M}\p{N}_\u200c/:@\-]|\.[\p{L}\p{N}])))",RegexOptions.Compiled|RegexOptions.CultureInvariant|RegexOptions.IgnoreCase);
    internal const string HintLine="HR heart rate; BP blood pressure; HTN high blood pressure; RR respiratory rate; SpO2 oxygen saturation; PR pulse; CBC; WBC; RBC; Hb; PLT; Cr; BUN; Na; K; Ca; FBS; RBS; BS; ECG; CXR; CT; MRI; BID; TID; QID; PRN; PO; IM; IV; NS. Keep these abbreviations and patient-history lab terms in Latin letters in Persian notes. Transcribe English medical words, vital signs and letter abbreviations in Latin script (heart rate/HR, blood pressure/BP, CBC, ECG), not in Persian transliteration.";
    internal static string Apply(string text){
      if(String.IsNullOrEmpty(text))return text;
      return Matcher.Replace(text,match=>Lookup[Key(match.Value)]);
    }
    internal static string Hint(string vocabulary){return String.IsNullOrEmpty(vocabulary)?HintLine:vocabulary+Environment.NewLine+HintLine;}
    internal static string KnownWords(){return String.Join("\n",Abbrevs.Keys.Concat(Abbrevs.Values).Distinct());}
  }
}