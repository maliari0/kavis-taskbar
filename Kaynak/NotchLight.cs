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

public class CrestConfig {
 public int pace=1,motion=28,smoke=65,particles=58,dot=42,fade=880,lowGain=100,midGain=100,highGain=100;
 public bool wave=true,artGlow=true;
 public bool live=true,reverse,showDate=true,showTime=true;
 public bool enabled,hover=true,full=true,lowPower=true,middle=true,stack,react=true,lit=true,album,cycling,volume=true,brightness=true,bluetooth;
 public int shape,width=192,height=38,gap=8,x=50,radius=24,opacity=97,speed=225,mode=17,reach=70,power=72,spread=32,mist=89,stroke=3,tempo=42,gain=100,delivery=0,seconds=4;
 public string color="#76E4FB",second="#B093FF",baseColor="#05060A";
 public List<int> mini=new List<int>{2,1,3},large=new List<int>{0,2,5,6,9,10,11,12};
 public Dictionary<string,int> effects=new Dictionary<string,int>();
}
partial class Kavis {
 static readonly string[] fxNames={"Aura","Aurora","Liquid","Pulse","Wings","Orbit","Smoke","Prism","Sparks","Eclipse","Duman","İpek sis","Kutup tülü","Çift jet","Kuyruklu yıldız","Ses fişeği","Işık sörfü","Klasik","Sis","İpek","Köz","Yıldız tozu","Kuzey ışıkları","Nebula","Yansıma"};
 static readonly string[] notchStyles={"Kapsül","MacBook","Minimal","Cam","Görünmez"};
 static readonly string[] modsN={"Müzik","Ses dalgası","Saat","Bildirimler","Pil","Ses","Parlaklık","Bluetooth","Odak","Notlar","Dosya rafı","Sistem","Hızlı erişim"};
 static readonly string[] modGlyph={"\uE8D6","\uE9D9","\uE917","\uEA8F","\uE850","\uE767","\uE706","\uE702","\uE916","\uE70B","\uE8B7","\uE950","\uECAA"};
 CrestConfig nc{get{return d.notch;}}
 sealed class GlowSurface:FrameworkElement {
  public CrestConfig config;public int mode;public double phase,punch,bass,mid,high,amp,inset,top;public string tint;
  RectangleGeometry outside=new RectangleGeometry(),inside=new RectangleGeometry();CombinedGeometry mask;
  public double depth;
  struct Shot{public double age,strength;public int seed;}
  readonly Shot[] jets=new Shot[6];int nextJet,serial;
  double hold,previous,previousHigh;
  public void ResetShots(){Array.Clear(jets,0,jets.Length);hold=previous=previousHigh=0;}
  public int Bursts{get{return serial;}}
  public double RocketStep(double elapsed,double hit,double hi,bool sample){
   hold-=elapsed;double remaining=0;
   for(int i=0;i<jets.Length;i++){
    jets[i].age+=elapsed*1000/Math.Max(180,config.fade);
    remaining=Math.Max(remaining,(1-jets[i].age)*jets[i].strength);
   }
   bool attack=hit>.085&&hit>previous+.035||hi>.12&&hi>previousHigh+.075;
   previous=hit;previousHigh=hi;
   if(hold<=0&&(sample||attack)){
    jets[nextJet]=new Shot{age=0,strength=sample?.81:Math.Min(1,.42+hit*.6+hi*.33),seed=serial++};
    nextJet=(nextJet+1)%jets.Length;hold=sample?.83:.19;remaining=1;
   }
   return remaining;
  }
  public double span;
  public static double SpanFor(CrestConfig n){return 88+Math.Min(100,Math.Max(0,n.reach))*1.55;}
  static double Noise(int seed){
   unchecked{uint a=(uint)seed*747796405u+2891336453u;a=((a>>((int)(a>>28)+4))^a)*277803737u;return ((a>>22)^a)/4294967296d;}
  }
  static LinearGradientBrush Feather(bool down){
   var grad=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=down?new Point(0,1):new Point(1,0)};
   if(!down){
    grad.GradientStops.Add(new GradientStop(Colors.Transparent,0));
    grad.GradientStops.Add(new GradientStop(Colors.Transparent,.016));
    grad.GradientStops.Add(new GradientStop(Colors.White,.17));
   }else grad.GradientStops.Add(new GradientStop(Colors.White,0));
   grad.GradientStops.Add(new GradientStop(Colors.White,down?.6:.83));
   grad.GradientStops.Add(new GradientStop(Colors.Transparent,down?.965:.984));
   grad.GradientStops.Add(new GradientStop(Colors.Transparent,1));grad.Freeze();return grad;
  }
  readonly Brush bottomFade=Feather(true);
  readonly StreamGeometry[] silk=Enumerable.Range(0,12).Select(x=>new StreamGeometry()).ToArray();
  readonly Pen[] silkInk=Enumerable.Range(0,12).Select(x=>new Pen(new SolidColorBrush(),1)).ToArray();
  // Yeni ışıklarda (13 ve sonrası) kenar solması ve genel parlaklık her parçaya baştan yazılır.
  // Böylece pencereyi kaplayan üst üste saydamlık katmanları gerekmez.
  readonly FogField fogs=new FogField(3,3);bool soft13,fogged;public void Attach(Window w){fogs.Attach(w);}double level=1,fadeLeft,fadeWidth,fadeTop,fadeHeight;Brush sideFade;
  static double Ramp(double v,double a,double b){return Math.Max(0,Math.Min(1,(v-a)/(b-a)));}
  double Across(double x){double u=(x-fadeLeft)/fadeWidth;return Ramp(u,.016,.17)*Ramp(1-u,.016,.17);}
  double Down(double y){double u=(y-fadeTop)/fadeHeight;return 1-Ramp(u,.6,.965);}
  void Cloud(DrawingContext g,int ink,double x,double y,double rx,double ry,double amount){
   if(soft13){
    if(Math.Min(rx,ry)>=5){fogs.Puff(tones[ink].Color,x,y,rx,ry,Math.Min(1,amount),.52);return;}
    amount=Math.Min(1,amount)*level*Across(x)*Down(y);
   }
   int step=Step(amount);if(step==0)return;
   if(config.cycling){g.PushOpacity(Math.Min(1,amount));g.DrawEllipse(haze[ink],null,new Point(x,y),rx,ry);g.Pop();return;}
   var b=mist[ink,step];
   if(b==null){Color c=tones[ink].Color,end=c;c.A=(byte)(step*255/Steps);end.A=0;b=mist[ink,step]=new RadialGradientBrush(c,end);b.Freeze();}
   g.DrawEllipse(b,null,new Point(x,y),rx,ry);
  }
  void Dot(DrawingContext g,int ink,double x,double y,double r,double amount){
   if(soft13)amount=Math.Min(1,amount)*level*Across(x)*Down(y);
   int step=Step(amount);if(step==0)return;
   if(config.cycling){g.PushOpacity(Math.Min(1,amount));g.DrawEllipse(tones[ink],null,new Point(x,y),r,r);g.Pop();return;}
   var b=specks[ink,step];
   if(b==null){Color c=tones[ink].Color;c.A=(byte)(step*255/Steps);b=specks[ink,step]=new SolidColorBrush(c);b.Freeze();}
   g.DrawEllipse(b,null,new Point(x,y),r,r);
  }
  // Every PushOpacity costs WPF an extra off-screen layer; ready-made translucent brushes do not.
  const int Steps=85;
  readonly RadialGradientBrush[,] mist=new RadialGradientBrush[12,Steps+1];
  readonly SolidColorBrush[,] specks=new SolidColorBrush[12,Steps+1];
  static int Step(double amount){return (int)(Math.Max(0,Math.Min(1,amount))*Steps+.5);}
  readonly bool[] silkDraw=new bool[12];
  void Atmosphere(DrawingContext g,double l,double w,double y,double h){
   double soft=config.mist*.01,move=config.motion*.01, density=config.smoke*.01;
   double baseY=y+Math.Min(21,h*.49),rise=config.spread, t=phase;
   double light=.48+.32*bass+.20*punch;
   for(int side=0;side<2;side++){
    double dir=side*2-1,x=l+w*side;
    int ink=side*5;
    double height=rise*(.72+.36*soft),s=span;
    if(mode==19){height*=.67;s*=.92;}
    if(mode==22){Cloud(g,ink,x+dir*s*.3,baseY,s*.59,height*1.3,density*.26);}
    // Three broad lobes and six interleaved silk lines from the early Mini design.
    if(mode==17||mode==19||mode==22||mode==24||mode==16){
     Cloud(g,ink,x+dir*s*.09,baseY,s*(.36+.30*light),height*(.8+light*.4),density*(.20+.38*light));
     Cloud(g,3,x+dir*s*(.24+.12*move*Math.Sin(t)),baseY+4,s*.72,height*1.24,density*.36);
     Cloud(g,ink,x,baseY,s*.26,height*.76,density*(.33+.37*punch));
     if(mode==24)continue;
     for(int layer=0;layer<6;layer++){
      using(var p=silk[layer+side*6].Open()){
       double angle=t*1.45+layer*.65+side*.26,angle2=t*1.97+layer*.7;
       double a=Math.Sin(angle),b=Math.Cos(angle),c=.43*Math.Sin(angle2),d=.43*Math.Cos(angle2);
       p.BeginFigure(new Point(x,baseY),false,false);
       for(int j=1;j<=52;j++){
        double bend=a*c1[j]+b*s1[j]+c*c2[j]+d*s2[j];
        double dy=height*curveSines[j]*(.23+move*(.32+.48*mid)*bend)*(mode==22?1.55:1);
        pathPoints[j-1]=new Point(x+dir*s*j/52,baseY+dy);
       }
       p.PolyLineTo(pathPoints,true,true);
      }
      var pen=silkInk[layer+side*6];double thickness=(layer==0?1.1:.56)*config.stroke/3d;if(thickness!=pen.Thickness)pen.Thickness=thickness;
      var gr=pen.Brush as LinearGradientBrush;
      if(gr==null){gr=new LinearGradientBrush();gr.StartPoint=new Point(side==0?1:0,0);gr.EndPoint=new Point(side==0?0:1,0);for(int q=0;q<=8;q++)gr.GradientStops.Add(new GradientStop(Colors.Transparent,q/8d));pen.Brush=gr;}
      var col=tones[(ink+layer)%12].Color;
      for(int q=0;q<=8;q++){col.A=(byte)(255*(1-q/8d)*Across(x+dir*s*q/8)+.5);if(gr.GradientStops[q].Color!=col)gr.GradientStops[q].Color=col;}
      gr.Opacity=Math.Min(1,(layer==0?.68:.36)*(1-.48*soft)*(mode==19?1.3:1))*level;
      silkDraw[layer+side*6]=true;
     }
    }else{
     int clouds=mode==23?9:6;
     for(int i=0;i<clouds;i++){
      double u=i/(double)clouds;double f=t*(.44+.17*u)+i*1.28+side*.72;
      double offset=u+.07*move*Math.Sin(f);
      double cy=baseY+height*(.13+(.12+.23*mid)*move*Math.Cos(f));
      double opacity=(1-u*u)*density*(mode==18?.092:mode==20||mode==21?.09:.165);
      Cloud(g,(i+ink)%12,x+dir*s*offset,cy,s*(.25+.16*soft),height*(.71+.41*light+.13*Math.Sin(f)),opacity);
     }
    }
   }
  }
  void Fire(DrawingContext g,double l,double w,double y,double h){
   double motion=config.motion*.01,soft=config.mist*.01;
   for(int i=0;i<jets.Length;i++){
    var shot=jets[i];if(shot.strength<=0||shot.age>=1||config.particles==0)continue;
    double age=shot.age;
    for(int side=0;side<2;side++){
     double dir=side*2-1,origin=l+w*side,cy=y+Math.Min(20,h*.5);
     int seed=shot.seed*811+side*173;
     int count=8+config.particles*34/100;
     double bloom=Math.Max(0,1-age*3.3),size=(10+23*Math.Sin(Math.Min(1,age*3.3)*Math.PI))*(.5+config.dot*.01);
     Cloud(g,(side*5+shot.seed)%12,origin+dir*(7+18*age),cy,size*1.6,size*.78,bloom*.62*shot.strength);
     for(int k=0;k<count;k++){
      int id=seed+k*9;
      double life=.49+.51*Noise(id),q=(age-.115*Noise(id+1))/life;
      if(q<=0||q>=1)continue;
      double u=1-Math.Pow(1-q,2.2),alpha=Math.Min(1,q*10)*Math.Pow(1-q,1.44)*shot.strength;
      double travel=(.18+.81*Noise(id+2))*span*(.43+.57*motion);
      double x=origin+dir*(5+u*travel);
      double height=config.spread*(.34+.66*motion);
      double path=(Noise(id+3)-.44)*1.6*u+.14*Math.Sin(q*5+Noise(id+4)*6)*q;
      if(mode==13)path*=.62;
      if(mode==20)path-=.34*q;
      if(mode==14)path+=.42*Math.Sin(q*3.14);
      if(mode==15)path+=.32*q*q;
      double yy=cy+height*path;
      double r=(.4+Noise(id+5)*1.56)*(.42+config.dot*.015)*(1-.54*q)*(mode==21?.68:1);
      int color=(k+side*4+shot.seed)%12;
      Cloud(g,color,x,yy,r*(4+soft*4),r*(4+soft*4),alpha*.54);
      Dot(g,color,x,yy,r,alpha*(.85-.31*soft));
     }
    }
   }
  }
  readonly Pen[] halo=new Pen[11];
  readonly SolidColorBrush[] tones=new SolidColorBrush[12];
  readonly RadialGradientBrush[] haze=new RadialGradientBrush[12];
  readonly Pen[] lines=new Pen[12];
  readonly LinearGradientBrush band=new LinearGradientBrush();
  readonly RotateTransform swivel=new RotateTransform(0,.5,.5);
  readonly GradientStop[] stops=new GradientStop[7];
  readonly StreamGeometry wave=new StreamGeometry();
  readonly Color[] rainbow={Colors.DeepPink,Colors.Orange,Colors.Gold,Colors.Aquamarine,Colors.DeepSkyBlue,Colors.MediumPurple,Colors.DeepPink};
  string lastA,lastB,lastTint;
  int lastMode=-1,lastStroke;
  bool wasCycling;
  readonly Point[] pathPoints=new Point[52];
  readonly double[] curveSines=new double[53],s1=new double[53],s2=new double[53],c1=new double[53],c2=new double[53];
  public GlowSurface(){
   for(int j=0;j<=52;j++){
    double u=j/52d;curveSines[j]=Math.Sin(Math.PI*u);
    s1[j]=Math.Sin(-10*u);c1[j]=Math.Cos(-10*u);s2[j]=Math.Sin(17*u);c2[j]=Math.Cos(17*u);
   }
   sideFade=Feather(false);IsHitTestVisible=false;RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.LowQuality);band.RelativeTransform=swivel;
   for(int i=0;i<7;i++){stops[i]=new GradientStop(Colors.White,i/6d);band.GradientStops.Add(stops[i]);}
   for(int i=0;i<12;i++){
    tones[i]=new SolidColorBrush();lines[i]=new Pen(tones[i],2){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    haze[i]=new RadialGradientBrush(Colors.White,Colors.Transparent);
   }
   for(int i=0;i<11;i++)halo[i]=new Pen(band,1);
  }
  public static int Frames;public static long Cost;public static readonly System.Collections.Generic.List<long> Stamps=new System.Collections.Generic.List<long>();
  protected override void OnRender(DrawingContext g){
   long begin=Stopwatch.GetTimestamp();fogged=false;Draw(g);if(!fogged)fogs.Blank();
   if(Kavis.benchLevel!=null){Frames++;Stamps.Add(begin);Cost+=Stopwatch.GetTimestamp()-begin;}
  }
  void Draw(DrawingContext g){
   var n=config;if(n==null||amp<.005||ActualWidth<=inset*2+1||ActualHeight<=top+depth)return;
   double w=ActualWidth-inset*2,h=ActualHeight-depth-top,l=inset,y=top,t=phase;
   var box=new Rect(l,y,w,h);double r=Math.Min(h*.5,n.radius);
   if(n.cycling||wasCycling||lastA!=n.color||lastB!=n.second||lastTint!=tint||lastMode!=mode||lastStroke!=n.stroke){
   lastA=n.color;lastB=n.second;lastTint=tint;lastMode=mode;lastStroke=n.stroke;wasCycling=n.cycling;
   Color a=C(tint??n.color),b=tint!=null?Blend(a,Colors.White,.22):C(n.second);
   if(mode==20&&tint==null){a=C("#FFAA50");b=C("#FF542C");}
   Array.Clear(mist,0,mist.Length);Array.Clear(specks,0,specks.Length);
   for(int i=0;i<7;i++)stops[i].Color=mode==7&&tint==null?rainbow[i]:Blend(a,b,.5-.5*Math.Cos(i*Math.PI*2/3+(n.cycling?t:0)));
   swivel.Angle=n.cycling?t*30:0;
   for(int i=0;i<12;i++){
    Color col=mode==7&&tint==null?rainbow[i%6]:Blend(a,b,.5+.5*Math.Sin(i*.8+(n.cycling?t:0)));
    tones[i].Color=col;lines[i].Thickness=n.stroke;
    haze[i].GradientStops[0].Color=col;col.A=0;haze[i].GradientStops[1].Color=col;
   }
   }
   var bounds=new Rect(0,0,ActualWidth,ActualHeight);var cut=n.live||n.shape==1?new Rect(l,y-r,w,h+r):box;
   if(outside.Rect!=bounds)outside.Rect=bounds;if(inside.Rect!=cut)inside.Rect=cut;if(inside.RadiusX!=r)inside.RadiusX=inside.RadiusY=r;if(mask==null)mask=new CombinedGeometry(GeometryCombineMode.Exclude,outside,inside);g.PushClip(mask);
   level=Math.Min(1,Math.Max(0,amp*n.power*.01));soft13=mode>=13;
   if(soft13){
    fadeLeft=l-span*1.08;fadeWidth=w+2.16*span;fadeTop=0;fadeHeight=Math.Min(ActualHeight,y+Math.Min(21,h*.49)+4+n.spread*(.72+.36*n.mist*.01)*1.3);
    fogs.Begin(ActualWidth,ActualHeight);Array.Clear(silkDraw,0,12);
    // Önce büyük bulutlar tek resimde toplanır, sonra çizgiler ve parçacıklar üstüne çizilir.
    Atmosphere(g,l,w,y,h);
    var group=mode<=15||mode==20||mode==21||mode==17?new DrawingGroup():null;
    if(group!=null)using(var dots=group.Open())Fire(dots,l,w,y,h);
    fogs.Fade(level,Across,Down);fogs.Cut(cut,r);fogs.Draw(g);fogged=true;
    for(int i=0;i<12;i++)if(silkDraw[i])g.DrawGeometry(null,silkInk[i],silk[i]);
    if(group!=null)g.DrawDrawing(group);
    g.Pop();return;
   }
   g.PushOpacityMask(sideFade);g.PushOpacityMask(bottomFade);g.PushOpacity(level);
   double extent=Math.Max(3,n.spread*.8),soft=n.mist*.01;
   int layers=mode<10&&n.lowPower&&F.SystemInformation.PowerStatus.PowerLineStatus==F.PowerLineStatus.Offline?5:10;
   for(int i=mode>=10?0:layers;i>0;i--){
    double k=i/(double)layers;halo[i].Thickness=n.stroke+extent*k*(.32+soft*1.5);
    double density=(mode==0||mode==9?.28:.12)*(1-.72*k)*10/layers;
    g.PushOpacity(density);g.DrawRoundedRectangle(null,halo[i],box,r,r);g.Pop();
   }
   halo[0].Thickness=n.stroke*(mode==2?1.1+.35*mid:1);
   if(mode<10&&mode!=6&&mode!=9)g.DrawRoundedRectangle(null,halo[0],box,r,r);
   double bottom=y+h;
   if(mode>=10){
    // Feathered plumes, without a hard perimeter.
    for(int layer=0;layer<3;layer++)for(int i=0;i<12;i++){
     double u=(i+.5)/12,phi=t*(.32+layer*.16)+i*.93+layer*2.4;
     double flow=(Math.Sin(phi)+.45*Math.Sin(phi*1.91))*n.motion*.01;
     double x=l+u*w+flow*(8+mid*11);
     double fall=mode==12?.32+.68*Math.Abs(Math.Cos(5*u+t*.34)):mode==11?.49+.14*flow:.76+.18*flow;
     double length=extent*fall*(.52+soft*.29+.26*bass+.35*punch);
     double cy=bottom-3+flow*(2+mid*6)+layer*length*.09;
     double rx=(w/10+extent*.27)*(mode==12?.52:1.15)*(1-layer*.15);
     double ry=length*(1-layer*.31);
     g.PushOpacity(n.smoke*.01*(.07+.06*layer)*(1+high*.22));
     g.DrawEllipse(haze[(i+layer)%12],null,new Point(x,cy),rx,ry);g.Pop();
    }
    for(int s=0;s<2;s++)Cloud(g,s*6,l+w*s,y+Math.Min(22,h*.65),extent*1.75,extent*.85,n.smoke*.003);
   }else if(mode==1||mode==6||mode==9||mode==0){
    int count=mode==9?2:mode==0?3:10;
    for(int i=0;i<count;i++){
     double v=(i+.5)/count;
     double x=l+w*(mode==9?(i==0?.11:.89):v+.055*Math.Sin(t+i));
     double cy=bottom-(mode==9?h*.43:extent*.12)+extent*(mode==0?0:.19*Math.Cos(i*2+t));
     double size=extent*(.55+soft*.36+.22*mid);
     g.PushOpacity(mode==6?n.smoke*.0015:mode==0?.31:.56);
     g.DrawEllipse(haze[i],null,new Point(x,cy),mode==9?w*.22:w/count+size*.45,size*(mode==6?1:.79));g.Pop();
    }
   }else if(mode==2||mode==4){
    for(int side=0;side<2;side++){
     using(var ctx=wave.Open()){
      for(int j=0;j<=56;j++){
       double q=j/56d;double x=mode==2?l+q*w:l+(side==0?-1:1)*q*(inset-4)+side*w;
       double yy=(mode==2?bottom:y+h*.55)+Math.Sin(q*17-t*3+side*2)*Math.Sin(Math.PI*q)*extent*(.09+.29*mid);
       var pt=new Point(x,yy);if(j==0)ctx.BeginFigure(pt,false,false);else ctx.LineTo(pt,true,true);
      }
     }
     g.DrawGeometry(null,lines[side*4],wave);
    }
   }else if(mode==3){
    for(int i=0;i<3;i++){double f=(t*.36+i/3d)%1;double dist=extent*f*(.52+punch*.45);
     var outer=box;outer.Inflate(dist,dist);g.PushOpacity((1-f)*(.44+.52*bass));g.DrawRoundedRectangle(null,lines[i*2],outer,r+dist,r+dist);g.Pop();}
   }else if(mode==5){
    for(int j=11;j>=0;j--){
     double u=(t-j*.045)*1.45;double x=Math.Cos(u),yy=Math.Sin(u);
     var pt=new Point(l+w*.5+Math.Sign(x)*Math.Pow(Math.Abs(x),.52)*w*.51,y+h*.5+Math.Sign(yy)*Math.Pow(Math.Abs(yy),.52)*(h*.5+3));
     g.PushOpacity(1-j/12d);g.DrawEllipse(haze[j],null,pt,extent*.65,extent*.55);g.DrawEllipse(tones[j],null,pt,n.stroke+1,n.stroke+1);g.Pop();
    }
   }else if(mode==8){
    for(int i=0;i<12;i++){double f=(i*.382+t*.62)%1;double size=(1+high*3.5)*(1-f);
     var pt=new Point(l+(i+.5)*w/12+8*Math.Sin(t+i*5),bottom+f*extent);
     g.PushOpacity((1-f)*(.26+.74*high));g.DrawEllipse(haze[i],null,pt,size*4,size*4);g.DrawEllipse(tones[i],null,pt,size,size);g.Pop();}
   }
   g.Pop();g.Pop();g.Pop();g.Pop();
  }
 }
}