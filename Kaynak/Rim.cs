using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;
partial class Kavis {
 static string[] shows={"İpek","Kutup ışığı","Spektrum","Yörünge","Dalga","Prizma","Kanatlar","Köşeler","Yıldız tozu","Plak"};
 static string[] notes={"Dört kenarda ince bir dalga","Yumuşak ışık perdeleri","Ses şeritleri","Ritimle dönen kuyruk","Üst kenarda vokal dalgası","Kırılan renkler","Üstte çift kanat","Köşe vurguları","Kenardan saçılan parıltı","Albüm rengiyle plak izleri"};
 static string[][] schemes={new[]{"#22E6FF","#8064FF","#FE56C5"},new[]{"#63FDBA","#00B7FD","#635CFF"},new[]{"#FFE088","#FF665A","#EE3C94"},new[]{"#E2C7FF","#AC87FF","#2CBFFD"}};
 static Color Blend(Color a,Color b,double t){return Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));}
 static Brush Ink(Color c,double v){c.A=(byte)(Math.Max(0,Math.Min(1,v))*255);var b=new SolidColorBrush(c);b.Freeze();return b;}

 sealed class PaintKit {
  public readonly StreamGeometry[] curves=new StreamGeometry[12];
  public readonly Pen[] pens=new Pen[24];
  public readonly RectangleGeometry clip=new RectangleGeometry(),cut=new RectangleGeometry();
  public CombinedGeometry clipped;
  public readonly TranslateTransform shift=new TranslateTransform();
  public readonly RotateTransform rotation=new RotateTransform();
  public readonly Dictionary<Color,RadialGradientBrush> fog=new Dictionary<Color,RadialGradientBrush>();
  public readonly Dictionary<Color,SolidColorBrush> solids=new Dictionary<Color,SolidColorBrush>();
  public readonly LinearGradientBrush trail=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute};
  public readonly LinearGradientBrush orbit=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute,SpreadMethod=GradientSpreadMethod.Repeat};
  public Brush scheme,halo,line,mist,lamp;Color lastA,lastB,lastC,lastLamp;bool fade;int softness;
  public PaintKit(){for(int i=0;i<12;i++){curves[i]=new StreamGeometry();pens[i*2]=new Pen();pens[i*2+1]=new Pen();}}
  public Pen Stroke(int index,Brush brush,double width){
   var p=pens[index];if(p.Brush!=brush)p.Brush=brush;if(p.Thickness!=width)p.Thickness=width;return p;
  }
  public Brush Solid(Color color,double alpha){
   color.A=(byte)(Math.Round(64*Math.Min(1,Math.Max(0,alpha)))*255/64);
   SolidColorBrush b;if(!solids.TryGetValue(color,out b)){if(solids.Count>=1024)solids.Clear();b=new SolidColorBrush(color);b.Freeze();solids[color]=b;}return b;
  }
  public Brush Smoke(Color color,int soft){
   if(softness!=soft){fog.Clear();softness=soft;}
   RadialGradientBrush b;if(!fog.TryGetValue(color,out b)){
    if(fog.Count>128)fog.Clear();
    b=new RadialGradientBrush(color,Color.FromArgb(0,color.R,color.G,color.B));
    b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(120-.65*soft),color.R,color.G,color.B),.48));b.Freeze();fog[color]=b;
   }return b;
  }
  public readonly FogField cloud=new FogField(8,4);public bool fogged;
  public Brush Lamp(Color col,bool soft){
   if(lamp==null||lastLamp!=col||fade!=soft){
    var b=new LinearGradientBrush(col,Color.FromArgb(0,col.R,col.G,col.B),90);b.GradientStops.Add(new GradientStop(col,soft?.24:.94));b.Freeze();lamp=b;lastLamp=col;fade=soft;
   }return lamp;
  }
  public Brush Palette(Color a,Color b,Color c){
   if(scheme==null||a!=lastA||b!=lastB||c!=lastC){
    var linear=new LinearGradientBrush(a,c,0);linear.GradientStops.Add(new GradientStop(b,.5));linear.Freeze();scheme=linear;halo=linear.Clone();line=linear.Clone();
    mist=new LinearGradientBrush(b,Color.FromArgb(0,b.R,b.G,b.B),90);
    lastA=a;lastB=b;lastC=c;
    var stops=orbit.GradientStops;stops.Clear();
    stops.Add(new GradientStop(Color.FromArgb(0,a.R,a.G,a.B),0));stops.Add(new GradientStop(a,.16));stops.Add(new GradientStop(c,.225));stops.Add(new GradientStop(Color.FromArgb(0,c.R,c.G,c.B),.25));
   }return scheme;
  }
  public Brush Sweep(Color c,double head,double span){
   var stops=trail.GradientStops;if(stops.Count==0||stops[1].Color!=c){
    stops.Clear();var blank=Color.FromArgb(0,c.R,c.G,c.B);
    stops.Add(new GradientStop(blank,0));stops.Add(new GradientStop(c,.94));stops.Add(new GradientStop(blank,1));
   }
   trail.StartPoint=new Point(head-span,0);trail.EndPoint=new Point(head,0);return trail;
  }
 }
 class Rim:FrameworkElement{
  readonly PaintKit kit=new PaintKit();
  public Kavis app;public int side;public double length,offset,perimeter,depth;
  public Rim(){RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.LowQuality);}
  public void Attach(Window w){kit.cloud.Attach(w);}
  protected override void OnRender(DrawingContext g){
   kit.fogged=false;kit.shift.X=side==1||side==2?ActualWidth:0;kit.shift.Y=side>=2?ActualHeight:0;kit.rotation.Angle=90*side;
   g.PushTransform(kit.shift);g.PushTransform(kit.rotation);
   app.PaintRim(g,side,length,depth,offset,perimeter,app.d.show,false,kit);
   g.Pop();g.Pop();if(!kit.fogged)kit.cloud.Blank();
  }
 }
 readonly List<Window> rims=new List<Window>();
 bool rimPrimary=true;bool lampFull;bool studio;double bass,vocals,treble,kick,turn;
 DateTime alertStart=DateTime.MinValue;
 string alertHue="#3BE27C";
 double AlertAge{get{return (DateTime.UtcNow-alertStart).TotalSeconds/1.85;}}
 bool AlertActive{get{return AlertAge<1;}}
 static Color Kelvin(int kelvin){
  if(kelvin<4200)return Blend(C("#FF9736"),C("#FFD8AE"),Math.Max(0,(kelvin-2200)/2000d));
  return Blend(C("#FFD8AE"),C("#FFFDFB"),Math.Min(1,(kelvin-4200)/2300d));
 }
 static Rect DockCut(double width,double height,double x,double y,double w,double h){return new Rect(width-x-w,height-y-h,w,h);}
 void PaintRim(DrawingContext g,int edge,double length,double depth,double offset,double total,int mode,bool sample=false,PaintKit kit=null){
  if(kit==null)kit=new PaintKit();
  double bass=sample?.61:this.bass,vocals=sample?.68:this.vocals,treble=sample?.55:this.treble,kick=sample?.28:this.kick,turn=sample?9:this.turn;
  kit.clip.Rect=new Rect(0,0,length,depth);kit.cut.Rect=Rect.Empty;
  var dock=mainView.dock;if(edge==2&&!sample&&rimPrimary&&dock!=null&&dock.IsVisible&&!hiddenFull&&!mainView.collapsed){
   var surface=(FrameworkElement)dock.Content;
   var p=surface.TranslatePoint(new Point(),dock);
   double scale=surface.ActualWidth>0?(surface.TranslatePoint(new Point(surface.ActualWidth,0),dock).X-p.X)/surface.ActualWidth:1;
   kit.cut.Rect=DockCut(length,mainArea.Height,dock.Left+p.X,dock.Top+p.Y,surface.ActualWidth*scale,surface.ActualHeight*scale);
   kit.cut.RadiusX=kit.cut.RadiusY=d.radius*scale;
   if(kit.clipped==null)kit.clipped=new CombinedGeometry(GeometryCombineMode.Exclude,kit.clip,kit.cut);
   g.PushClip(kit.clipped);
  }else g.PushClip(kit.clip);
  if(!sample&&studio&&!lampFull&&(!d.lampTop||edge==0)){
   var col=d.lampColor==""?Kelvin(d.warmth):C(d.lampColor);double light=d.studioLevel*.01;
   if(edge==1)light*=d.rightLamp*.01;if(edge==3)light*=d.leftLamp*.01;
   var fill=kit.Lamp(col,d.lampSoft);g.PushOpacity(light);
   g.DrawRectangle(fill,null,new Rect(0,0,length,depth));g.Pop();
  }
  double energy=Math.Max(bass,Math.Max(vocals,treble));
  if((lights&&!hiddenFull||sample)&&mode!=6&&energy>.007&&(sample||(mode==4?edge==0:(d.edges&(1<<edge))!=0))){
   var pal=schemes[d.lightStyle];var a=C(pal[0]);var b=C(pal[1]);var c=C(pal[2]);
   if(mode==9){a=C(tint);b=Blend(a,Colors.White,.6);c=a;}
   double f=d.thickness/3d,amp=d.brightness*.01*Math.Min(1,energy*1.1+kick*.46);
   double band=Math.Min(depth,(17+26*bass+16*kick)*f);
   kit.Palette(a,b,c);
   double soft=d.softness*.01, fog=d.haze*.01, wire=d.stroke*.01;
   // Saydamlık fırçalara yazılır. Bütün kenarı kaplayan ayrı bir katman yalnızca çok parçalı stillerde açılır.
   double k=amp*Math.Sqrt(wire)*(1-.65*soft);bool misty=mode!=7&&mode!=3&&wire>0;double glow=Math.Min(1,.11+bass*.32+kick*.45);
   kit.cloud.Begin(length,depth,edge);if(!kit.cut.Rect.IsEmpty)kit.cloud.Cut(kit.cut.Rect,kit.cut.RadiusX);
   if(fog>0){
    int patches=Math.Max(6,(int)Math.Ceiling(length/125));
    for(int i=0;i<patches;i++){
     double t=(i+.5)/patches;
     if(mode==7&&t>.21&&t<.79)continue;
     double phase=turn*.48+i*2.33;
     double mask=1;
     if(mode==3){double trail=(turn*.03-(offset+t*length)/total+10000)%1;mask=Math.Max(.04,1-trail/.32);}
     if(mode==2)mask=.28+.72*(i%3==0?bass:i%3==1?vocals:treble);
     if(mode==4)mask=.2+.8*Math.Sin(Math.PI*t);
     if(mode==5)mask=.45+.55*Math.Abs(Math.Sin(phase));
     if(mode==8)mask=.45+.55*treble;
     if(mode==1)phase=turn*.38+i*.83;
     double y=1+Math.Sin(phase)*vocals*(mode==1?15:6);
     double radius=Math.Min(depth-2,(12+soft*51+14*bass+8*kick)*(.81+.18*Math.Sin(phase*1.4)));
     var col=t<.5?Blend(a,b,2*t):Blend(b,c,2*t-1);
     kit.cloud.Puff(col,t*length+Math.Sin(phase*.7)*27,y,length/patches*(1.04+soft*.62),radius,mask*fog*(.31+.46*bass+.17*kick+.06*Math.Cos(phase)),(120-.65*d.softness)/255);
    }
   }
   kit.cloud.Fade(amp);
   if(misty&&kit.cloud.Direct)kit.cloud.Strip(b,band,k*glow);
   kit.cloud.Draw(g);kit.fogged=true;
   bool layer=mode==1||mode==2||mode==3||mode==5||mode==9;if(layer){g.PushOpacity(k);k=1;}
   if(misty&&!kit.cloud.Direct){kit.mist.Opacity=k*glow;g.DrawRectangle(kit.mist,null,new Rect(0,0,length,band));}
   int n=(int)Math.Max(24,length/6);
   if(wire>0){if(mode==3){
    double start=(turn*.03%1-.24)*total-offset;
    kit.orbit.StartPoint=new Point(start,0);kit.orbit.EndPoint=new Point(start+total,0);
    double h=(2+kick*4)*f*wire;
    g.PushOpacity(.18);g.DrawRectangle(kit.orbit,null,new Rect(0,0,length,h+5));g.Pop();
    g.DrawRectangle(kit.orbit,null,new Rect(0,0,length,h));
   }else if(mode==7){
    double len=length*.168,height=(4+12*bass)*f*wire;
    for(int end=0;end<2;end++){
     double x=end==0?0:length,sign=end==0?1:-1;
     var curve=kit.curves[end];
     using(var ctx=curve.Open()){
      ctx.BeginFigure(new Point(x,0),true,true);ctx.LineTo(new Point(x,height),true,false);
      ctx.BezierTo(new Point(x+len*sign*.38,height),new Point(x+len*sign*.48,0),new Point(x+len*sign,0),true,true);
     }
     g.DrawGeometry(kit.Solid(end==0?a:c,.95*k),null,curve);
    }
   }else if(mode==2){
    for(int i=0;i<n;i++){
     double t=(i+.5)/n,x=t*length;var col=Blend(a,c,t);
     {
      double level=i%3==0?bass:i%3==1?vocals:treble;
      g.DrawRoundedRectangle(kit.Solid(col,.87),null,new Rect(x-1.75*wire,0,3.5*wire,2+band*level*(.55+.42*Math.Sin(t*45+turn*2))),1.7,1.7);
     }
    }
   }else{
    int layers=mode==1?6:mode==9||mode==5?3:1;
    for(int j=0;j<layers;j++){
     var path=kit.curves[j];
     using(var ctx=path.Open()){
      for(int i=0;i<=n;i++){
       double t=(double)i/n,phase=t*16+turn+j*.65;
       double y=(1.8+bass*1.5+kick*2)*f;
       if(mode==0)y+=vocals*f*(2+Math.Sin(phase)*2);
       if(mode==1)y+=band*(.1+.085*j)*(.85+.42*Math.Cos(phase*.55)+.2*Math.Cos(phase*1.8));
       if(mode==4)y+=Math.Sin(t*Math.PI)*vocals*band*(.54+.35*Math.Sin(phase*2.5)+.1*Math.Cos(phase*6));
       if(mode==5)y+=((.24+.21*Math.Cos((t*8+turn*.08+j*.14)*Math.PI*2))*band*vocals)+j*3;
       if(mode==9)y+=j*5+Math.Sin(phase)*vocals*1.6;
       var pt=new Point(length*t,y);
       if(i==0)ctx.BeginFigure(pt,false,false);else ctx.LineTo(pt,true,false);
      }
     }
     var tone=j==0?a:j==1?b:c;Brush wide=mode==5?kit.Solid(tone,.171*k):kit.halo,pen=mode==5?kit.Solid(tone,.85*k):kit.line;
     if(mode!=5){kit.halo.Opacity=(mode==1?.16:.19)*k;kit.line.Opacity=(mode==1?.4:layer?.94:.6)*k;}
     g.DrawGeometry(null,kit.Stroke(j*2,wide,(mode==1?10:5)*f+kick*6),path);
     g.DrawGeometry(null,kit.Stroke(j*2+1,pen,Math.Max(.2,wire*((mode==8?1.1:1.8)*f+kick*2))),path);
    }
   }
   }
   if(d.sparkles&&treble>.04)for(int j=0;j<(int)(length/(mode==8?9:53));j++){
    double q=(turn*.17+j*.754)%1,x=((j*.618+turn*.007)%1)*length,r=(.5+treble*1.8)*(1-q);
    if(mode==7&&x>length*.14&&x<length*.86)continue;
    g.DrawEllipse(kit.Solid(Blend(a,Colors.White,.75),treble*k),null,new Point(x,2+q*band*(mode==8?1:.65)),r,r);
   }
   if(layer)g.Pop();
  }
  double age=sample?2:AlertAge;
  if(age>=0&&age<1){
   var sweep=kit.Sweep(C(alertHue),age*1.28*total-offset,.28*total);
   g.PushOpacity(Math.Min(1,(1-age)*10));
   for(int j=1;j<=4;j++){g.PushOpacity(j==1?.95:.14);g.DrawRectangle(sweep,null,new Rect(0,0,length,j*j*3));g.Pop();}
   g.Pop();
  }
  g.Pop();
 }
 void CloseRims(){foreach(var w in rims)w.Close();rims.Clear();}
 void BuildRims(){
  bool lamp=studio&&(!hiddenFull||d.keepStudio);
  if(closing||(!lamp&&(hiddenFull||(!AlertActive&&(!lights||d.show==6))))){CloseRims();return;}
  if(rims.Count>0&&(rims[0].Content is Rim)==(lamp&&lampFull))CloseRims();
  double x=0,y=0,w=mainArea.Width,h=mainArea.Height;
  rimPrimary=true;
  if(lamp){
   if(monitor<0||monitor>=F.Screen.AllScreens.Length)monitor=0;
   rimPrimary=F.Screen.AllScreens[monitor].Primary;var b=F.Screen.AllScreens[monitor].Bounds;double dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
   x=b.X/dpi;y=b.Y/dpi;w=b.Width/dpi;h=b.Height/dpi;
   if(lampFull&&rims.Count==0){
    var screen=new Window();StyleWindow(screen);screen.Left=x;screen.Top=y;screen.ShowActivated=false;
    var fill=new Border{Background=Ink(d.lampColor==""?Kelvin(d.warmth):C(d.lampColor),d.studioLevel*.01),Width=w,Height=h};
    fill.Child=new TextBlock{Text="Kapatmak için tıkla",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(14),Foreground=Brushes.Black};
    fill.MouseLeftButtonUp+=delegate{studio=lampFull=false;UpdateLights();if(open)Draw();if(prefs!=null&&prefs.IsVisible&&section==8)PaintPrefs();};screen.Content=fill;screen.Show();rims.Add(screen);
    if(hiddenFull||!lights&&!AlertActive)return;
   }
  }
  double th=Math.Min(Math.Min(w,h)*.32,studio?d.lampWidth:Math.Max(92,32+14*d.thickness));
  double off=0;int kept=lamp&&lampFull?1:0;
  for(int i=0;i<4;i++){
   double len=i%2==0?w:h;
   double before=off;off+=len;
   if(lamp&&lampFull&&(hiddenFull||!lights&&!AlertActive))continue;
   bool musicEdge=lights&&!hiddenFull&&d.show!=6&&(d.show==4?i==0:(d.edges&(1<<i))!=0);
   bool lampEdge=lamp&&!lampFull&&(!d.lampTop||i==0);
   if(!musicEdge&&!lampEdge&&(!AlertActive||hiddenFull))continue;
   Window edge=null;Rim face=null;
   for(int j=kept;j<rims.Count;j++){
    var existing=rims[j].Content as Rim;
    if(existing!=null&&existing.side==i){edge=rims[j];face=existing;rims[j]=rims[kept];rims[kept]=edge;break;}
   }
   if(edge==null){
    face=new Rim{app=this,side=i,ClipToBounds=true};
    edge=new Window();StyleWindow(edge);edge.Background=null;edge.IsHitTestVisible=false;edge.ShowActivated=false;edge.Content=face;
    Inactive(edge);var handle=new WindowInteropHelper(edge).Handle;SetWindowLong(handle,-20,GetWindowLong(handle,-20)|32);
    if(!testing)face.Attach(edge);rims.Insert(kept,edge);
   }
   kept++;face.length=len;face.offset=before;face.depth=th;face.perimeter=2*(w+h);
   face.HorizontalAlignment=HorizontalAlignment.Left;face.VerticalAlignment=VerticalAlignment.Top;
   face.Width=i%2==0?w:th;face.Height=i%2==0?th:h;
   edge.Left=x+(i==1?w-th:0);edge.Top=y+(i==2?h-th:0);if(!edge.IsVisible)edge.Show();face.InvalidateVisual();
  }
  while(rims.Count>kept){rims[kept].Close();rims.RemoveAt(kept);
  }
 }
 void RedrawRims(){foreach(var w in rims)if(w.Content is Rim)((Rim)w.Content).InvalidateVisual();}
 void Signal(string color){if(shooting)return;
  if(closing||hiddenFull||d.quiet)return;
  if(AlertActive){if(hues.Count>=12)hues.Dequeue();hues.Enqueue(color);return;}
  alertHue=color;alertStart=DateTime.UtcNow;
  if(!testing){UpdateLights();if(signalTimer==null){signalTimer=new DispatcherTimer();signalTimer.Tick+=delegate{signalTimer.Stop();alertStart=DateTime.MinValue;if(hues.Count>0&&!hiddenFull&&!closing&&!d.quiet&&!shooting)Signal(hues.Dequeue());else{hues.Clear();UpdateLights();RedrawRims();}};}
   signalTimer.Stop();signalTimer.Interval=TimeSpan.FromMilliseconds(1880);signalTimer.Start();}
 }
 readonly Queue<string> hues=new Queue<string>();
 void SilenceAlerts(){
  HideBanner();ResetCrownEvents();hues.Clear();
  if(signalTimer!=null)signalTimer.Stop();
  alertStart=DateTime.MinValue;UpdateLights();RedrawRims();
 }
 DispatcherTimer signalTimer,resizeLamp;
 void ResizeStudio(){
  if(!studio)return;
  if(resizeLamp==null){resizeLamp=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(65)};resizeLamp.Tick+=delegate{resizeLamp.Stop();if(!closing&&studio)BuildRims();};}
  if(!resizeLamp.IsEnabled)resizeLamp.Start();
 }
 double beatFloor,oldBass;
 void FeedLevels(double lo,double mid,double hi){
  double gain=d.sensitivity/90d;
  lo=Math.Min(1,gain*lo);mid=Math.Min(1,gain*mid);hi=Math.Min(1,gain*hi);
  double impact=Math.Max(0,lo-oldBass)*3.4+Math.Max(0,lo-beatFloor)*.55;
  oldBass=lo;beatFloor+=.13*(lo-beatFloor);
  double smoothing=d.drift*.008;
  lo+=smoothing*(bass-lo);mid+=smoothing*(vocals-mid);hi+=smoothing*(treble-hi);
  kick=Math.Max(kick*.69,Math.Min(1,impact));
  bass=Math.Max(bass*.84,lo);vocals=Math.Max(vocals*.83,mid);treble=Math.Max(treble*.7,hi);
  turn+=(.045*bass+.12*vocals+.02*treble)*(1-smoothing*.77);
 }
 void PaintFrame(){
  if(hiddenFull||closing)return;
  double previous=Math.Max(bass,Math.Max(vocals,treble));if(lights)Peaks();
  if(AlertActive||lights&&Math.Max(previous,Math.Max(bass,Math.Max(vocals,treble)))>.007)RedrawRims();
 }
 void UpdateLights(){
  Each(()=>{if(lightButton!=null)lightButton.Background=lights?Fade("#B8367993","#C865328C",30):B("#382D3E6B");});
  if(glowTimer==null){glowTimer=new DispatcherTimer(DispatcherPriority.Background);glowTimer.Tick+=delegate{PaintFrame();};}
  glowTimer.Stop();
  if(lightWindow!=null&&(!lights||hiddenFull||closing||d.show!=6)){lightWindow.Close();lightWindow=null;halo=null;}
  if(hiddenFull||closing){if(signalTimer!=null)signalTimer.Stop();alertStart=DateTime.MinValue;hues.Clear();}
  if((!lights||hiddenFull||closing)&&!CrestAudio){
   AudioOff();beatFloor=oldBass=bass=vocals=treble=kick=0;
   if(meterDevice!=null){Marshal.ReleaseComObject(meterDevice);meterDevice=null;lastMeter=DateTime.MinValue;}
  }
  BuildRims();
  if(CrestAudio)AudioOn();
  if(hiddenFull||closing)return;
  if(lights&&d.show==6)ShowWings();
  if(lights)AudioOn();
  if(!testing&&(lights||AlertActive)){
   bool battery=F.SystemInformation.PowerStatus.PowerLineStatus==F.PowerLineStatus.Offline;
   glowTimer.Interval=TimeSpan.FromMilliseconds(battery?66:1000d/d.fps);glowTimer.Start();
  }
 }
}
