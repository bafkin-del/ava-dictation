using System;

namespace Ava {
  internal struct Shortcut {
    internal int Modifiers;
    internal int Key;
    internal int Mouse;
    internal bool IsMouse{get{return Mouse==1||Mouse==2;}}
  }
  // User-configurable shortcuts. Keyboard form is any Ctrl/Alt/Shift/Win
  // combination plus one key; mouse form is an extra mouse button alone or
  // with modifiers. Stored as text (Ctrl+Space, Alt+Insert, Mouse X1) so
  // settings.json stays readable; anything unparsable falls back safely.
  internal static class Shortcuts {
    internal static readonly Shortcut RecordDefault=new Shortcut{Modifiers=1,Key=0x20};
    internal static readonly Shortcut InsertDefault=new Shortcut{Modifiers=2,Key=0x2D};
    internal static readonly Shortcut EnglishDefault=new Shortcut{Modifiers=2,Key=0x45};
    internal static bool IsKey(int code){
      if(code>=0x41&&code<=0x5A)return true;
      if(code>=0x30&&code<=0x39)return true;
      if(code>=0x70&&code<=0x7B)return true;
      return code==0x20||code==0x2D||code==0x2E||code==0x24||code==0x23||code==0x21||code==0x22;
    }
    internal static bool SafeBinding(Shortcut value){
      if(value.IsMouse)return true;
      return IsKey(value.Key)&&((value.Modifiers&11)!=0||(value.Key>=0x70&&value.Key<=0x7B));
    }
    internal static bool Distinct(Shortcut a,Shortcut b,Shortcut c){return !a.Equals(b)&&!a.Equals(c)&&!b.Equals(c);}
    internal static string KeyName(int code){
      if(code>=0x41&&code<=0x5A)return ((char)code).ToString();
      if(code>=0x30&&code<=0x39)return ((char)code).ToString();
      if(code>=0x70&&code<=0x7B)return "F"+(code-0x6F);
      switch(code){case 0x20:return "Space";case 0x2D:return "Insert";case 0x2E:return "Delete";case 0x24:return "Home";case 0x23:return "End";case 0x21:return "PageUp";case 0x22:return "PageDown";}
      return "?";
    }
    internal static string Format(Shortcut value){
      string text="";
      if((value.Modifiers&1)!=0)text+="Ctrl+";
      if((value.Modifiers&2)!=0)text+="Alt+";
      if((value.Modifiers&4)!=0)text+="Shift+";
      if((value.Modifiers&8)!=0)text+="Win+";
      if(value.IsMouse)return text+"Mouse X"+value.Mouse;
      return text+KeyName(value.Key);
    }
    internal static int KeyCode(string name){
      if(name.Length==1){char c=name[0];if(c>='A'&&c<='Z')return c;if(c>='a'&&c<='z')return c-32;if(c>='0'&&c<='9')return c;}
      if(name.Length==2&&name[0]=='F'){int number;if(int.TryParse(name.Substring(1),out number)&&number>=1&&number<=12)return 0x6F+number;}
      if(name.Length==3&&name[0]=='F'){int number;if(int.TryParse(name.Substring(1),out number)&&number>=1&&number<=12)return 0x6F+number;}
      switch(name.ToLowerInvariant()){case "space":return 0x20;case "insert":return 0x2D;case "delete":return 0x2E;case "home":return 0x24;case "end":return 0x23;case "pageup":case "pgup":return 0x21;case "pagedown":case "pgdn":return 0x22;}
      return 0;
    }
    internal static Shortcut Parse(string text,Shortcut fallback){
      try{
        if(String.IsNullOrWhiteSpace(text))return fallback;
        int modifiers=0,key=0,mouse=0;
        foreach(string raw in text.Split('+')){
          string part=raw.Trim();
          if(part.Equals("Ctrl",StringComparison.OrdinalIgnoreCase)||part.Equals("Control",StringComparison.OrdinalIgnoreCase))modifiers|=1;
          else if(part.Equals("Alt",StringComparison.OrdinalIgnoreCase))modifiers|=2;
          else if(part.Equals("Shift",StringComparison.OrdinalIgnoreCase))modifiers|=4;
          else if(part.Equals("Win",StringComparison.OrdinalIgnoreCase)||part.Equals("Windows",StringComparison.OrdinalIgnoreCase))modifiers|=8;
          else if(part.Equals("Mouse X1",StringComparison.OrdinalIgnoreCase)||part.Equals("MouseX1",StringComparison.OrdinalIgnoreCase)||part.Equals("XButton1",StringComparison.OrdinalIgnoreCase))mouse=1;
          else if(part.Equals("Mouse X2",StringComparison.OrdinalIgnoreCase)||part.Equals("MouseX2",StringComparison.OrdinalIgnoreCase)||part.Equals("XButton2",StringComparison.OrdinalIgnoreCase))mouse=2;
          else{int code=KeyCode(part);if(code==0)return fallback;if(key!=0)return fallback;key=code;}
        }
        if(mouse!=0){if(key!=0)return fallback;return new Shortcut{Modifiers=modifiers,Mouse=mouse};}
        var value=new Shortcut{Modifiers=modifiers,Key=key};
        return SafeBinding(value)?value:fallback;
      }catch(Exception){return fallback;}
    }
    internal static uint RegisterModifiers(int modifiers){
      uint value=0x4000;
      if((modifiers&1)!=0)value|=2;if((modifiers&2)!=0)value|=1;if((modifiers&4)!=0)value|=4;if((modifiers&8)!=0)value|=8;
      return value;
    }
    internal static bool ModifiersDown(int modifiers){
      bool control=(Native.GetAsyncKeyState(0x11)&0x8000)!=0,alt=(Native.GetAsyncKeyState(0x12)&0x8000)!=0,
        shift=(Native.GetAsyncKeyState(0x10)&0x8000)!=0,win=(Native.GetAsyncKeyState(0x5B)&0x8000)!=0||(Native.GetAsyncKeyState(0x5C)&0x8000)!=0;
      return ((control?1:0)|(alt?2:0)|(shift?4:0)|(win?8:0))==modifiers;
    }
    internal static bool IsDown(Shortcut value){
      if(!ModifiersDown(value.Modifiers))return false;
      if(value.IsMouse)return (Native.GetAsyncKeyState(value.Mouse==1?0x05:0x06)&0x8000)!=0;
      return value.Key!=0&&(Native.GetAsyncKeyState(value.Key)&0x8000)!=0;
    }
    internal static bool HeldMajority(int held,int total){return total>0&&held*2>total;}
  }
}