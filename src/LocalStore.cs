using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace Ava {
  internal sealed class LocalPreferences {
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
    public bool KeepOfflineWarm {get;set;}
    public string CustomGlossary {get;set;}
    public LocalPreferences(){Dictionary="";MicrophoneKey="";AutoInsert=true;TidyPersian=true;AutoMode=false;MedicalEnglish=true;}
  }
  internal sealed class LocalStore {
    private readonly string directory;
    internal LocalStore(string folder=null){directory=folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AvaDictation");}
    private string SettingsPath {get{return Path.Combine(directory,"settings.json");}}
    private string NotePath {get{return Path.Combine(directory,"last-note.dat");}}
    internal LocalPreferences LoadPreferences(){
      if(!File.Exists(SettingsPath))return new LocalPreferences();
      var value=new JavaScriptSerializer().Deserialize<LocalPreferences>(File.ReadAllText(SettingsPath,Encoding.UTF8));
      if(value==null||value.Dictionary==null||value.Dictionary.Length>500)throw new InvalidDataException("Saved dictionary is invalid.");
      return value;
    }
    internal static bool IsStorageError(Exception error){return error is IOException||error is UnauthorizedAccessException||error is CryptographicException||error is ArgumentException||error is InvalidOperationException;}
    internal void SavePreferences(LocalPreferences value){Write(SettingsPath,Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(value)),true);}
    internal string LoadNote(){return File.Exists(NotePath)?Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(NotePath),null,DataProtectionScope.CurrentUser)):"";}
    internal void SaveNote(string text){Write(NotePath,ProtectedData.Protect(Encoding.UTF8.GetBytes(text),null,DataProtectionScope.CurrentUser),false);}
    private void Write(string file,byte[] bytes,bool backup){
      Directory.CreateDirectory(directory);string temporary=file+"."+Guid.NewGuid().ToString("N")+".tmp";
      try{File.WriteAllBytes(temporary,bytes);if(File.Exists(file))File.Replace(temporary,file,backup?file+".bak":null);else File.Move(temporary,file);}
      finally{if(File.Exists(temporary))File.Delete(temporary);}
    }
  }
}
