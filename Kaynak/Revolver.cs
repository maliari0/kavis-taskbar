using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading.Tasks;
using F=System.Windows.Forms;

public class RevStep {
 public int type;public string target="",label="",icon="";public uint mods,key;
 public int delay=500;
}
public class RevSlot:RevStep { public List<RevStep> steps=new List<RevStep>(); }
public class RevPage {
 public string id=Guid.NewGuid().ToString("N"),name="Genel",exe="";
 public int count=8;public bool dual;
 public List<RevSlot> slots=new List<RevSlot>();
 public RevSlot center=new RevSlot{type=5,target="Kapat"};
 public void Prepare(){
  if(!new[]{4,6,8,10,12}.Contains(count))count=8;
  if(slots==null)slots=new List<RevSlot>();
  while(slots.Count<24)slots.Add(new RevSlot());
  if(center==null)center=new RevSlot();
  for(int i=0;i<24;i++)if(slots[i]==null)slots[i]=new RevSlot();
  foreach(var a in slots.Concat(new[]{center}))if(a.steps==null)a.steps=new List<RevStep>();
 }
}
public class RevOptions {
 public bool magnet=true,chain=true,neighbors=true;
 public bool enabled,sticky,automatic=true,wedge=true,animation=true,glow=true;
 public int trigger=2,style=4,size=44,gap=28,speed=170,opacity=91;
 public uint mods=1,key=82;public string color="#81ECC9",home="";
 public List<RevPage> pages=new List<RevPage>();
}
partial class Kavis {
 RevOptions rev{get{return d.revolver;}}
 static readonly string[] revTools={"Kapat","Geri","Arama","Uygulamalar","Ayarlar","Revolver ayarları","Dosya rafı","Denetim","Temizle","Takvim","Notlar","Görevler","Studio Light aç","Studio Light kapat","Studio Light değiştir","Müzik ışıkları","Sessize al / aç","Sesi yükselt","Sesi azalt","Ekran alıntısı","Masaüstünü göster","Hesap makinesi","Dosya Gezgini","Oynat / duraklat","Sonraki parça","Önceki parça"};
 static readonly string[] revKinds={"Boş","Uygulama","Dosya / klasör","Web sitesi","Kısayol","İşlev","Alt menü","Makro","Bekle"};
 static RevSlot FuncSlot(string name){return new RevSlot{type=5,target=name};}
 void PrepareRev(){
  if(d.revolver==null)d.revolver=new RevOptions();
  if(rev.pages==null)rev.pages=new List<RevPage>();
  rev.pages.RemoveAll(p=>p==null);
  if(rev.pages.Count==0){
   var first=new RevPage();
   foreach(int i in new[]{22,2,19,13,16,10,21,3})first.slots.Add(FuncSlot(revTools[i]));
   first.slots[3]=FuncSlot("Studio Light değiştir");rev.pages.Add(first);
  }
  foreach(var page in rev.pages)page.Prepare();
  if(!rev.pages.Any(p=>p.id==rev.home))rev.home=rev.pages[0].id;
  rev.trigger=Math.Max(0,Math.Min(5,rev.trigger));rev.size=Math.Max(28,Math.Min(68,rev.size));
  rev.gap=Math.Max(8,Math.Min(86,rev.gap));rev.speed=Math.Max(50,Math.Min(450,rev.speed));
  rev.opacity=Math.Max(15,Math.Min(100,rev.opacity));rev.style=Math.Max(0,Math.Min(9,rev.style));
  try{C(rev.color);}catch{rev.color="#81ECC9";}
 }
 RevPage ChoosePage(string exe){
  return (rev.automatic?rev.pages.FirstOrDefault(p=>!String.IsNullOrWhiteSpace(p.exe)&&p.exe.Equals(exe,StringComparison.OrdinalIgnoreCase)):null)??rev.pages.First(p=>p.id==rev.home);
 }
 string RevName(RevStep a){
  if(a==null||a.type==0)return "Boş";
  if(!String.IsNullOrWhiteSpace(a.label))return a.label;
  if(a.type==4)return a.key==0?"Tuş seç":Shortcut(a.mods,a.key);
  if(a.type==6){var next=rev.pages.Find(p=>p.id==a.target);return next==null?"Alt menü":next.name;}
  if(a.type==7)return "Makro";if(a.type==8)return a.delay+" ms";
  if(String.IsNullOrWhiteSpace(a.target))return revKinds[Math.Min(8,Math.Max(0,a.type))];
  if(a.type==1||a.type==2)try{return Path.GetFileNameWithoutExtension(a.target.TrimEnd('\\'));}catch{}
  return a.target;
 }
 // The hook thread only handles the configured mouse gesture and active wheel events.
 KeyProc revProc;Dispatcher revLoop;IntPtr revHook;
 volatile bool revVisible,revArmed;
 bool revRegistered;string revStatus="";
 int pressedRev;uint mouseMods;int mouseButton;
 static uint HeldMods(){return (uint)((GetAsyncKeyState(18)<0?1:0)|(GetAsyncKeyState(17)<0?2:0)|(GetAsyncKeyState(16)<0?4:0)|(GetAsyncKeyState(91)<0||GetAsyncKeyState(92)<0?8:0));}
 static int ButtonId(int m,int extra){
  if(m==0x201||m==0x202)return 1;if(m==0x204||m==0x205)return 2;if(m==0x207||m==0x208)return 3;
  if(m==0x20b||m==0x20c)return (extra>>16)==1?4:5;return 0;
 }
 IntPtr RevMouse(int code,IntPtr message,IntPtr ptr){
  try{
   if(code>=0&&revArmed&& !closing&&message.ToInt32()!=0x200&&(Marshal.ReadInt32(ptr,12)&1)==0){
    int m=message.ToInt32(),info=Marshal.ReadInt32(ptr,8),btn=ButtonId(m,info);
    bool down=m==0x201||m==0x204||m==0x207||m==0x20b;
    var pt=new System.Drawing.Point(Marshal.ReadInt32(ptr),Marshal.ReadInt32(ptr,4));
    if(m==0x20a&&revVisible){
     int by=info>0?-1:1;Dispatcher.BeginInvoke(new Action(()=>SpinRev(by)));return new IntPtr(1);
    }
    if(btn!=0&&!down&&btn==pressedRev){
     pressedRev=0;Dispatcher.BeginInvoke(new Action(()=>ReleaseRev(pt)));return new IntPtr(1);
    }
    if(down&&btn==mouseButton&&HeldMods()==mouseMods){
     pressedRev=btn;var focus=GetForegroundWindow();
     Dispatcher.BeginInvoke(new Action(()=>TriggerRev(pt,focus,false)));return new IntPtr(1);
    }
    if(down&&revVisible)Dispatcher.BeginInvoke(new Action(()=>{if(revVisible&&!WheelInside(pt))CloseRev();}));
   }
  }catch{}
  return CallNextHookEx(revHook,code,message,ptr);
 }
 void StopRev(){
  revArmed=false;CloseRev();revRun++;
  if(revRegistered){UnregisterHotKey(mainHandle,705);revRegistered=false;}
  var loop=revLoop;revLoop=null;
  if(loop!=null&&!loop.HasShutdownStarted)try{loop.Invoke(new Action(()=>{if(revHook!=IntPtr.Zero)UnhookWindowsHookEx(revHook);revHook=IntPtr.Zero;loop.InvokeShutdown();}));}catch{}
  pressedRev=0;
 }
 void BindRev(){
  StopRev();PrepareRev();revStatus="Kapalı";
  if(!rev.enabled||closing||testing)return;
  mouseMods=rev.mods;mouseButton=rev.trigger;
  if(mouseButton==0){
   revRegistered=rev.mods!=0&&RegisterHotKey(mainHandle,705,rev.mods|0x4000,rev.key);
   if(!revRegistered){revStatus="Kısayol kaydedilemedi. Başka bir kombinasyon seç.";return;}
  }
  if(mouseButton<=2&&mouseButton>0&&mouseMods==0){revStatus="Sol ve sağ tık için bir değiştirici seç.";return;}
  StartRevListener();
  revArmed=revHook!=IntPtr.Zero;
  revStatus=revArmed?"Etkin":revRegistered?"Tuş etkin. Fare erişimi yok.":"Windows fare erişimi vermedi.";
 }
 void StartRevListener(){
  var ready=new System.Threading.ManualResetEventSlim();
  var thread=new System.Threading.Thread(()=>{
   var loop=Dispatcher.CurrentDispatcher;revProc=RevMouse;
   revHook=SetWindowsHookEx(14,revProc,GetModuleHandle(null),0);
   if(revHook!=IntPtr.Zero)revLoop=loop;ready.Set();
   if(revLoop==loop)Dispatcher.Run();
  }){IsBackground=true,Name="Kavis.Revolver"};
  thread.Start();ready.Wait();ready.Dispose();
 }
 async void ExecuteRev(RevSlot slot,IntPtr owner){await RunRev(slot,owner);}
 int revRun;
 static bool WebOK(string url){Uri u;return Uri.TryCreate(url,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https")&&!String.IsNullOrEmpty(u.Host);}
 static Input[] Chord(uint mods,uint vk){
  var keys=new List<ushort>();if((mods&2)!=0)keys.Add(17);if((mods&1)!=0)keys.Add(18);if((mods&4)!=0)keys.Add(16);if((mods&8)!=0)keys.Add(91);keys.Add((ushort)vk);
  var input=new List<Input>();
  for(int i=0;i<keys.Count*2;i++){
   ushort k=keys[i<keys.Count?i:keys.Count*2-i-1];
   input.Add(new Input{type=1,vk=k,flags=(uint)((i>=keys.Count?2:0)+(k>=33&&k<=46||k==91?1:0))});
  }
  return input.ToArray();
 }
 void RevFunction(string target){
  switch(target){
   case "Arama":Search();break;case "Uygulamalar":AppMenu();break;case "Ayarlar":ShowPrefs(7);break;case "Revolver ayarları":ShowPrefs(11);break;
   case "Dosya rafı":Go(2);break;case "Denetim":Go(3);break;case "Temizle":Go(8);break;case "Takvim":Go(6);break;case "Notlar":Go(7);break;case "Görevler":Go(1);break;
   case "Studio Light aç":case "Studio Light kapat":case "Studio Light değiştir":lampFull=false;studio=target=="Studio Light değiştir"?!studio:target=="Studio Light aç";UpdateLights();break;
   case "Müzik ışıkları":FlipLights();break;case "Sessize al / aç":Volume(-1,true);break;
   case "Sesi yükselt":MediaKey(175);break;case "Sesi azalt":MediaKey(174);break;
   case "Oynat / duraklat":MediaKey(179);break;case "Sonraki parça":MediaKey(176);break;case "Önceki parça":MediaKey(177);break;
   case "Ekran alıntısı":Capture();break;case "Hesap makinesi":Launch(Sys("calc"));break;case "Dosya Gezgini":Run(Explorer);break;
   case "Masaüstünü göster":dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));try{shell.ToggleDesktop();}finally{Marshal.ReleaseComObject(shell);}break;
  }
 }
 async Task RunRev(RevSlot slot,IntPtr owner,bool proof=false){
  int token=++revRun;
  try{
   var steps=slot.type==7?slot.steps.ToArray():new RevStep[]{slot};
   foreach(var step in steps){
    if(token!=revRun||closing||!rev.enabled||testing&&!proof)return;
    if(testing&&proof&&step.type!=8&&!(step.type==1&&step.target==Path.Combine(dir,"Kavis demo.lnk")))return;
    if(step.type==8){for(int ms=Math.Min(60000,step.delay);ms>0;ms-=80){await Task.Delay(Math.Min(80,ms));if(token!=revRun||closing||GetAsyncKeyState(27)<0)return;}continue;}
    if(step.type==0)continue;
    if(!testing&&step.type>=1&&step.type<=5){
     for(int i=0;i<160&&HeldMods()!=0;i++)await Task.Delay(15);
     if(HeldMods()!=0||token!=revRun||closing)return;
    }
    switch(step.type){
     case 1:
      if(step.target.StartsWith("@"))Launch(step.target);
      else if(!Path.IsPathRooted(step.target)&&step.target.Contains("!"))ActivatePackage(step.target);
      else if(IsExecutable(step.target))LaunchPath(step.target);else throw new InvalidOperationException();
      break;
     case 2:if(!File.Exists(step.target)&&!Directory.Exists(step.target))throw new FileNotFoundException();Run(step.target);break;
     case 3:if(!WebOK(step.target))throw new InvalidOperationException();Run(step.target);break;
     case 4:
      if(step.key==0||step.key>254||GetForegroundWindow()!=owner||owner==IntPtr.Zero)throw new InvalidOperationException();
      var keys=Chord(step.mods,step.key);if(SendInput((uint)keys.Length,keys,40)!=keys.Length)throw new InvalidOperationException();
      break;
     case 5:RevFunction(step.target);break;
    }
    if(steps.Length>1)await Task.Delay(65);
   }
  }catch(Exception ex){Fault(ex);if(!testing&&!closing)MessageBox.Show("İşlem tamamlanamadı. Hedefi, kısayolu ve odaktaki pencereyi kontrol et.","Kavis Revolver");}
 }
}