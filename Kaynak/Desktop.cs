using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using F=System.Windows.Forms;
partial class Kavis {
 static string GuardName(int pid){return @"Local\Kavis.Guard.5."+pid;}
 Process helper;
 bool EnsureGuard(){
  if(guardStarted&&helper!=null&&!helper.HasExited)return true;
  using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,GuardName(myPid))){
   helper=Process.Start(new ProcessStartInfo(F.Application.ExecutablePath,(testing?"--testguard ":"--guard ")+myPid){UseShellExecute=false,CreateNoWindow=true});
   guardStarted=helper!=null&&ready.WaitOne(2200);
   return guardStarted;
  }
 }
 static string TrayFile{get{return Path.Combine(dir,"tray-5.txt");}}
 static bool PrimaryTray(IntPtr h,int pid){
  int owner;GetWindowThreadProcessId(h,out owner);
  return h!=IntPtr.Zero&&pid==owner&&ClassOf(h)=="Shell_TrayWnd"&&h==FindWindow("Shell_TrayWnd",null);
 }
 static void RestoreTray(int owner=0){
  RestoreSides(owner);
  try{
   if(!File.Exists(TrayFile))return;
   var info=File.ReadAllText(TrayFile).Split(',');
   if(owner!=0&&int.Parse(info[0])!=owner)return;
   var h=new IntPtr(long.Parse(info[1]));int pid=int.Parse(info[2]);
   if(PrimaryTray(h,pid)){
    ShowWindowAsync(h,4);
    for(int i=0;i<12&&!IsWindowVisible(h);i++)Thread.Sleep(15);
    if(!IsWindowVisible(h))return;
   }
   File.Delete(TrayFile);
  }catch{}
 }
 bool UseTrayHide{get{return d.dock&&d.replace&&d.strict;}}
 string trayStatus="Windows çubuğu bekleniyor",winStatus=""; 
 delegate void WinEvent(IntPtr hook,uint kind,IntPtr hwnd,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint lo,uint hi,IntPtr mod,WinEvent fn,uint pid,uint tid,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
 WinEvent trayWatch;
 IntPtr trayHook;
 void EndTrayWatch(){
  if(trayHook!=IntPtr.Zero){UnhookWinEvent(trayHook);trayHook=IntPtr.Zero;}
 }
 void WatchTray(int pid){
  EndTrayWatch();
  trayWatch=(hook,kind,h,obj,child,thread,ms)=>{
   if(kind==0x8002&&obj==0&&h!=ownedTray&&UseTrayHide&&!closing&&ClassOf(h)=="Shell_SecondaryTrayWnd"){Dispatcher.BeginInvoke(new Action(HideSides));return;}
   if(h!=ownedTray||obj!=0||child!=0||!UseTrayHide||closing||trayFault)return;
   if(kind==0x8003){revealCount=0;return;}
   // Act only on Explorer's own taskbar window becoming visible again.
   if(kind==0x8002&&revealCount==0){
    hideAttempt=DateTime.MinValue;Dispatcher.BeginInvoke(new Action(VerifyTray));
   }
  };
  trayHook=SetWinEventHook(0x8002,0x8003,IntPtr.Zero,trayWatch,(uint)pid,0,2);
 }
 IntPtr ownedTray;
 bool trayFault,desktopReady;
 int revealCount;
 DateTime hideAttempt;
 void VerifyTray(){
  if(Peeking||!desktopReady||!UseTrayHide||trayFault||closing||testing)return;
  if(ownedTray!=IntPtr.Zero&&(helper==null||helper.HasExited)){RestoreTray(myPid);ownedTray=IntPtr.Zero;trayFault=true;trayStatus="Geri yükleme işlemi durdu. Windows çubuğu serbest bırakıldı.";return;}
  var h=FindWindow("Shell_TrayWnd",null);
  if(h==IntPtr.Zero)return;
  if(h!=ownedTray){ownedTray=IntPtr.Zero;revealCount=0;}
  if(!IsWindowVisible(h)){revealCount=0;if(ownedTray==h&&trayStatus!="Birincil görev çubuğu gizli"){PlaceBar();PositionDock();}trayStatus=ownedTray==h?"Birincil görev çubuğu gizli":"Windows çubuğu zaten gizli";return;}
  if((DateTime.UtcNow-hideAttempt).TotalMilliseconds<650)return;
  try{
   if(!EnsureGuard())throw new IOException("Geri yükleme işlemi başlatılamadı.");
   if(ownedTray!=h){
    int pid;GetWindowThreadProcessId(h,out pid);
    if(!PrimaryTray(h,pid))return;
    Directory.CreateDirectory(dir);
    File.WriteAllText(TrayFile,myPid+","+h.ToInt64()+","+pid);
    ownedTray=h;WatchTray(pid);
   }
   if((DateTime.UtcNow-hideAttempt).TotalSeconds>8)revealCount=0;
   if(++revealCount>3||!ShowWindowAsync(h,0))throw new IOException("Windows çubuğun gizlenmesine izin vermedi.");
   hideAttempt=DateTime.UtcNow;trayStatus="Gizleme isteği gönderildi";
  }catch(Exception e){trayFault=true;trayStatus=e.Message;EndTrayWatch();RestoreTray(myPid);ownedTray=IntPtr.Zero;}
 }
 void SyncDesktop(){
  if(testing||!desktopReady)return;
  if(!UseTrayHide){trayUntil=DateTime.MinValue;EndTrayWatch();trayStatus="Windows çubuğu bekleniyor";RestoreTray(myPid);ownedTray=IntPtr.Zero;trayFault=false;revealCount=0;}
  if(KeysWanted)ConnectWin();else DisconnectWin();
 }
 const string RestoreEventName=@"Local\Kavis.ReturnTaskbar.5";
 EventWaitHandle emergency;
 static void Rescue(){
  try{
   using(var request=EventWaitHandle.OpenExisting(RestoreEventName)){request.Set();}
  }catch(WaitHandleCannotBeOpenedException){RestoreTray();Recover();}
  catch(Exception e){MessageBox.Show(e.Message,"Kavis");}
 }
 void ReturnWindows(){
  d.replace=false;d.winMenu=false;Save();Dock();
  if(prefs!=null&&prefs.IsVisible)PaintPrefs();
 }
 // Ekran kartı sürücüsü her programda onlarca MB yer tutar. Kavis'in yüzeyleri küçük olduğu için işlemciyle çizmek aynı akıcılıktadır.
 void SyncDrawing(){
  System.Windows.Media.RenderOptions.ProcessRenderMode=d.lightMemory?System.Windows.Interop.RenderMode.SoftwareOnly:System.Windows.Interop.RenderMode.Default;
 }
 void BeginDesktop(){
  try{emergency=new EventWaitHandle(false,EventResetMode.AutoReset,RestoreEventName);}catch{}
  desktopReady=true;VerifyTray();SyncDesktop();StartCatalog();InitIsland();InitMedia();WatchWall();
 }
 void RefreshDesktop(){
  if(testing||closing||!desktopReady)return;
  if(emergency!=null&&emergency.WaitOne(0)){ReturnWindows();return;}
  if(trayUntil!=DateTime.MinValue&&!Peeking){trayUntil=DateTime.MinValue;PositionDock();}
  VerifyTray();HideSides();if(UseTrayHide&&taskStatus!=trayStatus){taskStatus=trayStatus;if(prefs!=null&&prefs.IsVisible&&section==1)PaintPrefs();}
  CheckCatalog();WatchIsland();
 }
 void EndDesktop(){
  if(testing)return;
  DisconnectWin();EndTrayWatch();RestoreTray(myPid);StopCatalog();if(emergency!=null)emergency.Dispose();if(helper!=null)helper.Dispose();
 }
 // Detect only a solitary Windows key release. All other keys and combinations pass through.
 delegate IntPtr KeyProc(int code,IntPtr message,IntPtr data);
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int type,KeyProc fn,IntPtr module,int thread);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("kernel32.dll")]static extern IntPtr GetModuleHandle(string name);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [StructLayout(LayoutKind.Explicit,Size=40)]struct Input {
  [FieldOffset(0)] public uint type;[FieldOffset(8)]public ushort vk;[FieldOffset(12)]public uint flags;
 }
 [DllImport("user32.dll")]static extern uint SendInput(uint count,Input[] items,int size);
 KeyProc keyProc;IntPtr winHook;int heldWin;bool combination;
 System.Windows.Threading.Dispatcher keyLoop;
 void ConnectWin(){
  if(keyLoop!=null)return;
  var ready=new ManualResetEventSlim();
  var worker=new Thread(()=>{
   var loop=System.Windows.Threading.Dispatcher.CurrentDispatcher;
   keyProc=WindowsKey;winHook=SetWindowsHookEx(13,keyProc,GetModuleHandle(null),0);
   keyLoop=loop;ready.Set();
   try{System.Windows.Threading.Dispatcher.Run();}
   finally{if(keyLoop==loop&&winHook!=IntPtr.Zero)UnhookWindowsHookEx(winHook);}
  }){IsBackground=true,Name="Kavis.Win"};
  worker.Start();ready.Wait();
  winStatus=winHook!=IntPtr.Zero?"Tek başına Windows tuşu uygulamaları açar.":"Windows izin vermedi. Dokuz noktayı kullan.";
 }
 void DisconnectWin(){
  var loop=keyLoop;if(loop!=null){
   loop.Invoke(new Action(()=>{if(winHook!=IntPtr.Zero)UnhookWindowsHookEx(winHook);winHook=IntPtr.Zero;heldWin=0;loop.InvokeShutdown();}));
   keyLoop=null;
  }
  winStatus="Windows tuşu sistemde kalır.";
 }
 bool SoloWin(int vk,bool down,bool modified){
  if(vk==76&&down&&heldWin!=0){heldWin=0;combination=false;return false;}
  if(vk!=91&&vk!=92){if(heldWin!=0&&down)combination=true;return false;}
  if(down){
   if(heldWin==0){heldWin=vk;combination=modified;}else if(heldWin!=vk)combination=true;
   return false;
  }
  bool hit=heldWin==vk&&!combination&&!modified;heldWin=0;return hit;
 }
 IntPtr WindowsKey(int code,IntPtr msg,IntPtr data){
  try{
   if(!testing&&code>=0&&!closing&&(Marshal.ReadInt32(data,8)&16)==0){
    int vk=Marshal.ReadInt32(data);bool down=msg.ToInt32()==0x100||msg.ToInt32()==0x104;
    if(vk==9||vk==0x56||altOn||eaten.Count>0){
     Action act;bool mask,take=TakeKey(vk,down,(Marshal.ReadInt32(data,8)&32)!=0,GetAsyncKeyState(17)<0,GetAsyncKeyState(16)<0,GetAsyncKeyState(91)<0||GetAsyncKeyState(92)<0,FrontFull,out act,out mask);
     if(mask)MaskModifier();if(act!=null)Dispatcher.BeginInvoke(new Action(()=>Safe(act)));
     if(take){if(heldWin!=0)combination=true;return new IntPtr(1);}
    }
    bool modified=(vk==91||vk==92)&&(GetAsyncKeyState(16)<0||GetAsyncKeyState(17)<0||GetAsyncKeyState(18)<0);
    if(SoloWin(vk,down,modified)&&!hiddenFull&&d.dock&&d.winMenu&&!(d.winTasks&&FrontFull())){
     // Cancel the shell's bare modifier menu, then release the same Windows key.
     var input=new[]{new Input{type=1,vk=0xE8},new Input{type=1,vk=0xE8,flags=2},new Input{type=1,vk=(ushort)vk,flags=3}};
     if(SendInput(3,input,40)==3){Dispatcher.BeginInvoke(new Action(()=>Safe(WinKeyPressed)));return new IntPtr(1);}
    }
   }
  }catch{}
  return CallNextHookEx(winHook,code,msg,data);
 }
}
