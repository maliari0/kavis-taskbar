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
 Window crown,shineWindow;Border crownBody;GlowSurface shine;
 bool notchOpen,notchFull,notchDemo;

 double notchPhase;long rocketClock,liveClock;
 int frameMs=33;
 // Follows the screen refresh while something moves; the timer only watches for sound at rest.
 bool smooth;long lastFrame,lastPeaks;
 static readonly int[] paceGap={38,22,11};
 void Smooth(bool on){
  if(on==smooth)return;smooth=on;
  if(on)CompositionTarget.Rendering+=FrameTick;else CompositionTarget.Rendering-=FrameTick;
 }
 void FrameTick(object s,EventArgs e){
  if(closing||testing||notchFrames==null||!notchFrames.IsEnabled){Smooth(false);return;}
  long now=((RenderingEventArgs)e).RenderingTime.Ticks;
  if(now-lastFrame<paceGap[nc.pace]*10000L&&now>=lastFrame)return;
  lastFrame=now;CrownFrame(false);
 }
 string notchStamp="";
 class CrownEvent {public Notice notice;public string color;public int fx;public bool lightOnly,edge;public DateTime expires;}
 readonly Queue<CrownEvent> crownQueue=new Queue<CrownEvent>();
 CrownEvent crownEvent;

 DispatcherTimer notchFrames,notchEnd;
 readonly List<Border[]> notchBars=new List<Border[]>();
 bool HasNotch{get{return d.notch!=null&&(nc.enabled||notchDemo)&&!notchFull&&!closing;}}
 bool CrestAudio{get{return HasNotch&&(!notchDemo||nc.enabled)&&((nc.react&&nc.lit)||nc.wave);}}

 bool CrestVisible{get{return HasNotch&&(nc.live||nc.shape!=4||notchDemo||notchOpen||crownEvent!=null||music.playing||Math.Max(treble,Math.Max(bass,vocals))>.015);}}
 void ValidateNotch(){
  if(d.notch==null)d.notch=new CrestConfig();
  nc.mini=(nc.mini??new List<int>()).Where(i=>i>=0&&i<13).Distinct().Take(4).ToList();
  nc.large=(nc.large??new List<int>()).Where(i=>i>=0&&i<13).Distinct().ToList();
  if(nc.effects==null)nc.effects=new Dictionary<string,int>();
  nc.pace=Math.Max(0,Math.Min(2,nc.pace));nc.reach=Math.Max(0,Math.Min(100,nc.reach));nc.mode=Math.Max(0,Math.Min(fxNames.Length-1,nc.mode));nc.shape=Math.Max(0,Math.Min(4,nc.shape));nc.width=Math.Max(112,Math.Min(440,nc.width));nc.height=Math.Max(24,Math.Min(78,nc.height));
  nc.opacity=Math.Max(12,Math.Min(100,nc.opacity));nc.spread=Math.Max(6,Math.Min(92,nc.spread));nc.radius=Math.Max(0,Math.Min(48,nc.radius));nc.speed=Math.Max(0,Math.Min(600,nc.speed));
  try{C(nc.color);C(nc.second);C(nc.baseColor);}catch{nc.color="#76E4FB";nc.second="#B093FF";nc.baseColor="#05060A";}
 }
 void ResetCrownEvents(){
  crownQueue.Clear();crownEvent=null;if(notchEnd!=null)notchEnd.Stop();
  if(crown!=null&&!closing)PaintNotch(true);
 }
 void EndNotch(){
  if(repaintNotch!=null)repaintNotch.Stop();
  if(holdLive!=null)holdLive.Stop();peekLive=false;lastLive=null;liveFill=null;elapsedLive=remainingLive=null;slidingLive=false;
  Smooth(false);if(demoEnd!=null)demoEnd.Stop();notchDemo=false;if(notchFrames!=null)notchFrames.Stop();if(notchEnd!=null)notchEnd.Stop();
  if(crown!=null)crown.Close();if(shineWindow!=null)shineWindow.Close();
  crown=null;crownBody=null;shineWindow=null;shine=null;notchOpen=false;notchStamp="";
  crownQueue.Clear();crownEvent=null;notchBars.Clear();
 }
 void NotchStart(){
  ValidateNotch();
  notchFull=nc.enabled&&nc.full&&!testing&&Full(mainView);
  if(!HasNotch){if(crown!=null){EndNotch();UpdateLights();}return;}
  if(crown==null){
   var w=crown=new Window();StyleWindow(w);w.Title="Kavis • Çentik";w.ShowActivated=false;Inactive(w);

   w.MouseEnter+=delegate{LiveHover(true);};
   w.MouseLeave+=delegate{LiveHover(false);};
   w.MouseLeftButtonUp+=(s,e)=>{
    if(e.Handled)return;e.Handled=true;
    if(crownEvent!=null&&!crownEvent.lightOnly){var n=crownEvent.notice;NextCrown();if(n.id!="preview")OpenNotice(n);return;}
    ExpandNotch(!notchOpen);
   };
   w.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Quick(crownBody,add=>{
    add("Çentik ayarları",()=>ShowPrefs(12));add("Bildirimler",()=>ShowPrefs(4));add("Çentiği kapat",()=>{nc.enabled=false;Save();NotchStart();if(prefs!=null&&prefs.IsVisible)PaintPrefs();});
   });};
   w.MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle&&nc.middle){e.Handled=true;
    if(!rev.enabled){ShowPrefs(11);return;}
    var h=GetForegroundWindow();int pid;GetWindowThreadProcessId(h,out pid);ShowRev(ChoosePage(Path.GetFileName(ImagePath(pid))),F.Cursor.Position,h,false,false);
   }};
  }
  PaintNotch(true);if(!testing&&(!lights||hiddenFull)&&CrestAudio!=(fft!=null))UpdateLights();
 }

 void ExpandNotch(bool value){
  peekLive=false;if(holdLive!=null)holdLive.Stop();notchOpen=value;PaintNotch(true);
 }
 void ScaleCrown(double end,int ms){
  if(crownBody==null||!d.motion||nc.speed==0)return;
  var transform=(ScaleTransform)crownBody.RenderTransform;
  var anim=new DoubleAnimation(end,TimeSpan.FromMilliseconds(ms)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
  transform.BeginAnimation(ScaleTransform.ScaleXProperty,anim);transform.BeginAnimation(ScaleTransform.ScaleYProperty,anim);
 }
 void NotchTick(){
  if(!HasNotch)return;
  if(d.quiet||shooting){if(crownEvent!=null)ResetCrownEvents();}
  LiveTrack();UpdateLiveTime();
  if(notchOpen&&GetAsyncKeyState(27)<0)ExpandNotch(false);
  PaintNotch(false);
 }

 void QueueCrown(Notice n,bool lightOnly=false,bool edge=false){
  if(!HasNotch||d.quiet||shooting||nc.delivery==1)return;
  string key=Simple(n.app);
  int mode;if(!nc.effects.TryGetValue(key,out mode)&&!(key.Contains("premiere")&&nc.effects.TryGetValue("premierepro",out mode)))mode=nc.mode;
  if(mode<0||mode>=fxNames.Length)mode=nc.mode;
  var masked=new Notice{app=n.app,id=n.id,toast=n.toast,body=d.showText?n.body:"Yeni bildirim"};
  if(crownQueue.Count>=12)crownQueue.Dequeue();
  crownQueue.Enqueue(new CrownEvent{notice=masked,color=AppColor(n.app,n.id),fx=mode,edge=edge,lightOnly=lightOnly||nc.delivery==2});
  if(crownEvent==null)NextCrown();
 }
 void NextCrown(){
  if(notchEnd!=null)notchEnd.Stop();
  crownEvent=crownQueue.Count==0||shooting||d.quiet?null:crownQueue.Dequeue();
  if(crownEvent!=null){
   if(crownEvent.edge)Signal(crownEvent.color);
   if(notchEnd==null){notchEnd=new DispatcherTimer();notchEnd.Tick+=delegate{NextCrown();};}
   notchEnd.Interval=TimeSpan.FromSeconds(Math.Max(1,Math.Min(15,nc.seconds)));crownEvent.expires=DateTime.UtcNow+notchEnd.Interval;
   if(!testing)notchEnd.Start();
  }
  PaintNotch(true);
 }
 void SyncShine(double width,double height,double left,double top){
  bool need=nc.lit||crownEvent!=null&&crownEvent.lightOnly;
  if(need){
   if(shineWindow==null){
    var w=shineWindow=new Window();StyleWindow(w);w.Title="Kavis • Çentik ışığı";
    w.ShowActivated=false;w.IsHitTestVisible=false;Inactive(w);var handle=new System.Windows.Interop.WindowInteropHelper(w).Handle;
    SetWindowLong(handle,-20,GetWindowLong(handle,-20)|32);
    w.Content=shine=new GlowSurface{HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
    if(!testing)shine.Attach(w);
   }
   int style=crownEvent==null?nc.mode:crownEvent.fx;
   // Hundreds of tiny dots in a layered window: the graphics card path costs about twice as much there.
   bool dots=nc.particles>0&&!nc.cycling&&(style>=13&&style<=15||style==17||style==20||style==21);
   var target=System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(shineWindow).Handle).CompositionTarget;
   var wanted=dots?System.Windows.Interop.RenderMode.SoftwareOnly:System.Windows.Interop.RenderMode.Default;
   if(target.RenderMode!=wanted)target.RenderMode=wanted;
   double bleed=Math.Max(48,nc.spread*2+20);shine.depth=bleed;
   shine.span=GlowSurface.SpanFor(nc);
   double across=style>=13?Math.Ceiling(shine.span+62):Math.Max(90,Math.Ceiling(nc.spread*1.8+32));
   shine.top=Math.Min(bleed,top);shine.inset=across;
   shine.Width=width+2*across;shine.Height=height+bleed+shine.top;shine.config=nc;
   shineWindow.Left=left-across;shineWindow.Top=top-shine.top;
   if(!shineWindow.IsVisible)shineWindow.Show();
  }else if(shineWindow!=null){shineWindow.Close();shineWindow=null;shine=null;}
  if(notchFrames==null){notchFrames=new DispatcherTimer(DispatcherPriority.Background);notchFrames.Tick+=delegate{if(!smooth)CrownFrame(false);};}
  notchFrames.Stop();CrownFrame(true);
  if(!testing&&(need||notchBars.Count>0||liveFill!=null&&music.playing)){
   bool low=nc.lowPower&&F.SystemInformation.PowerStatus.PowerLineStatus==F.PowerLineStatus.Offline;
   frameMs=!need&&notchBars.Count==0?180:low?84:33;
   notchFrames.Interval=TimeSpan.FromMilliseconds(frameMs);notchFrames.Start();
  }
 }
 void CrownFrame(bool force){
  if(!HasNotch)return;
  if(liveFill!=null&&music.playing&&!testing){
   long now=Stopwatch.GetTimestamp();if(now-liveClock>Stopwatch.Frequency/6){liveClock=now;UpdateLiveTime();}
  }
  if(CrestAudio&&(!lights||hiddenFull)&&!testing){
   long now=Stopwatch.GetTimestamp();if(now-lastPeaks>=Stopwatch.Frequency/42){lastPeaks=now;Peaks();}
  }
  double low=Math.Min(1,bass*nc.lowGain*.01),mid=Math.Min(1,vocals*nc.midGain*.01),high=Math.Min(1,treble*nc.highGain*.01);
  double beat=Math.Min(1,kick*nc.lowGain*.01);
  double activity=Math.Max(low,Math.Max(mid,high));
  if(!nc.live&&nc.shape==4&&(crown.IsVisible!=CrestVisible)){PaintNotch(true);return;}
  if(!testing&&notchFrames!=null&&crown.IsVisible&&notchFrames.IsEnabled){
   bool resting=activity<.006&&beat<.006&&!notchDemo&&crownEvent==null&&(shine==null||nc.react&&shine.amp==0);
   Smooth(!resting&&frameMs<=33);
   int interval=resting?Math.Max(CrestAudio?45:95,frameMs):smooth?250:frameMs;
   if(notchFrames.Interval.TotalMilliseconds!=interval)notchFrames.Interval=TimeSpan.FromMilliseconds(interval);
  }
  bool demo=notchDemo&&(!nc.enabled||activity<.008);
  double power=demo?.62:ReactiveGain(activity);
  if(shine!=null&&(crown.IsVisible||force)){
   double alpha=crownEvent!=null?Math.Min(1,Math.Max(0,(crownEvent.expires-DateTime.UtcNow).TotalSeconds*3)):nc.react?power:1;
   int fx=crownEvent==null?nc.mode:crownEvent.fx;
   long clock=Stopwatch.GetTimestamp();
   double dt=rocketClock==0?.033:Math.Min(.24,(clock-rocketClock)/(double)Stopwatch.Frequency);
   if(shine.mode!=fx){shine.ResetShots();shine.amp=0;}
   if(nc.motion>0&&nc.tempo>0&&nc.particles>0&&(fx>=13&&fx<=15||fx==20||fx==21||fx==17)){
    double trail=shine.RocketStep(dt,beat*nc.gain*.01,high*nc.gain*.01,demo||!nc.react||crownEvent!=null);
    if(nc.particles>0)alpha=Math.Max(alpha,trail);
   }
   if(crownEvent==null&&alpha<shine.amp)alpha=Math.Max(alpha,shine.amp-dt*1000/Math.Max(180,nc.fade));
   rocketClock=clock;
   if(alpha<.008)alpha=0;
   bool fixedPose=nc.motion==0||nc.tempo==0;
   if(fixedPose)shine.ResetShots();
   if(force||alpha!=shine.amp||alpha>0&&!fixedPose){
    notchPhase+=dt*.027*nc.tempo*(nc.motion==0?0:.35+.009*nc.motion)*(nc.react&&crownEvent==null?.3+power:.76);
    shine.phase=notchPhase;shine.mode=crownEvent==null?nc.mode:crownEvent.fx;
    bool follow=nc.react&&!fixedPose;
    shine.amp=alpha;shine.punch=follow?beat:0;shine.bass=follow?low:0;shine.mid=follow?mid:0;shine.high=follow?high:0;
    shine.tint=crownEvent!=null?crownEvent.color:(nc.album||fx==24)&&music.cover!=null?tint:null;shine.InvalidateVisual();
   }
  }
  foreach(var bars in notchBars)for(int i=0;i<bars.Length;i++){
   double n=demo?.5:i%3==0?low:i%3==1?mid:high;
   var scale=(ScaleTransform)bars[i].RenderTransform;
   double factor=(3+Math.Round(Math.Min(1,n)*(.55+.45*Math.Sin(turn+i*3.7))*15))/18;
   if(scale.ScaleY!=factor)scale.ScaleY=factor;
  }
 }
 UIElement Wavelet(){
  var r=Row();var bars=new Border[9];
  for(int i=0;i<bars.Length;i++){var b=bars[i]=new Border{Width=2.6,Height=18,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform(1,1d/6),CornerRadius=new CornerRadius(2),Margin=new Thickness(1,0,1,0),Background=B(i<5?nc.color:nc.second)};r.Children.Add(b);}
  r.Height=19;notchBars.Add(bars);return r;
 }
 FrameworkElement NotchInterior(bool expanded,bool alert){
  if(alert){
   var n=crownEvent.notice;
   var title=Txt(n.app,13,white,true);title.Width=279;
   var body=Txt(d.showText&&!String.IsNullOrWhiteSpace(n.body)?n.body:"Yeni bildirim",12,"#CFD5E4");body.Width=279;
   var icon=index.FirstOrDefault(x=>x.kind==1&&(x.match==Simple(n.app)||x.path==n.id));
   var src=icon==null?null:SystemIcon(icon.path,48);
   UIElement badge=src==null?(UIElement)Symbol("\uEA8F",21,crownEvent.color):new Image{Source=src,Width=30,Height=30,Margin=new Thickness(6)};
   return Row(badge,Col(title,body),Circle("\uE711",NextCrown,"Kapat",24));
  }
  return LiveContent(expanded);
 }
 void PaintNotch(bool animate,bool layout=false){
  if(!HasNotch||crown==null)return;
  if(!CrestVisible){
   Smooth(false);crown.Hide();if(shineWindow!=null)shineWindow.Hide();notchStamp="";notchBars.Clear();
   if(CrestAudio&&!testing){
    if(notchFrames==null){notchFrames=new DispatcherTimer(DispatcherPriority.Background);notchFrames.Tick+=delegate{if(!smooth)CrownFrame(false);};}
    notchFrames.Interval=TimeSpan.FromMilliseconds(145);notchFrames.Start();
   }else if(notchFrames!=null)notchFrames.Stop();
   return;
  }
  bool alert=crownEvent!=null&&!crownEvent.lightOnly,expanded=notchOpen&&!alert;

  if(!animate&&(!layout&&alert||slidingLive))return;
  string stamp=alert?"alert":LiveKey();
  if(!animate&&!layout&&stamp==notchStamp)return;
  notchStamp=stamp;liveFill=null;elapsedLive=remainingLive=null;slidingLive=false;
  bool attached=nc.live||nc.shape==1;
  double width=alert?394:expanded?388:LivePeek?346:nc.width;
  double height=alert?66:expanded?0:LivePeek?65:!nc.live&&nc.shape==2?7:nc.height;
  double top=attached?0:nc.gap;
  var scroll=crownBody==null?null:Visuals<ScrollViewer>(crownBody).FirstOrDefault();
  double oldY=scroll==null?0:scroll.VerticalOffset;
  double oldW=crownBody==null?width:crownBody.ActualWidth;
  double oldH=crownBody==null?height:crownBody.ActualHeight;
  notchBars.Clear();
  var content=NotchInterior(expanded,alert);content.VerticalAlignment=VerticalAlignment.Center;
  var surface=!nc.live&&nc.shape==3?(Brush)Fade("#DB52617A","#C0151B28",78):new SolidColorBrush(C(nc.baseColor));surface.Opacity=nc.opacity/100d;
  var b=crownBody=new Border{Width=width,Background=surface,Child=expanded?(UIElement)content:new Viewbox{Child=content,StretchDirection=StretchDirection.DownOnly},CornerRadius=attached?new CornerRadius(0,0,nc.radius,nc.radius):new CornerRadius(nc.radius),Padding=new Thickness(expanded?12:8,expanded?9:1,expanded?12:8,expanded?12:1),Cursor=Cursors.Hand};
  if(expanded&&nc.artGlow&&LiveTrack().cover!=null){Color tone=C(LiveTrack().color);b.Background=new LinearGradientBrush(Blend(C(nc.baseColor),tone,.22),C(nc.baseColor),55){Opacity=nc.opacity*.01};}
  if(height>0)b.Height=height;
  if(!nc.live&&nc.shape==3){b.BorderBrush=Fade("#91FFFFFF","#24FFFFFF",50);b.BorderThickness=new Thickness(1);}
  b.Measure(new Size(width,double.PositiveInfinity));height=b.DesiredSize.Height;
  double left=Math.Round((mainArea.Width-width)*nc.x/100);
  b.RenderTransformOrigin=new Point(.5,0);b.RenderTransform=new ScaleTransform(1,1);
  var wrapper=new Grid{Width=width+24,Height=height+10};wrapper.Children.Add(b);b.VerticalAlignment=VerticalAlignment.Top;
  if(attached){
   for(int i=0;i<2;i++){
    var part=new System.Windows.Shapes.Path{Fill=surface,Data=Geometry.Parse("M0,0 L12,0 L12,12 Q12,0 0,0"),VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=i==0?HorizontalAlignment.Left:HorizontalAlignment.Right};
    if(i==1){part.RenderTransformOrigin=new Point(.5,0);part.RenderTransform=new ScaleTransform(-1,1);}wrapper.Children.Add(part);
   }
  }
  crown.Left=left-12;crown.Top=top;crown.Content=wrapper;
  if(!crown.IsVisible)crown.Show();crown.UpdateLayout();
  if(oldY>0){var next=Visuals<ScrollViewer>(b).FirstOrDefault();if(next!=null)next.ScrollToVerticalOffset(oldY);}
  if(animate&&d.motion&&nc.speed>0){
   var ease=new BackEase{Amplitude=.22,EasingMode=EasingMode.EaseOut};
   var duration=TimeSpan.FromMilliseconds(nc.speed);
   var transform=(ScaleTransform)b.RenderTransform;
   transform.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(Math.Min(1.06,Math.Max(.54,oldW/width)),1,duration){EasingFunction=ease});
   transform.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(Math.Min(1.08,Math.Max(.32,oldH/height)),1,duration){EasingFunction=ease});
   b.BeginAnimation(OpacityProperty,new DoubleAnimation(attached?.94:.45,1,duration));
  }
  SyncShine(width,height,left,top);
 }
}