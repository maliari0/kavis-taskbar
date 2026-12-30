using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Threading;

partial class Kavis {
 // Only an audio-reactive display, independent of the Dock panels.
 sealed class Halo:FrameworkElement {
  public readonly double[] energy=new double[90];
  public double power,phase,flash;
  readonly Data d;
  public Halo(Data settings){d=settings;Width=920;Height=144;IsHitTestVisible=false;}
  public void Feed(double level){
   double p=Math.Min(1,Math.Sqrt(Math.Max(0,level))*d.sensitivity/92.0);
   flash=Math.Max(flash*.81,Math.Min(1,Math.Max(0,p-power)*2.2));
   power+= (p-power)*(p>power?.64:.16);
   for(int i=energy.Length-1;i>0;i--)energy[i]=energy[i-1];
   energy[0]=power;
   phase+=.036+.13*power;InvalidateVisual();
  }
  readonly PaintKit kit=new PaintKit();readonly ScaleTransform[] mirrors={new ScaleTransform(-1,1),new ScaleTransform(1,1)};
  readonly TranslateTransform origin=new TranslateTransform(460,0);readonly LinearGradientBrush[] gradients=new LinearGradientBrush[2];int style=-1;
  Brush Glow(Color color,double alpha){
   color.A=(byte)(Math.Round(Math.Min(1,alpha)*16)*255/16);return kit.Smoke(color,100);
  }
  static Color Mix(Color a,Color b,double f){
   return Color.FromRgb((byte)(a.R+(b.R-a.R)*f),(byte)(a.G+(b.G-a.G)*f),(byte)(a.B+(b.B-a.B)*f));
  }
  static readonly string[][] colors={new[]{"#00EEFF","#8260FF","#FF429F"},new[]{"#9CF9BE","#12C5F7","#6E65FF"},new[]{"#FFD94E","#FF5054","#FB38AF"},new[]{"#D0BFFF","#814DF9","#38EAFF"}};
  Geometry frame;readonly Brush bg=Fade("#03040A","#090917",90);readonly Pen rimPen=new Pen(Fade("#16FFFFFF","#669BACFA",90),1);
  protected override void OnRender(DrawingContext dc){
   kit.clip.Rect=new Rect(0,0,920,144);dc.PushClip(kit.clip);dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,920,144));
   if(power<.004){dc.Pop();return;}
   var pal=colors[Math.Max(0,Math.Min(3,d.lightStyle))];
   var a=C(pal[0]);var b=C(pal[1]);var c=C(pal[2]);
   double u=power,light=d.brightness/100d;double wire=d.stroke*.01,soft=d.softness*.01;double w=99;
   dc.PushTransform(origin);if(style!=d.lightStyle){gradients[0]=gradients[1]=null;style=d.lightStyle;}
   dc.PushOpacity(light);
   for(int side=-1;side<=1;side+=2){int sideIndex=side<0?0:1;
    dc.PushTransform(mirrors[sideIndex]);
    var edge=side<0?a:c;
    dc.PushOpacity((.2+.8*d.haze*.01)*(.6+.4*soft));dc.DrawEllipse(Glow(edge,.18+u*.45),null,new Point(w+30,22),112+u*124,36+u*43);
    dc.DrawEllipse(Glow(b,.13+u*.33),null,new Point(165+40*Math.Sin(phase),32),174+90*u,75);
    dc.DrawEllipse(Glow(edge,.4+flash*.5),null,new Point(99,23),60+u*40,24+u*10);
    dc.Pop();dc.PushOpacity(wire*(1-.5*soft));for(int layer=0;layer<6;layer++){
     int slot=sideIndex*6+layer;var curve=kit.curves[slot];
     using(var path=curve.Open()){
      path.BeginFigure(new Point(w-12,23),false,false);
      for(int i=0;i<=86;i++){
       double t=i/86d,h=energy[i];
       double envelope=Math.Sin(t*Math.PI)*(.26+.74*h);
       double y=23+envelope*(18+Math.Sin(phase*1.8-t*12+layer*.65+side*.25)*(20+17*h)+Math.Sin(phase*2.3+t*21+layer*.7)*10)+Math.Sin(t*21+phase)*4*h;
       path.LineTo(new Point(w+t*337,y),true,true);
      }
     }
     var grad=gradients[sideIndex];if(grad==null){grad=gradients[sideIndex]=new LinearGradientBrush(edge,Color.FromArgb(0,b.R,b.G,b.B),0);
     grad.GradientStops.Add(new GradientStop(Mix(edge,b,.5),.22));
     grad.GradientStops.Add(new GradientStop(Color.FromArgb(82,b.R,b.G,b.B),.64));grad.Freeze();}
     dc.PushOpacity((layer==0?.97:.54)*(.11+u*.89));
     dc.DrawGeometry(null,kit.Stroke(slot*2,grad,Math.Max(.2,wire*(layer==0?2.2:1.02))),curve);
     dc.PushOpacity(.11);dc.DrawGeometry(null,kit.Stroke(slot*2+1,grad,8.6),curve);dc.Pop();dc.Pop();
    }
    if(d.sparkles&&u>.028)for(int j=0;j<46;j++){
     double t=(phase*.081*(1+(j%6)*.23)+j*.618)%1;
     double y=21+Math.Sin(j*47.7+side+phase*.69)*Math.Sqrt(t)*42+t*(j%9)*6;
     double r=.5+(j%5)*.26+flash;
     dc.PushOpacity((1-t)*u*.96);
     dc.DrawEllipse(kit.Solid(Mix(edge,Colors.White,.42),1),null,new Point(w-4+t*339,y),r,r);dc.Pop();
    }
    dc.Pop();dc.Pop();
   }
   dc.DrawEllipse(Glow(b,.16+u*.26),null,new Point(0,31),180,48);
   dc.Pop();
   if(frame==null)frame=Geometry.Parse("M -117,-1 Q -100,0 -100,14 L -100,15 Q -100,40 -75,40 L75,40 Q100,40 100,15 L100,14 Q100,0 117,-1 Z");
   dc.PushOpacity(wire);dc.DrawGeometry(bg,rimPen,frame);
   dc.PushOpacity(light);
   dc.DrawEllipse(Glow(b,.15+.3*u),null,new Point(0,20),85,20);
   for(int j=-22;j<=22;j++){
    int k=Math.Abs(j);double v=energy[k];
    double h=1.6+v*(.45+.55*Math.Abs(Math.Sin(j*.65+phase*1.6)))*(13-8*k/22d);
    var col=j<0?Mix(b,a,k/22d):Mix(b,c,k/22d);
    dc.DrawRoundedRectangle(kit.Solid(Mix(col,Colors.White,.18),1),null,new Rect(j*3.77-1.15,19-h,2.3,h*2),1.15,1.15);
   }
   dc.Pop();dc.Pop();dc.Pop();dc.Pop();
  }
 }
 bool lights;
 Halo halo;
 Window lightWindow;
 DispatcherTimer glowTimer;
 void FlipLights(){
  lights=!lights;d.rememberLights=lights;if(!testing)Save();UpdateLights();
  if(prefs!=null&&prefs.IsVisible&&section==0)PaintPrefs();
 }
 void ShowWings(){
  Each(()=>{if(lightButton!=null)lightButton.Background=lights?Fade("#B8367993","#C865328C",30):B("#382D3E6B");});
  if(!lights||hiddenFull||closing){
   if(glowTimer!=null)glowTimer.Stop();
   if(lightWindow!=null)lightWindow.Hide();
   if(meterDevice!=null){Marshal.ReleaseComObject(meterDevice);meterDevice=null;lastMeter=DateTime.MinValue;}
   return;
  }
  if(lightWindow==null){
   var w=new Window();lightWindow=w;StyleWindow(w);w.ShowActivated=false;w.IsHitTestVisible=false;w.Title="Kavis • Işıklar";
   halo=new Halo(d);w.Content=halo;Inactive(w);
   var h=new WindowInteropHelper(w).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x20);
   
   
  }
  double scale=Math.Min(d.lightScale/100.0,mainArea.Width/920);
  halo.LayoutTransform=new ScaleTransform(scale,scale);
  lightWindow.Top=0;lightWindow.Left=Math.Round((mainArea.Width-920*scale)/2);
  lightWindow.Show();
 }
}
