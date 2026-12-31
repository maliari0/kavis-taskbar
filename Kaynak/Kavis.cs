using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Interop;
using System.Web.Script.Serialization;
using F=System.Windows.Forms;

public class Placement {public string type;public double x,y;}
public class Data {
 public CrestConfig notch=new CrestConfig();public Dictionary<string,string> notchPresets=new Dictionary<string,string>();
 public RevOptions revolver=new RevOptions();
 public List<Placement> widgets=new List<Placement>();
 public List<string> cleanup=new List<string>(),appOrder=new List<string>();
 public bool temp=true,downloads=true,appBlock=true,systemBlock=true,toolBlock=true;
 public bool tempRemoved=false;
 public List<string> disabledFolders=new List<string>(),flow=new List<string>(),removed=new List<string>();
 public Dictionary<string,string> layouts=new Dictionary<string,string>();
 public string dockColor="";public int surfaceOpacity=100;
 public int[] zones; public List<int> order;public bool rememberLights,keepStudio;
 public bool setup=false,glass=false,neon=false,albumGlow=false,cursorGlow=false,reverse=false,second=false,clock24=true;
 public int softness=45,haze=22,stroke=75,drift=35;
 public int show=0,edges=15,thickness=3,fps=30,warmth=5000,studioLevel=78,leftLamp=100,rightLamp=100,lampWidth=116;
 public string lampColor="";public bool lampSoft=true;public bool lampTop=false;public int gap=6,pad=3,position=1,spacing=10,radius=24,clockFace=0,clockFont=0;
 public string clockColor="#F5F6FC",datePattern="dd MMM";
 public int notifyMode=2;
 public Dictionary<string,string> alertColors=new Dictionary<string,string>();
 public Dictionary<string,int> alertModes=new Dictionary<string,int>();
 public List<int> tools=new List<int>{0,1,2,3};
 public int lightStyle=0,brightness=85,sensitivity=90,lightScale=100;
 public bool sparkles=true;
 public int corner=0;
 public bool strict=true,winMenu=false,winTasks=false,altTab=false,clipMenu=false,lightMemory=true,allDisks=false,hideNotch=false,onlineLrc=false,autoSource=true;
 public bool waveColor=true,volHud=true,btHud=false,showClock=true;
 public int mode=5;
 public string preferredSource="",lyricsFolder="";
 public List<string> favorites=new List<string>(),recentApps=new List<string>();
 public Dictionary<string,List<string>> collections=new Dictionary<string,List<string>>();
 public List<int> home=new List<int>{0,1,2,3};
 public int compact=0,scale=100,miniScale=100,hoverMs=240,zoom=140,seconds=4;
 public Dictionary<string,List<int>> profiles=new Dictionary<string,List<int>>();
 public Dictionary<string,int> profileScale=new Dictionary<string,int>();
 public uint mods=2,vk=32;
 public string findFolder="";
 public bool shortcut=true,findWindows=true,findFiles=false,recent=false,lowSearch=false;
 public bool sessionHistory=false,direct=true,artwork=true,dotTime=true,dockSong=true,dockEnergy=false,dockStats=true;
 public bool power=true,motion=true,pill=false,resume=false,native=false,banners=false,showText=false,quiet=false;
 public List<string> tasks=new List<string>(), files=new List<string>(), pins=new List<string>();
 public string note="", script="", day="",color="#86F2C7";
 public int water=0;
 public int version=0,size=46;
 public bool twoRows=false; public bool clear=true,replace=false,reserve=true,modules=true,preview=true,hideFull=true,eyes=true;
 public Dictionary<string,string> agenda=new Dictionary<string,string>();
 public int dockScale=80,wallPower=70;public bool multi=true,ownWindows=false,wallTint=true;
 public Dictionary<string,ScreenLook> screens=new Dictionary<string,ScreenLook>();
 public List<string> noDock=new List<string>();
 public bool auto=false; public bool dock=true,bar=false,hover=true;
}
partial class Kavis : Window {
 [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,int flags,UIntPtr extra);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int command);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool LockWorkStation();
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,System.Text.StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SystemParametersInfo(int a,int b,string c,int d);
 static string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Kavis");
 static string file=Path.Combine(dir,"ayar.json");
 JavaScriptSerializer json=new JavaScriptSerializer();
 Data d=new Data();
 bool open,testing,dirty,dialog;
 int page,remaining=1500;
 DateTime until;
 bool running;
 string accent{get{return d.color;}}
 const string muted="#B1B4C1",white="#F5F6FC",panel="#1A1B21";
 StackPanel root=new StackPanel(),body;
 TextBlock timer;
 F.NotifyIcon tray;
 List<Window> widgets=new List<Window>();
 static readonly Dictionary<string,Brush> inks=new Dictionary<string,Brush>();
 static Brush B(string c){Brush brush;if(inks.TryGetValue(c,out brush))return brush;brush=(Brush)new BrushConverter().ConvertFromString(c);brush.Freeze();inks[c]=brush;return brush;}
 static TextBlock T(string s,double size=14,string color=white){
 return new TextBlock{Text=s,FontSize=size,Foreground=B(color),FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,3,6,3),TextTrimming=TextTrimming.CharacterEllipsis};}
 static StackPanel Row(params UIElement[] items){var r=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};foreach(var i in items)r.Children.Add(i);return r;}
 static Border Box(UIElement child,string bg,double radius=14,double pad=6){
 return new Border{Child=child,Background=B(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad),Margin=new Thickness(3)};}
 Border Btn(string s,Action click,bool active=false,double width=0){
 var t=T(s,13,active?"#0C1516":white);t.HorizontalAlignment=HorizontalAlignment.Center;
 var b=Box(t,active?accent:"#292B33",10,5);b.Cursor=Cursors.Hand;if(width>0)b.Width=width;
 b.MouseEnter+=delegate{b.Opacity=.73;};b.MouseLeave+=delegate{b.Opacity=1;};
 b.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Safe(click);};return b;}
 void Safe(Action a){try{a();}catch(Exception ex){Fault(ex);MessageBox.Show(ex.Message,"Kavis");}}
 static void StyleWindow(Window w){
 w.WindowStyle=WindowStyle.None;w.AllowsTransparency=true;w.Background=Brushes.Transparent;w.ShowInTaskbar=false;w.Topmost=true;w.ResizeMode=ResizeMode.NoResize;w.SizeToContent=SizeToContent.WidthAndHeight;w.FontFamily=new FontFamily("Segoe UI");w.UseLayoutRounding=true;w.Title="Kavis";}
 void Save(){
 if(testing && !dir.EndsWith("TestKavis"))return;
 try{Directory.CreateDirectory(dir);File.WriteAllText(file+".tmp",json.Serialize(d));if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);dirty=false;}
 catch(Exception e){Fault(e);dirty=false;MessageBox.Show(e.Message,"Kavis • Kayıt hatası");}}
 void Center(){Within(panelView??mainView,()=>{Left=PopupX(ActualWidth);Top=Math.Max(area.Top+8,(dock!=null&&!collapsed&&dock.Top-area.Top>100?dock.Top:area.Bottom)-ActualHeight-9);});}
 void Go(int n){AimAtCursor();if(editing)FinishEdit();if(n==5){ShowPrefs();return;}if(Again("go"+n)||open&&page==n&&dockPress){if(open)Fold();return;}panelView=view;DismissCompanions();HideBanner();if(FullHere){if(view.main)hiddenFull=false;else view.full=false;Opacity=1;IsHitTestVisible=true;if(dock!=null){dock.Opacity=1;dock.IsHitTestVisible=true;}}Opacity=1;IsHitTestVisible=true;bool entering=!open;open=true;page=n;Draw();if(entering&&!testing&&d.motion){
  var zoom=new ScaleTransform(.64,.36);shell.RenderTransformOrigin=new Point(.5,1);shell.RenderTransform=zoom;
  var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
  zoom.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(205)){EasingFunction=ease});
  zoom.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,TimeSpan.FromMilliseconds(205)){EasingFunction=ease});
 }Activate();}
 void Fold(){Opacity=0;IsHitTestVisible=false;shell.RenderTransform=Transform.Identity;open=false;root.LayoutTransform=Transform.Identity;Draw();}
 string Clock(){return DateTime.Now.ToString("HH:mm");}
 string Duration(){return (remaining/60).ToString("00")+":"+(remaining%60).ToString("00");}
 string Status(){
 var p=F.SystemInformation.PowerStatus;
 return (System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()?"●  Çevrimiçi":"○  Çevrimdışı")+(p.BatteryLifePercent>=0&&p.BatteryLifePercent<=1&&(int)p.BatteryChargeStatus<128?"    %"+Math.Round(p.BatteryLifePercent*100):"");}
 public Kavis(bool test){
 testing=test;StyleWindow(this);
 ReadSettings();if(!test&&!d.setup)SetSafeDefaults();SyncDrawing();
 var frame=Box(root,"#FC090A0D",20,5);frame.Margin=new Thickness(0);frame.CornerRadius=new CornerRadius(0,0,20,20);Content=frame;shell=frame;frame.BorderThickness=new Thickness(1,0,1,1);frame.BorderBrush=B("#29FFFFFF");
 SizeChanged+=delegate{Center();};
 Deactivated+=delegate{if(open&&!dialog){LostPanel("go"+page);Fold();}};
 PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape)Fold();};
 ShowActivated=false;

  if(d.day!=DateTime.Today.ToString("yyyyMMdd")){d.water=0;d.day=DateTime.Today.ToString("yyyyMMdd");}var tick=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 tick.Tick+=delegate{Tick();};tick.Start();
 if(!test){
 tray=new F.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(F.Application.ExecutablePath)??System.Drawing.SystemIcons.Application,Text="Kavis",Visible=true};
 var m=new F.ContextMenuStrip();m.Items.Add("Arama",null,delegate{Search();});m.Items.Add("Windows görev çubuğu",null,delegate{Safe(()=>Run("ms-settings:taskbar"));});m.Items.Add("Dock aç / kapat",null,delegate{d.dock=!d.dock;Save();Dock();Draw();});m.Items.Add("Müzik ışıkları",null,delegate{FlipLights();});m.Items.Add("Dock araçları",null,delegate{Go(0);});m.Items.Add("Ayarlar",null,delegate{Go(5);});m.Items.Add("Çıkış",null,delegate{Close();});m.Items.Add("Çentik",null,delegate{ShowPrefs(12);});m.Items.Add("Revolver",null,delegate{ShowPrefs(11);});m.Items.Insert(0,new F.ToolStripMenuItem("Uygulamalar",null,delegate{AppMenu();}));if(!d.setup)m.Enabled=false;tray.ContextMenuStrip=m;tray.DoubleClick+=delegate{Go(0);};
 }
 Closed+=delegate{EndShoot();CloseExtras();ShutdownShell();UpdateLights();if(dirty)Save();if(tray!=null)tray.Dispose();Application.Current.Shutdown();};
 Draw();Loaded+=delegate{Center();if(!testing&&!d.setup){Dispatcher.BeginInvoke(new Action(Welcome));}else Boot();};
 }

 readonly Dictionary<Window,DateTime> retired=new Dictionary<Window,DateTime>();
 void ManagePanel(Window w){
  w.IsVisibleChanged+=delegate{
   if(closing)return;
   if(w.IsVisible)retired.Remove(w);
   else{
    retired[w]=DateTime.UtcNow.AddSeconds(8);
    if(w==board||w==finder){
     iconCache.Clear();
     if((board==null||!board.IsVisible)&&(finder==null||!finder.IsVisible)){
      lock(pendingPics)pendingPics.Clear();loadingPics.Clear();
     }
    }
    if(w==board){boardKey=null;boardTiles.Clear();boardActs.Clear();boardList.Children.Clear();}
   }
  };
 }
 Window releasing;
 void PurgePanels(bool force=false){
  if(retired.Count==0||dialog||boardMenu)return;
  bool removed=false;
  foreach(var pair in retired.ToArray()){
   var w=pair.Key;if(!force&&pair.Value>DateTime.UtcNow)continue;
   retired.Remove(w);if(w.IsVisible)continue;
   releasing=w;
   try{
    w.Close();w.Content=null;w.Tag=null;
    if(w==prefs){prefs=null;settingsPlayer=null;recordRev=null;rail=options=matchesPane=null;prefQuery=null;scroller=null;prefTitle=null;previewLight=null;binding=false;}
    if(w==clips){clips=null;clipQuery=null;clipList=null;clipScroll=null;}
    if(w==player){player=null;playerArt=playerButton=playerFrame=null;playerSong=playerArtist=playerStatus=lyricPast=lyricNow=lyricNext=timeLeft=timeRight=null;seekSlider=null;sourceRow=null;currentIds.Clear();}
    if(w==finder){requestNo++;fileSearchPending=false;finder=null;query=null;found=filters=null;resultScroll=null;pinAction=null;hitRows.Clear();diskHits.Clear();results.Clear();live.Clear();lastQuery="";}
    if(w==board){board=null;boardInput=null;boardTags=boardList=null;boardScroll=null;boardCount=null;boardKey=null;boardTiles.Clear();boardActs.Clear();}
    removed=true;
   }finally{releasing=null;}
  }
  if(removed&&retired.Count==0)GC.Collect(2,GCCollectionMode.Optimized,false);
 }
 static readonly object faultGate=new object();
 static string FaultCode(Exception ex){
  string where="Kavis.Unknown";
  foreach(var frame in new StackTrace(ex,false).GetFrames()??new StackFrame[0]){
   var method=frame.GetMethod();if(method==null||method.DeclaringType==null||method.DeclaringType.Assembly!=typeof(Kavis).Assembly)continue;
   string name=method.Name;if(name.StartsWith("<")&&name.Contains(">"))name=name.Substring(1,name.IndexOf(">")-1);
   var owner=method.DeclaringType;while(owner.Name.StartsWith("<")&&owner.DeclaringType!=null)owner=owner.DeclaringType;
   where=System.Text.RegularExpressions.Regex.Replace(owner.Name+"."+name,"[^A-Za-z0-9_.]","_");break;
  }
  return DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture)+" UTC  "+(ex is System.Runtime.InteropServices.COMException?"COM":ex is IOException?"IO":ex is InvalidOperationException?"State":ex is ArgumentException?"Input":ex is NullReferenceException?"Null":"Runtime")+"  "+ex.HResult.ToString("X8")+" "+where;
 }
 static void Fault(Exception ex){
  try{if(ex==null)return;lock(faultGate){
   Directory.CreateDirectory(dir);var path=Path.Combine(dir,"hatalar.log");
   if(File.Exists(path)&&new FileInfo(path).Length>24000)File.WriteAllText(path,"");
   File.AppendAllText(path,FaultCode(ex)+Environment.NewLine);
  }}catch{}
 }
 static string RecentFaults(){
  try{lock(faultGate){return String.Join(Environment.NewLine,File.ReadLines(Path.Combine(dir,"hatalar.log")).Where(x=>System.Text.RegularExpressions.Regex.IsMatch(x,@"^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d UTC  (COM|IO|State|Input|Null|Runtime)  [0-9A-F]{8}( [A-Za-z0-9_]+\.[A-Za-z0-9_]+)?$")).Reverse().Take(15));}}catch{return "";}
 }
 void Tick(){if(!testing&&!desktopReady)return;if(!testing)PurgePanels();RefreshDesktop();PollAlerts();TrackLabels();MeasureSystem();NotchTick();UpdateModules();PollMedia();
 if(dirty)Save();
 if(d.day!=DateTime.Today.ToString("yyyyMMdd")){d.day=DateTime.Today.ToString("yyyyMMdd");d.water=0;dirty=true;BuildDock();if(open&&page==0)Draw();}
 if(running){remaining=Math.Max(0,(int)Math.Ceiling((until-DateTime.Now).TotalSeconds));if(remaining==0){running=false;if(!shooting&&tray!=null)tray.ShowBalloonTip(5000,"Kavis","Süre doldu",F.ToolTipIcon.Info);if(!shooting)System.Media.SystemSounds.Exclamation.Play();Draw();if(!d.quiet)Banner("Odak","Süre doldu",true);}}
 if(timer!=null)timer.Text=Duration();

 foreach(var w in widgets.ToArray())((Action)w.Tag)();
 }
 void Add(params UIElement[] items){foreach(var x in items)body.Children.Add(x);}
 TextBox Edit(string value,int h){
 return new TextBox{Text=value,Height=h,AcceptsReturn=h>45,TextWrapping=TextWrapping.Wrap,Background=B(panel),Foreground=B(white),CaretBrush=B(accent),Padding=new Thickness(10,7,10,7),Margin=new Thickness(4),FontSize=15,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,BorderThickness=new Thickness(0)};}
 void MediaKey(byte k){keybd_event(k,0,0,UIntPtr.Zero);keybd_event(k,0,2,UIntPtr.Zero);}
 void Reset(int minutes){remaining=minutes*60;running=false;Draw();}
 void Tasks(){
 var input=Edit("",39);input.Width=435;
 Action add=()=>{if(input.Text.Trim().Length>0){d.tasks.Add(input.Text.Trim());Save();Draw();}};
 input.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)add();};Add(Row(input,Btn("+ Ekle",add,true,100)));
 foreach(var x in d.tasks){var t=T(x,15);t.Width=422;t.ToolTip=x;Add(Box(Row(t,Btn("Tamam",()=>{d.tasks.Remove(x);Save();Draw();})),panel));}
 }
 void Shelf(){
  var top=Split(T("Dosyaları Dock’taki Raf simgesine bırak.",13,muted),Choice("+ Dosya seç",true,()=>Pick(false)));
  Add(top,LineH());
  if(d.files.Count==0){
   var text=T("Raf boş",16);text.TextAlignment=TextAlignment.Center;
   var detail=T("Dosyalar yerinde kalır. Raf yalnızca konumlarını saklar.",12,muted);detail.TextAlignment=TextAlignment.Center;
   var view=Col(Symbol("\uE8B7",26,"#89CCFF"),text,detail);view.Margin=new Thickness(0,9,0,18);Add(view);
  }
  foreach(string f in d.files.ToArray()){
   string target=f;
   var name=T(Path.GetFileName(target),14);name.Width=332;
   var location=Txt(target,11,muted);location.Width=326;location.Margin=new Thickness(6,0,0,2);
   var fileTile=Tap(Row(Symbol("\uE8A5",19,blue),Col(name,location)),()=>Run(target),target,"#121F253F",8,4);
   bool down=false;Point at=new Point();
   fileTile.PreviewMouseLeftButtonDown+=(o,e)=>{down=true;at=e.GetPosition(fileTile);};
   fileTile.PreviewMouseLeftButtonUp+=delegate{down=false;};
   fileTile.MouseLeave+=delegate{down=false;};
   fileTile.MouseMove+=(o,e)=>{if(down&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(fileTile)-at).Length>6){
    down=false;DragDrop.DoDragDrop(fileTile,new DataObject(DataFormats.FileDrop,new[]{target}),DragDropEffects.Copy);
   }};
   var actions=Row(Circle("\uE8C8",()=>{var files=new System.Collections.Specialized.StringCollection();files.Add(target);Clipboard.SetFileDropList(files);},"Dosyayı kopyala"),
    Circle("\uE838",()=>Process.Start(Explorer,"/select,\""+target+"\""),"Konumu aç"),
    Circle("\uE711",()=>{d.files.Remove(target);Save();TrackLabels();Draw();},"Raftan kaldır"));
   Add(Glass(Split(fileTile,actions),14,4,"#242838","#191C28"));
  }
 }
 void Run(string s){Process.Start(new ProcessStartInfo(s){UseShellExecute=true});}
 void Pick(bool pin){
 dialog=true;try{var p=new Microsoft.Win32.OpenFileDialog{Multiselect=true};if(pin)p.Filter="Uygulama|*.exe;*.lnk";if(p.ShowDialog(prefs!=null&&prefs.IsVisible?prefs:this)==true){var list=pin?d.pins:d.files;foreach(var f in p.FileNames)if(!list.Contains(f))list.Add(f);Save();TrackLabels();Draw();if(pin){Dock();PaintPrefs();}}}finally{dialog=false;}}

 void Script(){
 Add(T("Metni yapıştır. Okuma penceresini üst şeritten taşıyabilirsin.",13,muted));
 var s=Edit(d.script,212);s.TextChanged+=delegate{d.script=s.Text;dirty=true;};Add(s,Btn("Okuma penceresini aç",()=>{if(!String.IsNullOrWhiteSpace(s.Text))Prompt(s.Text);},true));
 }
 void Prompt(string s){
 Fold();var w=new Window();StyleWindow(w);w.Width=Math.Min(740,area.Width-20);w.SizeToContent=SizeToContent.Height;w.Left=area.Left+(area.Width-w.Width)/2;w.Top=area.Top+44;
 var text=T(s,32);text.TextWrapping=TextWrapping.Wrap;text.TextTrimming=TextTrimming.None;text.Margin=new Thickness(24,66,24,170);
 var v=new ScrollViewer{Content=text,Height=Math.Min(275,area.Height*.46),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
 var timer1=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(24)};
 var speed=new Slider{Minimum=10,Maximum=145,Value=42,Width=115,VerticalAlignment=VerticalAlignment.Center};
 var watch=new Stopwatch();double pos=0;
 Action toggle=()=>{if(timer1.IsEnabled){timer1.Stop();watch.Stop();}else{pos=v.VerticalOffset;watch.Restart();timer1.Start();}};
 timer1.Tick+=delegate{pos+=speed.Value*watch.Elapsed.TotalSeconds;watch.Restart();v.ScrollToVerticalOffset(pos);if(pos>=v.ScrollableHeight)timer1.Stop();};
 var grip=T("⠿   KAVİS",13,accent);grip.Cursor=Cursors.SizeAll;grip.MouseLeftButtonDown+=delegate{w.DragMove();};
 var p=new StackPanel();p.Children.Add(Row(grip,Btn("▶ / Ⅱ",toggle,true),Btn("↺",()=>{pos=0;v.ScrollToTop();}),T("Hız",12),speed,Btn("A−",()=>text.FontSize=Math.Max(18,text.FontSize-2)),Btn("A+",()=>text.FontSize=Math.Min(74,text.FontSize+2)),Btn("×",w.Close)));p.Children.Add(v);
 w.Content=Box(p,"#F00A0A0E",20,10);w.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Space){toggle();e.Handled=true;}if(e.Key==Key.Escape)w.Close();};w.Closed+=delegate{timer1.Stop();};w.Show();
 }
 void Widget(string type,Placement saved=null){
 var w=new Window();StyleWindow(w);w.Topmost=false;w.ShowActivated=false;w.Left=mainArea.Right-285;w.Top=mainArea.Top+70+widgets.Count*40;
 var p=new StackPanel{Width=238};var grip=T("⠿  "+type,14,accent);grip.Width=170;grip.Cursor=Cursors.SizeAll;grip.MouseLeftButtonDown+=delegate{w.DragMove();};
 p.Children.Add(Row(grip,Btn("×",w.Close)));var t=T("",type=="Saat"?36:17);t.TextWrapping=TextWrapping.Wrap;t.MaxHeight=176;p.Children.Add(t);
 Action update=()=>{switch(type){case "Saat":t.Text=Clock();break;case "Tarih":t.Text=DateTime.Now.ToString("dd MMMM yyyy\ndddd",new System.Globalization.CultureInfo("tr-TR"));break;case "Su":t.Text=(250*d.water)+" ml";break;case "Görevler":t.Text=d.tasks.Count>0?String.Join("\n",d.tasks.Take(6)):"Bekleyen görev yok";break;case "Not":t.Text=d.note;break;case "Durum":t.Text=Status();break;case "Sistem":t.Text="CPU  "+cpu+"%    RAM  "+ram+"%";break;case "Odak":t.Text=Duration();break;}};
 if(type=="Su")p.Children.Add(Btn("+ 250 ml",()=>{d.water++;Save();update();if(open&&page==0)Draw();}));
 var location=saved??new Placement{type=type,x=w.Left,y=w.Top};
 if(saved==null){d.widgets.Add(location);Save();}
 double vx=SystemParameters.VirtualScreenLeft,vy=SystemParameters.VirtualScreenTop;
 w.Left=Math.Min(Math.Max(vx,location.x),Math.Max(vx,vx+SystemParameters.VirtualScreenWidth-260));w.Top=Math.Min(Math.Max(vy,location.y),Math.Max(vy,vy+SystemParameters.VirtualScreenHeight-100));
 w.LocationChanged+=delegate{if(!closing&&w.IsVisible){location.x=w.Left;location.y=w.Top;dirty=true;}};
 w.Tag=update;update();w.Content=Glass(p,22,12);widgets.Add(w);w.Closed+=delegate{widgets.Remove(w);if(!closing){d.widgets.Remove(location);Save();}};w.Show();
 }
 void Wallpaper(){
 dialog=true;try{var p=new Microsoft.Win32.OpenFileDialog{Filter="Resim|*.jpg;*.bmp;*.png"};if(p.ShowDialog(prefs!=null&&prefs.IsVisible?prefs:this)==true&&MessageBox.Show("Seçilen resim Windows masaüstü arka planı olsun mu?","Kavis",MessageBoxButton.YesNo)==MessageBoxResult.Yes&&!SystemParametersInfo(20,0,p.FileName,3))MessageBox.Show("Arka plan değiştirilemedi.");}finally{dialog=false;}}
}
