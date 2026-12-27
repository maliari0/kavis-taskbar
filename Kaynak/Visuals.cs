using System;
using System.Windows;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.IO;
using System.Threading.Tasks;
using Windows.Media.Control;
using Windows.Foundation;
using F=System.Windows.Forms;
using Rect=System.Windows.Rect;
using Size=System.Windows.Size;
using Point=System.Windows.Point;
partial class Kavis {
 [ThreadStatic]static System.Collections.Generic.Dictionary<string,Color> parsed;
 static Color C(string hex){
  if(parsed==null)parsed=new System.Collections.Generic.Dictionary<string,Color>();Color col;
  if(parsed.TryGetValue(hex,out col))return col;
  if(parsed.Count>=160)parsed.Clear();return parsed[hex]=(Color)ColorConverter.ConvertFromString(hex);
 }
 static LinearGradientBrush Fade(string a,string b,double angle=90){
  return new LinearGradientBrush(C(a),C(b),angle);
 }
 static Border Glass(UIElement child,double radius=22,double pad=8,string a="#E3363944",string b="#F31B1D25"){
  var z=Box(child,panel,radius,pad);z.Background=Fade(a,b,82);
  z.BorderBrush=Fade("#51FFFFFF","#1CFFFFFF");z.BorderThickness=new Thickness(1);return z;
 }
 static TextBlock Symbol(string s,double size=16,string color=white){
  var t=T(s,size,color);t.FontFamily=new FontFamily("Segoe MDL2 Assets");t.FontWeight=FontWeights.Normal;
  t.TextAlignment=TextAlignment.Center;t.HorizontalAlignment=HorizontalAlignment.Center;t.Margin=new Thickness(0);return t;
 }
 static StackPanel Col(params UIElement[] items){var p=new StackPanel{VerticalAlignment=VerticalAlignment.Center};foreach(var i in items)p.Children.Add(i);return p;}
 static T Tip<T>(T x,string hint) where T:FrameworkElement{if(hint!=null){x.ToolTip=hint;ToolTipService.SetInitialShowDelay(x,500);}return x;}
 Border Tap(UIElement child,Action click,string hint=null,string bg="#01FFFFFF",double radius=12,double pad=5){
  var b=Box(child,bg,radius,pad);b.Cursor=Cursors.Hand;
  b.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Safe(click);};
  b.MouseEnter+=delegate{b.Opacity=.76;};b.MouseLeave+=delegate{b.Opacity=1;};
  return Tip(b,hint);
 }
 Border Circle(string glyph,Action click,string hint,double size=31,string bg="#22FFFFFF",double font=14,string color=white){
  var b=Tap(Symbol(glyph,font,color),click,hint,bg,40,0);b.Width=b.Height=size;return b;
 }
 static Border Line(double h=91){return new Border{Background=B("#27FFFFFF"),Width=1,Height=h,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,10,0)};}
 static Border Meter(double val,double w,string color,double height=4){
  var r=new Border{Background=B(color),Width=Math.Max(0,Math.Min(1,val))*w,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(5)};
  return new Border{Child=r,Width=w,Background=B("#35FFFFFF"),Height=height,CornerRadius=new CornerRadius(5),Margin=new Thickness(5,4,5,4)};
 }
 static Grid Ring(double val,double size,string label,string color){
  var g=new Grid{Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
  double a=size/2,r=a-3,theta=Math.Max(.0001,Math.Min(.99999,val))*2*Math.PI;
  g.Children.Add(new Ellipse{Stroke=B("#26FFFFFF"),StrokeThickness=5,Margin=new Thickness(.5)});
  var fig=new PathFigure{StartPoint=new Point(a,3)};
  fig.Segments.Add(new ArcSegment(new Point(a+r*Math.Sin(theta),a-r*Math.Cos(theta)),new Size(r,r),0,val>.5,SweepDirection.Clockwise,true));
  g.Children.Add(new System.Windows.Shapes.Path{Data=new PathGeometry(new[]{fig}),Stroke=B(color),StrokeThickness=5,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round});
  var t=T(label,size*.235);t.Margin=new Thickness(0);t.HorizontalAlignment=HorizontalAlignment.Center;g.Children.Add(t);return g;
 }
 static readonly string[] digits={"0E11111111110E","040C040404040E","0E11010204081F","1E01010E01011E","02060A121F0202","1F10101E01011E","0E10101E11110E","1F010204080808","0E11110E11110E","0E11110F01010E","00000400040000"};
 class Dots:FrameworkElement {public Brush foreground=Brushes.White;
  string value="";public void Set(string next){if(value!=next){value=next;InvalidateVisual();}}
  protected override void OnRender(DrawingContext dc){
   double step=ActualWidth/(value.Length>5?40:26);var off=B("#13FFFFFF");
   for(int k=0,x=0;k<value.Length;k++){
    int n=value[k]==':'?10:value[k]-'0';if(n<0||n>10)continue;
    for(int j=0;j<7;j++){
     var mask=Convert.ToInt32(digits[n].Substring(j*2,2),16);
     for(int i=n==10?2:0;i<(n==10?3:5);i++){
      bool on=(mask&(16>>i))!=0;
      dc.DrawEllipse(on?foreground:off,null,new Point((x+i+(n==10?-1.5:.5))*step,(j+.5)*step),step*.392,step*.392);
     }
    }x+=n==10?2:6;
   }
  }
 }
 static Border Art(double size,string glyph,string a,string b,string iconColor=white){
  var z=Glass(Symbol(glyph,size*.54,iconColor),size*.24,0,a,b);z.Height=z.Width=size;z.Margin=new Thickness(0);return z;
 }
 static Border Album(double size,ImageSource image){
  var z=Art(size,"\uE8D6","#FC89AB","#713EC2");if(image==null){
   var g=new Grid{Clip=new RectangleGeometry(new Rect(0,0,size-2,size-2),size*.18,size*.18)};
   var grad=Fade("#523391","#F78776");grad.GradientStops.Add(new GradientStop(C("#AC467F"),.46));grad.GradientStops.Add(new GradientStop(C("#FFB97E"),.78));z.Background=grad;
   g.Children.Add(new Ellipse{Width=size*.34,Height=size*.34,Fill=B("#FFF2B7"),VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,size*.17)});
   var hills=new System.Windows.Shapes.Path{Fill=B("#783566"),Data=Geometry.Parse("M0,75 L22,53 44,74 70,65 84,49 100,60 100,100 0,100 Z"),Stretch=Stretch.Fill,VerticalAlignment=VerticalAlignment.Bottom,Height=size*.35};
   g.Children.Add(hills);
   g.Children.Add(new System.Windows.Shapes.Path{Fill=B("#35234E"),Data=Geometry.Parse("M0,60 L18,76 32,70 53,81 79,60 100,76 100,100 0,100 Z"),Stretch=Stretch.Fill,VerticalAlignment=VerticalAlignment.Bottom,Height=size*.24});
   var mark=Symbol("\uE8D6",size*.18);mark.HorizontalAlignment=HorizontalAlignment.Right;mark.VerticalAlignment=VerticalAlignment.Bottom;mark.Margin=new Thickness(0,0,size*.08,size*.08);g.Children.Add(mark);z.Child=g;
  }else{z.Background=new ImageBrush(image){Stretch=Stretch.UniformToFill};z.Child=null;}return z;
 }
 class Track {
  public string title="",artist="",source="",id="",color="#9BCAFF";
  public string[] choices=new string[0];
  public bool playing,seek;public double progress,duration,position,start,speed=1;
  public DateTime moment;public ImageSource cover;
  public GlobalSystemMediaTransportControlsSession session;
 }
 Track music=new Track();
 GlobalSystemMediaTransportControlsSessionManager manager;
 bool pending;
 DateTime retryMedia;
 static async Task AwaitOp(IAsyncInfo op){
  for(int i=0;op.Status==AsyncStatus.Started;i++){if(i>100){op.Cancel();throw new TimeoutException();}await Task.Delay(25);}
 }
 async Task<Track> ReadTrack(){
  if(manager==null){var request=GlobalSystemMediaTransportControlsSessionManager.RequestAsync();await AwaitOp(request);manager=request.GetResults();}
  var sessions=manager.GetSessions().ToArray();
  var names=sessions.Select(o=>o.SourceAppUserModelId).ToArray();
  var s=d.autoSource?manager.GetCurrentSession():sessions.FirstOrDefault(o=>o.SourceAppUserModelId==d.preferredSource);
  if(s==null)return new Track{choices=names};
  var info=s.GetPlaybackInfo();
  var x=new Track{playing=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,session=s,source=s.SourceAppUserModelId,choices=names,seek=info.Controls.IsPlaybackPositionEnabled};
  try{x.speed=info.PlaybackRate??1;if(x.speed<=0)x.speed=1;}catch{}
  try{
   var p=s.GetTimelineProperties();x.start=p.StartTime.TotalSeconds;x.duration=(p.EndTime-p.StartTime).TotalSeconds;
   double elapsed=(DateTimeOffset.Now-p.LastUpdatedTime).TotalSeconds;
   if(elapsed<0||elapsed>86400)elapsed=0;
   x.position=(p.Position-p.StartTime).TotalSeconds+(x.playing?elapsed*x.speed:0);
   x.moment=DateTime.UtcNow;
   if(x.duration>0)x.progress=Math.Max(0,Math.Min(1,x.position/x.duration));
  }catch{}
  try{var read=s.TryGetMediaPropertiesAsync();await AwaitOp(read);var meta=read.GetResults();x.title=meta.Title??"";x.artist=meta.Artist??"";
  x.id=x.source+"|"+x.artist+"|"+x.title;
  if(!d.artwork)return x;if(x.id==music.id&&music.cover!=null){x.cover=music.cover;x.color=music.color;}
  else if(meta.Thumbnail!=null)try{
   var load=meta.Thumbnail.OpenReadAsync();await AwaitOp(load);
   using(var stream=load.GetResults()){
    if(stream.Size>0&&stream.Size<=8000000)using(var reader=new Windows.Storage.Streams.DataReader(stream)){
     var request=reader.LoadAsync((uint)stream.Size);await AwaitOp(request);
     var bytes=new byte[request.GetResults()];reader.ReadBytes(bytes);
     using(var ms=new MemoryStream(bytes)){var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelWidth=200;img.StreamSource=ms;img.EndInit();img.Freeze();x.cover=img;x.color=Palette(img);}
    }
   }
  }catch{}
  }catch{}
  return x;
 }
 async void PollMedia(){
  if(pending||DateTime.Now<retryMedia||testing||sending||DateTime.UtcNow<protect)return;int stamp=mediaStamp;pending=true;
  try{
   var next=await Task.Run(()=>ReadTrack());if(closing||stamp!=mediaStamp||sending)return;
   mediaIssue="";music=next;retryMedia=DateTime.Now.AddMilliseconds(650);tint=music.color;
   RefreshMusic();RefreshPanel();SyncLyrics(false);
  }catch(Exception ex){
   manager=null;
   mediaIssue=ex is UnauthorizedAccessException?"Medya erişimi yok":"Oynatıcıya ulaşılamadı";
   retryMedia=DateTime.Now.AddSeconds(ex is UnauthorizedAccessException?20:4);
   if(!closing){music=new Track();RefreshMusic();RefreshPanel();SyncLyrics(false);}
  }
  finally{pending=false;}
 }
 Border dockMusic;
 [StructLayout(LayoutKind.Sequential)]struct Mem {public uint size,used;public ulong a,b,c,d,e,f,g;}
 [DllImport("kernel32")]static extern bool GlobalMemoryStatusEx(ref Mem m);
 [DllImport("kernel32")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 long oldIdle,oldAll;int cpu=-1,ram;
 void MeasureSystem(){
  long idle,k,u;
  if(GetSystemTimes(out idle,out k,out u)){
   long all=k+u;if(oldAll!=0&&all>oldAll)cpu=(int)Math.Max(0,Math.Min(100,100-100*(idle-oldIdle)/(all-oldAll)));oldIdle=idle;oldAll=all;
  }
  var m=new Mem{size=(uint)Marshal.SizeOf(typeof(Mem))};if(GlobalMemoryStatusEx(ref m))ram=(int)m.used;
 }
 UIElement Stats(){
  Func<int,string,string,UIElement> part=(value,label,color)=>{
   var bars=Row();for(int j=0;j<10;j++)bars.Children.Add(new Border{Width=5,Height=5,CornerRadius=new CornerRadius(1.5),Margin=new Thickness(1),Background=B(j*10<value?color:"#21FFFFFF")});
   var name=T("● "+label,11,color);var val=T(value<0?"–":value+"%",16);name.Margin=val.Margin=new Thickness(4,0,4,1);return Col(name,val,bars);
  };
  return Row(part(cpu,"CPU","#69CFFF"),part(ram,"RAM","#AD94FF"));
 }
}
