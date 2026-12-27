using System;
using System.Runtime.InteropServices;
using System.Threading;
partial class Kavis {
 [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface AudioClient {
  void Init(int mode,uint flags,long duration,long period,IntPtr format,IntPtr session);
  void A();void B();void C();void D();void Format(out IntPtr format);void F();void Start();void Stop();void I();void J();
  void Service(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
 }
 [ComImport,Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface CaptureStream {void Buffer(out IntPtr data,out uint frames,out uint flags,IntPtr pos,IntPtr qpc);void Release(uint frames);void Next(out uint n);}
 // Work only with the current default render endpoint. No capture endpoint is opened.
 sealed class Spectrum {
  const int N=2048;
  readonly double[] samples=new double[N],real=new double[N],imag=new double[N];
  int head;
  internal volatile float low,mid,high;
  internal volatile bool stop,ready;
  public void Push(double sample){samples[head]=sample;head=(head+1)%N;}
  public void Transform(int hz){
   int j=0;
   for(int i=0;i<N;i++){
    real[j]=samples[(head+i)%N]*(.5-.5*Math.Cos(2*Math.PI*i/(N-1)));imag[j]=0;
    int k=N>>1;while(k>0&&j>=k){j-=k;k>>=1;}j+=k;
   }
   for(int step=2;step<=N;step*=2){
    double co=Math.Cos(2*Math.PI/step),si=-Math.Sin(2*Math.PI/step);
    for(int block=0;block<N;block+=step){
     double a=1,b=0;
     for(int i=block;i<block+step/2;i++){
      j=i+step/2;double r=a*real[j]-b*imag[j],q=a*imag[j]+b*real[j];
      real[j]=real[i]-r;imag[j]=imag[i]-q;real[i]+=r;imag[i]+=q;
      double next=a*co-b*si;b=a*si+b*co;a=next;
     }
    }
   }
   double bass=0,vocal=0,treble=0;
   for(int i=1;i<N/2;i++){double f=(double)i*hz/N,v=(real[i]*real[i]+imag[i]*imag[i])/(N*N);
    if(f<220)bass+=v;else if(f<3600)vocal+=v;else if(f<17000)treble+=v;
   }
   low=Energy(bass,4);mid=Energy(vocal,6);high=Energy(treble,10);
  }
  static float Energy(double power,double gain){return (float)Math.Min(1,Math.Sqrt(Math.Sqrt(power)*gain));}
  int dominant;
  public void Packet(float[] buf,short[] pcm,int size,int channels,bool floating,bool blank){
   // Avoid phase cancellation and dilution by silent surround channels.
   double best=0;int choice=0;
   if(!blank)for(int k=0;k<channels;k++){
    double e=0;for(int i=k;i<size;i+=channels){double x=floating?buf[i]:pcm[i]/32768d;e+=x*x;}
    if(k==dominant)e*=1.5;
    if(e>best){best=e;choice=k;}
   }
   dominant=choice;
   for(int i=choice;i<size;i+=channels)Push(blank?0:floating?buf[i]:pcm[i]/32768d);
  }
  public void Run(){
   while(!stop){
    Devices devices=null;Device dev=null;object obj=null,service=null;IntPtr fmt=IntPtr.Zero;
    try{
     devices=(Devices)new AudioDevices();devices.GetDefault(0,1,out dev);
     Guid id=typeof(AudioClient).GUID;dev.Activate(ref id,23,IntPtr.Zero,out obj);
     var client=(AudioClient)obj;client.Format(out fmt);
     int type=(ushort)Marshal.ReadInt16(fmt),channels=Marshal.ReadInt16(fmt,2),rate=Marshal.ReadInt32(fmt,4),block=Marshal.ReadInt16(fmt,12),bits=Marshal.ReadInt16(fmt,14);
     if(type==65534)type=Marshal.ReadInt32(fmt,24);
     if(!(type==3&&bits==32||type==1&&bits==16)||channels<1||block<channels*bits/8)throw new NotSupportedException();
     client.Init(0,0x20000,1000000,0,fmt,IntPtr.Zero);
     id=typeof(CaptureStream).GUID;client.Service(ref id,out service);var src=(CaptureStream)service;
     float[] buf=new float[rate*channels];short[] pcm=new short[buf.Length];
     string current;dev.GetId(out current);DateTime check=DateTime.UtcNow;
     Array.Clear(samples,0,N);head=0;low=mid=high=0;
     DateTime lastPacket=DateTime.MinValue;
     client.Start();ready=true;
     while(!stop){
      if(DateTime.UtcNow>=check){
       check=DateTime.UtcNow.AddSeconds(1);Device active=null;
       try{devices.GetDefault(0,1,out active);string next;active.GetId(out next);if(!String.Equals(next,current,StringComparison.OrdinalIgnoreCase))break;}
       finally{if(active!=null)Marshal.ReleaseComObject(active);}
      }
      uint n;src.Next(out n);bool got=false;
      while(n>0&&!stop){
       IntPtr data;uint flags;src.Buffer(out data,out n,out flags,IntPtr.Zero,IntPtr.Zero);
       try{
        int size=(int)n*channels;if(size>buf.Length)throw new InvalidOperationException();
        bool blank=(flags&2)!=0||data==IntPtr.Zero;
        if(!blank){if(type==3)Marshal.Copy(data,buf,0,size);else Marshal.Copy(data,pcm,0,size);}
        Packet(buf,pcm,size,channels,type==3,blank);
        got=true;
       }finally{src.Release(n);}
       src.Next(out n);
      }
      if(got){Transform(rate);lastPacket=DateTime.UtcNow;}
      else if((DateTime.UtcNow-lastPacket).TotalMilliseconds>65&&lastPacket!=DateTime.MinValue){
       low=mid=high=0;Array.Clear(samples,0,N);lastPacket=DateTime.MinValue;
      }
      Thread.Sleep(16);
     }
     client.Stop();
    }catch{ready=false;}
    finally{ready=false;if(fmt!=IntPtr.Zero)Marshal.FreeCoTaskMem(fmt);foreach(object x in new object[]{service,obj,dev,devices})if(x!=null)Marshal.ReleaseComObject(x);}
    for(int i=0;i<5&&!stop;i++)Thread.Sleep(100);
   }
  }
 }
 Spectrum fft;
 void AudioOn(){
  if(fft!=null||testing)return;
  fft=new Spectrum();var t=new Thread(fft.Run){IsBackground=true,Priority=ThreadPriority.BelowNormal};t.Start();
 }
 void AudioOff(){if(fft!=null)fft.stop=true;fft=null;}
}
