using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
partial class Kavis {
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface AudioMeter {void GetPeakValue(out float peak);}
 AudioMeter meterDevice;
 DateTime lastMeter;
 void MeterConnect(){
  if(meterDevice!=null){Marshal.ReleaseComObject(meterDevice);meterDevice=null;}
  lastMeter=DateTime.UtcNow;
  Devices devices=null;Device dev=null;
  try{
   devices=(Devices)new AudioDevices();devices.GetDefault(0,1,out dev);var id=typeof(AudioMeter).GUID;
   object obj;dev.Activate(ref id,23,IntPtr.Zero,out obj);meterDevice=(AudioMeter)obj;
  }catch{}finally{if(dev!=null)Marshal.ReleaseComObject(dev);if(devices!=null)Marshal.ReleaseComObject(devices);}
 }
 void Peaks(){
  if(benchLevel!=null){var v=benchLevel();FeedLevels(v[0],v[1],v[2]);return;}
  if(fft!=null&&fft.ready)FeedLevels(fft.low,fft.mid,fft.high);
  else{
   if((DateTime.UtcNow-lastMeter).TotalSeconds>10)MeterConnect();
   float peak=0;try{if(meterDevice!=null)meterDevice.GetPeakValue(out peak);}catch{}
   double p=Math.Sqrt(Math.Max(0,peak));FeedLevels(p,p,p*.6);
  }
  if(d.show==6&&halo!=null)halo.Feed(Math.Pow(Math.Max(bass,vocals),2));
 }
 void InitIsland(){
  var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(220)};
  t.Tick+=delegate{if(closing)t.Stop();else TickLyrics();};t.Start();
 }
 HashSet<string> lastDevices;bool btBusy;
 DateTime btNext;
 async void WatchIsland(){
  if((!d.btHud)||hiddenFull||btBusy||DateTime.UtcNow<btNext)return;
  btNext=DateTime.UtcNow.AddSeconds(7);btBusy=true;
  try{
   var op=DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
   await AwaitOp(op);if(closing||(!d.btHud&&!(HasNotch&&nc.bluetooth)))return;
   var devices=op.GetResults().Where(x=>!String.IsNullOrEmpty(x.Name)).ToArray();
   if(lastDevices!=null){
    var item=devices.FirstOrDefault(x=>!lastDevices.Contains(x.Id));
    if(item!=null&&!open&&!hiddenFull&&!d.quiet){
     {
     Banner("Bluetooth","",true);
     if(banner!=null)((TextBlock)((StackPanel)((Border)banner.Content).Child).Children[2]).Text=item.Name+" bağlandı";}
    }
   }
   lastDevices=new HashSet<string>(devices.Select(x=>x.Id));
  }catch{btNext=DateTime.UtcNow.AddMinutes(2);}finally{btBusy=false;}
 }
}
