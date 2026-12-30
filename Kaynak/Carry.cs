using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using G=System.Drawing;
using F=System.Windows.Forms;
// Açık pencereler ekranında kartı diğer ekrana taşıma ve ekran köşesiyle açma.
partial class Kavis {
 [StructLayout(LayoutKind.Sequential)]struct WinSpot{public int size,flags,show;public int minX,minY,maxX,maxY;public R normal;}
 [DllImport("user32.dll",SetLastError=true)]static extern bool GetWindowPlacement(IntPtr h,ref WinSpot p);
 [DllImport("user32.dll",SetLastError=true)]static extern bool SetWindowPlacement(IntPtr h,ref WinSpot p);
 [DllImport("user32.dll",SetLastError=true)]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int t,int flags);

 StageCard carried;Stage carryFrom,carryTo;Window ghost;IntPtr ghostThumb;G.Point carryStart;bool carrying;DateTime stageHold;
 const int CarryStep=8;

 // Karta basınca başlar. Fare biraz ilerlemeden taşıma sayılmaz, tıklama eskisi gibi çalışır.
 void CarryReady(Stage s,StageCard c){
  CarryEnd();if(!StageOpen||stages.Count<2)return;
  carried=c;carryFrom=s;carryStart=F.Cursor.Position;c.face.CaptureMouse();
 }
 // Kapatma düğmesi kartı tutmaz, yoksa fare karta geçer ve düğme çalışmaz.
 static bool CarryGrip(DependencyObject close,DependencyObject at){
  for(;at!=null;at=at is System.Windows.Media.Visual?System.Windows.Media.VisualTreeHelper.GetParent(at):LogicalTreeHelper.GetParent(at))if(at==close)return false;
  return true;
 }
 void CarryMove(StageCard c){
  if(carried!=c)return;if(Mouse.LeftButton!=MouseButtonState.Pressed){CarryEnd();return;}
  var p=F.Cursor.Position;
  if(!carrying){
   if(Math.Abs(p.X-carryStart.X)<CarryStep&&Math.Abs(p.Y-carryStart.Y)<CarryStep)return;
   carrying=true;c.face.Opacity=.35;ShowGhost(c);
  }
  MoveGhost(p);CarryAim(StageAt(p));
 }
 Stage StageAt(G.Point p){return StageOpen?stages.FirstOrDefault(s=>s.v.bounds.Contains(p)):null;}
 void CarryAim(Stage s){
  if(s==carryFrom)s=null;if(s==carryTo)return;
  if(carryTo!=null)carryTo.edge.Visibility=Visibility.Collapsed;
  carryTo=s;if(s!=null)s.edge.Visibility=Visibility.Visible;
 }
 // true dönerse bırakma bir taşımaydı, kart açılmaz.
 bool CarryDrop(StageCard c){
  if(carried!=c||!carrying){CarryEnd();return false;}
  CarryAim(StageAt(F.Cursor.Position));var from=carryFrom;var to=carryTo;CarryEnd();
  if(to!=null&&!testing)Safe(()=>SendAcross(c.win.h,from.v.bounds,to.v.bounds));
  return true;
 }
 void CarryEnd(){
  var c=carried;carried=null;carrying=false;CarryAim(null);carryFrom=null;
  if(ghostThumb!=IntPtr.Zero){DwmUnregisterThumbnail(ghostThumb);ghostThumb=IntPtr.Zero;}
  if(ghost!=null){ghost.Close();ghost=null;}
  if(c!=null){c.face.Opacity=1;if(c.face.IsMouseCaptured)c.face.ReleaseMouseCapture();}
 }
 // Farenin yanında giden küçük canlı görüntü.
 void ShowGhost(StageCard c){
  if(testing)return;
  double k=Math.Min(300/c.size.Width,220/c.size.Height),w=Math.Max(120,c.size.Width*k),h=Math.Max(80,c.size.Height*k);bool live=!IsIconic(c.win.h);
  if(!live){w=200;h=125;}
  ghost=new Window{Title="Kavis • Taşınan pencere",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Topmost=true,Focusable=false,IsHitTestVisible=false,
   Background=B("#1B1F2C"),Width=w,Height=h,WindowStartupLocation=WindowStartupLocation.Manual,Left=-32000,Top=-32000};
  var icon=IconFor(c.win.path,c.win.h,48);if(icon!=null)ghost.Content=new Image{Source=icon,Width=40,Height=40};
  Inactive(ghost);ghost.Show();
  var host=new WindowInteropHelper(ghost).Handle;int round=2;DwmSetWindowAttribute(host,33,ref round,4);
  double dpi=DeviceScale();
  if(live&&DwmRegisterThumbnail(host,c.win.h,out ghostThumb)==0){
   var info=new ThumbInfo{flags=1|4|8|(c.cropped?2:0),visible=1,opacity=255,src=c.crop,dest=new R{l=0,t=0,r=(int)Math.Round(w*dpi),b=(int)Math.Round(h*dpi)}};DwmUpdateThumbnailProperties(ghostThumb,ref info);
  }else ghostThumb=IntPtr.Zero;
 }
 void MoveGhost(G.Point p){
  if(ghost!=null)SetWindowPos(new WindowInteropHelper(ghost).Handle,new IntPtr(-1),p.X+14,p.Y+14,0,0,1|0x10);
 }
 // Pencere yeni ekranda aynı orana gelir. Sığmıyorsa küçülür, eski ekranı kaplıyorsa yenisini de kaplar.
 // Diğer pencereler dock için ayrılan alanın dışında kalır.
 static G.Rectangle Across(G.Rectangle w,G.Rectangle a,G.Rectangle b,G.Rectangle roomA,G.Rectangle roomB){
  if(w.Contains(a))return b;
  a=roomA;b=roomB;
  int x=Math.Min(w.Width,b.Width),y=Math.Min(w.Height,b.Height);
  Func<int,int,int,int,int,int,int> place=(at,size,from,length,to,room)=>{
   double free=length-size,p=free<=0?0:Math.Max(0,Math.Min(1,(at-from)/free));return to+(int)Math.Round(p*room);
  };
  return new G.Rectangle(place(w.X,w.Width,a.X,a.Width,b.X,b.Width-x),place(w.Y,w.Height,a.Y,a.Height,b.Y,b.Height-y),x,y);
 }
 void SendAcross(IntPtr h,G.Rectangle a,G.Rectangle b){
  if(!IsWindow(h))return;
  Func<R,G.Rectangle> rect=r=>G.Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
  var roomA=F.Screen.FromRectangle(a).WorkingArea;var roomB=F.Screen.FromRectangle(b).WorkingArea;
  var p=new WinSpot();p.size=Marshal.SizeOf(typeof(WinSpot));if(!GetWindowPlacement(h,ref p))return;
  // Büyütülen pencere etkinleşir. O sırada bu ekran kapanmasın.
  stageHold=DateTime.UtcNow.AddMilliseconds(900);
  if(p.show==2||p.show==3){
   var n=Across(rect(p.normal),a,b,roomA,roomB);p.normal=new R{l=n.Left,t=n.Top,r=n.Right,b=n.Bottom};
   bool large=p.show==3;p.flags|=4;p.show=large?4:7;SetWindowPlacement(h,ref p);if(large)ShowWindowAsync(h,3);
  }else{
   R r;if(!GetWindowRect(h,out r))return;var n=Across(rect(r),a,b,roomA,roomB);SetWindowPos(h,IntPtr.Zero,n.X,n.Y,n.Width,n.Height,4|0x10|0x4000);
  }
  var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};int turn=0;
  wait.Tick+=delegate{
   if(!StageOpen||++turn>3){wait.Stop();return;}
   if(!carrying)SyncStages();if(!stages.Any(s=>s.w.IsActive))stages[0].w.Activate();
  };wait.Start();
 }

 // Ekran köşesi: 0 kapalı, 1 sol üst, 2 sağ üst.
 bool cornerUsed;int cornerTicks;
 // Yanında başka ekran olan köşe kullanılmaz: fare orada durmaz, ekranlar arasında geçerken istemeden açılırdı.
 static bool InCorner(G.Point p,IEnumerable<G.Rectangle> screens,int side,int reach){
  return screens.Any(s=>{
   int x=side==1?s.Left:s.Right-1,beyond=side==1?x-1:x+1;
   return !screens.Any(o=>o.Contains(beyond,s.Top))&&!screens.Any(o=>o.Contains(x,s.Top-1))&&s.Contains(p)&&Math.Abs(p.X-x)<=reach&&p.Y-s.Top<=reach;
  });
 }
 void WatchCorner(){
  if(d.corner==0||testing||editing)return;
  var p=F.Cursor.Position;var screens=F.Screen.AllScreens.Select(s=>s.Bounds).ToArray();
  if(cornerUsed){if(!InCorner(p,screens,d.corner,40))cornerUsed=false;return;}
  if(!InCorner(p,screens,d.corner,1)){cornerTicks=0;return;}
  if(++cornerTicks<2)return;cornerTicks=0;cornerUsed=true;
  if(F.Control.MouseButtons!=F.MouseButtons.None||FrontFull())return;
  // Windows, son girdiyi gönderen uygulamanın öne geçmesine izin verir. 0xE8 hiçbir şeye bağlı değildir.
  if(!StageOpen){var key=new[]{new Input{type=1,vk=0xE8},new Input{type=1,vk=0xE8,flags=2}};SendInput(2,key,40);}
  Safe(Overview);
 }

 void CarryChecks(){
  var label=new TextBlock();var button=new Border{Child=label};var card=new Border{Child=button};
  Check(!CarryGrip(button,label)&&!CarryGrip(button,button)&&CarryGrip(button,card),"close button does not drag the card");
  var a=new G.Rectangle(0,0,1920,1080);var b=new G.Rectangle(-1440,0,1440,900);
  Check(Across(a,a,b,a,b)==b&&Across(b,b,a,b,a)==a,"full window fills the other screen");
  var big=Across(new G.Rectangle(100,20,1800,1000),a,b,a,b);Check(b.Contains(big)&&big.Width==1440&&big.Height==900,"large window fits the other screen");
  Check(Across(new G.Rectangle(0,0,400,300),a,b,a,b)==new G.Rectangle(-1440,0,400,300)&&Across(new G.Rectangle(1520,780,400,300),a,b,a,b)==new G.Rectangle(-400,600,400,300),"window keeps its place on the other screen");
  Check(b.Contains(Across(new G.Rectangle(-50,-20,400,300),a,b,a,b)),"window partly outside lands inside");
  var free=new G.Rectangle(-1440,0,1440,827);Check(free.Contains(Across(new G.Rectangle(100,130,1390,815),a,b,new G.Rectangle(0,0,1920,1007),free)),"moved window stays above the dock");
  var both=new[]{a,b};
  Check(InCorner(new G.Point(-1440,0),both,1,1)&&!InCorner(new G.Point(0,0),both,1,1)&&InCorner(new G.Point(1919,0),both,2,1)&&!InCorner(new G.Point(-1,0),both,2,1),"only outer corners open the screen");
  Check(InCorner(new G.Point(0,0),new[]{a},1,1)&&!InCorner(new G.Point(30,0),new[]{a},1,1)&&new Data().corner==0,"single screen corner, off by default");
 }
}
