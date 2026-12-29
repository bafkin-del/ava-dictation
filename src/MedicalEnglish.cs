using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ava {
  internal struct EnglishOption {
    internal static List<Suggestion> None=new List<Suggestion>();
  }
  // Built-in English medical library. Words powers correction options for
  // near-miss English medical terms in the transcript preview (metforman ->
  // metformin); Common keeps everyday English quiet so only plausible
  // medical typos are flagged. Nothing is rewritten without a user choice.
  internal static class MedicalEnglish {
    private static readonly string[] Words={
      "heart","cardiac","myocardial","infarction","ischemia","angina","arrhythmia","fibrillation","flutter",
      "tachycardia","bradycardia","palpitation","murmur","failure","hypertension","hypotension","shock","syncope",
      "edema","cyanosis","embolism","thrombosis","hemorrhage","hematoma","transfusion","coagulation","anemia",
      "leukemia","lymphoma","neutropenia","thrombocytopenia",
      "lung","pulmonary","pneumonia","pneumothorax","effusion","bronchitis","bronchospasm","bronchiectasis","asthma",
      "wheeze","dyspnea","tachypnea","bradypnea","cough","sputum","hemoptysis","hypoxia","hypoxemia","respiratory",
      "brain","stroke","seizure","headache","migraine","dizziness","vertigo","coma","delirium","dementia",
      "meningitis","encephalitis","neuropathy","neuropathic","anxiety","depression","insomnia","psychosis","addiction","withdrawal",
      "kidney","renal","dialysis","creatinine","proteinuria","hematuria","oliguria","nephropathy","glomerulonephritis","pyelonephritis",
      "liver","hepatic","hepatitis","cirrhosis","jaundice","ascites","gallbladder","pancreatitis","pancreatic",
      "stomach","gastric","ulcer","nausea","vomiting","diarrhea","constipation","abdominal","bowel","rectal",
      "bleeding","melena","hematemesis","appendicitis","cholecystitis","gastroenteritis","colitis","ileus","obstruction",
      "diabetes","insulin","glucose","hypoglycemia","hyperglycemia","ketoacidosis","thyroid","hypothyroidism","hyperthyroidism",
      "infection","fever","chills","sepsis","septic","bacteremia","cellulitis","abscess","osteomyelitis","tuberculosis",
      "skin","rash","urticaria","psoriasis","eczema","wound","burn","blister",
      "bone","fracture","joint","arthritis","osteoarthritis","rheumatoid","lupus","osteoporosis","dislocation","sprain","muscle","cramp","gout",
      "eye","vision","cataract","glaucoma","conjunctivitis","ear","hearing","otitis","nose","sinusitis","throat","pharyngitis","tonsillitis",
      "cancer","tumor","benign","malignant","metastasis","chemotherapy","radiotherapy","biopsy","screening","carcinoma","sarcoma",
      "surgery","surgical","anesthesia","incision","suture","drain","dressing","postoperative","preoperative","transplant",
      "pregnancy","cesarean","delivery","miscarriage","placenta","neonatal","eclampsia","preeclampsia",
      "artery","vein","aorta","capillary","oxygen","saturation","pressure","systolic","diastolic","pulse","temperature","rhythm","regular","irregular",
      "acute","chronic","severe","mild","moderate","bilateral","unilateral","normal","abnormal","stable","critical","urgent","routine",
      "dose","tablet","capsule","syrup","injection","infusion","ointment","inhaler","prescription","allergy","diagnosis","prognosis","symptom","syndrome","disease","trauma","emergency",
      "aspirin","metformin","warfarin","heparin","enoxaparin","clopidogrel","insulin","atorvastatin","metoprolol","propranolol","furosemide","spironolactone","amlodipine","losartan","omeprazole",
      "ceftriaxone","amoxicillin","azithromycin","ciprofloxacin","vancomycin","gentamicin","metronidazole","penicillin",
      "prednisolone","dexamethasone","hydrocortisone","levothyroxine","salbutamol","morphine","tramadol","paracetamol","ibuprofen","diclofenac",
      "nitroglycerin","digoxin","amiodarone","lidocaine","epinephrine","fentanyl","midazolam","propofol","ketamine","ondansetron",
      "ultrasound","doppler","echocardiography","electrocardiogram","endoscopy","colonoscopy","bronchoscopy","angiography","catheter","catheterization","culture","smear","scan","stent","bypass","dialysis","echo",
      "cardiology","neurology","dermatology","ophthalmology","pediatrics","pediatric","geriatrics","oncology","radiology","pathology","psychiatry","surgeon","physician","pharmacist","midwife","paramedic","anesthesiologist","cardiologist","neurologist","gynecology","obstetrics","urology","nephrology","endocrinology","gastroenterology","pulmonology","rheumatology","hematology",
      "epilepsy","parkinson","alzheimer","sclerosis","scoliosis","hernia","varicose","gangrene","necrosis","fibrosis","colic","reflux","dyspepsia","bloating","flatulence","dysphagia","dysuria","nocturia","polyuria","incontinence","menopause","infertility","bursitis","tendinitis","myalgia","arthralgia","neuralgia","sciatica","tinnitus","epistaxis","stomatitis","gingivitis","fistula","prolapse","stenosis","regurgitation","insufficiency","hemorrhoids","melena",
      "atenolol","verapamil","diltiazem","nifedipine","valsartan","enalapril","captopril","hydrochlorothiazide","apixaban","rivaroxaban","isosorbide","dobutamine","dopamine","labetalol","methyldopa","rosuvastatin","naproxen","ketorolac","codeine","methadone","naloxone","levofloxacin","amikacin","clindamycin","nitrofurantoin","isoniazid","rifampin","pyrazinamide","ethambutol","pantoprazole","famotidine","metoclopramide","lactulose","oxytocin","betamethasone","cefixime","cephalexin","doxycycline","clarithromycin","erythromycin","fluconazole","acyclovir","oseltamivir","gabapentin","pregabalin","carbamazepine","valproate","phenytoin","levetiracetam","haloperidol","risperidone","olanzapine","quetiapine","sertraline","fluoxetine","citalopram","amitriptyline","diazepam","lorazepam","alprazolam","clonazepam","zolpidem","melatonin","cetirizine","loratadine","montelukast","budesonide","fluticasone","ipratropium","ferrous","folic",
      "thermometer","stethoscope","syringe","needle","cannula","pacemaker","defibrillator","ventilator","nebulizer","spirometer","glucometer","oximeter","electrode","scalpel","bandage","gauze","saline","dextrose","ringer","intravenous","intramuscular","subcutaneous","epidural","intubation","hemoglobin","hematocrit","platelet","neutrophil","lymphocyte","monocyte","sodium","potassium","calcium","magnesium","phosphate","chloride","bicarbonate","ketone","cholesterol","triglyceride","protein","urea","atrium","ventricle","septum","pericardium","pleura","peritoneum","diaphragm","trachea","bronchus","ureter","urethra","bladder","prostate","ovary","uterus","cervix","pancreas","bile","spleen","breast","groin","thigh","calf","ankle","wrist","elbow","shoulder","spine","rib","sternum","skull","cornea","retina","lens","iris","pharynx","larynx","esophagus","duodenum","ileum","appendix","colon","triage","intensive","coronary","consult","consultation","protocol","guideline","consent","transfer"
    };
    private static readonly string[] Common={
      "the","a","an","and","or","but","if","then","else","when","while","because","until","of","at","by","for","with","about","into","through","during","before","after","above","below","to","from","up","down","in","on","off","out","over","under","again","further","once","here","there","where","which","who","whom","this","that","these","those",
      "am","is","are","was","were","be","been","being","have","has","had","having","do","does","did","doing","would","should","could","ought","shall","will","may","might","must",
      "i","you","he","she","it","we","they","them","him","us","me","my","your","his","her","its","our","their","mine","yours","hers","ours","theirs","myself","yourself","himself","herself","itself","ourselves","themselves",
      "what","whose","whom","whose","how","why","all","any","both","each","few","more","most","other","some","such","only","own","same","than","too","very","can","just","now",
      "one","two","three","four","five","six","seven","eight","nine","ten","eleven","twelve","twenty","thirty","hundred","thousand","first","second","third",
      "today","tomorrow","yesterday","morning","evening","night","week","month","year","hour","minute","second","monday","tuesday","wednesday","thursday","friday","saturday","sunday","january","february","march","april","june","july","august","september","october","november","december",
      "time","people","way","day","man","woman","child","children","world","life","hand","part","place","work","case","point","home","water","room","area","mother","father","friend","family","meeting","presentation","file","report","message","email","project","office","doctor","hospital","patient","clinic","medicine","health","please","thanks","hello","good","well","also","back","make","made","take","took","come","came","go","went","know","knew","think","thought","see","saw","get","got","give","gave","find","found","tell","told","ask","asked","need","needed","want","wanted","use","used","call","called","try","tried","leave","left","feel","felt","become","became","send","sent","receive","show","showed","help","helped","start","started","stop","stopped","continue","continued","keep","kept","cold","sign","line","code","user","note","date","color","column","stock","hash","turn"
    };
    private static readonly string[][] Contrasts={
      new[]{"normal","abnormal"},new[]{"regular","irregular"},new[]{"stable","unstable"},new[]{"conscious","unconscious"},
      new[]{"benign","malignant"},new[]{"acute","chronic"},new[]{"bilateral","unilateral"},new[]{"acidosis","alkalosis"},new[]{"continence","incontinence"},
      new[]{"hypotension","hypertension"},new[]{"hypoglycemia","hyperglycemia"},new[]{"hypothyroidism","hyperthyroidism"},
      new[]{"hypokalemia","hyperkalemia"},new[]{"hyponatremia","hypernatremia"},new[]{"hypocalcemia","hypercalcemia"},
      new[]{"tachycardia","bradycardia"},new[]{"tachypnea","bradypnea"},new[]{"preoperative","postoperative"},new[]{"preeclampsia","eclampsia"}
    };
    private static readonly string[] DictionaryWords=Words.Concat(Contrasts.SelectMany(pair=>pair)).Distinct().ToArray();
    private static readonly string[][] ContrastPrefixes={new[]{"hypo","hyper"},new[]{"tachy","brady"},new[]{"pre","post"}};
    private static readonly Regex Token=new Regex(@"[A-Za-z]{4,}",RegexOptions.Compiled);
    internal static List<Suggestion> Find(string text,string knownExtra,Dictionary<string,string[]> cache=null){
      var found=new List<Suggestion>();
      if(String.IsNullOrEmpty(text))return found;
      var known=new HashSet<string>(DictionaryWords.Concat(Common),StringComparer.OrdinalIgnoreCase);
      if(!String.IsNullOrEmpty(knownExtra))foreach(Match word in Token.Matches(knownExtra))known.Add(word.Value);
      foreach(Match match in Token.Matches(text)){
        string token=match.Value;
        if(token==token.ToUpperInvariant())continue;
        if(known.Contains(token))continue;
        string key=token.ToLowerInvariant();string[] options;
        if(cache==null||!cache.TryGetValue(key,out options)){
          options=Suggest(token).ToArray();
          if(cache!=null){if(cache.Count>=256)cache.Clear();cache[key]=options;}
        }
        if(options.Length>0)found.Add(new Suggestion{Start=match.Index,Length=token.Length,Original=token,Kind="Possible English typo",Options=options});
      }
      return found;
    }
    internal static List<string> Suggest(string token){
      string lower=token.ToLowerInvariant();
      if(DictionaryWords.Contains(lower))return new List<string>();
      var near=new List<string>();
      var far=new List<string>();
      foreach(string word in DictionaryWords){
        if(ChangesContrast(lower,word))continue;
        int distance=Distance(word,lower);
        if(distance==1)near.Add(word);
        else if(distance==2&&word[0]==lower[0])far.Add(word);
      }
      var options=new List<string>(near);options.AddRange(far);
      return options.Distinct().Take(3).ToList();
    }
    private static bool ChangesContrast(string input,string candidate){
      foreach(string[] pair in Contrasts){
        if((candidate==pair[0]&&Distance(pair[1],input)<=1)||
           (candidate==pair[1]&&Distance(pair[0],input)<=1))return true;
        // An intact clinical prefix disambiguates a typo in the suffix. The
        // whole-word pair restricts this rule to corresponding conditions.
        if((candidate==pair[0]&&OppositePrefix(input,pair[1],pair[0]))||
           (candidate==pair[1]&&OppositePrefix(input,pair[0],pair[1])))return true;
      }
      return false;
    }
    private static bool OppositePrefix(string input,string same,string opposite){
      foreach(string[] prefixes in ContrastPrefixes)
        if((same.StartsWith(prefixes[0],StringComparison.Ordinal)&&opposite.StartsWith(prefixes[1],StringComparison.Ordinal)&&input.StartsWith(prefixes[0],StringComparison.Ordinal))||
           (same.StartsWith(prefixes[1],StringComparison.Ordinal)&&opposite.StartsWith(prefixes[0],StringComparison.Ordinal)&&input.StartsWith(prefixes[1],StringComparison.Ordinal)))return true;
      return false;
    }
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
