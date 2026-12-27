using System;
using System.Linq;
using System.Diagnostics;
using System.Management;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using Windows.Devices.Radios;
using Windows.Devices.Enumeration;
using F=System.Windows.Forms;
partial class Kavis {
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions{void A();void B();void List(out SessionList list);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionList{void Count(out int n);void Item(int i,[MarshalAs(UnmanagedType.IUnknown)]out object session);}
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionInfo{void State(out int state);void B();void C();void D();void E();void F();void G();void H();void I();void J();void K();void Pid(out int pid);}
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionLevel{void Set(float level,ref Guid context);void Get(out float level);void Mute(int mute,ref Guid id);void Muted(out int mute);}
 [ComImport,Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]class PolicyClass{}
 [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Policy{void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();void Default([MarshalAs(UnmanagedType.LPWStr)]string id,int role);}
 Border Level(string name,int value,Action<int> set,int max=100,int min=0){
  var label=T(name,13);label.Width=148;
  var num=T(value+"",13,ice);num.Width=43;
  var slider=new Slider{Minimum=min,Maximum=max,Value=value,Width=282,VerticalAlignment=VerticalAlignment.Center,IsMoveToPointEnabled=true};
  slider.ValueChanged+=delegate{int n=(int)Math.Round(slider.Value);if(num.Text==n.ToString())return;num.Text=n.ToString();try{set(n);}catch{num.Text="—";}};
  return Box(Row(label,slider,num),"#1A8CAACD",14,7);
 }
 void AppLevels(StackPanel p){
  try{
   Device dev;((Devices)new AudioDevices()).GetDefault(0,1,out dev);
   object mgr;var id=typeof(Sessions).GUID;dev.Activate(ref id,23,IntPtr.Zero,out mgr);
   SessionList ls;((Sessions)mgr).List(out ls);int count;ls.Count(out count);
   for(int i=0;i<count;i++)try{
    object item;ls.Item(i,out item);int pid,state;((SessionInfo)item).State(out state);if(state==2)continue;
    ((SessionInfo)item).Pid(out pid);
    var volume=(SessionLevel)item;float v;volume.Get(out v);
    string name="Sistem sesleri",path="";
    if(pid!=0)using(var proc=Process.GetProcessById(pid)){
     name=proc.ProcessName;try{path=proc.MainModule.FileName;var full=FileVersionInfo.GetVersionInfo(path).FileDescription;if(!String.IsNullOrWhiteSpace(full))name=full;}catch{}
    }
    int mute;volume.Muted(out mute);
    var title=T(name,12);title.Width=107;title.ToolTip=name;
    var pic=path==""?(UIElement)Symbol("\uE767",17):new Image{Source=SystemIcon(path),Width=21,Height=21};
    var slider=new Slider{Width=113,Minimum=0,Maximum=100,Value=v*100,VerticalAlignment=VerticalAlignment.Center};
    slider.ValueChanged+=delegate{Safe(()=>{var token=Guid.Empty;volume.Set((float)(slider.Value/100),ref token);});};
    Border key=null;key=Circle(mute==0?"\uE767":"\uE74F",()=>{var token=Guid.Empty;volume.Muted(out mute);volume.Mute(mute==0?1:0,ref token);volume.Muted(out mute);key.Child=Symbol(mute==0?"\uE767":"\uE74F",15);},"Sessiz",29);
    p.Children.Add(Row(pic,title,slider,key));
   }catch{}
  }catch{}
  if(p.Children.Count==0)p.Children.Add(T("Ses oturumu bulunamadı. Windows karıştırıcısını açabilirsin.",12,soft));
 }
 async void Outputs(StackPanel p){
  try{
   var op=DeviceInformation.FindAllAsync(DeviceClass.AudioRender);await AwaitOp(op);
   if(closing)return;
   string current="";try{Device dev;((Devices)new AudioDevices()).GetDefault(0,1,out dev);dev.GetId(out current);}catch{}
   foreach(var info in op.GetResults()){
    int start=info.Id.IndexOf("{0.0.0.",StringComparison.Ordinal);
    if(start<0)continue;
    string device=info.Id.Substring(start).Split('#')[0];
    bool selected=String.Equals(current,device,StringComparison.OrdinalIgnoreCase);var option=Btn((selected?"✓  ":"")+info.Name,()=>{try{var policy=(Policy)new PolicyClass();for(int i=0;i<2;i++)policy.Default(device,i);AudioOff();if(lights||CrestAudio)AudioOn();p.Children.Clear();Outputs(p);}catch{Run("ms-settings:sound");}},selected);option.MaxWidth=299;option.ToolTip=info.Name;p.Children.Add(option);
   }
  }catch{}
 }
 async void Wireless(RadioKind kind){
  string fallback=kind==RadioKind.WiFi?"ms-settings:network-wifi":"ms-settings:bluetooth";
  try{
   var req=Radio.RequestAccessAsync();await AwaitOp(req);
   if(req.GetResults()==RadioAccessStatus.Allowed){
    var op=Radio.GetRadiosAsync();await AwaitOp(op);var r=op.GetResults().First(x=>x.Kind==kind);
    var state=r.State==RadioState.On?RadioState.Off:RadioState.On;
    var change=r.SetStateAsync(state);await AwaitOp(change);if(change.GetResults()==RadioAccessStatus.Allowed){if(open&&page==3)Draw();return;}
   }
  }catch{}Run(fallback);
 }
 Window shade;int dim=100;int monitor=Array.FindIndex(F.Screen.AllScreens,s=>s.Primary);
 void Wash(int n){
  dim=n;if(shade!=null){if(n!=100){shade.Opacity=(100-n)*.0078;return;}shade.Close();shade=null;}
  if(n==100)return;if(monitor<0||monitor>=F.Screen.AllScreens.Length)monitor=0;
  var b=F.Screen.AllScreens[monitor].Bounds;double dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
  var w=new Window();StyleWindow(w);shade=w;w.ShowActivated=false;w.IsHitTestVisible=false;
  w.Left=b.X/dpi;w.Top=b.Y/dpi;w.Content=new Border{Width=b.Width/dpi,Height=b.Height/dpi,Background=Brushes.Black};w.Opacity=(100-n)*.0078;
  Inactive(w);var h=new WindowInteropHelper(w).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|32);w.Show();
 }

 static int Percent(int n){return Math.Max(0,Math.Min(100,n));}
 FrameworkElement ControlGlyph(double size){
  var panel=new StackPanel();
  for(int k=0;k<2;k++){
   var dot=new Border{Width=9,Height=9,CornerRadius=new CornerRadius(5),Background=B(k==0?"#222B42":"#E1EEFF"),HorizontalAlignment=k==0?HorizontalAlignment.Left:HorizontalAlignment.Right};
   panel.Children.Add(new Border{Width=29,Height=13,Background=B(k==0?"#ECF5FF":"#6198F0"),CornerRadius=new CornerRadius(8),Padding=new Thickness(2),Child=dot,Margin=new Thickness(0,1,0,1)});
  }
  var icon=new Viewbox{Width=size*.68,Height=size*.68,Child=panel};
  if(size<30){icon.Width=icon.Height=size;return icon;}
  return new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size*.24),Background=Fade("#506483","#192338",75),Child=icon,BorderBrush=B("#33FFFFFF"),BorderThickness=new Thickness(1)};
 }
 static int PillValue(double y){return Percent((int)Math.Round(100-y*100/164));}
 Border Pill(string title,string glyph,int initial,Action<int> write,out Action<int> sync){
  var bed=new Grid{Width=88,Height=164,Background=B("#9E101520"),Clip=new RectangleGeometry(new Rect(0,0,88,164),26,26)};
  var fill=new Border{VerticalAlignment=VerticalAlignment.Bottom,Background=Fade("#FFFFFF","#DFE8FA",86)};bed.Children.Add(fill);
  var value=Txt("",12,white,true);
  var icon=Symbol(glyph,25);icon.VerticalAlignment=VerticalAlignment.Bottom;icon.Margin=new Thickness(0,0,0,19);bed.Children.Add(icon);
  var dark=new Grid{Width=88,Height=164,IsHitTestVisible=false};
  var di=Symbol(glyph,25,"#172033");di.VerticalAlignment=icon.VerticalAlignment;di.Margin=icon.Margin;
  dark.Children.Add(di);bed.Children.Add(dark);
  int current=initial;
  Action<int> render=n=>{current=n;if(title=="Ses")icon.Text=di.Text=n==0?"\uE74F":glyph;value.Text=n<0?"—":"%"+n;fill.Height=1.64*Math.Max(0,n);
   dark.Clip=new RectangleGeometry(new Rect(0,164-fill.Height,88,fill.Height));};
  sync=render;render(initial);
  Action<int> set=n=>{n=Percent(n);if(n!=current){render(n);write(n);}};
  bed.Cursor=System.Windows.Input.Cursors.Hand;bed.Focusable=true;
  bed.MouseLeftButtonDown+=(o,e)=>{bed.Focus();var pointer=e.GetPosition(bed);if(title=="Ses"&&Math.Abs(pointer.X-44)<24&&Math.Abs(pointer.Y-133)<23){e.Handled=true;if(!testing){float v=Volume(-1,true);render(v<0?-1:(int)Math.Round(v*100));}return;}bed.CaptureMouse();set(PillValue(e.GetPosition(bed).Y));e.Handled=true;};
  bed.MouseMove+=(o,e)=>{if(bed.IsMouseCaptured)set(PillValue(e.GetPosition(bed).Y));};
  bed.MouseLeftButtonUp+=(o,e)=>{bed.ReleaseMouseCapture();e.Handled=true;};
  bed.MouseWheel+=(o,e)=>{set(current+Math.Sign(e.Delta)*3);e.Handled=true;};
  bed.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Up||e.Key==System.Windows.Input.Key.Down){set(current+(e.Key==System.Windows.Input.Key.Up?2:-2));e.Handled=true;}};
  var caption=Row(Txt(title+"  ",12,"#B7C4DE"),value);caption.Margin=new Thickness(0,8,0,0);
  return new Border{Child=Col(bed,caption),Margin=new Thickness(7,0,7,0)};
 }
 async void WifiStatus(TextBlock label,Border circle){
  try{
   var op=Radio.GetRadiosAsync();await AwaitOp(op);var r=op.GetResults().First(x=>x.Kind==RadioKind.WiFi);
   bool on=r.State==RadioState.On;label.Text=NetworkLabel(on?"Açık":"Kapalı");circle.Background=B(on?"#3684FF":"#565F74");
  }catch{label.Text=NetworkLabel("Ayarlar");}
 }

 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct PhysicalDisplay{public IntPtr handle;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string label;}
 [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(System.Drawing.Point pt,uint flags);
 [DllImport("dxva2.dll")] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr h,out uint count);
 [DllImport("dxva2.dll")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr h,uint count,[Out]PhysicalDisplay[] displays);
 [DllImport("dxva2.dll")] static extern bool DestroyPhysicalMonitors(uint count,PhysicalDisplay[] displays);
 [DllImport("dxva2.dll")] static extern bool GetMonitorBrightness(IntPtr h,out uint low,out uint value,out uint high);
 [DllImport("dxva2.dll")] static extern bool SetMonitorBrightness(IntPtr h,uint value);
 static uint DdcValue(uint lo,uint hi,int percent){return lo+(uint)Math.Round((hi-lo)*Percent(percent)/100d);}
 static int Ddc(F.Screen screen,int next){
  try{
   var b=screen.Bounds;
   var h=MonitorFromPoint(new System.Drawing.Point(b.Left+b.Width/2,b.Top+b.Height/2),0);
   uint count;if(h==IntPtr.Zero||!GetNumberOfPhysicalMonitorsFromHMONITOR(h,out count)||count!=1)return -1;
   var displays=new PhysicalDisplay[count];if(!GetPhysicalMonitorsFromHMONITOR(h,count,displays))return -1;
   try{
    uint lo,cur,hi;var physical=displays[0].handle;
    if(!GetMonitorBrightness(physical,out lo,out cur,out hi)||hi<=lo||cur<lo||cur>hi)return -1;
    if(next<0)return (int)Math.Round((cur-lo)*100d/(hi-lo));
    return SetMonitorBrightness(physical,DdcValue(lo,hi,next))?next:-1;
   }finally{DestroyPhysicalMonitors(count,displays);}
  }catch{return -1;}
 }
 static int WmiLevel(int next){
  try{
   if(next<0){
    using(var q=new ManagementObjectSearcher(@"root\wmi","SELECT * FROM WmiMonitorBrightness WHERE Active=TRUE"))
     foreach(ManagementObject x in q.Get())return Convert.ToInt32(x["CurrentBrightness"]);
   }else using(var q=new ManagementObjectSearcher(@"root\wmi","SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE"))
    foreach(ManagementObject x in q.Get())return Convert.ToUInt32(x.InvokeMethod("WmiSetBrightness",new object[]{(uint)0,(byte)Math.Max(1,next)}))==0?next:-1;
  }catch{}return -1;
 }

 sealed class BrightControl{
  public F.Screen target;public int mode,desired=-1;public bool busy,ready;
  public TextBlock caption;public Action<int> update;
 }
 void Describe(BrightControl state){
  state.caption.Text=state.mode==0?"Yazılımsal":"";
  state.caption.Visibility=state.mode==0?Visibility.Visible:Visibility.Collapsed;
 }
 async void DetectPanel(BrightControl state){
  var probe=System.Threading.Tasks.Task.Run(()=>Ddc(state.target,-1));
  int n=await System.Threading.Tasks.Task.WhenAny(probe,System.Threading.Tasks.Task.Delay(1600))==probe?probe.Result:-1;
  state.mode=n>=0?1:0;
  if(n<0&&F.Screen.AllScreens.Length==1){
   n=await System.Threading.Tasks.Task.Run(()=>WmiLevel(-1));if(n>=0)state.mode=2;
  }
  if(closing||!CurrentScreen(state))return;
  if(n>=0&&dim!=100)Wash(100);
  state.ready=true;Describe(state);
  if(state.desired>=0)SetLight(state,state.desired);else state.update(n>=0?n:dim);
 }
 bool CurrentScreen(BrightControl state){
  var screens=F.Screen.AllScreens;return monitor>=0&&monitor<screens.Length&&screens[monitor].DeviceName==state.target.DeviceName;
 }
 async void SetLight(BrightControl state,int n){
  state.desired=n;if(state.busy||!state.ready)return;
  state.busy=true;
  try{
   while(state.desired>=0&&!closing&&CurrentScreen(state)){
    if(state.mode!=0)await System.Threading.Tasks.Task.Delay(80);
    if(!CurrentScreen(state)||closing)return;
    int next=state.desired;state.desired=-1;
    if(state.mode!=0){
     int ok=await System.Threading.Tasks.Task.Run(()=>state.mode==1?Ddc(state.target,next):WmiLevel(next));
     if(closing||!CurrentScreen(state))return;
     if(ok<0){state.mode=0;Describe(state);}
    }
    if(state.mode==0)Wash(next);
    
   }
  }finally{state.busy=false;}
 }
 string NetworkLabel(string fallback){
  try{var profile=Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile();
   if(profile!=null){if(profile.NetworkAdapter!=null&&profile.NetworkAdapter.IanaInterfaceType==6)return "Ethernet";
    if(profile.IsWlanConnectionProfile)return profile.WlanConnectionProfileDetails.GetConnectedSsid();}
  }catch{}return fallback;
 }
 void ControlPage(){
  body=new StackPanel{Width=326};root.Children.Add(body);
  shell.Padding=new Thickness(12,13,12,15);shell.CornerRadius=new CornerRadius(31);shell.Background=Fade("#FC424D65","#FC1B2030",58);
  root.LayoutTransform=Transform.Identity;
  var wave=new System.Windows.Shapes.Path{Stroke=Brushes.White,StrokeThickness=2.1,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Data=Geometry.Parse("M1,6 Q11,-2 21,6 M4,10 Q11,4 18,10 M8,14 Q11,11.5 14,14 M11,17 L11,17.35"),Width=22,Height=19,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  var badge=Box(wave,testing?"#3684FF":"#56647C",21,0);badge.Width=badge.Height=40;
  var state=Txt(testing?"Açık":"…",12,"#C4CDDD");
  state.MaxWidth=84;state.TextTrimming=TextTrimming.CharacterEllipsis;var text=Col(Txt("Wi-Fi",15,white,true),state);text.Margin=new Thickness(8,0,0,0);
  var wifi=Row(badge,text);wifi.HorizontalAlignment=HorizontalAlignment.Left;
  var tile=Tap(wifi,()=>{if(!testing)Wireless(RadioKind.WiFi);},"Wi-Fi aç / kapat","#3F101622",24,6);tile.Margin=new Thickness(7,0,7,14);
  Add(Row(tile,Circle("\uE76C",()=>Run("ms-availablenetworks:"),"Ağlar",28),Tile("\uE702","Bluetooth",()=>Wireless(RadioKind.Bluetooth),116)));if(!testing)WifiStatus(state,badge);
  var vol=testing?.64f:Volume();Action<int> vSync=null,bSync;
  var volume=Pill("Ses","\uE767",vol<0?-1:(int)Math.Round(vol*100),n=>{if(!testing){float result=Volume(n/100f);vSync(result<0?-1:(int)Math.Round(result*100));}},out vSync);
  if(monitor<0||monitor>=F.Screen.AllScreens.Length)monitor=0;
  var stateLight=new BrightControl{target=F.Screen.AllScreens[monitor],caption=Txt("Yazılımsal",11,soft)};
  stateLight.caption.HorizontalAlignment=HorizontalAlignment.Center;stateLight.caption.Visibility=Visibility.Collapsed;
  var light=Pill("Parlaklık","\uE706",testing?82:dim,n=>{if(!testing)SetLight(stateLight,n);},out bSync);
  stateLight.update=bSync;((StackPanel)light.Child).Children.Add(stateLight.caption);volume.VerticalAlignment=light.VerticalAlignment=VerticalAlignment.Top;
  var mid=Row(volume,light);mid.HorizontalAlignment=HorizontalAlignment.Center;Add(mid);
  var extra=Col();var scroll=new ScrollViewer{MaxHeight=Math.Min(185,area.Height*.23),Content=extra,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  Add(Row(Tile("\uE7F5","Ses çıkışı",()=>{if(extra.Children.Count>0){extra.Children.Clear();return;}
    var devices=Col();extra.Children.Add(devices);Outputs(devices);extra.Children.Add(T("Uygulama sesleri",13,ice));var apps=Col();AppLevels(apps);extra.Children.Add(apps);
   },149),Tile("\uE8C8","Ekran alıntısı",Capture,155)),scroll);if(!testing)DetectPanel(stateLight);
 }
}