using System;
using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Automation;

namespace Ava {
  internal struct Target {
    public IntPtr Window, Focus;
    public uint Process;
    public int[] Element;
    public bool Password,Editable;
  }
  internal static class Native {
    [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
    [DllImport("dwmapi.dll")] internal static extern int DwmFlush();
#if AVA_WARM_FIXTURE
    // A non-input test desktop has no system foreground window. Consult its own
    // UI thread instead. All real control, focus, editability and target checks run.
    [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
    [DllImport("user32.dll",EntryPoint="GetForegroundWindow")] private static extern IntPtr SystemForegroundWindow();
    internal static IntPtr GetForegroundWindow(){return IsolatedTest?GetActiveWindow():SystemForegroundWindow();}
#else
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
#endif
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] internal static extern bool GetGUIThreadInfo(uint thread, ref GuiInfo info);
    [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern int GetClassName(IntPtr window,StringBuilder name,int capacity);
    [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr window,int index);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr window,out Rect rectangle);
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", SetLastError=true)] internal static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr window,int message,IntPtr wparam,IntPtr lparam);
    [DllImport("user32.dll")] internal static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wparam, IntPtr lparam);
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] internal struct GuiInfo {
      public int Size; public uint Flags; public IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret; public Rect CaretRect;
    }
    [StructLayout(LayoutKind.Sequential)] internal struct Keyboard { public ushort Key, Scan; public uint Flags, Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] internal struct Mouse { public int X,Y; public uint Data,Flags,Time; public UIntPtr Extra; }
    [StructLayout(LayoutKind.Explicit)] internal struct Union { [FieldOffset(0)] public Keyboard Keyboard; [FieldOffset(0)] public Mouse Mouse; }
    [StructLayout(LayoutKind.Sequential)] internal struct Input { public uint Type; public Union Data; }
    internal static Target Capture() {
      Target target = new Target(); target.Window = GetForegroundWindow();
      uint thread = GetWindowThreadProcessId(target.Window, out target.Process);
      GuiInfo info = new GuiInfo(); info.Size = Marshal.SizeOf(typeof(GuiInfo));
      if (GetGUIThreadInfo(thread, ref info)) target.Focus = info.Focus;
      var name=new StringBuilder(256);GetClassName(target.Focus,name,name.Capacity);string control=name.ToString();
      bool edit=control.Equals("Edit",StringComparison.OrdinalIgnoreCase)||control.IndexOf("RICHEDIT",StringComparison.OrdinalIgnoreCase)>=0||control.IndexOf(".EDIT.",StringComparison.OrdinalIgnoreCase)>=0;
      long style=edit?GetWindowLongPtr(target.Focus,-16).ToInt64():0;
      bool readOnly=edit&&(style&0x800)!=0;target.Password=edit&&(style&0x20)!=0;
      target.Editable=edit||info.Caret!=IntPtr.Zero;
      try {
        var focused=AutomationElement.FocusedElement;
        if(focused!=null&&focused.Current.ProcessId==(int)target.Process){
          target.Element=focused.GetRuntimeId();target.Password|=focused.Current.IsPassword;
          object pattern;
          if(!focused.Current.IsEnabled)target.Editable=false;
          else if(focused.TryGetCurrentPattern(ValuePattern.Pattern,out pattern))target.Editable=!((ValuePattern)pattern).Current.IsReadOnly;
          else if(focused.TryGetCurrentPattern(TextPattern.Pattern,out pattern)){
            object value=((TextPattern)pattern).DocumentRange.GetAttributeValue(TextPattern.IsReadOnlyAttribute);
            if(value is bool)target.Editable=!(bool)value;
          }
        }
      }catch(ElementNotAvailableException){} catch(InvalidOperationException){} catch(COMException){}
      // Automation can pump messages. Never pair a stale handle with a new foreground element.
      var latest=new GuiInfo{Size=Marshal.SizeOf(typeof(GuiInfo))};
      target.Editable=target.Editable&&!readOnly&&!target.Password&&IsWindowEnabled(target.Focus)
        &&thread!=0&&GetForegroundWindow()==target.Window&&GetGUIThreadInfo(thread,ref latest)&&latest.Focus==target.Focus;
      return target;
    }
    internal static string DestinationName(Target target,bool allowOwn=false){
      if(!target.Editable||target.Password||target.Window==IntPtr.Zero)return "Ava notes";
      if(target.Process==(uint)Process.GetCurrentProcess().Id)return allowOwn?"Text field":"Ava notes";
      try{using(var process=Process.GetProcessById((int)target.Process)){
        string name=process.ProcessName;
        switch(name.ToLowerInvariant()){case "notepad":return "Notepad";case "winword":return "Word";case "chrome":return "Chrome";case "msedge":return "Edge";case "firefox":return "Firefox";default:return name;}
      }}catch(ArgumentException){return "Selected field";}catch(InvalidOperationException){return "Selected field";}catch(Win32Exception){return "Selected field";}
    }
    internal static bool Matches(Target target) {
      return SameField(target,Capture())&&IsWindow(target.Window);
    }
    internal static bool SameField(Target target,Target current) {
      if(target.Password || current.Password || !target.Editable || !current.Editable)return false;
      if((target.Element==null)!=(current.Element==null))return false;
      if(target.Element!=null&&!System.Linq.Enumerable.SequenceEqual(target.Element,current.Element))return false;
      return target.Focus!=IntPtr.Zero && target.Window != IntPtr.Zero && target.Window == current.Window && target.Process == current.Process && target.Focus == current.Focus;
    }
    internal static Input Key(ushort key, bool up) {
      Input value = new Input(); value.Type = 1;
      value.Data.Keyboard.Key = key; value.Data.Keyboard.Flags = up ? 2u : 0u; return value;
    }
    internal static bool Chord(ushort modifier1, ushort modifier2, ushort key) {
      Input[] inputs = modifier2 == 0
        ? new [] { Key(modifier1,false), Key(key,false), Key(key,true), Key(modifier1,true) }
        : new [] { Key(modifier1,false), Key(modifier2,false), Key(key,false), Key(key,true), Key(modifier2,true), Key(modifier1,true) };
      return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input))) == inputs.Length;
    }
    internal static Shortcut MouseRecord,MouseInsert;
    internal static Action<int> MouseAction;
    private delegate IntPtr HookProc(int nCode,IntPtr wParam,IntPtr lParam);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int idHook,HookProc lpfn,IntPtr hMod,uint dwThreadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk,int nCode,IntPtr wParam,IntPtr lParam);
    [DllImport("kernel32.dll",CharSet=CharSet.Auto)] private static extern IntPtr GetModuleHandle(string name);
    private const int WH_MOUSE_LL=14,WM_XBUTTONDOWN=0x020B;
    private static HookProc mouseProc;
    private static IntPtr mouseHook;
    internal static bool InstallMouseHook(){
      if(mouseHook!=IntPtr.Zero)return true;
      mouseProc=MouseHook;mouseHook=SetWindowsHookEx(WH_MOUSE_LL,mouseProc,GetModuleHandle(null),0);return mouseHook!=IntPtr.Zero;
    }
    internal static void RemoveMouseHook(){if(mouseHook!=IntPtr.Zero){UnhookWindowsHookEx(mouseHook);mouseHook=IntPtr.Zero;}mouseProc=null;}
    private static IntPtr MouseHook(int nCode,IntPtr wParam,IntPtr lParam){
      if(nCode>=0&&wParam==(IntPtr)WM_XBUTTONDOWN){
        int button=(Marshal.ReadInt32(lParam,8)>>16)&0xFFFF;
        if((button==1&&MouseRecord.Mouse==1&&Shortcuts.ModifiersDown(MouseRecord.Modifiers))||(button==2&&MouseRecord.Mouse==2&&Shortcuts.ModifiersDown(MouseRecord.Modifiers))){if(MouseAction!=null)MouseAction(1);return (IntPtr)1;}
        if((button==1&&MouseInsert.Mouse==1&&Shortcuts.ModifiersDown(MouseInsert.Modifiers))||(button==2&&MouseInsert.Mouse==2&&Shortcuts.ModifiersDown(MouseInsert.Modifiers))){if(MouseAction!=null)MouseAction(2);return (IntPtr)1;}
      }
      return CallNextHookEx(mouseHook,nCode,wParam,lParam);
    }
    private static bool pasting;
    // An opt-in fixture replaces the final clipboard transport only, after normal field checks.
    internal static bool IsolatedTest {get;set;}
    internal static async Task<bool> Paste(string text,Target target,System.Threading.CancellationToken token=default(System.Threading.CancellationToken)){
      if(pasting||String.IsNullOrWhiteSpace(text))return false;
      pasting=true;
      try{
        if(!Matches(target))return false;
        for(int i=0;i<100&&!Shortcuts.ModifiersDown(0);i++){
          await Task.Delay(20,token);
          if(GetForegroundWindow()!=target.Window)return false;
        }
        token.ThrowIfCancellationRequested();
        if(!Shortcuts.ModifiersDown(0)||!Matches(target))return false;
        if(IsolatedTest){
          var field=Control.FromHandle(target.Focus) as TextBoxBase;
          if(target.Process!=(uint)Process.GetCurrentProcess().Id||field==null||!field.Focused||field.ReadOnly||!Matches(target))return false;
          field.SelectedText=text;return true;
        }
        // Avoid blocking the UI during clipboard contention. Only retry before
        // sending any keys, and only while the intended field is still current.
        var data=new DataObject();data.SetText(text,TextDataFormat.UnicodeText);
        uint previous=GetClipboardSequenceNumber();
        for(int attempt=0;;attempt++){
          try{Clipboard.SetDataObject(data,true,0,0);break;}
          catch(ExternalException error){
            if(error.ErrorCode!=unchecked((int)0x800401D0)||attempt>=4)return false;
          }
          await Task.Delay(40,token);
          if(!Matches(target)||!Shortcuts.ModifiersDown(0)||GetClipboardSequenceNumber()!=previous)return false;
        }
        uint generation=GetClipboardSequenceNumber();
        if(!Matches(target)||!Shortcuts.ModifiersDown(0)||token.IsCancellationRequested)return false;
        return generation==GetClipboardSequenceNumber()&&Chord(0x11,0,0x56);
      }catch(ExternalException){return false;}
      finally{pasting=false;}
    }
  }
}
