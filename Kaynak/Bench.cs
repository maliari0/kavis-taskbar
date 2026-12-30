using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
// Kavis.exe --test --olcum : çentiği sahte müzikle çalıştırır, kare hızını ve işlemci yükünü test.log'a yazar.
partial class Kavis {
 static Func<double[]> benchLevel;
 [DllImport("kernel32")]static extern bool QueryProcessCycleTime(IntPtr process,out ulong cycles);
 // Processor time is counted in 15 ms ticks and misses short frames; cycles are exact.
 static ulong Cycles(){ulong n;QueryProcessCycleTime(Process.GetCurrentProcess().Handle,out n);return n;}
 double cyclesPerSecond;
 void Bench(){
  var clock=Stopwatch.StartNew();ulong from=Cycles();while(clock.ElapsedMilliseconds<400){}cyclesPerSecond=(Cycles()-from)/clock.Elapsed.TotalSeconds;
  double[] quiet={0,0,0};
  Func<double[]> song=()=>{double t=clock.Elapsed.TotalSeconds,b=Math.Pow(1-(t*2.1)%1,3);return new[]{.15+.7*b,.35+.2*Math.Sin(t*3.1),.2+.25*Math.Pow(1-(t*4.2)%1,4)};};
  d.notch=new CrestConfig{enabled=true};d.motion=true;notchDemo=false;
  foreach(int mode in new[]{17,13,0})foreach(int pace in new[]{0,1,2}){
   nc.mode=mode;nc.pace=pace;benchLevel=song;testing=false;NotchStart();
   try{PumpUntil(()=>false,700);Sample("efekt "+fxNames[mode]+", akıcılık "+pace,2500);}finally{testing=true;}
  }
  benchLevel=()=>quiet;testing=false;try{PumpUntil(()=>false,2500);Sample("sessiz",2500);}finally{testing=true;}
  benchLevel=song;testing=false;
  try{
   var ms=new List<double>();for(int i=0;i<12;i++){var w=Stopwatch.StartNew();ExpandNotch(i%2==0);ms.Add(w.Elapsed.TotalMilliseconds);PumpUntil(()=>false,120);}
   File.AppendAllText("test.log","aç/kapa ortalama "+ms.Average().ToString("0.0")+" ms, en kötü "+ms.Max().ToString("0.0")+" ms"+Environment.NewLine);
   nc.enabled=false;NotchStart();
  }finally{testing=true;benchLevel=null;}
 }
 void Sample(string name,int length){
  GlowSurface.Frames=0;GlowSurface.Cost=0;GlowSurface.Stamps.Clear();
  ulong from=Cycles();var w=Stopwatch.StartNew();
  PumpUntil(()=>false,length);
  double seconds=w.Elapsed.TotalSeconds,used=(Cycles()-from)/cyclesPerSecond;
  var gaps=GlowSurface.Stamps.Zip(GlowSurface.Stamps.Skip(1),(a,b)=>(b-a)*1000d/Stopwatch.Frequency).OrderBy(x=>x).ToList();
  File.AppendAllText("test.log",name+": "+(GlowSurface.Frames/seconds).ToString("0.0")+" kare/sn, en yavaş %5 "+(gaps.Count>0?gaps[(int)(gaps.Count*.95)]:0).ToString("0")+" ms, işlemci %"+(100*used/seconds).ToString("0.0")+" (tek çekirdek)"+Environment.NewLine);
 }
}
