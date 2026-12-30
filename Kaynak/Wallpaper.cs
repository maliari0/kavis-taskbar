using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Brush=System.Windows.Media.Brush;
using Media=System.Windows.Media;
// Dock rengi duvar kâğıdını izler. Hareketli duvar kâğıtları (Wallpaper Engine) dahil masaüstü katmanından okunur,
// üstteki pencereler rengi etkilemez. Görüntü yalnızca bellekte kısa süre durur.
partial class Kavis {
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,int flags);
 DispatcherTimer wallTimer;bool readingWall;
 static IntPtr WallWindow(){
  IntPtr shell=FindWindow("Progman",null),layer=FindWindowEx(shell,IntPtr.Zero,"WorkerW",null);
  if(layer!=IntPtr.Zero&&IsWindowVisible(layer))return layer;
  // Windows 11 24H2 öncesinde katman, masaüstü simgelerini taşıyan pencerenin arkasındaki WorkerW'dir.
  IntPtr top=IntPtr.Zero;
  EnumWindows((h,x)=>{if(FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null)!=IntPtr.Zero)top=FindWindowEx(IntPtr.Zero,h,"WorkerW",null);return true;},IntPtr.Zero);
  return top!=IntPtr.Zero&&IsWindowVisible(top)?top:shell;
 }
 static Media.Color?[] ReadWall(Rectangle[] screens){
  var h=WallWindow();R r;
  if(h!=IntPtr.Zero&&GetWindowRect(h,out r)&&r.r-r.l>0&&r.b-r.t>0)
   using(var shot=new Bitmap(r.r-r.l,r.b-r.t,PixelFormat.Format32bppRgb)){
    bool ok;using(var g=Graphics.FromImage(shot)){var dc=g.GetHdc();try{ok=PrintWindow(h,dc,2);}finally{g.ReleaseHdc(dc);}}
    if(ok){
     var found=screens.Select(s=>{s.Offset(-r.l,-r.t);return Tone(shot,s);}).ToArray();
     if(found.Any(x=>x.HasValue))return found;
    }
   }
  string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Windows\Themes\TranscodedWallpaper");
  if(File.Exists(file))using(var stream=new MemoryStream(File.ReadAllBytes(file)))using(var img=new Bitmap(stream)){
   var tone=Tone(img,new Rectangle(0,0,img.Width,img.Height));return screens.Select(s=>tone).ToArray();
  }
  return new Media.Color?[screens.Length];
 }
 // En çok yer kaplayan canlı renk ailesi. Resim tamamen siyahsa null, griyse gri döner.
 static Media.Color? Tone(Bitmap img,Rectangle part){
  part.Intersect(new Rectangle(0,0,img.Width,img.Height));if(part.Width<2||part.Height<2)return null;
  var weight=new double[13];var sum=new double[13,3];double light=0;int count=0;
  var bits=img.LockBits(part,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
  try{
   for(int y=0;y<54;y++)for(int x=0;x<96;x++){
    int c=Marshal.ReadInt32(bits.Scan0,part.Height*y/54*bits.Stride+part.Width*x/96*4);
    double r=c>>16&255,g=c>>8&255,b=c&255,max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),span=max-min;
    light+=max;count++;
    double hue=span==0?0:max==r?((g-b)/span+6)%6:max==g?(b-r)/span+2:(r-g)/span+4;
    bool gray=max==0||span/max<.12||max<22;
    int bin=gray?12:(int)(hue*2)%12;double w=gray?max*.0002:span/max*max/255;
    weight[bin]+=w;sum[bin,0]+=r*w;sum[bin,1]+=g*w;sum[bin,2]+=b*w;
   }
  }finally{img.UnlockBits(bits);}
  if(light/count<1.5)return null;
  int best=0;for(int i=1;i<13;i++)if(weight[i]>weight[best])best=i;
  return Media.Color.FromRgb((byte)(sum[best,0]/weight[best]),(byte)(sum[best,1]/weight[best]),(byte)(sum[best,2]/weight[best]));
 }
 bool WallOn{get{return d.wallTint&&String.IsNullOrEmpty(d.dockColor);}}
 // Beyaz yazılar okunur kalsın diye parlaklık sabitlenir, ton duvar kâğıdından gelir.
 static Media.Color WallInk(Media.Color tone,double light,int power,byte alpha){
  // Koyu ve soluk resimlerde de renk seçilsin diye doygunluk biraz artırılır. Gri, gri kalır.
  double peak=Math.Max(tone.R,Math.Max(tone.G,tone.B));Func<byte,byte> rich=x=>(byte)Math.Max(0,peak-(peak-x)*1.45);
  tone=Media.Color.FromRgb(rich(tone.R),rich(tone.G),rich(tone.B));
  double max=Math.Max(1.0,Math.Max(tone.R,Math.Max(tone.G,tone.B))),k=light*255/max;
  var c=Blend(C("#3A3D4A"),Media.Color.FromRgb((byte)Math.Min(255,tone.R*k),(byte)Math.Min(255,tone.G*k),(byte)Math.Min(255,tone.B*k)),Math.Max(0,Math.Min(100,power))/100d);
  if(light<.25)c=Blend(Media.Colors.Black,c,power<100?.45+power*.0055:1);
  c.A=alpha;return c;
 }
 Media.Color[] WallPair(Media.Color tone){
  byte high=(byte)(d.glass?168:d.clear?176:232),low=(byte)(d.glass?150:d.clear?190:246);
  return new[]{WallInk(tone,.52,d.wallPower,high),WallInk(tone,.2,d.wallPower,low)};
 }
 void WallDeck(System.Windows.Controls.Border panel){
  view.wallStops=null;if(!WallOn||!view.wall.HasValue)return;
  var pair=WallPair(view.wall.Value);
  var brush=new Media.LinearGradientBrush(pair[0],pair[1],82);brush.GradientStops[1].Offset=1;
  panel.Background=brush;
 }
 void ApplyWall(DockView v,Media.Color? tone){
  if(!tone.HasValue)return;var t=tone.Value;
  if(v.wall.HasValue){var o=v.wall.Value;if(Math.Abs(o.R-t.R)+Math.Abs(o.G-t.G)+Math.Abs(o.B-t.B)<24)return;}
  bool first=!v.wall.HasValue||v.wallStops==null;v.wall=t;
  Within(v,()=>{
   if(first){if(dock!=null&&!editing&&!resizing)BuildOne();return;}
   var pair=WallPair(t);
   for(int i=0;i<2;i++)v.wallStops[i].BeginAnimation(Media.GradientStop.ColorProperty,new ColorAnimation(pair[i],TimeSpan.FromMilliseconds(d.motion?1600:0)));
  });
 }
 async void PollWall(){
  if(testing||closing||readingWall||!WallOn||hiddenFull||!AnyDock)return;
  readingWall=true;
  try{
   var views=Views.Where(v=>v.bounds.Width>0).ToArray();var areas=views.Select(v=>v.bounds).ToArray();
   var tones=await Task.Run(()=>ReadWall(areas));if(closing)return;
   for(int i=0;i<views.Length;i++)if(Views.Contains(views[i]))ApplyWall(views[i],tones[i]);
  }catch{}finally{readingWall=false;}
 }
 void WatchWall(){
  if(testing)return;
  if(wallTimer==null){wallTimer=new DispatcherTimer(DispatcherPriority.Background);wallTimer.Tick+=delegate{if(closing){wallTimer.Stop();return;}wallTimer.Interval=TimeSpan.FromSeconds(20);PollWall();};}
  wallTimer.Stop();if(!WallOn)return;
  wallTimer.Interval=TimeSpan.FromSeconds(1.2);wallTimer.Start();
 }
}
