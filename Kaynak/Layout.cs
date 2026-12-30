using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
partial class Kavis {
 bool dockPress;
 double PopupX(double width){return Math.Max(area.Left+5,Math.Min(area.Right-width-5,(double.IsNaN(anchor)?area.Left+area.Width/2:anchor)-width/2));}
 void DismissCompanions(){
  if(player!=null&&player.IsVisible&&!dialog)player.Hide();
  if(finder!=null&&finder.IsVisible)finder.Hide();
  if(board!=null&&board.IsVisible)board.Hide();
 }
 static int DragSize(int start,double movement){
  return Math.Max(32,Math.Min(72,start+(int)Math.Round(movement/2)));
 }
 bool resizing;
 int originY,originSize;
 double gripScale=1;
 void ApplyDrag(int screenY){
  int next=DragScale(originSize,(originY-screenY)/gripScale);
  if(ScaleHere==next)return;
  ScaleHere=next;BuildDock();
 }
 void FinishDrag(Window w){
  if(!resizing)return;
  resizing=false;w.Cursor=null;w.ForceCursor=false;
  if(w.IsMouseCaptured)w.ReleaseMouseCapture();
  Save();if(prefs!=null&&prefs.IsVisible&&section==1)PaintPrefs();
 }
 Border Divider(){
  gripCount++;
  var mark=Line(d.size*.84);
  var grip=new Border{Child=mark,Background=Brushes.Transparent,Cursor=Cursors.SizeNS,ToolTip="Dock boyutu • Yukarı veya aşağı sürükle"};
  grip.MouseEnter+=delegate{mark.Background=B("#9BFFFFFF");};
  grip.MouseLeave+=delegate{mark.Background=B("#27FFFFFF");};
  grip.PreviewMouseLeftButtonDown+=(o,e)=>{
   if(dock==null||!dock.CaptureMouse())return;
   e.Handled=true;resizing=true;ClosePreview();originY=System.Windows.Forms.Cursor.Position.Y;originSize=ScaleHere;
   gripScale=PresentationSource.FromVisual(dock).CompositionTarget.TransformToDevice.M22;
   dock.Cursor=Cursors.SizeNS;dock.ForceCursor=true;
  };
  return grip;
 }
 void InstallClicks(Window w){
  w.LostMouseCapture+=delegate{if(resizing&&!w.IsMouseCaptured)FinishDrag(w);};
  w.PreviewMouseMove+=(o,e)=>{if(resizing){if(e.LeftButton==MouseButtonState.Released)FinishDrag(w);else ApplyDrag(System.Windows.Forms.Cursor.Position.Y);e.Handled=true;}};
  w.PreviewMouseLeftButtonDown+=delegate{PressDown();};
  w.PreviewMouseLeftButtonUp+=(o,e)=>{
   if(resizing){ApplyDrag(System.Windows.Forms.Cursor.Position.Y);FinishDrag(w);e.Handled=true;return;}
   anchor=w.Left+e.GetPosition(w).X;PressUp();
   Dispatcher.BeginInvoke(new Action(()=>{dockPress=false;pressKey=null;}),DispatcherPriority.Input);
  };
 }
 double ReservedHeight(){
  if(dock==null)return 0;
  return Math.Max(1,dock.ActualHeight-(DoubleRow?2:Headroom)+d.gap+d.pad);
 }
 static int ReserveTop(int bottom,int edge,int height,bool hidden){
  return hidden?Math.Min(edge,bottom-height):edge-height;
 }
 string[] clockNames={"Dot Matrix","Sade","İnce","Kalın","Analog","Tarihli","İki satır","Neon","Flip","LCD"};
 static string[] fonts={"Segoe UI","Consolas","Bahnschrift"};
 double clockWidth{get{return d.clockFace==4?52:d.clockFace==5?205:d.second?152:115;}}
 class Dial:FrameworkElement{
  public DateTime now;public Brush ink;public bool seconds;
  protected override void OnRender(DrawingContext dc){
   dc.PushTransform(new TranslateTransform(21,21));dc.DrawEllipse(B("#14192B"),new Pen(ink,1),new Point(),20,20);
   for(int i=0;i<12;i++){dc.PushTransform(new RotateTransform(30*i));dc.DrawLine(new Pen(ink,1),new Point(0,-17),new Point(0,-15));dc.Pop();}
   Action<double,int,Brush,double> hand=(angle,len,col,size)=>{dc.PushTransform(new RotateTransform(angle));dc.DrawLine(new Pen(col,size),new Point(),new Point(0,-len));dc.Pop();};
   hand(now.TimeOfDay.TotalHours*30,9,ink,2);hand(now.TimeOfDay.TotalMinutes*6,15,ink,1.5);if(seconds)hand(now.Second*6,15,B("#FF818D"),1);dc.Pop();
  }
 }
 FrameworkElement ClockDesign(int style){
  var dt=DateTime.Now;string str=dt.ToString((d.clock24?"HH":"hh")+(d.second?":mm:ss":":mm"));
  string color=d.clockColor;
  if(style==0){var dd=new Dots{foreground=B(color),Width=d.second?148:104,Height=28,VerticalAlignment=VerticalAlignment.Center};dd.Set(str);return dd;}
  if(style==4)return new Dial{Width=42,Height=42,now=dt,seconds=d.second,ink=B(color),HorizontalAlignment=HorizontalAlignment.Center};
  if(style==8){
   var p=Row();foreach(char ch in str){
    var face=Txt(ch.ToString(),21,color,true);face.TextAlignment=TextAlignment.Center;if(ch==':')face.FontSize=13;
    var tile=Box(face,ch==':'?"#01000000":"#343847",5,1);tile.Width=ch==':'?10:19;tile.Margin=new Thickness(1);p.Children.Add(tile);
   }return p;
  }
  var t=Txt(str,style==6?18:style==5?21:26,style==9?"#B8FFAB":color,style==3);
  t.FontFamily=new FontFamily(style==9?"Consolas":fonts[d.clockFont]);t.HorizontalAlignment=HorizontalAlignment.Center;
  if(style==2)t.FontWeight=FontWeights.Light;
  if(style==7)t.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=C(color),ShadowDepth=0,BlurRadius=10};
  var date=Txt(dt.ToString(d.datePattern,tr),12,"#AFBFD6");date.HorizontalAlignment=HorizontalAlignment.Center;
  if(style==6)return Col(t,date);
  if(style==5)return Row(t,T("   "+date.Text,12,soft));
  return t;
 }
 void PaintClock(){
  if(clockHost==null)return;
  string key=DateTime.Now.ToString(d.second?"yyyyMMddHHmmss":"yyyyMMddHHmm");
  if(oldClock==key)return;var item=ClockDesign(d.clockFace);
  clockHost.Child=new Viewbox{Child=item,StretchDirection=StretchDirection.DownOnly};
  if(oldClock!=""&&d.clockFace==8&&d.motion){var rot=new ScaleTransform(1,.2);item.RenderTransformOrigin=new Point(.5,.5);item.RenderTransform=rot;rot.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(220)));}
  oldClock=key;
 }
 void Deck(Border panel){
  plates.Add(panel);panel.CornerRadius=new CornerRadius(d.radius);
  if(d.glass){
   var bg=Fade("#A85D7595","#B324304F",82);bg.GradientStops.Add(new GradientStop(C("#633F5677"),.46));bg.GradientStops.Add(new GradientStop(C("#81485D85"),.85));panel.Background=bg;
   panel.BorderBrush=Fade("#DAFFFFFF","#456D88AC",47);
  }
  if(!String.IsNullOrEmpty(d.dockColor))try{panel.Background=Fade(d.dockColor,d.glass?"#77182236":"#EF141821",85);}catch{}
  WallDeck(panel);
  var surfaceBrush=panel.Background.Clone();surfaceBrush.Opacity=Math.Max(.1,Math.Min(1,d.surfaceOpacity/100d));panel.Background=surfaceBrush;
  if(WallOn&&view.wall.HasValue)view.wallStops=((LinearGradientBrush)surfaceBrush).GradientStops;
  var stops=view.wallStops;
  panel.MouseMove+=(o,e)=>{
   if(!d.cursorGlow||hiddenFull)return;
   double x=Math.Max(0,Math.Min(1,e.GetPosition(panel).X/Math.Max(1,panel.ActualWidth)));
   var brush=new RadialGradientBrush(C("#BF7C90C2"),stops!=null?stops[1].Color:C(d.glass?"#AF354360":"#EA242634")){Center=new Point(x,.45),GradientOrigin=new Point(x,.45),RadiusX=Math.Min(.5,154/panel.ActualWidth),RadiusY=1.3};brush.Opacity=surfaceBrush.Opacity;panel.Background=brush;
  };
  var original=panel.Background;panel.MouseLeave+=delegate{panel.Background=original;};
  if(d.neon&&!hiddenFull){
   var brush=new LinearGradientBrush(C("#4E8FB1FF"),C("#4E8FB1FF"),0);
   var pulse=new GradientStop(C("#FF5EFFF1"),0);var twin=new GradientStop(C("#FFFF77C3"),.15);
   brush.GradientStops.Add(pulse);brush.GradientStops.Add(twin);panel.BorderBrush=brush;
   foreach(var stop in new[]{pulse,twin})stop.BeginAnimation(GradientStop.OffsetProperty,new DoubleAnimation(stop.Offset,stop.Offset+.85,TimeSpan.FromSeconds(3)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});
  }
 }
 void AccentDeck(){
  if(!hiddenFull&&d.albumGlow)foreach(var p in plates){
   var fx=p.Effect as System.Windows.Media.Effects.DropShadowEffect;
   if(fx==null)p.Effect=fx=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=14,ShadowDepth=0,Opacity=.76};
   fx.Color=C(tint);
  }
 }
 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ShellImage{[PreserveSig]int GetImage(long size,int flags,out IntPtr bitmap);}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int SHCreateItemFromParsingName(string path,IntPtr bind,ref Guid id,[MarshalAs(UnmanagedType.Interface)]out ShellImage image);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr h);
 // Bazı Store uygulamalarının exe dosyasında simge yoktur. Gerçek simge paketten, "ad_yayıncı!uygulama" kimliğiyle okunur.
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int ExtractIconEx(string file,int index,IntPtr large,IntPtr small,int count);
 static string StoreEntry(string manifest,string exe){
  try{
   var apps=System.Xml.Linq.XDocument.Parse(manifest).Descendants().Where(x=>x.Name.LocalName=="Application"&&x.Attribute("Id")!=null).ToList();
   var hit=apps.FirstOrDefault(x=>x.Attribute("Executable")!=null&&String.Equals(x.Attribute("Executable").Value.Replace('/','\\'),exe,StringComparison.OrdinalIgnoreCase))??apps.FirstOrDefault();
   return hit==null?null:hit.Attribute("Id").Value;
  }catch{return null;}
 }
 static string StoreId(string path){
  try{
   const string home=@"\WindowsApps\";int at=path.IndexOf(home,StringComparison.OrdinalIgnoreCase);if(at<0)return null;
   int start=at+home.Length,end=path.IndexOf('\\',start);if(end<0)return null;
   var part=path.Substring(start,end-start).Split('_');if(part.Length!=5||ExtractIconEx(path,-1,IntPtr.Zero,IntPtr.Zero,0)!=0)return null;
   string id=StoreEntry(System.IO.File.ReadAllText(System.IO.Path.Combine(path.Substring(0,end),"AppxManifest.xml")),path.Substring(end+1));
   return id==null?null:part[0]+"_"+part[4]+"!"+id;
  }catch{return null;}
 }
 static ImageSource Sharp(string path,int px){
  string store=StoreId(path);if(store!=null){var own=Sharp(store,px);if(own!=null)return own;}
  ShellImage item=null;IntPtr handle=IntPtr.Zero;
  try{
   Guid id=typeof(ShellImage).GUID;
   if(SHCreateItemFromParsingName(System.IO.Path.IsPathRooted(path)?path:@"shell:AppsFolder\"+path,IntPtr.Zero,ref id,out item)!=0)return null;
   if(item.GetImage(((long)px<<32)|(uint)px,5,out handle)!=0||handle==IntPtr.Zero)return null;
   var img=Imaging.CreateBitmapSourceFromHBitmap(handle,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(px,px));img.Freeze();return img;
  }catch{return null;}finally{if(handle!=IntPtr.Zero)DeleteObject(handle);if(item!=null)Marshal.ReleaseComObject(item);}
 }
}
