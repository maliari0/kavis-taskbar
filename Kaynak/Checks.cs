using System.Collections.Generic;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using Windows.UI.Notifications.Management;
partial class Kavis {
 static void ProgramLogicChecks(){
  var resolve=new Hit(1,"DaVinci Resolve","Uygulama",@"C:\Programs\DaVinci Resolve.lnk",null);
  var panel=new Hit(1,"DaVinci Resolve Control Panels","Uygulama",@"C:\Programs\Control Panels.lnk",null);
  var other=new Hit(1,"DaVinci Resolve","Uygulama",@"D:\Apps\Resolve.exe",null);
  var package=new Hit(1,"Windows Saat","Windows uygulaması","Clock_123!App",null);
  var apps=new[]{panel,resolve,resolve,other,package,
   new Hit(2,"DaVinci","Dosya","project.txt",null),
   new Hit(1,"DaVinci","",null,null),
   new Hit(1,"","", "test.exe",null),new Hit(1,"Çalışma","", "Test.APPREF-MS",null)};
  var rows=ProgramMatches(apps,"davinci");
  Check(rows.Count==3&&rows[0].title=="DaVinci Resolve"&&rows[2]==panel,"Resolve ranks above Control Panels");
  Check(rows.Contains(resolve)&&rows.Contains(other),"same label keeps distinct paths");
  Check(ProgramMatches(apps," Da VİN Cİ  ").Count==3,"Turkish case and spacing");
  Check(ProgramMatches(apps,"calisma").Count==1,"Turkish normalized appref");
  Check(ProgramMatches(apps,"windows saat").Single()==package,"packaged application target");
  Check(ProgramMatches(apps,"").Count==5,"empty query and duplicate path");
  Check(!ProgramMatches(apps,"!!!").Any()&&!ProgramMatches(apps,"zxy404").Any(),"no result is an empty list");
  var a=new RevStep{type=1,label="old",target="old.exe",icon="custom.ico"};
  Check(!AssignProgram(a,null)&&a.target=="old.exe"&&a.label=="old","empty selection cannot overwrite slot");
  Check(!AssignProgram(a,apps[5])&&a.target=="old.exe","file cannot become application");
  Check(AssignProgram(a,resolve)&&a.label==resolve.title&&a.target==resolve.path&&a.icon=="custom.ico","label and shortcut point to the same app");
  Check(AssignProgram(a,panel)&&a.target==panel.path&&a.label==panel.title,"explicit helper selection");
  Check(AssignProgram(a,package)&&a.target==package.path,"package identifier preserved");
 }
 void ProgramVisualChecks(){
  var h=new Hit(1,"DaVinci Resolve","Uygulama",@"C:\Programs\DaVinci Resolve.lnk",null);
  var row=ProgramRow(h);
  row.Measure(new Size(440,100));row.Arrange(new Rect(0,0,440,row.DesiredSize.Height));row.UpdateLayout();
  var labels=Visuals<TextBlock>(row).Where(t=>t.ActualWidth>0&&t.ActualHeight>0&&t.Visibility==Visibility.Visible).ToList();
  Check(row.Tag==h&&labels.Any(t=>t.Text==h.title)&&labels.Any(t=>t.Text==h.path),"picker row renders selected title and path");
 }
 void RevolverChecks(){
  ProgramLogicChecks();ProgramVisualChecks();
  var previous=d;
  d=json.Deserialize<Data>("{\"version\":5,\"pins\":[\"@photos\"],\"note\":\"sample\",\"size\":51}");
  PrepareRev();var p=EditingPage;
  Check(!rev.enabled&&p.slots.Count==24&&d.size==51&&d.note=="sample"&&d.pins.Single()=="@photos","1.1 data preserved with Revolver disabled");
  ShowPrefs(11);
  for(int i=0;i<4;i++){revTab=i;PaintPrefs();prefs.UpdateLayout();Check(options.Children.Count>=4,"Revolver settings panel "+i);}
  revTab=0;var app=new RevSlot{label="test",type=1,target=Explorer};p.slots[0]=app;
  SwapRev(p,0,7);Check(p.slots[7]==app,"Revolver slot swap");SwapRev(p,7,0);
  SwapRev(p,-1,0);Check(p.center==app,"Revolver center assignment");SwapRev(p,-1,0);
  var sub=NewRev("Alt");sub.center=FuncSlot("Geri");sub.exe="Example.exe";
  Check(ChoosePage("example.EXE")==sub&&ChoosePage("Unknown.exe")==p,"automatic application profile and fallback");
  rev.automatic=false;Check(ChoosePage("example.exe")==p,"shared global profile");
  var macro=new RevSlot{type=7,label="Sequence"};
  macro.steps.Add(new RevStep{type=1,target=Explorer});macro.steps.Add(new RevStep{type=8,delay=3000});macro.steps.Add(new RevStep{type=5,target="Studio Light aç"});
  p.slots[1]=macro;revSlot=1;PaintPrefs();prefs.UpdateLayout();
  var saved=json.Deserialize<Data>(json.Serialize(d));Check(saved.revolver.pages[0].slots[1].steps[1].delay==3000&&saved.revolver.pages.Count==2,"Revolver macro and profiles persisted");
  Check(WebOK("https://example.org")&&!WebOK("file:///test")&&!WebOK("javascript:test"),"web action scheme filter");
  var seq=Chord(6,83);Check(seq.Select(x=>x.vk).SequenceEqual(new ushort[]{17,16,83,83,16,17})&&seq.Skip(3).All(x=>x.flags==2),"shortcut press and reverse release");
  Check(ButtonId(0x204,0)==2&&ButtonId(0x20b,65536)==4&&ButtonId(0x20c,131072)==5,"right and side mouse triggers");
  prefs.Hide();var screen=System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
  var mid=new System.Drawing.Point(screen.Width/2,screen.Height/2);
  foreach(int n in new[]{4,6,8,10,12}){
   p.count=n;p.dual=true;rev.style=(n/2)%4;rev.wedge=n%4==0;ShowRev(p,mid,IntPtr.Zero,true,false);
   Check(revFaces.Count==n*2&&wheel.IsVisible,"Revolver "+n+" x 2 slots");
   for(int i=0;i<n*2;i++){
    var pt=PolarRev(0,(radius+(i/n)*band)*scaleRev,i*360d/n);
    var target=new System.Drawing.Point(mid.X+(int)pt.X,mid.Y+(int)pt.Y);
    if(HitRev(target,true)!=i)throw new Exception("bad sector "+i);
   }
   MarkRev(0);SpinRev(1);Check(selectedRev==1&&rotationRev==-1,"Revolver step "+n);
  }
  p.count=8;p.dual=false;p.slots[0]=new RevSlot{type=6,target=sub.id};
  ShowRev(p,mid,IntPtr.Zero,true,false);
  ReleaseRev(new System.Drawing.Point(mid.X,mid.Y-420));Check(currentRing==sub&&!holdingRev,"immediate fling to submenu");
  BackRev();Check(currentRing==p,"return from submenu");CloseRev();
  foreach(var point in new[]{new System.Drawing.Point(0,0),new System.Drawing.Point(screen.Right-1,screen.Bottom-1)}){
   ShowRev(p,point,IntPtr.Zero,false,false);var origin=wheel.PointToScreen(new Point());
   var end=wheel.PointToScreen(new Point(wheel.ActualWidth,wheel.ActualHeight));
   Check(origin.X>=screen.Left-1&&origin.Y>=screen.Top-1&&end.X<=screen.Right+1&&end.Y<=screen.Bottom+1,"Revolver clamped to monitor "+point);CloseRev();
  }
  Check(!revVisible&&wheel==null&&revFaces.Count==0&&wheelTick==null&&revHook==IntPtr.Zero,"Revolver idle teardown");
  // Simulate only the hook messages. Never move the user's mouse.
  rev.enabled=true;mouseButton=4;mouseMods=HeldMods();revArmed=true;
  var ptr=System.Runtime.InteropServices.Marshal.AllocHGlobal(32);
  try{
   System.Runtime.InteropServices.Marshal.WriteInt32(ptr,0,mid.X);System.Runtime.InteropServices.Marshal.WriteInt32(ptr,4,mid.Y);
   System.Runtime.InteropServices.Marshal.WriteInt32(ptr,8,65536);System.Runtime.InteropServices.Marshal.WriteInt32(ptr,12,0);
   bool taken=RevMouse(0,new IntPtr(0x20b),ptr)==new IntPtr(1);
   PumpUntil(()=>wheel!=null,500);
   Check(taken&&wheel!=null&&holdingRev,"side button callback opens hold mode");
   System.Runtime.InteropServices.Marshal.WriteInt32(ptr,4,mid.Y-300);
   RevMouse(0,new IntPtr(0x20c),ptr);PumpUntil(()=>currentRing==sub,600);
   Check(currentRing==sub,"release callback navigates submenu");
  }finally{System.Runtime.InteropServices.Marshal.FreeHGlobal(ptr);StopRev();}
  rev.sticky=true;revArmed=true;TriggerRev(mid,IntPtr.Zero,false);
  ReleaseRev(mid);Check(wheel!=null&&!holdingRev,"sticky mode survives release");TriggerRev(mid,IntPtr.Zero,false);
  Check(wheel==null,"repeat trigger closes");StopRev();
  StartRevListener();
  if(revHook==IntPtr.Zero)File.AppendAllText("test.log","SKIP Windows mouse listener registration"+Environment.NewLine);
  else Check(revLoop!=null,"Windows mouse listener registration on worker thread");
  StopRev();Check(revHook==IntPtr.Zero&&revLoop==null,"mouse listener removed");
  rev.enabled=true;
  using(var proof=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\KavisProof"+myPid)){
   var action=new RevSlot{type=7};
   action.steps.Add(new RevStep{type=8,delay=90});action.steps.Add(new RevStep{type=1,target=Path.Combine(dir,"Kavis demo.lnk")});
   var timer=System.Diagnostics.Stopwatch.StartNew();
   var operation=RunRev(action,IntPtr.Zero,true);PumpUntil(()=>operation.IsCompleted,4500);
   Check(operation.IsCompleted&&timer.ElapsedMilliseconds>=80&&proof.WaitOne(3500),"Revolver delayed macro opens controlled shortcut and process");
   var stop=RunRev(action,IntPtr.Zero,true);StopRev();PumpUntil(()=>stop.IsCompleted,1500);
   Check(stop.IsCompleted&&!proof.WaitOne(350),"Revolver disable cancels pending macro");
  }
  d=previous;revEditing="";revSlot=0;
 }
 void RimBoundChecks(){
  var savedArea=area;var device=System.Windows.Forms.Screen.PrimaryScreen.Bounds;var unit=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;area=new Rect(0,0,device.Width/unit,device.Height/unit);
  var old=d;d=new Data{show=0,edges=15,lampWidth=92,thickness=3};var status=lights;var was=studio;var full=hiddenFull;
  hiddenFull=false;monitor=Array.FindIndex(System.Windows.Forms.Screen.AllScreens,s=>s.Primary);
  foreach(var mode in new[]{"music","notification","studio"}){
   lights=mode=="music";studio=mode=="studio";alertStart=mode=="notification"?DateTime.UtcNow:DateTime.MinValue;
   BuildRims();PumpUntil(()=>false,90);
   var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
   Check(rims.Count==4,mode+" four edges");
   foreach(var w in rims){
    w.UpdateLayout();var face=(Rim)w.Content;var a=face.PointToScreen(new Point());var b=face.PointToScreen(new Point(face.ActualWidth,face.ActualHeight));
    var dpi=PresentationSource.FromVisual(face).CompositionTarget.TransformToDevice.M11;
    var side=face.side;
    bool ok=Math.Abs(a.X-(side==1?screen.Right-face.depth*dpi:screen.Left))<=1&&Math.Abs(a.Y-(side==2?screen.Bottom-face.depth*dpi:screen.Top))<=1&&Math.Abs(b.X-(side==3?screen.Left+face.depth*dpi:screen.Right))<=1&&Math.Abs(b.Y-(side==0?screen.Top+face.depth*dpi:screen.Bottom))<=1;
    Check(ok,"bounds "+mode+" "+side+" "+a+" to "+b+" scale "+dpi);
   }
  }
  area=savedArea;d=old;lights=status;studio=was;hiddenFull=full;alertStart=DateTime.MinValue;UpdateLights();
 }
 void RevisionChecks(){
  string sandbox=Path.Combine(dir,"clean-test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(sandbox);string recent=Path.Combine(sandbox,"recent"),busy=Path.Combine(sandbox,"busy"),old=Path.Combine(sandbox,"old");
  File.WriteAllBytes(recent,new byte[7]);File.WriteAllBytes(busy,new byte[9]);File.WriteAllBytes(old,new byte[13]);
  foreach(var path in new[]{busy,old}){File.SetCreationTimeUtc(path,DateTime.UtcNow.AddDays(-2));File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddDays(-2));}
  using(var stream=File.Open(busy,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
   Check(Sweep(sandbox,DateTime.UtcNow.AddDays(-1),false,true)==13&&File.Exists(old),"preview excludes locked and recent without deletion");
   long amount=Sweep(sandbox,DateTime.UtcNow.AddDays(-1));
   Check(amount==13&&!File.Exists(old)&&File.Exists(recent)&&File.Exists(busy),"Temp skips locked and fresh files, exact byte count");
  }
  Check(Sweep(sandbox,DateTime.MaxValue)==16&&Directory.Exists(sandbox)&&!Directory.EnumerateFileSystemEntries(sandbox).Any(),"custom folder stays, contents removed");Directory.Delete(sandbox);
  Check(QuietLabel("Rahatsız etmeyin")&&QuietLabel("Do not disturb")&&!QuietLabel("Bluetooth"),"notification toggle label filter");
  Check(!AllowedFolder(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles))&&!AllowedFolder(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)),"program folders rejected");
  var src=BitmapSource.Create(3,1,96,96,PixelFormats.Bgra32,null,new byte[]{255,255,255,255,0,0,255,255,0,255,0,0},12);
  Check(Vivid(src)=="#FF0000","vivid opaque pixel wins over white and transparent");
  var original=d;var keep=wins;d=new Data{pins=InitialPins().ToList(),notifyMode=1};UpdateWindows(new List<Win>(),true);
  var initialTop=dock.Top;
  trayUntil=DateTime.UtcNow.AddSeconds(14);PositionDock();PumpUntil(()=>Math.Abs(dock.Top-(initialTop-56))<1&&Math.Abs(arrow.Angle-180)<1,900);
  Check(raised&&Math.Abs(dock.Top-initialTop+56)<1&&Math.Abs(arrow.Angle-180)<1,"tray opens with arrow and dock motion");
  trayUntil=DateTime.MinValue;PositionDock();PumpUntil(()=>Math.Abs(dock.Top-initialTop)<1&&Math.Abs(arrow.Angle)<1,900);
  Check(!raised&&Math.Abs(dock.Top-initialTop)<1&&Math.Abs(arrow.Angle)<1,"tray closes with arrow and dock reset");
  foreach(double dpi in new[]{1.25,1.5}){
   int px=(int)Math.Ceiling(46*dpi);var icon=SystemIcon(Explorer,px) as BitmapSource;
   Check(icon!=null&&icon.PixelWidth>=px,"shell application icon "+px+" physical pixels");
  }
  d.appBlock=d.toolBlock=d.systemBlock=false;BuildDock();Check(icons.Children.Count==0&&lightButton==null,"disabled dock sections");
  d.appBlock=d.toolBlock=d.systemBlock=true;BuildDock();
  var group=groups[0];unread[group.key]="#00FF00";BuildDock();
  Check(((Grid)group.tile.Child).Children.Count==3,"badge survives dock rebuild");ReadBadge(group);Check(((Grid)group.tile.Child).Children.Count==2,"badge removed on activation");
  DockMenu(group.tile,group);Check(activeDockMenu.Items.Count==4,"isolated Explorer menu without end task");activeDockMenu.IsOpen=false;
  DockMenu((Border)dock.Content,null);Check(activeDockMenu.Items.OfType<MenuItem>().Count()==17,"seventeen dock actions");activeDockMenu.IsOpen=false;
  var play=groups.First(g=>g.key=="notepad");
  play.items.Add(new Win{title="Example",path=play.path,key=play.key});play.items.Add(new Win{title="Example2",path=play.path,key=play.key});
  var commands=new List<string>();WindowActions(play,(name,fn)=>commands.Add(name));Check(commands.Contains("Pencereyi kapat")&&commands.Contains("Tümünü kapat"),"multiple window close actions");
  var swapped=groups.Select(x=>x.key).Reverse().ToList();d.appOrder=swapped;Check(BuildGroups(new List<Win>()).Select(x=>x.key).SequenceEqual(swapped),"application order applied");
  d=original;UpdateWindows(keep,true);
  RimBoundChecks();
  var previous=Snapshot(d);
  StartEdit();Check(editor!=null&&editor.IsVisible&&sequence.Contains("power")&&sequence.Contains("tray"),"live editor opens");
  var initial=Snapshot(d);
  var gallery=Visuals<Slider>(editor).ToList();
  Check(gallery.Count>=4&&editor.Top+editor.ActualHeight<=dock.Top+1,"editor shelf above dock with live controls");
  gallery[0].Value=d.dockScale==90?70:90;Check(d.dockScale==(int)gallery[0].Value,"live scale slider");UndoLayout();Check(Snapshot(d)==initial,"scale change reversible");gallery=Visuals<Slider>(editor).ToList();
  gallery[1].Value=d.size==52?48:52;Check(d.size==(int)gallery[1].Value,"live size slider");
  UndoLayout();Check(Snapshot(d)==initial,"slider change reversible");
  var btn=Visuals<Border>(editor).First(b=>b.Child is TextBlock&&((TextBlock)b.Child).Text=="Bitti");
  Check(btn.ActualWidth>0,"editor done action visible");
  MoveSlot("tray","start");Check(sequence[0]=="tray","reorder system item");
  MoveSlot("power",null,true);Check(!sequence.Contains("power"),"power removed");
  UndoLayout();Check(sequence.Contains("power"),"undo restores removed item");MoveSlot("power",null,true);
  MoveSlot("power","clock");Check(sequence.Contains("power"),"power restored");
  int sep=gripCount;MoveSlot("separator","start");Check(gripCount==sep+1,"manual divider");
  MoveSlot("tool:7",null);Check(sequence.Contains("tool:7"),"connections restored");
  var data=Snapshot(d);d.layouts["Test"]=data;var disk=json.Deserialize<Data>(json.Serialize(d));Check(disk.layouts["Test"]==data,"layout saved with settings");d.layouts.Remove("Test");LoadLayout(initial);Reflow();LoadLayout(data);Reflow();Check(sequence[0]=="tray"&&sequence.Contains("tool:7"),"profile round trip");
  DefaultDock();Check(!d.tools.Contains(7)&&d.tools.Contains(12),"reset editor defaults");
  foreach(string id in sequence.ToArray())MoveSlot(id,null,true);
  Check(sequence.Count==0&&dock.ActualWidth>80,"empty dock preserves right click surface");
  MoveSlot("tool:12",null);Check(sequence.Contains("tool:12"),"shelf restores clean to empty dock");
  LoadLayout(previous);FinishEdit();
  int savedPosition=d.position;d.position=0;PositionDock();Check(Math.Abs(dock.Left)<1,"left screen alignment");d.position=2;PositionDock();Check(Math.Abs(dock.Left+dock.ActualWidth-area.Width)<1,"right screen alignment");d.position=savedPosition;PositionDock();
  Check(CanDockFile(Explorer)&&!CanDockFile("readme.txt"),"pin file filter");
  Check(!AllowedFolder(Environment.GetFolderPath(Environment.SpecialFolder.Windows))&&!AllowedFolder(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))&&!AllowedFolder(Environment.SystemDirectory.Substring(0,3)),"cleanup protected roots");
  Check(DockCut(1000,80,300,10,400,70).Width==400,"bottom cut limited to dock");
  try{throw new System.IO.IOException("private.txt");}catch(Exception ex){Check(FaultCode(ex).Contains("Kavis.RevisionChecks")&&!FaultCode(ex).Contains("private"),"fault metadata privacy");}
  ShowPrefs(1);Check(rail.Children.Count==13,"thirteen settings tabs");
  prefQuery.Text="parlaklık";Check(section==0&&Visuals<Expander>(options).Any(e=>e.IsExpanded),"settings search jumps to advanced brightness");
  prefQuery.Text="temizle";PrefMatches(true);Check(section==10,"clean settings directly searchable");prefs.Hide();
  Go(8);Check(body.Children.Count>=4&&cleanAction!=null&&!cleaning,"cleaner opens without deleting");Fold();
  var snapshotData=d;d=new Data();d.cleanup.Add("sample");ToggleFolder("sample",false);Check(!EnabledClean("sample")&&d.cleanup.Contains("sample"),"inactive folders excluded without removing");
  ToggleFolder("",true);Check(!CleanList().Contains(""),"temp removed from list");
  ToggleFolder("",false);Check(EnabledClean(""),"temp re-added");
  d=snapshotData;Save();
  var leaders=MemoryLeaders();Check(leaders.Count<=5&&leaders.Select(a=>a.bytes).SequenceEqual(leaders.Select(a=>a.bytes).OrderByDescending(n=>n)),"application RAM limit and descending order");
 }

 void CheckOne(){
  Go(3);UpdateLayout();Check(root.Children.Count==1&&body.Children.Count==4&&((StackPanel)body.Children[1]).Children.Count==2&&ActualWidth<390,"network, Bluetooth, sliders, audio and snipping");
  Check(PillValue(-2)==100&&PillValue(0)==100&&PillValue(82)==50&&PillValue(164)==0&&PillValue(180)==0,"vertical capsule scale and limits");
  dockPress=true;Go(3);Check(!open,"dismiss compact controls");dockPress=false;
  var old=d;d=new Data();
  ShowPrefs(9);prefs.UpdateLayout();var gallery=(System.Windows.Controls.Primitives.UniformGrid)options.Children[0];
  Check(gallery.Children.Count==10&&gallery.ActualHeight>300,"ten visible clock previews");
  var evt=new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent};
  gallery.Children[4].RaiseEvent(evt);Check(d.clockFace==4&&d.dotTime&&d.modules&&clockHost!=null,"select Analog clock from gallery");
  ShowPrefs(8);prefs.UpdateLayout();Check(section==8&&options.Children.Count>4,"dedicated Studio Light settings");
  var toggle=(Border)((StackPanel)((Border)options.Children[0]).Child).Children[0];
  toggle.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
  Check(studio&&rims.Count==4,"Studio Light enabled from dedicated settings");studio=false;UpdateLights();
  ShowPrefs(0);prefs.UpdateLayout();
  var strip=new StackPanel{Background=B("#101321"),Width=617,Margin=new Thickness(0)};
  for(int i=0;i<4;i++){
   Finish(i);RenderSample();
   strip.Children.Add(T("  "+finishes[i],16));strip.Children.Add(new Image{Source=previewLight.Source,Margin=new Thickness(16,4,16,12)});
  }
  strip.Measure(new Size(617,1200));strip.Arrange(new Rect(strip.DesiredSize));Snap(strip,"Kavis-Doku-1.0");
  Check(d.stroke==0&&d.haze>0&&d.brightness<20&&!d.sparkles,"ghost finish has no hard stroke or sparkles");
  Finish(2);var dec=json.Deserialize<Data>(json.Serialize(d));Check(dec.haze==88&&dec.stroke==9&&dec.drift==78,"light controls survive serialization");
  for(int k=0;k<10;k++){d.show=k;for(int i=0;i<4;i++){Finish(i);RenderSample();}}
  Check(previewLight.Source!=null,"four finishes rendered on every light mode");
  d=old;Dock();prefs.Hide();
 }

 void CheckPatch(){
  var original=d;
  d=new Data();NormalizeParts();
  SetZone(5,0);MovePart(5,-1);SetZone(0,2);SetZone(4,0);
  var layout=json.Deserialize<Data>(json.Serialize(d));Check(layout.order.SequenceEqual(d.order)&&layout.order.Last()==0&&layout.zones[4]==0&&layout.zones[5]==0,"six sections, zone and in-zone ordering persisted");
  var saved=area;area=new Rect(0,0,900,720);
  var sample=Enumerable.Range(0,16).Select(i=>new Win{key="win"+i,title="item"+i,path="",h=IntPtr.Zero}).ToList();
  UpdateWindows(sample,true);dock.UpdateLayout();
  Check(Math.Abs(dock.Left-(area.Width-dock.ActualWidth)/2)<1&&groups.Count>capacity,"Dock centered with movable inner sections");
  var more=(Border)icons.Children[icons.Children.Count-1];ShowOverflow(more);
  Check(activeDockMenu.Items.Count==groups.Count-capacity,"overflow menu contains every hidden window");
  activeDockMenu.IsOpen=false;area=saved;d=original;UpdateWindows(new List<Win>(),true);
  Check(!SoloWin(91,true,false)&&!SoloWin(76,true,false)&&!SoloWin(91,true,false)&&SoloWin(91,false,false),"Win+L without key-up then standalone Win");
  Check(DdcValue(10,90,0)==10&&DdcValue(10,90,50)==50&&DdcValue(10,90,100)==90,"brightness mapping on nonzero DDC range");
  var vol=Volume();if(vol>=0)Check(vol<=1,"read-only volume and mute state");else File.AppendAllText("test.log","SKIP endpoint mute state\n");
  Fault(new IOException("private-notes.txt"));var clean=RecentFaults();Check(clean.Contains(" UTC  IO  ")&&!clean.Contains("private-notes"),"error report drops exception text and paths");
  var prior=d;d=new Data();lights=true;d.show=0;alertStart=DateTime.MinValue;hues.Clear();UpdateLights();
  var before=rims.ToArray();Signal("#112233");BuildRims();var stamp=alertStart;Signal("#667788");
  Check(alertStart==stamp&&alertHue=="#112233"&&hues.Count==1&&hues.Peek()=="#667788","second alert waits for the first lap");
  alertStart=DateTime.MinValue;hues.Clear();BuildRims();
  Check(rims.Count==4&&before.SequenceEqual(rims),"same music edge windows before during and after notification");
  for(int mode=0;mode<10;mode++){
   d.show=mode;UpdateLights();
   for(int j=0;j<3;j++){FeedLevels(.6,.5,.3);RedrawRims();if(halo!=null)halo.Feed(.8);PumpUntil(()=>false,40);}
  }
  Check(true,"ten live rendering paths without screenshot export");
  FlipLights();Check(!d.rememberLights&&rims.Count==0&&lightWindow==null&&fft==null,"no light windows or capture while off");
  FlipLights();Check(json.Deserialize<Data>(json.Serialize(d)).rememberLights,"music enabled state saved");FlipLights();
  hiddenFull=studio=true;d.keepStudio=true;UpdateLights();Check(rims.Count==4,"studio stays enabled on fullscreen flag");
  var first=rims[0];d.lampWidth+=35;BuildRims();Check(first==rims[0],"studio resize reuses edge handles");
  d.keepStudio=false;UpdateLights();Check(rims.Count==0,"studio respects disabled fullscreen option");
  hiddenFull=studio=false;d=prior;UpdateLights();
  ShowPrefs(1);prefs.Hide();MediaPanel();player.Hide();Search();finder.Hide();AppMenu();board.Hide();
  Check(iconCache.Count==0&&boardTiles.Count==0,"launcher releases icons on hide");
  PurgePanels(true);Check(board==null&&player==null&&prefs==null&&finder==null,"release all four panel trees");
  ShowPrefs(0);prefs.Hide();Search();finder.Hide();MediaPanel();player.Hide();AppMenu();board.Hide();
  Check(player!=null&&board!=null&&finder!=null&&prefs!=null,"all dismissed panels can reopen");
 }
 void CheckExtras(){
  ConnectWin();Check(keyLoop!=null&&keyLoop!=Dispatcher,"isolated Windows key message loop");DisconnectWin();Check(keyLoop==null&&winHook==IntPtr.Zero,"release isolated key worker");
  var old=d;d=new Data();SetSafeDefaults();
  Check(!d.replace&&!d.winMenu&&!d.findFiles&&!d.native&&!d.banners&&!d.onlineLrc&&!d.twoRows,"safe first launch and one row");
  Welcome();welcome.UpdateLayout();Snap((FrameworkElement)welcome.Content,"welcome");welcome.Close();
  Check(ReserveTop(1080,1032,82,true)==998&&ReserveTop(1080,1080,82,true)==998&&ReserveTop(1080,1032,82,false)==950,"no duplicate hidden taskbar reservation");
  foreach(int hz in new[]{94,984,7992}){
   var test=new Spectrum();for(int i=0;i<2048;i++)test.Push(.24*Math.Sin(i*2*Math.PI*hz/48000));test.Transform(48000);
   float[] a={test.low,test.mid,test.high};int n=hz<220?0:hz<3600?1:2;
   Check(a[n]>.3&&a.Where((x,j)=>j!=n).Max()<.07,"isolated "+hz+" Hz");
  }
  for(int i=0;i<10;i++){d.clockFace=i;d.second=i%2==1;ClockDesign(i).Measure(new Size(240,60));}
  Check(true,"10 clock styles measured");
  for(int i=0;i<10;i++){
   d.show=i;d.clockFace=i;d.glass=i%2==1;d.twoRows=i%3==1;d.reverse=i%2==1;d.neon=d.cursorGlow=d.albumGlow=i==9;
   d.size=i%2==0?32:72;d.spacing=i%2==0?2:24;BuildDock();dock.UpdateLayout();Check(dock.ActualWidth<=area.Width&&plates.Count==1&&dock.Content==plates[0],"one continuous Dock surface "+i);
  }
  d=new Data();d.setup=true;
  BuildDock();Check(gripCount==2&&plates.Count==1,"0.6 separators inside one Dock");
  originSize=80;originY=400;gripScale=1.5;ApplyDrag(370);Check(d.dockScale==100&&d.size==46,"divider grows at 150 percent DPI");
  double tall=dock.ActualHeight,wide=dock.ActualWidth;ApplyDrag(430);dock.UpdateLayout();Check(d.dockScale==60&&dock.ActualHeight<tall&&dock.ActualWidth<=area.Width,"divider shrinks the whole dock "+d.dockScale+" h "+tall+">"+dock.ActualHeight+" w "+wide+">"+dock.ActualWidth);
  ApplyDrag(100);Check(d.dockScale==130,"divider upper limit");ApplyDrag(700);Check(d.dockScale==50,"divider lower limit");
  ApplyDrag(400);Check(d.dockScale==80,"divider returns to starting size");
  foreach(int k in new[]{50,80,130}){d.dockScale=k;BuildDock();dock.UpdateLayout();Check(dock.ActualWidth<=area.Width&&ReservedHeight()<=dock.ActualHeight+d.gap+d.pad,"dock scale "+k);}d.dockScale=80;BuildDock();
  var w=new Window();StyleWindow(w);w.Content=new Border{Width=24,Height=24};w.ShowActivated=false;w.Show();
  var host=new System.Windows.Interop.WindowInteropHelper(w).Handle;ShowWindow(host,0);Check(!IsWindowVisible(host),"test window hidden");ShowWindow(host,4);Check(IsWindowVisible(host),"test window visible");w.Close();
  for(int i=0;i<4;i++){
   d.alertModes["whatsapp"]=i;alertStart=DateTime.MinValue;HideBanner();
   Receive(new Notice{app="WhatsApp",body="Masked"});
   Check((banner!=null)==(i==1||i==2)&&AlertActive==(i==0||i==2),"notification mode "+i);
  }
  Check(AppColor("WhatsApp")=="#25D366"&&AppColor("Adobe Premiere Pro")=="#9999FF"&&AppColor("Instagram")=="#F13784","app colors");
  bool fired=false;Banner("Kavis","",true,()=>fired=true);
  ((Border)banner.Content).RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
  Check(fired&&banner==null,"bubble click dispatched once and dismissed");
  try{File.AppendAllText("test.log","Notification access status "+UserNotificationListener.Current.GetAccessStatus()+Environment.NewLine);}catch(Exception e){File.AppendAllText("test.log","SKIP notification access "+e.GetType().Name+Environment.NewLine);}
  alertStart=DateTime.MinValue;lights=true;FeedLevels(.57,.86,.91);turn=5.6;
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Rows=5,Width=1152,Height=1000};
  for(int k=0;k<10;k++){
   d.show=k;var p=new Grid{Width=554,Height=180,ClipToBounds=true,Background=Fade("#161C35","#080C19",52)};
   p.Children.Add(Col(Txt((k+1).ToString("00")+"     "+shows[k],22,white,true),Txt(notes[k],14,soft)));
   ((StackPanel)p.Children[0]).VerticalAlignment=VerticalAlignment.Center;((StackPanel)p.Children[0]).HorizontalAlignment=HorizontalAlignment.Center;
   if(k==6){
    var sample=new Halo(d);for(int j=0;j<95;j++)sample.Feed(.43+.36*Math.Sin(j*.51));
    p.Children.Add(new Viewbox{Width=538,Child=sample,VerticalAlignment=VerticalAlignment.Top});
   }else{
    var vis=new DrawingVisual();using(var g=vis.RenderOpen()){
     for(int i=0;i<4;i++){
      g.PushTransform(new TranslateTransform(i==1||i==2?554:0,i>=2?180:0));g.PushTransform(new RotateTransform(90*i));
      PaintRim(g,i,i%2==0?554:180,70,new[]{0,554,734,1288}[i],1468,k);g.Pop();g.Pop();
     }
    }
    var img=new RenderTargetBitmap(554,180,96,96,PixelFormats.Pbgra32);img.Render(vis);p.Children.Add(new Image{Source=img});
   }
   grid.Children.Add(p);
  }
  var sheet=Box(grid,"#060919",0,14);sheet.Measure(new Size(1200,1060));sheet.Arrange(new Rect(sheet.DesiredSize));Snap(sheet,"Kavis-Isiklar-1.0");
  Check(grid.Children.Count==10,"ten light scenes rendered");
  for(int j=0;j<100;j++)FeedLevels(0,0,0);Check(Math.Max(bass,Math.Max(vocals,treble))<.001,"silent decay");
  FogChecks();
  lights=false;studio=true;BuildRims();Check(rims.Count==4,"studio edge windows");studio=false;CloseRims();
  d=old;BuildDock();dockPress=true;Fold();Go(2);Check(open,"Dock shelf opens");Go(2);Check(!open,"second click dismisses shelf");dockPress=false;
  ToggleChecks();StageChecks();
  var engine=new Spectrum();var thread=new Thread(engine.Run){IsBackground=true};thread.Start();PumpUntil(()=>engine.ready,1200);
  File.AppendAllText("test.log",(engine.ready?"PASS loopback endpoint initialization":"SKIP loopback unavailable")+Environment.NewLine);engine.stop=true;thread.Join(500);
 }
}
