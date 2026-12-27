using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading;
using F=System.Windows.Forms;

partial class Kavis {
 [StructLayout(LayoutKind.Sequential)] struct R {public int l,t,r,b;}
 [StructLayout(LayoutKind.Sequential)] struct AB {public int size; public IntPtr hwnd; public int callback,edge; public R rc;public IntPtr param;}
 [DllImport("shell32.dll",SetLastError=true)]static extern UIntPtr SHAppBarMessage(int msg,ref AB a);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string name,string title);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string name);
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out R r);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int n);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetWindowLong(IntPtr h,int n,int val);
 [DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int size);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int data,int n);
 delegate bool Visitor(IntPtr h,IntPtr p);
 [DllImport("user32.dll")]static extern bool EnumWindows(Visitor v,IntPtr p);
 [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,Visitor v,IntPtr p);
 [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(int rights,bool inherited,int pid);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr h,int flags,StringBuilder name,ref int len);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessageTimeout(IntPtr h,int msg,IntPtr w,IntPtr l,int flags,int timeout,out IntPtr result);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 static readonly int myPid=Process.GetCurrentProcess().Id;
 static AB Bar(IntPtr h){return new AB{size=Marshal.SizeOf(typeof(AB)),hwnd=h,edge=3};}
 static int BarState(){var a=Bar(FindWindow("Shell_TrayWnd",null));return a.hwnd==IntPtr.Zero?-1:(int)SHAppBarMessage(4,ref a).ToUInt32();}
 static bool SetBar(int state){
  var a=Bar(FindWindow("Shell_TrayWnd",null));if(a.hwnd==IntPtr.Zero)return false;
  a.param=new IntPtr(state);SHAppBarMessage(10,ref a);return BarState()==state;
 }
 static string restorePath{get{return Path.Combine(dir,"gorev-cubugu.txt");}}
 static void Recover(int owner=0){
  try{
   if(!File.Exists(restorePath))return;
   var values=File.ReadAllText(restorePath).Split(',');
   int id=int.Parse(values[0]),saved=int.Parse(values[1]);
   if(owner!=0&&owner!=id)return;
   if(saved!=0&&saved!=2)return;
   var state=BarState();
   if(state==saved||(state==(saved|1)&&SetBar(saved)))File.Delete(restorePath);
  }catch{}
 }
 internal static void AfterExit(int pid,bool test){
  if(test)dir=Path.Combine(Environment.CurrentDirectory,"TestKavis");
  if(!test)RestoreIcons(pid);RestoreTray(pid);Recover(pid);if(!test)ShellQuiet(false,pid);
 }
 bool changed,registered,hotkey,taskFailure,guardStarted;
 int callback=RegisterWindowMessage("Kavis.Dock.Space.2"),restarted=RegisterWindowMessage("TaskbarCreated");
 IntPtr mainHandle;
 double dockBottom;
 string taskStatus="";
 void InitShell(){
  mainHandle=new WindowInteropHelper(this).Handle;
  HwndSource.FromHwnd(mainHandle).AddHook(Hook);
  if(!testing){try{WTSRegisterSessionNotification(mainHandle,0);}catch{}RestoreIcons(0);RestoreTray();Recover();hotkey=RegisterHotKey(mainHandle,703,3,0x4B);
   if(!BindSearch(d.mods,d.vk)&&tray!=null)tray.ShowBalloonTip(5600,"Kavis Arama",keyError+" Dock’taki dokuz noktadan aramayı açabilirsin.",F.ToolTipIcon.Info);}
 }
 IntPtr Hook(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
  if(msg==0x02B1&&(wp.ToInt32()==7||wp.ToInt32()==8)){
   if(wp.ToInt32()==7){StopRev();SilenceAlerts();}else{BindRev();NotchStart();}
   if(wp.ToInt32()==7)DisconnectWin();else if(d.dock&&d.winMenu&&!testing){DisconnectWin();ConnectWin();}
  }
  if(msg==0x312&&wp.ToInt32()==705){TriggerRev(F.Cursor.Position,GetForegroundWindow(),true);handled=true;}
  if(msg==0x312&&wp.ToInt32()==704){Safe(Search);handled=true;}if(msg==0x312&&wp.ToInt32()==703){Go(5);handled=true;}
  if(msg==0x7e||(msg==0x1A&&wp.ToInt64()==47)||msg==restarted||(msg==callback&&wp.ToInt32()==1)){
   if(msg==restarted){registered=false;lastSpace=0;}
   if(!layoutPending&&!closing){layoutPending=true;Dispatcher.BeginInvoke(new Action(()=>{try{if(!closing){if(msg==restarted){SyncBar();}else PlaceBar();if(msg==0x7e){if(dock!=null)BuildDock();NotchStart();}PositionDock();Center();}}finally{layoutPending=false;}}),DispatcherPriority.Background);}
  }
  return IntPtr.Zero;
 }
 bool layoutPending,closing;
 void SyncBar(){
  if(testing)return;
  SyncDesktop();
  bool want=d.dock&&d.replace&&!d.strict;
  if(!want&&changed){Recover(myPid);changed=File.Exists(restorePath);}
  int current=BarState();
  if(!want)taskFailure=false; if(want&&current>=0&&(current&1)==0&&!taskFailure){
   try{
    Directory.CreateDirectory(dir);
    File.WriteAllText(restorePath,myPid+","+current);
    if(!EnsureGuard())throw new IOException();
    changed=true;
    if(!SetBar(current|1)&&BarState()==current){
     taskFailure=true;Recover(myPid);changed=false;
    }
   }catch{taskFailure=true;Recover(myPid);changed=false;}
  }
  taskStatus=UseTrayHide?trayStatus:!want?"Windows görev çubuğu kendi ayarında":BarState()>0&&(BarState()&1)==1?"Windows görev çubuğu otomatik gizleniyor":"Windows otomatik gizlemeyi uygulamadı";
  PlaceBar();
 }
 // The dock uses its own HWND for the appbar, so the notch never moves into the reserved strip.
 void PlaceBar(){
  if(testing)return;
  var screen=F.Screen.PrimaryScreen;
  double dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
  var bounds=screen.Bounds;
  area=new Rect(0,0,bounds.Width/dpi,bounds.Height/dpi);
  if(dock==null)return;
  var a=Bar(new WindowInteropHelper(dock).Handle);a.callback=callback;
  if(!d.auto&&d.reserve&&d.replace&&dock.ActualHeight>0){
   if(!registered)registered=SHAppBarMessage(0,ref a)!=UIntPtr.Zero;
   if(registered){
    int height=(int)Math.Ceiling(ReservedHeight()*dpi);
    a.rc=new R{l=bounds.Left,t=bounds.Bottom-height,r=bounds.Right,b=bounds.Bottom};
    SHAppBarMessage(2,ref a);bool hidden=ownedTray!=IntPtr.Zero&&!IsWindowVisible(ownedTray);a.rc.t=ReserveTop(bounds.Bottom,a.rc.b,height,hidden);
    if(lastSpace!=a.rc.t||lastRight!=a.rc.r||lastBottom!=a.rc.b){
     lastSpace=a.rc.t;lastRight=a.rc.r;lastBottom=a.rc.b;SHAppBarMessage(3,ref a);
    }
    dockBottom=ownedTray!=IntPtr.Zero&&!IsWindowVisible(ownedTray)?area.Bottom:a.rc.b/dpi;return;
   }
  }
  ReleaseSpace();dockBottom=screen.WorkingArea.Bottom/dpi;
  if(ownedTray!=IntPtr.Zero&&!IsWindowVisible(ownedTray))dockBottom=area.Bottom;
  else if(d.replace&&BarState()>=0&&(BarState()&1)!=0)dockBottom=area.Bottom-2;
 }
 int lastSpace,lastRight,lastBottom;
 void ReleaseSpace(){
  if(registered&&dock!=null){registered=false;var a=Bar(new WindowInteropHelper(dock).Handle);SHAppBarMessage(1,ref a);}
  lastSpace=lastRight=lastBottom=0;
 }
 [DllImport("wtsapi32.dll")]static extern bool WTSRegisterSessionNotification(IntPtr h,int flag);
 [DllImport("wtsapi32.dll")]static extern bool WTSUnRegisterSessionNotification(IntPtr h);
 void ShutdownShell(){
  if(!testing)try{WTSUnRegisterSessionNotification(mainHandle);}catch{}
  closing=true;StopRev();EndDesktop();if(searchRegistered)UnregisterHotKey(mainHandle,704);ReleaseSpace();if(changed)Recover(myPid);if(hotkey)UnregisterHotKey(mainHandle,703);
 }
 static string ClassOf(IntPtr h){var s=new StringBuilder(128);GetClassName(h,s,128);return s.ToString();}
 static string ImagePath(int pid){
  IntPtr h=OpenProcess(0x1000,false,pid);if(h==IntPtr.Zero)return "";
  try{int n=2048;var s=new StringBuilder(n);return QueryFullProcessImageName(h,0,s,ref n)?s.ToString():"";}finally{CloseHandle(h);}
 }
 class Win {public IntPtr h;public string title,path,key;}
 static string KeyOf(string fileName){
  string k=Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
  if(k=="calculatorapp"||k=="calculator")return "calc";
  if(k=="mspaint"||k=="paint")return "mspaint";
  if(k=="windowsmediaplayer"||k=="microsoft.media.player")return "wmplayer";
  return k;
 }
 static bool Valid(IntPtr h){
  if(!IsWindowVisible(h))return false;
  int ex=GetWindowLong(h,-20);
  if((ex&0x40000)==0&&((ex&0x80)!=0||GetWindow(h,4)!=IntPtr.Zero||(ex&0x08000000)!=0))return false;
  int cloak;return DwmGetWindowAttribute(h,14,out cloak,4)!=0||cloak==0;
 }
 static List<Win> Scan(){
  var result=new List<Win>();var paths=new Dictionary<int,string>();
  EnumWindows((h,unused)=>{
   try{
    if(!Valid(h))return true;int pid;GetWindowThreadProcessId(h,out pid);if(pid==myPid)return true;
    var cls=ClassOf(h);if(cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd"||cls=="Progman"||cls=="WorkerW")return true;
    var title=new StringBuilder(512);if(GetWindowText(h,title,512)<1)return true;
    if(cls=="ApplicationFrameWindow")EnumChildWindows(h,(child,x)=>{int id;GetWindowThreadProcessId(child,out id);if(id!=pid&&ClassOf(child)=="Windows.UI.Core.CoreWindow"){pid=id;return false;}return true;},IntPtr.Zero);
    string path;if(!paths.TryGetValue(pid,out path))paths[pid]=path=ImagePath(pid);
    string key=KeyOf(path);
    if(key=="shellexperiencehost"||key=="startmenuexperiencehost"||key=="searchhost"||key=="textinputhost")return true;
    if(key==""||key=="applicationframehost")key="win"+pid+"_"+h;
    result.Add(new Win{h=h,title=title.ToString(),path=path,key=key});
   }catch{}return true;
  },IntPtr.Zero);
  return result;
 }
 static void SwitchTo(IntPtr h,bool toggle){
  if(!IsWindow(h))return;
  if(toggle&&GetForegroundWindow()==h&&!IsIconic(h)){ShowWindowAsync(h,6);return;}
  if(IsIconic(h))ShowWindowAsync(h,9);SetForegroundWindow(h);
 }
 static bool Full(){
  var h=GetForegroundWindow();if(h==IntPtr.Zero||IsIconic(h))return false;
  int pid;GetWindowThreadProcessId(h,out pid);if(pid==myPid)return false;
  string c=ClassOf(h);if(c=="Progman"||c=="WorkerW"||c=="Shell_TrayWnd")return false;
  R r;var b=F.Screen.PrimaryScreen.Bounds;return GetWindowRect(h,out r)&&r.l<=0&&r.t<=0&&r.r>=b.Right&&r.b>=b.Bottom&&(GetWindowLong(h,-16)&0xC00000)==0;
 }
 static Dictionary<string,ImageSource> sharpCache=new Dictionary<string,ImageSource>();
 static ImageSource IconFor(string path,IntPtr h,int px,bool cache=true){
  if(cache&&!string.IsNullOrEmpty(path)){ImageSource source;string key=px+"|"+path;if(!sharpCache.TryGetValue(key,out source)){if(sharpCache.Count>=24)sharpCache.Clear();sharpCache[key]=source=Sharp(path,px);}if(source!=null)return source;}
  try{
   if(h!=IntPtr.Zero){IntPtr icon;SendMessageTimeout(h,0x7F,new IntPtr(1),IntPtr.Zero,2,35,out icon);
    if(icon!=IntPtr.Zero){var src=Imaging.CreateBitmapSourceFromHIcon(icon,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(px,px));src.Freeze();return src;}}
  }catch{}
  try{if(!String.IsNullOrEmpty(path))using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(path)){var src=Imaging.CreateBitmapSourceFromHIcon(ico.Handle,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(px,px));src.Freeze();return src;}}catch{}
  return null;
 }
 static void Inactive(Window w){
  var h=new WindowInteropHelper(w).EnsureHandle();
  SetWindowLong(h,-20,GetWindowLong(h,-20)|0x8000080);
 }
}
