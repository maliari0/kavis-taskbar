using System;
using System.Linq;
using System.Windows;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Windows.Controls.Primitives;
using System.Runtime.InteropServices;
// Müzik kutusunda tekerlek: yalnızca çalan uygulamanın sesi. Uygulama bulunamazsa sistem sesi.
partial class Kavis {
 List<SessionLevel> voices=new List<SessionLevel>();
 static readonly string[] mozilla={"firefox","zen","librewolf","waterfox","floorp"};
 string voicesOf,voiceName="";DateTime voicesAt;
 Popup volumeTip;TextBlock volumeText;Border volumeFill;DispatcherTimer volumeEnd;
 int wheelRest;

 // source: Windows medya oturumunun uygulama kimliği. process: ses oturumunun işlem adı.
 static bool SamePlayer(string source,string process){
  if(String.IsNullOrEmpty(source)||String.IsNullOrEmpty(process))return false;
  string p=Simple(process),name=Simple(SourceName(source));
  // Firefox ailesi kendini kurulum yolunun 16 haneli özetiyle tanıtır.
  if(source.Length>12&&source.Length<=16&&source.All(Uri.IsHexDigit))return mozilla.Contains(p);
  return p.Length>1&&(p==name||source.Split('!','_','.','\\').Any(x=>Simple(x)==p));
 }
 static float NextLevel(float now,int steps){
  int p=(int)Math.Round(now*100);
  for(int i=0;i<Math.Abs(steps);i++)p+=steps>0?(p<10?2:5):(p<=10?-2:-5);
  return Math.Max(0,Math.Min(100,p))/100f;
 }
 void FindVoices(){
  if(voicesOf==music.source&&(DateTime.UtcNow-voicesAt).TotalSeconds<4)return;
  voices.Clear();voicesOf=music.source;voicesAt=DateTime.UtcNow;
  if(testing||String.IsNullOrEmpty(music.source))return;
  Device dev=null;object mgr=null;
  try{
   ((Devices)new AudioDevices()).GetDefault(0,1,out dev);var id=typeof(Sessions).GUID;dev.Activate(ref id,23,IntPtr.Zero,out mgr);
   SessionList list;((Sessions)mgr).List(out list);int count;list.Count(out count);
   for(int i=0;i<count;i++)try{
    object item;list.Item(i,out item);int pid,state;var info=(SessionInfo)item;info.State(out state);info.Pid(out pid);
    if(state==2||pid==0)continue;
    string name;using(var p=Process.GetProcessById(pid))name=p.ProcessName;
    if(SamePlayer(music.source,name)){voices.Add((SessionLevel)item);voiceName=SourceName(name);}
   }catch{}
  }catch{}
  finally{if(mgr!=null)Marshal.ReleaseComObject(mgr);if(dev!=null)Marshal.ReleaseComObject(dev);}
 }
 void PlayerWheel(FrameworkElement at,int delta){
  wheelRest+=delta;int steps=wheelRest/120;wheelRest%=120;if(steps==0)return;
  FindVoices();
  try{
   if(voices.Count>0){
    float now;voices[0].Get(out now);float next=NextLevel(now,steps);var none=Guid.Empty;
    foreach(var v in voices){v.Set(next,ref none);if(steps>0){int mute;v.Muted(out mute);if(mute!=0)v.Mute(0,ref none);}}
    ShowVolume(at,voiceName,(int)Math.Round(next*100));return;
   }
  }catch{voices.Clear();voicesOf=null;}
  if(!testing)for(int i=0;i<Math.Abs(steps);i++)MediaKey((byte)(steps>0?175:174));
  ShowVolume(at,"Sistem sesi",-1);
 }
 void ShowVolume(FrameworkElement at,string name,int value){
  if(volumeTip==null){
   volumeText=Txt("",12,white,true);volumeText.HorizontalAlignment=HorizontalAlignment.Center;
   volumeFill=new Border{Height=4,CornerRadius=new CornerRadius(2),HorizontalAlignment=HorizontalAlignment.Left,Background=B(accent)};
   var rail=new Border{Width=120,Height=4,CornerRadius=new CornerRadius(2),Background=B("#35FFFFFF"),Child=volumeFill,Margin=new Thickness(0,6,0,2)};
   volumeTip=new Popup{AllowsTransparency=true,Placement=PlacementMode.Top,VerticalOffset=-6,IsHitTestVisible=false,Child=Box(Col(volumeText,rail),"#F01B1D28",12,10)};
   volumeEnd=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1100)};
   volumeEnd.Tick+=delegate{volumeEnd.Stop();volumeTip.IsOpen=false;};
  }
  volumeText.Text=value<0?name:name+"  %"+value;((FrameworkElement)volumeFill.Parent).Visibility=value<0?Visibility.Collapsed:Visibility.Visible;
  volumeFill.Width=120*Math.Max(0,value)/100d;
  volumeTip.PlacementTarget=at;
  if(!capturing)volumeTip.IsOpen=true;volumeEnd.Stop();volumeEnd.Start();
 }
}
