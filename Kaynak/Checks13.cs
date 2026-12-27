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
partial class Kavis{
 bool FeatherTest(){
  // Only inspect alpha values of the isolated effect in memory.
  shine.RocketStep(.18,1,.6,true);shine.amp=1;shine.InvalidateVisual();shine.UpdateLayout();
  int w=(int)shine.ActualWidth,h=(int)shine.ActualHeight;
  var target=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);target.Render(shine);
  var pixels=new byte[w*h*4];target.CopyPixels(pixels,w*4,0);
  int left=0,right=0,border=0;
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   int a=pixels[(y*w+x)*4+3];
   if(x<2||x>=w-2||y>=h-2)border=Math.Max(border,a);
   if(x<shine.inset)left=Math.Max(left,a);
   if(x>w-shine.inset)right=Math.Max(right,a);
  }
  File.AppendAllText("test.log",fxNames[shine.mode]+" alpha left/right/edge "+left+"/"+right+"/"+border+Environment.NewLine);
  return border<=1&&left>3&&right>3;
 }
 void Checks13(){
  var savedArea=area;var device=F.Screen.PrimaryScreen.Bounds;var unit=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;area=new Rect(0,0,device.Width/unit,device.Height/unit);
  var old=d;d=new Data();PrepareRev();ValidateNotch();
  Check(!HasNotch&&crown==null,"notch default off");
  ShowPrefs(12);for(int i=0;i<4;i++){notchTab=i;PaintPrefs();prefs.UpdateLayout();Check(options.Children.Count>3,"notch settings "+i);}
  nc.live=false;nc.enabled=true;notchDemo=true;nc.speed=0;NotchStart();
  for(int i=0;i<5;i++){
   nc.shape=i;PaintNotch(true);PumpUntil(()=>false,45);
   Check(crown.IsVisible&&crownBody.ActualWidth==nc.width&&Math.Abs(crownBody.PointToScreen(new Point(nc.width*.5,0)).X-F.Screen.PrimaryScreen.Bounds.Width*.5)<2,"notch centered "+notchStyles[i]+" x="+crownBody.PointToScreen(new Point(nc.width*.5,0)).X);
  }
  nc.shape=0;
  for(int i=0;i<fxNames.Length;i++){
   nc.mode=i;PaintNotch(true);CrownFrame(false);PumpUntil(()=>false,50);
   if(i>=10)Check(FeatherTest(),"soft boundary "+fxNames[i]);
   Check(shineWindow.IsVisible&&shine.ActualWidth>nc.width&&shine.mode==i&&shine.amp>0,"notch effect "+fxNames[i]);
  }
  nc.live=true;nc.mode=13;nc.gap=44;var track=music;lastLive=null;music=new Track();PaintNotch(true);PumpUntil(()=>false,70);
  var p0=crownBody.PointToScreen(new Point(0,0));
  Check(p0.Y==0&&shine.span>=150&&shine.span<=250&&shine.inset>shine.span+50,"top y=0, constrained spread with overscan");
  Check(Visuals<TextBlock>(crownBody).Any(x=>x.Text==Clock())&&Visuals<TextBlock>(crownBody).Any(x=>x.Text==DateTime.Now.ToString("d MMM",tr)),"time and date visible");
  ExpandNotch(true);Check(Visuals<TextBlock>(crownBody).Any(x=>x.Text=="Medya bekleniyor"),"idle click remains in player");
  ExpandNotch(false);music=new Track{title="Test title",artist="Test artist",playing=true,duration=120,position=30,seek=true};peekLive=true;PaintNotch(true);
  Check(crownBody.Width==346&&Visuals<TextBlock>(crownBody).Any(x=>x.Text=="Test title"),"synthetic song hover");
  ExpandNotch(true);Check(crownBody.Width==388&&crownBody.ActualHeight<200&&Visuals<TextBlock>(crownBody).All(x=>!x.Text.Contains("CPU")),"single live player without stats");
  var shell=crownBody;music.position=42;UpdateLiveTime();PaintNotch(false);
  Check(crownBody==shell&&elapsedLive.Text=="0:42"&&remainingLive.Text=="−1:18","progress updates in place");
  var activeTrack=music;
  music=new Track{playing=true};PaintNotch(false);
  Check(crownBody==shell&&LiveTrack()==activeTrack,"playing without metadata keeps prior song");
  music=new Track();PaintNotch(false);
  Check(crownBody==shell&&Visuals<TextBlock>(shell).Any(x=>x.Text=="Test title"),"temporary metadata gap preserves song");
  liveSeen=DateTime.UtcNow.AddSeconds(-7);PaintNotch(false);
  Check(notchOpen&&liveFill!=null&&Visuals<TextBlock>(crownBody).Any(x=>x.Text=="Medya bekleniyor"),"long gap remains in player");
  music=activeTrack;music.playing=false;PaintNotch(false);
  Check(notchOpen&&liveFill!=null&&Visuals<TextBlock>(crownBody).Any(x=>x.Text=="Test title"),"paused track stays open");
  d.quiet=false;QueueCrown(new Notice{app="Discord",id="preview"});Check(crownEvent!=null&&notchOpen,"temporary notification");NextCrown();
  Check(notchOpen&&liveFill!=null&&Visuals<TextBlock>(crownBody).Any(x=>x.Text=="Test title"),"player restored after notice");
  ExpandNotch(false);music=track;
  var probe=new GlowSurface{config=nc};var sample=new Spectrum();var data=new float[4096];
  for(int n=0;n<2048;n++){data[2*n]=(float)(.18*Math.Sin(n*Math.PI*2*94/48000));data[2*n+1]=-data[2*n];}
  sample.Packet(data,null,data.Length,2,true,false);sample.Transform(48000);
  Check(sample.low>.3&&sample.mid<.06,"inverse stereo phase bass survives analysis");
  oldBass=beatFloor=kick=bass=vocals=treble=0;FeedLevels(sample.low,sample.mid,sample.high);
  probe.RocketStep(.03,kick,treble,false);Check(probe.Bursts==1,"measured low band triggers a spark burst");
  for(int n=0;n<24;n++){FeedLevels(sample.low,0,0);probe.RocketStep(.03,kick,0,false);}
  Check(probe.Bursts==1,"sustained bass does not repeat the launch");
  double rest=1;
  for(int n=0;n<90;n++){FeedLevels(0,0,0);rest=probe.RocketStep(.03,kick,0,false);}
  Check(rest==0&&ReactiveGain(bass)<.008,"tails fade to silence");
  probe.RocketStep(.03,0,.49,false);Check(probe.Bursts==2,"treble transient triggers a burst");
  nc.live=false;nc.mode=1;
  for(int j=0;j<3;j++){ApplyFeel(j);Check(nc.motion==new[]{28,48,75}[j],"light preset "+j);}
  d.quiet=false;d.showText=false;nc.effects[Simple("WhatsApp")]=6;
  QueueCrown(new Notice{app="WhatsApp",body="test",id="preview"});QueueCrown(new Notice{app="Discord",id="preview"});
  Check(crownEvent!=null&&crownEvent.fx==6&&crownEvent.notice.body=="Yeni bildirim"&&crownQueue.Count==1,"synthetic notification privacy, color effect and queue");
  NextCrown();Check(crownEvent.notice.app=="Discord","next synthetic notice");NextCrown();
  nc.delivery=2;QueueCrown(new Notice{app="Discord",id="preview"});Check(crownEvent.lightOnly,"light-only notice");NextCrown();
  d.quiet=true;QueueCrown(new Notice{app="Discord",id="preview"});Check(crownEvent==null,"silent mode");
  string ns=SnapshotSkin(0);nc.width=304;UseSkin(0,ns);Check(nc.width==192&&nc.motion==75,"notch profile restore");
  d.quiet=false;d.notifyMode=2;nc.delivery=0;nc.live=true;notchDemo=false;
  SilenceAlerts();NotchStart();int previousBadges=unread.Count;
  TestNotice("WhatsApp");BuildRims();
  Check(banner==null&&crownEvent!=null&&crownEvent.notice.app=="WhatsApp"&&AlertActive&&alertHue==crownEvent.color&&rims.Count==4,"notification preview routes to notch and four edges");
  Check(unread.Count==previousBadges,"preview does not create unread badge");
  TestNotice("Discord");TestNotice("Instagram");
  Check(crownQueue.Count==2&&hues.Count==0,"queued notices do not start lights early");
  alertStart=DateTime.MinValue;NextCrown();
  Check(crownEvent.notice.app=="Discord"&&crownEvent.color==alertHue,"next notice and matching edge hue");
  alertStart=DateTime.MinValue;NextCrown();
  Check(crownEvent.notice.app=="Instagram"&&crownEvent.color==alertHue,"third notice and matching edge hue");
  d.quiet=true;SilenceAlerts();TestNotice("Kavis");
  Check(banner==null&&!AlertActive&&crownQueue.Count==0&&crownEvent==null&&hues.Count==0,"quiet mode stops pending and active previews");
  d.quiet=false;d.showText=true;d.sessionHistory=true;Receive(new Notice{app="WhatsApp",body="private test",id="preview"});ToggleMessagePrivacy();
  Check(!d.showText&&inbox.Count==0&&crownEvent==null&&banner==null,"privacy clears prior history and active surfaces");
  SilenceAlerts();nc.delivery=1;TestNotice("Kavis");
  Check(banner!=null&&crownEvent==null&&AlertActive,"explicit classic preview with edge signal");
  SilenceAlerts();nc.delivery=2;TestNotice("Kavis");
  Check(banner==null&&crownEvent.lightOnly&&AlertActive,"light only does not create banner");
  SilenceAlerts();nc.delivery=0;d.alertModes["discord"]=3;TestNotice("Discord");Check(!AlertActive&&crownEvent==null,"muted app preview suppressed");
  var skin=SnapshotSkin(0);nc.delivery=1;nc.seconds=13;nc.lowGain=71;nc.hover=false;UseSkin(0,skin);
  Check(nc.delivery==1&&nc.seconds==13&&nc.lowGain==71&&!nc.hover,"visual preset preserves routing and input preferences");
  nc.mode=17;nc.motion=0;nc.react=false;PaintNotch(true);double phase=notchPhase;CrownFrame(false);
  Check(notchPhase==phase,"zero motion stops drift");
  nc.lit=false;nc.wave=false;PaintNotch(true);
  Check(!CrestAudio&&shineWindow==null&&notchBars.Count==0,"disabled effects and wave release capture demand");
  notchDemo=nc.enabled=false;NotchStart();Check(crown==null&&shineWindow==null&&!notchFrames.IsEnabled,"notch disabled releases windows");
  var page=EditingPage;
  for(int i=0;i<10;i++){
   rev.style=i;PrepareRev();ShowRev(page,new System.Drawing.Point(520,450),IntPtr.Zero,false,false,true);MarkRev(0);SpinRev(1);PumpUntil(()=>false,45);
   Check(rev.style==i&&selectedRev==1&&revIcon.Child!=null&&needle.Opacity==1,"ring focus "+skinNames[i]);CloseRev();
  }
  string rs=SnapshotSkin(1);rev.style=0;UseSkin(1,rs);Check(rev.style==9&&EditingPage==page,"theme preserves action profile");
  var logo=new Image{Width=26,Height=26};var btn=Btn("Kapat",()=>{});
  var line=RamLine(new RamEntry{name="WhatsApp.Root",bytes=120000000},250000000,btn,logo);
  line.Measure(new Size(550,60));line.Arrange(new Rect(0,0,550,60));line.UpdateLayout();
  Check(logo.TranslatePoint(new Point(),line).X<35&&btn.TranslatePoint(new Point(),line).X>430&&Visuals<TextBlock>(line).Any(x=>x.Text=="WhatsApp"),"cleaner app alignment and label");
  area=savedArea;d=old;
 }
}