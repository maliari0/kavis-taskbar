using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;
// Her ekranın kendi dock'u vardır. Dock'a ait bütün durum DockView içinde durur.
// Aşağıdaki özellikler "o an üzerinde çalışılan" ekranı gösterir. Diğer dosyalar tek dock varmış gibi yazılabilir.
public class ScreenLook {
 // 0 saat, 1 müzik, 2 CPU ve RAM, 3 araçlar, 4 uygulamalar, 5 sistem simgeleri
 public List<int> parts=new List<int>{1,4};
 public int scale=80;
}
partial class Kavis {
 class DockView {
  public ScreenLook look;
  public Color? wall;public GradientStopCollection wallStops;
  public bool main;
  public string device="",monitor="";
  public System.Drawing.Rectangle bounds;
  public Window dock;
  public Rect area=SystemParameters.WorkArea;
  public double dockBottom,anchor=double.NaN;
  public bool registered,collapsed,raised,full;
  public int lastSpace,lastRight,lastBottom,offset,capacity,gripCount;
  public string signature="",oldClock="";
  public StackPanel icons;
  public List<Group> groups=new List<Group>(),dockGroups=new List<Group>();
  public List<Border> zoomItems=new List<Border>(),plates=new List<Border>();
  public List<string> sequence=new List<string>();
  public Border stats,energy,dockMusic,clockHost,lightButton;
  public Dots dots;
  public PlayerView smallPlayer;
  public RotateTransform arrow,spin;
  public TextBlock shelfCount,waterCount,focusCount,cleanText;
  public IntPtr fullWin,sideTray;
  public bool sideGone;
  public int sideTries;
  public DateTime sideAt,spaceAt;
  public int spaceTries;
 }
 readonly DockView mainView=new DockView{main=true};
 readonly List<DockView> sideViews=new List<DockView>();
 DockView current,panelView,editorView;
 int pinned;
 DockView view{get{return current??mainView;}}
 DockView[] Views{get{return new[]{mainView}.Concat(sideViews).ToArray();}}
 Rect mainArea{get{return mainView.area;}}

 Window dock{get{return view.dock;}set{view.dock=value;}}
 Rect area{get{return view.area;}set{view.area=value;}}
 double dockBottom{get{return view.dockBottom;}set{view.dockBottom=value;}}
 double anchor{get{return view.anchor;}set{view.anchor=value;}}
 bool registered{get{return view.registered;}set{view.registered=value;}}
 bool collapsed{get{return view.collapsed;}set{view.collapsed=value;}}
 bool raised{get{return view.raised;}set{view.raised=value;}}
 int lastSpace{get{return view.lastSpace;}set{view.lastSpace=value;}}
 int lastRight{get{return view.lastRight;}set{view.lastRight=value;}}
 int lastBottom{get{return view.lastBottom;}set{view.lastBottom=value;}}
 int offset{get{return view.offset;}set{view.offset=value;}}
 int capacity{get{return view.capacity;}set{view.capacity=value;}}
 int gripCount{get{return view.gripCount;}set{view.gripCount=value;}}
 string signature{get{return view.signature;}set{view.signature=value;}}
 string oldClock{get{return view.oldClock;}set{view.oldClock=value;}}
 StackPanel icons{get{return view.icons;}set{view.icons=value;}}
 List<Group> groups{get{return view.groups;}set{view.groups=value;}}
 List<Group> dockGroups{get{return view.dockGroups;}set{view.dockGroups=value;}}
 List<Border> zoomItems{get{return view.zoomItems;}}
 List<Border> plates{get{return view.plates;}}
 List<string> sequence{get{return view.sequence;}set{view.sequence=value;}}
 Border stats{get{return view.stats;}set{view.stats=value;}}
 Border energy{get{return view.energy;}set{view.energy=value;}}
 Border dockMusic{get{return view.dockMusic;}set{view.dockMusic=value;}}
 Border clockHost{get{return view.clockHost;}set{view.clockHost=value;}}
 Border lightButton{get{return view.lightButton;}set{view.lightButton=value;}}
 Dots dots{get{return view.dots;}set{view.dots=value;}}
 PlayerView smallPlayer{get{return view.smallPlayer;}set{view.smallPlayer=value;}}
 RotateTransform arrow{get{return view.arrow;}set{view.arrow=value;}}
 RotateTransform spin{get{return view.spin;}set{view.spin=value;}}
 TextBlock shelfCount{get{return view.shelfCount;}set{view.shelfCount=value;}}
 TextBlock waterCount{get{return view.waterCount;}set{view.waterCount=value;}}
 TextBlock focusCount{get{return view.focusCount;}set{view.focusCount=value;}}
 TextBlock cleanText{get{return view.cleanText;}set{view.cleanText=value;}}
 bool FullHere{get{return view.main?hiddenFull:view.full;}}
 bool AnyDock{get{return Views.Any(v=>v.dock!=null);}}

 // Dock ölçeği: ikonlarla birlikte saat, müzik ve araç kutularını da küçültür.
 double DockScale{get{return Math.Max(50,Math.Min(130,ScaleHere))/100d;}}
 int ScaleHere{get{return view.look==null?d.dockScale:view.look.scale;}set{if(view.look==null)d.dockScale=value;else view.look.scale=value;}}
 // Ekrana özel düzeni olmayan ekranlar ana düzeni kullanır.
 void FindLook(){
  ScreenLook look=null;if(!view.main&&d.screens!=null)d.screens.TryGetValue(view.monitor,out look);
  if(look!=null){look.parts=(look.parts??new List<int>()).Where(i=>i>=0&&i<6).Distinct().ToList();look.scale=Math.Max(50,Math.Min(130,look.scale));}
  view.look=look;
 }
 bool ShownMain(int part){return new[]{d.modules&&d.dotTime,d.modules&&d.dockSong,d.modules&&d.dockStats,d.modules&&d.toolBlock,d.appBlock,d.systemBlock}[part];}
 bool Shown(int part){return view.look==null?ShownMain(part):view.look.parts.Contains(part);}
 void ScreenPrefs(){
  if(!d.multi||!d.dock)return;
  foreach(var item in Views.Where(v=>!v.main)){
   var v=item;string id=v.monitor;ScreenLook look;d.screens.TryGetValue(id,out look);
   Heading((sideViews.IndexOf(v)+2)+". ekran • "+v.bounds.Width+" × "+v.bounds.Height);
   bool off=DockOff(v);
   var shown=CheckRow("Bu ekranda Dock",UseTrayHide?"Kapatınca bu ekranda Windows çubuğu da gizli kalır.":"Windows çubuğunun da gizlenmesi için “Alt kenarda da gizle” açık olmalı.",!off,()=>{if(off)d.noDock.Remove(id);else (d.noDock??(d.noDock=new List<string>())).Add(id);},true);
   if(off){Card(shown);continue;}
   var rows=new List<UIElement>{shown,CheckRow("Bu ekrana özel düzen","Kapalıyken ana ekranla aynı görünür.",look!=null,()=>{if(look!=null)d.screens.Remove(id);else d.screens[id]=new ScreenLook{scale=d.dockScale};},true)};
   if(look!=null){
    foreach(int part in d.order){int k=part;bool on=look.parts.Contains(k);rows.Add(CheckRow(parts[k],"",on,()=>{if(on)look.parts.Remove(k);else look.parts.Add(k);},true));}
    rows.Add(FineSlider("Bu ekranda ölçek (%)",look.scale,50,130,x=>{look.scale=x;BuildDock();}));
   }
   Card(rows.ToArray());
  }
 }
 double Headroom{get{return Math.Ceiling(d.size*.46*DockScale);}}
 static int DragScale(int start,double movement){return Math.Max(50,Math.Min(130,start+(int)Math.Round(movement)));}

 void Within(DockView v,Action work){
  var keep=current;current=v;pinned++;
  try{work();}finally{pinned--;current=keep;}
 }
 void Each(Action work){foreach(var v in Views)Within(v,work);}
 void Aim(DockView v){if(pinned==0&&(v.main||sideViews.Contains(v)))current=v;}
 // Kısayolla açılan paneller farenin bulunduğu ekranda çıkar.
 void AimAtCursor(){
  if(testing||pinned>0||sideViews.Count==0)return;
  var p=F.Cursor.Position;var hit=Views.FirstOrDefault(v=>v.bounds.Contains(p));if(hit!=null)current=hit;
 }
 // DISPLAY1/2 numaraları yeniden başlatınca yer değiştirebilir. Düzenler monitörün kendi kimliğine bağlanır.
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct DisplayInfo{
  public int size;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string text;
  public int state;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string id;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string key;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string device,int index,ref DisplayInfo info,int flags);
 static string MonitorId(string device){
  var info=new DisplayInfo{size=Marshal.SizeOf(typeof(DisplayInfo))};
  return EnumDisplayDevices(device,0,ref info,1)&&!String.IsNullOrEmpty(info.id)?info.id:device;
 }
 double DeviceScale(){
  var source=PresentationSource.FromVisual(this);
  return source==null?1:source.CompositionTarget.TransformToDevice.M11;
 }
 F.Screen[] WantedSides(){
  return testing||!d.dock||!d.multi?new F.Screen[0]:F.Screen.AllScreens.Where(s=>!s.Primary).ToArray();
 }
 bool ScreensChanged(){
  var wanted=WantedSides();
  return wanted.Length!=sideViews.Count||wanted.Any(s=>!sideViews.Any(v=>v.device==s.DeviceName&&v.bounds==s.Bounds));
 }
 void Measure(DockView v,F.Screen s){
  double dpi=DeviceScale();v.device=s.DeviceName;v.monitor=MonitorId(s.DeviceName);v.bounds=s.Bounds;
  v.area=new Rect(s.Bounds.Left/dpi,s.Bounds.Top/dpi,s.Bounds.Width/dpi,s.Bounds.Height/dpi);
 }
 // Docklar kapalıyken çağrılır.
 void SyncViews(){
  if(testing)return;
  Measure(mainView,F.Screen.PrimaryScreen);
  var wanted=WantedSides();
  foreach(var old in sideViews.ToArray())if(!wanted.Any(s=>s.DeviceName==old.device)){
   sideViews.Remove(old);if(old.sideTray!=IntPtr.Zero)RestoreSides(myPid);
   if(current==old)current=null;if(panelView==old)panelView=null;if(editorView==old)editorView=null;
  }
  foreach(var s in wanted){
   var v=sideViews.Find(x=>x.device==s.DeviceName);
   if(v==null)sideViews.Add(v=new DockView());
   Measure(v,s);
  }
 }
 // Dock'u kapatılan ekran: Dock da Windows çubuğu da görünmez, paneller ve açık pencereler ekranı çalışır.
 bool DockOff(DockView v){return !v.main&&d.noDock!=null&&d.noDock.Contains(v.monitor);}
 F.Screen ScreenOf(DockView v){
  return v.main?F.Screen.PrimaryScreen:F.Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==v.device);
 }
 List<Win> WindowsHere(List<Win> all){
  if(!d.ownWindows||sideViews.Count==0)return all;
  return all.Where(w=>F.Screen.FromHandle(w.h).DeviceName==view.device).ToList();
 }

 static bool ShellClass(IntPtr h){var c=ClassOf(h);return c=="Progman"||c=="WorkerW"||c=="Shell_TrayWnd"||c=="Shell_SecondaryTrayWnd";}
 static bool Covers(IntPtr h,System.Drawing.Rectangle b){
  if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h))return false;
  int pid;GetWindowThreadProcessId(h,out pid);if(pid==myPid||ShellClass(h))return false;
  if((GetWindowLong(h,-20)&0x20)!=0)return false; // Tıklamayı alttaki pencereye geçiren saydam katman, oyun değil.
  R r;return GetWindowRect(h,out r)&&r.l<=b.Left&&r.t<=b.Top&&r.r>=b.Right&&r.b>=b.Bottom&&(GetWindowLong(h,-16)&0xC00000)==0;
 }
 // Bir ekranda oyun açıkken diğer ekrana tıklamak oyunun üstüne dock getirmez.
 bool Full(DockView v){
  var b=v.main?F.Screen.PrimaryScreen.Bounds:v.bounds;var h=GetForegroundWindow();
  if(Covers(h,b)){v.fullWin=h;return true;}
  if(sideViews.Count==0||v.fullWin==IntPtr.Zero||!Covers(v.fullWin,b)){v.fullWin=IntPtr.Zero;return false;}
  if(h==IntPtr.Zero||ShellClass(h)||F.Screen.FromHandle(h).Bounds!=b)return true;
  v.fullWin=IntPtr.Zero;return false;
 }

 // İkinci ekranların Windows çubukları. Gizlemeden önce dosyaya yazılır, koruma işlemi çökme sonrası geri getirir.
 static string SideFile{get{return Path.Combine(dir,"tray-yan.txt");}}
 static List<IntPtr> SideTrays(){
  var found=new List<IntPtr>();
  EnumWindows((h,x)=>{if(ClassOf(h)=="Shell_SecondaryTrayWnd")found.Add(h);return true;},IntPtr.Zero);
  return found;
 }
 // Windows, gizli çubuğun yerini boş tutar. Dock'u kapalı ekranda bu yer pencerelere verilir, çubuk dönünce geri alınır.
 [StructLayout(LayoutKind.Sequential)]struct MonitorArea{public int size;public R all,work;public int flags;}
 [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr h,int flag);
 [DllImport("user32.dll")]static extern bool GetMonitorInfo(IntPtr m,ref MonitorArea a);
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW")]static extern bool SetWorkArea(int action,int zero,ref R r,int flags);
 static bool AreaOf(IntPtr tray,out MonitorArea a){a=new MonitorArea();a.size=Marshal.SizeOf(typeof(MonitorArea));return GetMonitorInfo(MonitorFromWindow(tray,2),ref a);}
 static bool SameArea(R a,R b){return a.l==b.l&&a.t==b.t&&a.r==b.r&&a.b==b.b;}
 static void TakeSpace(DockView v,IntPtr tray){
  MonitorArea a;if(!AreaOf(tray,out a)||SameArea(a.all,a.work))return;
  if((DateTime.UtcNow-v.spaceAt).TotalSeconds>10)v.spaceTries=0;
  if(++v.spaceTries>4)return;
  v.spaceAt=DateTime.UtcNow;SetWorkArea(0x2F,0,ref a.all,0);
 }
 static void GiveSpace(IntPtr tray){
  MonitorArea a;R r;if(!AreaOf(tray,out a)||!SameArea(a.all,a.work)||!GetWindowRect(tray,out r)||r.t<=a.all.t+(a.all.b-a.all.t)/2||r.t>=a.all.b-4)return;
  a.work.b=r.t;SetWorkArea(0x2F,0,ref a.work,2);
 }
 static void RestoreSides(int owner=0){
  try{
   if(!File.Exists(SideFile))return;
   int id=int.Parse(File.ReadAllText(SideFile));if(owner!=0&&owner!=id)return;
   foreach(var h in SideTrays()){GiveSpace(h);if(!IsWindowVisible(h))ShowWindowAsync(h,4);}
   File.Delete(SideFile);
  }catch{}
 }
 // Dock'un yeri çubuğun anlık görünürlüğüne bağlı değildir. Alan değişince Windows çubuğu bir kez geri açar.
 // Yer sabit kaldığı için ikinci gizleme kalıcı olur ve ikisi birbirini tetiklemez.
 void HideSides(){
  if(testing||closing||!desktopReady)return;
  bool active=UseTrayHide&&!trayFault&&ownedTray!=IntPtr.Zero,moved=false;
  if(!active){
   foreach(var v in sideViews){if(v.sideGone)moved=true;v.sideGone=false;v.sideTray=IntPtr.Zero;v.sideTries=0;}
   if(moved){PlaceBar();PositionDock();}
   return;
  }
  foreach(var h in SideTrays()){
   R r;if(!GetWindowRect(h,out r))continue;
   var middle=new System.Drawing.Point((r.l+r.r)/2,(r.t+r.b)/2);
   var v=sideViews.Find(x=>(x.dock!=null||DockOff(x))&&x.bounds.Contains(middle));if(v==null)continue;
   bool gone=v.sideGone;
   if(IsWindowVisible(h)){
    if((DateTime.UtcNow-v.sideAt).TotalSeconds>10)v.sideTries=0;
    if(++v.sideTries<=6){
     try{
      if(!EnsureGuard())return;
      Directory.CreateDirectory(dir);File.WriteAllText(SideFile,myPid.ToString());
     }catch{return;}
     v.sideTray=h;v.sideAt=DateTime.UtcNow;ShowWindowAsync(h,0);
    }else gone=false;
   }else if(v.sideTray==h)gone=true;
   if(gone!=v.sideGone){v.sideGone=gone;moved=true;}
   if(gone&&DockOff(v))TakeSpace(v,h);
  }
  if(moved){PlaceBar();PositionDock();}
 }
 bool TrayHiddenHere{get{return view.main?ownedTray!=IntPtr.Zero&&!IsWindowVisible(ownedTray):view.sideGone;}}
 T Within2<T>(DockView v,Func<T> read){var result=default(T);Within(v,()=>result=read());return result;}
 void WallChecks(DockView side){
  using(var img=new System.Drawing.Bitmap(400,200))using(var g=System.Drawing.Graphics.FromImage(img)){
   g.Clear(System.Drawing.Color.FromArgb(12,12,14));g.FillRectangle(System.Drawing.Brushes.SteelBlue,0,0,120,200);g.FillRectangle(System.Drawing.Brushes.DarkRed,200,0,200,200);
   var left=Tone(img,new System.Drawing.Rectangle(0,0,200,200));var right=Tone(img,new System.Drawing.Rectangle(200,0,200,200));
   Check(left.HasValue&&left.Value.B>left.Value.R+40&&right.HasValue&&right.Value.R>right.Value.B+80,"wallpaper colour per screen");
   Check(!Tone(img,new System.Drawing.Rectangle(500,0,50,50)).HasValue,"screen outside wallpaper ignored");
   g.Clear(System.Drawing.Color.Black);Check(!Tone(img,new System.Drawing.Rectangle(0,0,400,200)).HasValue,"black capture ignored");
   g.Clear(System.Drawing.Color.Gray);var gray=Tone(img,new System.Drawing.Rectangle(0,0,400,200));Check(gray.HasValue&&Math.Abs(gray.Value.R-gray.Value.B)<3,"gray wallpaper stays gray");
  }
  string color=d.dockColor;d.dockColor="";d.wallTint=true;
  ApplyWall(side,Colors.SteelBlue);ApplyWall(mainView,Colors.DarkRed);
  Check(side.wallStops!=null&&side.wallStops[0].Color.B>side.wallStops[0].Color.R&&mainView.wallStops[0].Color.R>mainView.wallStops[0].Color.B,"each dock takes its own screen's colour");
  Check(WallInk(Colors.White,.2,100,255).R<=52&&WallInk(Colors.Yellow,.52,100,255).R<=133,"surface stays dark under white text");
  bool motion=d.motion;d.motion=false;ApplyWall(side,Colors.ForestGreen);PumpUntil(()=>side.wallStops[0].Color.G>side.wallStops[0].Color.B,500);Check(side.wallStops[0].Color.G>side.wallStops[0].Color.B,"colour follows a new wallpaper");d.motion=motion;
  d.dockColor="#112233";BuildDock();Check(side.wallStops==null,"hand-picked dock colour wins");d.dockColor=color;d.wallTint=false;BuildDock();Check(mainView.wallStops==null,"wallpaper colour can be turned off");
  d.wallTint=true;side.wall=mainView.wall=null;BuildDock();
  Check(SamePlayer("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify","Spotify")&&SamePlayer("Spotify.exe","Spotify")&&SamePlayer("chrome.exe","chrome")&&SamePlayer("MSEdge","msedge")&&!SamePlayer("Spotify.exe","chrome")&&!SamePlayer("","chrome")&&SamePlayer("308046B0AF4A39CB","firefox")&&!SamePlayer("308046B0AF4A39CB","Spotify"),"wheel matches only the playing app");
  Check(Math.Abs(NextLevel(.5f,1)-.55f)<.001&&Math.Abs(NextLevel(.04f,-1)-.02f)<.001&&NextLevel(.98f,2)==1&&NextLevel(.01f,-3)==0,"volume steps and limits");
  if(side.dockMusic!=null){
   var wheel=new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,120){RoutedEvent=UIElement.MouseWheelEvent};
   side.dockMusic.RaiseEvent(wheel);Check(wheel.Handled&&volumeText!=null&&volumeText.Text!="","wheel on the music box shows volume");volumeTip.IsOpen=false;
  }
 }
 void ScreenChecks(){
  var side=new DockView{device="TEST",monitor="TEST",bounds=new System.Drawing.Rectangle(-1440,0,1440,900),area=new Rect(-1440,0,1440,900)};
  UpdateWindows(wins,true);mainView.dock.UpdateLayout();PositionDock();
  var keep=wins;int before=mainView.groups.Count;double home=mainView.dock.Left;
  sideViews.Add(side);
  try{
   Within(side,OpenDock);UpdateWindows(keep,true);Each(()=>{dock.Show();dock.UpdateLayout();PositionOne();});
   Check(side.dock!=mainView.dock&&side.groups.Count==before&&mainView.groups.Count==before,"second screen has its own full dock");
   Check(side.dock.Left>=-1440&&side.dock.Left+side.dock.ActualWidth<=0&&side.dock.Top<900&&Math.Abs(mainView.dock.Left-home)<1,"docks stay on their own screens side "+side.dock.Left+"+"+side.dock.ActualWidth+" top "+side.dock.Top+" main "+home+">"+mainView.dock.Left);
   IntPtr reply;SendMessageTimeout(new WindowInteropHelper(side.dock).Handle,0x84,IntPtr.Zero,IntPtr.Zero,2,500,out reply);
   Check(view==side,"pointer selects second dock");
   Check(PopupX(400)==-920,"popup centered on negative screen");anchor=-1400;Check(PopupX(400)==-1435,"popup clamped to second screen");
   Go(3);UpdateLayout();Check(panelView==side&&Left>=-1440&&Left+ActualWidth<=0,"tool panel opens on second screen");
   Aim(mainView);Center();Check(view==mainView&&Left+ActualWidth<=0,"open panel does not jump between screens");Fold();
   Aim(side);AppMenu();board.UpdateLayout();Check(board.Left>=-1440&&board.Left+board.ActualWidth<=0,"application grid on second screen");board.Hide();
   Search();Check(finder.Left>=-1440&&finder.Left+finder.ActualWidth<=0,"search on second screen");finder.Hide();
   if(mainView.smallPlayer!=null){
    string song=music.title;music.title="İki ekran";RefreshMusic();
    Check(mainView.smallPlayer.title.Text=="İki ekran"&&side.smallPlayer.title.Text=="İki ekran","both docks follow the player");music.title=song;RefreshMusic();
   }
   string key=side.groups[0].key;unread[key]="#25D366";BadgeAll(key);
   Func<DockView,int> marks=v=>((Grid)v.groups[0].tile.Child).Children.Count;
   Check(marks(mainView)==3&&marks(side)==3,"badge on both docks");
   Within(side,()=>ReadBadge(groups[0]));Check(marks(mainView)==2&&marks(side)==2,"badge cleared on both docks");
   d.dockScale=50;BuildDock();side.dock.UpdateLayout();double small=side.dock.ActualHeight;d.dockScale=130;BuildDock();side.dock.UpdateLayout();
   Check(side.dock.ActualHeight>small&&side.dock.ActualWidth<=1440,"scale applies to second dock");d.dockScale=80;
   var screensBefore=d.screens;d.screens=new Dictionary<string,ScreenLook>{{"TEST",new ScreenLook{scale=60}}};BuildDock();
   Check(side.clockHost==null&&side.dockMusic!=null&&side.groups.Any(g=>g.tile!=null)&&mainView.groups.Any(g=>g.tile!=null)&&side.look!=null&&mainView.look==null,"own layout keeps only music and apps on second dock");
   Check(!side.sequence.Contains("trash")&&Within2(side,()=>DockScale)==.6&&Within2(mainView,()=>DockScale)==.8,"own scale for second dock");
   Within(side,()=>ScaleHere=70);Check(d.dockScale==80&&d.screens["TEST"].scale==70,"resizing second dock leaves the main one alone");
   d.screens["TEST"].parts.Clear();BuildDock();side.dock.UpdateLayout();Check(side.dockMusic==null&&side.dock.ActualWidth>20,"empty second layout keeps the start button");
   string packed=Snapshot(d);d.screens=new Dictionary<string,ScreenLook>();LoadLayout(packed);Check(d.screens["TEST"].scale==70,"saved layout includes screens");
   var older=json.Deserialize<Dictionary<string,object>>(packed);older.Remove("screens");LoadLayout(json.Serialize(older));Check(d.screens.ContainsKey("TEST"),"older saved layout keeps screen settings");
   d.screens=screensBefore;BuildDock();Check(side.look==null,"second dock returns to shared layout");
   Check(F.Screen.AllScreens.Select(s=>MonitorId(s.DeviceName)).Distinct().Count()==F.Screen.AllScreens.Length,"every monitor has its own identity");
   WallChecks(side);
   side.full=true;Within(side,PositionOne);Check(side.dock.Opacity==0&&mainView.dock.Opacity==1,"fullscreen hides only its own dock");
   side.full=false;d.noDock.Add("TEST");Dock();Check(side.dock==null&&mainView.dock!=null&&mainView.dock.IsVisible,"dock can be turned off on one screen");
   Within(side,PositionOne);UpdateWindows(keep,true);Overview();Check(stages.Count==2&&stages.Any(s=>s.v==side),"open windows screen works without a dock");CloseStages(false);
   d.noDock.Clear();Dock();Check(side.dock!=null,"dock returns to the screen");
  }finally{sideViews.Remove(side);current=panelView=null;side.dock.Close();BuildDock();PositionDock();}
 }
}
