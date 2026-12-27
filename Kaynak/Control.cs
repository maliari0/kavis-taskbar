using System;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using System.Linq;
partial class Kavis {
 [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class AudioDevices{}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices {void Skip();void GetDefault(int flow,int role,out Device device);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device {void Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj);void Properties();void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);}
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Endpoint {
  void A();void B();void C();void D();void Set(float value,ref Guid id);void E();void Get(out float value);void SetChannelDb();void SetChannelScalar();void GetChannelDb();void GetChannelScalar();void Mute(int value,ref Guid context);void IsMuted(out int value);
 }
 static float Volume(float next=-1,bool toggle=false){
  Devices devices=null;Device dev=null;object obj=null;
  try{
   devices=(Devices)new AudioDevices();devices.GetDefault(0,1,out dev);var id=typeof(Endpoint).GUID;
   dev.Activate(ref id,23,IntPtr.Zero,out obj);var v=(Endpoint)obj;
   var token=Guid.Empty;float level;
   int muted;v.IsMuted(out muted);v.Get(out level);
   if(toggle){muted=muted==0?1:0;v.Mute(muted,ref token);}
   if(next>=0){if(muted!=0&&next>0){v.Mute(0,ref token);muted=0;}v.Set(next,ref token);v.Get(out level);}
   return muted!=0?0:level;
  }catch{return -1;}finally{if(obj!=null)Marshal.ReleaseComObject(obj);if(dev!=null)Marshal.ReleaseComObject(dev);if(devices!=null)Marshal.ReleaseComObject(devices);}
 }
 Border Tile(string glyph,string label,Action run,double width=131){
  var b=Tap(Row(Symbol(glyph,17),T(label,13)),run,label,"#2B3649",24,7);b.Width=width;b.Height=47;return b;
 }
}

