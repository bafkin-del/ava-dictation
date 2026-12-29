using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace Ava {
  internal sealed class LocalPreferences {
    public int Version {get;set;}
    public bool PersianUi {get;set;}
    public string Theme {get;set;}
    public bool ReduceMotion {get;set;}
    public bool SetupComplete {get;set;}
    public WindowPlacement ToolbarPosition {get;set;}
    public WindowPlacement MiniPosition {get;set;}
    public string Dictionary {get;set;}
    public bool AutoInsert {get;set;}
    public bool HoldToTalk {get;set;}
    public string MicrophoneKey {get;set;}
    public bool TidyPersian {get;set;}
    public bool AutoMode {get;set;}
    public bool MedicalEnglish {get;set;}
    public string RecordShortcut {get;set;}
    public string InsertShortcut {get;set;}
    public string EnglishShortcut {get;set;}
    public bool MiniUi {get;set;}
    public bool HighNoise {get;set;}
    public bool EnglishMode {get;set;}
    public bool LiveDraft {get;set;}
    public bool CompareSpeech {get;set;}
    public bool NotesMode {get;set;}
    public int SpeechBufferMs {get;set;}
    public bool SileroAuto {get;set;}
    public bool LongerPreRoll {get;set;}
    public bool KeepOfflineWarm {get;set;}
    public string CustomGlossary {get;set;}
    public bool DisableRecovery {get;set;}
    public bool ReviewUncertain {get;set;}
    public int PauseSeconds {get;set;}
    public int FollowUpSeconds {get;set;}
    public string OfflineModel {get;set;}
    internal void Validate(){
      if(Version>2)throw new NotSupportedException("A newer Ava version saved these preferences.");
      if(Version<2)SetupComplete=true;
      Version=2;
      if(Theme!="dark"&&Theme!="system")Theme="light";
      if(Dictionary==null||Dictionary.Length>500||(CustomGlossary??"").Length>4000)
        throw new InvalidDataException("Saved vocabulary exceeds its limits.");
      if(SpeechBufferMs!=100&&SpeechBufferMs!=200)SpeechBufferMs=500;
      if(PauseSeconds<1||PauseSeconds>8)PauseSeconds=3;
      if(FollowUpSeconds<5||FollowUpSeconds>60)FollowUpSeconds=10;
      if(OfflineModels.Find(OfflineModel)==null)OfflineModel=OfflineModels.All[0].Id;
    }
    public LocalPreferences(){Theme="light";PauseSeconds=3;FollowUpSeconds=10;OfflineModel=OfflineModels.All[0].Id;Dictionary="";MicrophoneKey="";AutoInsert=true;TidyPersian=true;AutoMode=false;MedicalEnglish=true;}
  }
  internal sealed class LocalStore {
    private readonly string directory;
    internal LocalStore(string folder=null){directory=folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvaDictation");}
    private string SettingsPath {get{return Path.Combine(directory,"settings.json");}}
    private string NotePath {get{return Path.Combine(directory,"last-note.dat");}}
    internal bool HasPreferences {get{return File.Exists(SettingsPath)||File.Exists(SettingsPath+".bak");}}
    internal bool UsedBackup {get;private set;}
    internal bool HasNote {get{return File.Exists(NotePath);}}
    internal void DeleteNote(){if(Directory.Exists(directory))File.Delete(NotePath);}
    private static LocalPreferences ReadPreferences(string path){
      if(new FileInfo(path).Length>128*1024)throw new InvalidDataException("Saved preferences are too large.");
      var value=new JavaScriptSerializer().Deserialize<LocalPreferences>(File.ReadAllText(path,Encoding.UTF8));
      if(value==null)throw new InvalidDataException("Empty preferences.");
      value.Validate();
      return value;
    }
    internal LocalPreferences LoadPreferences(){
      UsedBackup=false;
      if(!File.Exists(SettingsPath)&&!File.Exists(SettingsPath+".bak"))return new LocalPreferences();
      try{return ReadPreferences(SettingsPath);}
      catch(Exception error){
        if(!IsStorageError(error)||!File.Exists(SettingsPath+".bak"))throw;
        var recovered=ReadPreferences(SettingsPath+".bak");
        UsedBackup=true;
        return recovered;
      }
    }
    internal static bool IsStorageError(Exception error){return error is InvalidDataException||error is FormatException||error is OverflowException||error is IOException||error is UnauthorizedAccessException||error is CryptographicException||error is ArgumentException||error is InvalidOperationException;}
    internal void SavePreferences(LocalPreferences value){
      value.Validate();
      Write(SettingsPath,Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(value)),!UsedBackup);
      UsedBackup=false;
    }
    internal string LoadNote(){return File.Exists(NotePath)?Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(NotePath),null,DataProtectionScope.CurrentUser)):"";}
    internal void SaveNote(string text){Write(NotePath,ProtectedData.Protect(Encoding.UTF8.GetBytes(text),null,DataProtectionScope.CurrentUser),false);}
    internal string ReadSpellings(){
      string file=Path.Combine(directory,"spellings.dat");
      if(!File.Exists(file))return "";
      if(new FileInfo(file).Length>65536)throw new InvalidDataException();
      return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser));
    }
    internal void SaveSpellings(string text){
      string file=Path.Combine(directory,"spellings.dat");
      if(text.Length==0){if(File.Exists(file))File.Delete(file);return;}
      Write(file,ProtectedData.Protect(Encoding.UTF8.GetBytes(text),null,DataProtectionScope.CurrentUser),false);
    }
    private void Write(string file,byte[] bytes,bool backup){
      Directory.CreateDirectory(directory);
      // Keep atomic writes on this volume and within legacy Windows path limits.
      string temporary=Path.Combine(directory,Path.GetRandomFileName());
      var output=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None);
      try{
        using(output)output.Write(bytes,0,bytes.Length);
        if(File.Exists(file))File.Replace(temporary,file,backup?file+".bak":null);else File.Move(temporary,file);
      }finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
  }
}
