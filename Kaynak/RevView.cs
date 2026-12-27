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

partial class Kavis {
 Window wheel;
 DispatcherTimer wheelTick;
 RevPage currentRing;
 Stack<RevPage> ringTrail=new Stack<RevPage>();
 System.Drawing.Point revOrigin,lastPointer;
 IntPtr revOwner;
 double hub,radius,band,scaleRev,stageSize;
 int selectedRev=-2,rotationRev;
 bool revPreview;
 bool holdingRev,keyboardRev,movedRev;
 DateTime openedRev;
 Canvas revDial,revStage;
 TextBlock revCaption,revSub;
 Border revHub;
 readonly List<FrameworkElement> revFaces=new List<FrameworkElement>();
 readonly List<string> revTones=new List<string>();
 static int ModRev(int n,int count){return (n%count+count)%count;}
 static int Sector(double x,double y,int count,int rotation){
  return ModRev((int)Math.Floor(Math.Atan2(x,-y)*count/(2*Math.PI)+.5)-rotation,count);
 }
 static Point PolarRev(double c,double r,double deg){
  double a=deg*Math.PI/180;return new Point(c+Math.Sin(a)*r,c-Math.Cos(a)*r);
 }
 static Geometry SliceRev(double center,double inner,double outer,double deg,double half){
  var path=new StreamGeometry();var outerSize=new Size(outer,outer);var innerSize=new Size(inner,inner);
  using(var g=path.Open()){
   g.BeginFigure(PolarRev(center,outer,deg-half),true,true);
   g.ArcTo(PolarRev(center,outer,deg+half),outerSize,0,false,SweepDirection.Clockwise,true,true);
   g.LineTo(PolarRev(center,inner,deg+half),true,true);
   g.ArcTo(PolarRev(center,inner,deg-half),innerSize,0,false,SweepDirection.Counterclockwise,true,true);
  }
  path.Freeze();return path;
 }
 static ImageSource UserPicture(string file){
  if(String.IsNullOrWhiteSpace(file)||!File.Exists(file))return null;
  try{
   using(var stream=File.OpenRead(file)){
    var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=96;bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();return bmp;
   }
  }catch{return null;}
 }
 static string RevGlyph(RevStep a){
  if(a.type==0)return "\uE710";if(a.type==6)return "\uE76C";if(a.type==7)return "\uE768";if(a.type==4)return "\uE765";if(a.type==3)return "\uE774";if(a.type==8)return "\uE823";
  if(a.type==2)return "\uE8B7";
  switch(a.target){
   case "Revolver ayarları":case "Ayarlar":return "\uE713";case "Ekran alıntısı":return "\uE8C8";case "Denetim":return "\uE9E9";
   case "Arama":return "\uE721";case "Müzik ışıkları":return "\uE945";case "Sessize al / aç":return "\uE74F";case "Notlar":return "\uE70F";
   case "Kapat":return "\uE711";case "Geri":return "\uE72B";case "Takvim":return "\uE787";case "Dosya rafı":case "Dosya Gezgini":return "\uE8B7";
   case "Hesap makinesi":return "\uE8EF";case "Temizle":return "\uE894";case "Oynat / duraklat":return "\uE768";
   case "Studio Light değiştir":case "Studio Light aç":case "Studio Light kapat":return "\uE706";
  }
  return "\uECAA";
 }
 static ImageSource ReadRevArt(string path,string icon,int kind){
  var img=UserPicture(icon);
  if(img==null&&(kind==1||kind==2)&&!String.IsNullOrWhiteSpace(path))try{img=SystemIcon(path,96);}catch{}
  return img;
 }
 // Decode file and shell icons off the input path. Abandon stale rings on close.
 async void FillRevArt(Canvas stage,RevPage page){
  try{
   int count=revFaces.Count;
   for(int i=0;i<count;i++){
    if(stage!=revStage||closing)return;
    var a=page.slots[i];if(a.type!=1&&a.type!=2&&String.IsNullOrEmpty(a.icon))continue;
    string path=a.target,icon=a.icon;int kind=a.type;
    var img=await Task.Run(()=>ReadRevArt(path,icon,kind));
    if(stage!=revStage||closing)return;
    if(img==null)continue;
    var view=new Image{Source=img,Width=rev.size*.8,Height=rev.size*.8};
    RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.HighQuality);((Border)revFaces[i]).Child=view;
    if(rev.glow&&img is BitmapSource)revTones[i]=Vivid((BitmapSource)img);
    if(selectedRev==i){HighlightRev(i,true);HubFocus(i);}
   }
  }catch(Exception ex){Fault(ex);}
 }
 FrameworkElement RevArt(RevStep a,double size,out string tone,bool placeholder=false){
  tone=rev.color;
  var img=placeholder?null:ReadRevArt(a.target,a.icon,a.type);
  if(img==null&&a.type==4&&a.key!=0){var key=KeyInterop.KeyFromVirtualKey((int)a.key).ToString();
   if(key=="Delete")key="Del";if(key=="Space")key="␣";
   var t=Txt(key,Math.Max(10,size*(key.Length==1?.69:.36)),rev.color,true);t.TextAlignment=TextAlignment.Center;t.TextTrimming=TextTrimming.CharacterEllipsis;return t;}
  if(img==null)return Symbol(RevGlyph(a),size*.79,a.type==0?"#65718A":rev.color);
  try{tone=Vivid((BitmapSource)img);}catch{}
  var view=new Image{Source=img,Width=size,Height=size,Stretch=Stretch.Uniform};
  RenderOptions.SetBitmapScalingMode(view,BitmapScalingMode.HighQuality);return view;
 }
 void TriggerRev(System.Drawing.Point pt,IntPtr foreground,bool keyboard){
  if(recordRev!=null||closing||!rev.enabled||!revArmed&&!revRegistered||editing||dialog)return;
  if(wheel!=null){CloseRev();return;}
  int pid;GetWindowThreadProcessId(foreground,out pid);
  string name=Path.GetFileName(ImagePath(pid));
  ShowRev(ChoosePage(name),pt,foreground,!rev.sticky,keyboard);
 }
 void ShowRev(RevPage profile,System.Drawing.Point pt,IntPtr foreground,bool hold,bool keyboard,bool previewOnly=false){
  CloseRev();revPreview=previewOnly;revRun++;revOrigin=lastPointer=pt;revOwner=foreground;holdingRev=hold;keyboardRev=keyboard;movedRev=false;
  currentRing=profile;ringTrail.Clear();
  wheel=new Window();StyleWindow(wheel);wheel.Title="Kavis Revolver";wheel.ShowActivated=false;Inactive(wheel);
  wheel.PreviewMouseLeftButtonDown+=(o,e)=>{e.Handled=true;var pos=F.Cursor.Position;if(!WheelInside(pos)){CloseRev();return;}if(!holdingRev){pressing=true;wheel.CaptureMouse();int id=HitRev(pos,false);MarkRev(id);if(id>=0)HighlightRev(id,true);}};
  wheel.PreviewMouseLeftButtonUp+=(o,e)=>{if(pressing&&wheel==o){e.Handled=true;pressing=false;wheel.ReleaseMouseCapture();CommitRev(F.Cursor.Position,false);}};
  wheel.PreviewMouseRightButtonDown+=(o,e)=>{e.Handled=true;BackRev();};
  wheel.MouseWheel+=(o,e)=>{e.Handled=true;SpinRev(e.Delta>0?-1:1);};
  DrawWheel();wheel.Show();wheel.UpdateLayout();revVisible=true;openedRev=DateTime.UtcNow;
  if(testing)return;
  wheelTick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
  wheelTick.Tick+=delegate{
   if(wheel==null)return;
   if(GetAsyncKeyState(27)<0||closing||(!holdingRev&&GetForegroundWindow()!=revOwner&&revOwner!=IntPtr.Zero)){CloseRev();return;}
   var pointer=F.Cursor.Position;
   if(pointer!=lastPointer){
    lastPointer=pointer;
    if(Math.Abs(pointer.X-revOrigin.X)+Math.Abs(pointer.Y-revOrigin.Y)>5)movedRev=true;
    if(movedRev)MarkRev(HitRev(pointer,holdingRev));
   }
   if(rev.chain&&!pressing&&selectedRev>=0&&currentRing.slots[selectedRev].type==6&&DateTime.UtcNow>=subAt){CommitRev(pointer,false);return;}
   if(holdingRev&&keyboardRev&&GetAsyncKeyState((int)rev.key)>=0)ReleaseRev(pointer);
   if(holdingRev&&(DateTime.UtcNow-openedRev).TotalSeconds>45)CloseRev();
  };wheelTick.Start();
 }
 void DrawWheel(){
  var settings=rev;int count=currentRing.count;
  int all=count*(currentRing.dual?2:1);
  radius=Math.Max(55+settings.size*.64+settings.gap,(settings.size+16)/(2*Math.Sin(Math.PI/count)));
  band=settings.size+19;hub=Math.Max(42,Math.Min(62,radius-band*.54-6));
  double outer=radius+(currentRing.dual?band:0);
  stageSize=Math.Ceiling((outer+band*.58+14)*2);double mid=stageSize/2;
  var screen=F.Screen.FromPoint(revOrigin).WorkingArea;var dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
  scaleRev=Math.Min(dpi,(Math.Min(screen.Width,screen.Height)-8)/stageSize);
  double pixels=stageSize*scaleRev;
  wheel.Left=Math.Round(Math.Max(screen.Left,Math.Min(screen.Right-pixels,revOrigin.X-pixels/2))/dpi);
  wheel.Top=Math.Round(Math.Max(screen.Top,Math.Min(screen.Bottom-pixels,revOrigin.Y-pixels/2))/dpi);
  var stage=revStage=new Canvas{Width=stageSize,Height=stageSize,Background=Brushes.Transparent};
  var dial=revDial=new Canvas{Width=stageSize,Height=stageSize,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform()};
  stage.Children.Add(dial);rotationRev=0;revFaces.Clear();revTones.Clear();
  var bg=settings.style==0?Fade("#DC495267","#E91C2234",68):settings.style==1?Fade("#FF323744","#FF20232E",65):settings.style==2?Fade("#FF050505","#FF000000",0):Fade("#00000000","#00000000",0);
  if(settings.style>=4&&settings.style<7)bg=Fade("#71435672","#BD0E111D",80);
  if(settings.style==0){
   bg.GradientStops.Add(new GradientStop(C("#9E626E88"),.19));
   bg.GradientStops.Add(new GradientStop(C("#A02A344A"),.27));
   bg.GradientStops.Add(new GradientStop(C("#BE39445B"),.85));
  }
  bg.Opacity=settings.opacity/100d;
  for(int i=0;i<all;i++){
   double deg=i%count*360d/count,dist=radius+(i/count)*band;
   if(settings.wedge&&settings.style!=3&&settings.style<7){
    dial.Children.Add(new System.Windows.Shapes.Path{Data=SliceRev(mid,dist-band*.48,dist+band*.48,deg,180d/count-.8),Fill=bg,Stroke=B(settings.style==0?"#46FFFFFF":"#1FFFFFFF"),StrokeThickness=1});
   }
   var a=currentRing.slots[i];string tone;var art=RevArt(a,settings.size*.8,out tone,true);
   var p=PolarRev(mid,dist,deg);double w=settings.size+9;
   var button=new Border{Width=w,Height=w,CornerRadius=new CornerRadius(w*.36),Child=art,RenderTransformOrigin=new Point(.5,.5),BorderThickness=new Thickness(1),Opacity=a.type==0?.48:1};
   art.VerticalAlignment=VerticalAlignment.Center;art.HorizontalAlignment=HorizontalAlignment.Center;
   var trans=new TransformGroup();trans.Children.Add(new RotateTransform());trans.Children.Add(new ScaleTransform());trans.Children.Add(new TranslateTransform());button.RenderTransform=trans;
   if(!settings.wedge&&settings.style!=3){button.Background=bg;button.BorderBrush=B("#3BFFFFFF");}
   PolishButton(button,false);Canvas.SetLeft(button,p.X-w/2);Canvas.SetTop(button,p.Y-w/2);dial.Children.Add(button);revFaces.Add(button);revTones.Add(tone);
  }
  revCaption=Txt(currentRing.name,13,white,true);revCaption.TextWrapping=TextWrapping.Wrap;revCaption.MaxHeight=36;revCaption.TextAlignment=TextAlignment.Center;revCaption.Width=hub*2-14;revCaption.TextTrimming=TextTrimming.CharacterEllipsis;
  revSub=Txt("REVOLVER",10,settings.color,true);revSub.TextAlignment=TextAlignment.Center;revSub.MaxWidth=hub*2-12;
  revIcon=new Border{HorizontalAlignment=HorizontalAlignment.Center};var center=Col(revIcon,revSub,revCaption);center.VerticalAlignment=VerticalAlignment.Center;
  revHub=new Border{Child=center,Width=hub*2,Height=hub*2,Background=bg,BorderBrush=B("#54FFFFFF"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(hub)};
  Canvas.SetLeft(revHub,mid-hub);Canvas.SetTop(revHub,mid-hub);stage.Children.Add(revHub);PointerRing(mid);
  selectedRev=-2;
  var host=new Viewbox{Width=pixels/dpi,Height=pixels/dpi,Child=stage};
  wheel.Content=host;FillRevArt(stage,currentRing);
  if(settings.animation){
   var time=TimeSpan.FromMilliseconds(settings.speed);
   var easing=new CubicEase{EasingMode=EasingMode.EaseOut};
   stage.RenderTransformOrigin=new Point(.5,.5);var trans=new TransformGroup();var grow=new ScaleTransform();var turn=new RotateTransform();
   trans.Children.Add(grow);trans.Children.Add(turn);stage.RenderTransform=trans;
   var anim=new DoubleAnimation(.27,1,time){EasingFunction=easing};
   grow.BeginAnimation(ScaleTransform.ScaleXProperty,anim);grow.BeginAnimation(ScaleTransform.ScaleYProperty,anim);turn.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(-32,0,time){EasingFunction=easing});stage.BeginAnimation(OpacityProperty,new DoubleAnimation(.1,1,time));
  }
 }
 Vector DeltaRev(System.Drawing.Point pt){
  var dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
  return new Vector((pt.X-wheel.Left*dpi)/scaleRev-stageSize/2,(pt.Y-wheel.Top*dpi)/scaleRev-stageSize/2);
 }
 bool WheelInside(System.Drawing.Point pt){return wheel!=null&&DeltaRev(pt).Length<=stageSize/2;}
 int HitRev(System.Drawing.Point pt,bool fling){
  var v=DeltaRev(pt);
  if(fling&&v.Length>stageSize/2)v=new Vector(pt.X-revOrigin.X,pt.Y-revOrigin.Y);
  if(v.Length<hub)return -1;
  if(!fling&&v.Length>stageSize/2)return -2;
  int ring=currentRing.dual&&v.Length>radius+band*.5?1:0;
  int id=Sector(v.X,v.Y,currentRing.count,rotationRev);
  if(!rev.magnet&&!fling&&!rev.wedge){
   var point=PolarRev(0,radius+ring*band,(id+rotationRev)*360d/currentRing.count);
   if((new Point(v.X,v.Y)-point).Length>(rev.size+9)*.5)return -2;
  }
  return ring*currentRing.count+id;
 }
 void MarkRev(int id){
  if(wheel==null||selectedRev==id)return;
  if(selectedRev>=0)HighlightRev(selectedRev,false);
  selectedRev=id;subAt=DateTime.UtcNow.AddMilliseconds(440);ShiftPeers(id);HubFocus(id);
  if(id>=0)HighlightRev(id,true);
  var a=id<0?currentRing.center:currentRing.slots[id];
  revCaption.Text=id==-2?currentRing.name:RevName(a);
  revSub.Text=id==-2?"REVOLVER":id==-1?"MERKEZ":(id+1).ToString("00")+"  /  "+revKinds[Math.Min(8,Math.Max(0,a.type))];
  revHub.BorderBrush=B(id==-1?rev.color:"#54FFFFFF");
 }
 void HighlightRev(int id,bool active){
  var face=revFaces[id];var transform=(ScaleTransform)((TransformGroup)face.RenderTransform).Children[1];
  var size=new DoubleAnimation(active?(pressing?.91:1.16):1,TimeSpan.FromMilliseconds(rev.animation?85:0));
  transform.BeginAnimation(ScaleTransform.ScaleXProperty,size);transform.BeginAnimation(ScaleTransform.ScaleYProperty,size);
  face.Effect=active&&rev.glow?new System.Windows.Media.Effects.DropShadowEffect{Color=C(revTones[id]),BlurRadius=24,ShadowDepth=0,Opacity=.95}:null;
  if(!active&&rev.style==9)PolishButton((Border)face,false);Panel.SetZIndex(face,active?2:1);
 }
 void SpinRev(int by){
  if(wheel==null)return;
  int old=selectedRev,count=currentRing.count;rotationRev-=by;
  double angle=rotationRev*360d/count;var time=TimeSpan.FromMilliseconds(rev.animation?Math.Min(145,rev.speed):0);
  ((RotateTransform)revDial.RenderTransform).BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(angle,time));
  foreach(var face in revFaces)((RotateTransform)((TransformGroup)face.RenderTransform).Children[0]).BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(-angle,time));
  MarkRev(old<0?ModRev(-rotationRev,count):old/count*count+ModRev(old+by,count));
 }
 void ReleaseRev(System.Drawing.Point pt){if(wheel!=null&&holdingRev)CommitRev(pt,true);}
 void CommitRev(System.Drawing.Point pt,bool flick){
  int id=selectedRev>=0&&pt==lastPointer?selectedRev:HitRev(pt,flick);
  if(flick&&selectedRev<0&&Math.Abs(pt.X-revOrigin.X)+Math.Abs(pt.Y-revOrigin.Y)<6)id=-1;
  if(id==-2){CloseRev();return;}
  var action=id<0?currentRing.center:currentRing.slots[id];
  if(action.type==6){
   var sub=rev.pages.Find(x=>x.id==action.target);
   if(sub!=null&&ringTrail.Count<12){ringTrail.Push(currentRing);currentRing=sub;holdingRev=false;DrawWheel();return;}
  }
  if(action.type==5&&action.target=="Geri"){BackRev();return;}
  var owner=revOwner;CloseRev();
  if(!revPreview&&action.type!=0&&action.type!=6)ExecuteRev(action,owner);
 }
 void BackRev(){
  if(ringTrail.Count==0){CloseRev();return;}
  currentRing=ringTrail.Pop();holdingRev=false;DrawWheel();
 }
 void CloseRev(){
  revVisible=false;if(wheelTick!=null){wheelTick.Stop();wheelTick=null;}
  var old=wheel;wheel=null;if(old!=null){if(pressing)old.ReleaseMouseCapture();Retract(old);}revIcon=needle=null;pressing=false;
  revDial=revStage=null;revHub=null;revCaption=revSub=null;currentRing=null;
  revFaces.Clear();revTones.Clear();ringTrail.Clear();
 }
}