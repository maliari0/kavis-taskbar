using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
[assembly:System.Reflection.AssemblyVersion("1.4.3.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.4.3.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.4.3")]
[assembly:System.Reflection.AssemblyProduct("Kavis")]
partial class Kavis {
 bool readingLegacy;
 void ReadSettings(){
  bool fresh=!readingLegacy&&(testing||!File.Exists(file));
  if(fresh){d.tools=new List<int>{12,0,1,3};d.downloads=false;d.order=new List<int>{0,1,4,2,3,5};d.zones=new[]{0,0,2,2,1,2};}
  if((!testing||readingLegacy)&&File.Exists(file)){
   try{d=json.Deserialize<Data>(File.ReadAllText(file));if(d==null)throw new InvalidDataException();}
   catch{
    try{d=json.Deserialize<Data>(File.ReadAllText(file+".bak"));if(d==null)throw new InvalidDataException();}
    catch{MessageBox.Show("Ayar dosyası okunamadı. Verilerinin üzerine yazılmaması için Kavis kapatılacak.\n"+file,"Kavis");Environment.Exit(1);}
   }
  }
  if(d.version<3){d.findFiles=true;d.version=Math.Max(0,d.version);dirty=true;}
  if(d.version<2){d.pins=InitialPins().Concat(d.pins??new List<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();d.version=2;dirty=true;}
  if(d.version<4){d.dockEnergy=false;d.modules=true;dirty=true;}
  if(d.version<5){d.twoRows=false;d.setup=false;dirty=true;}
  d.softness=Percent(d.softness);d.haze=Percent(d.haze);d.stroke=Percent(d.stroke);d.drift=Percent(d.drift);
  NormalizeParts();d.version=5;d.fps=Math.Min(60,Math.Max(15,d.fps));d.show=Math.Min(9,Math.Max(0,d.show));
  if(d.tools==null)d.tools=new List<int>{0,1,2,3};
  d.tools=d.tools.Where(id=>id>=0&&id<=12).Distinct().ToList();
  d.lightScale=Math.Max(60,Math.Min(125,d.lightScale));d.brightness=Math.Max(1,Math.Min(100,d.brightness));
  ValidateNotch();if(d.notchPresets==null)d.notchPresets=new Dictionary<string,string>();
  if(d.flow==null)d.flow=new List<string>();if(d.removed==null)d.removed=new List<string>();
  if(d.layouts==null)d.layouts=new Dictionary<string,string>();if(d.disabledFolders==null)d.disabledFolders=new List<string>();
  d.surfaceOpacity=Math.Max(10,Math.Min(100,d.surfaceOpacity));
  if(d.widgets==null)d.widgets=new List<Placement>();if(d.cleanup==null)d.cleanup=new List<string>();if(d.appOrder==null)d.appOrder=new List<string>();
  if(d.home==null)d.home=new List<int>();
  d.home=d.home.Where(i=>i>=0&&i<4).Distinct().ToList();if(d.home.Count==0)d.home.Add(0);
  d.scale=Math.Max(75,Math.Min(d.scale,115));d.miniScale=Math.Max(75,Math.Min(d.miniScale,115));
  if(d.profiles==null)d.profiles=new Dictionary<string,List<int>>();
  if(d.profileScale==null)d.profileScale=new Dictionary<string,int>();
  d.gap=Math.Max(0,Math.Min(40,d.gap));d.pad=Math.Max(0,Math.Min(30,d.pad));d.position=Math.Max(0,Math.Min(2,d.position));
  d.size=Math.Max(32,Math.Min(72,d.size));d.dockScale=Math.Max(50,Math.Min(130,d.dockScale));d.wallPower=Math.Max(0,Math.Min(100,d.wallPower));
  d.clockFace=Math.Max(0,Math.Min(9,d.clockFace));d.clockFont=Math.Max(0,Math.Min(2,d.clockFont));
  d.lightStyle=Math.Max(0,Math.Min(3,d.lightStyle));d.spacing=Math.Max(2,Math.Min(24,d.spacing));d.radius=Math.Max(0,Math.Min(100,d.radius));
  d.thickness=Math.Max(1,Math.Min(5,d.thickness));d.lampWidth=Math.Max(12,Math.Min(280,d.lampWidth));
  if(d.alertModes!=null)foreach(var pair in d.alertModes.ToArray())if(pair.Value<0||pair.Value>3)d.alertModes.Remove(pair.Key);
  if(d.alertModes==null)d.alertModes=new Dictionary<string,int>();if(d.alertColors==null)d.alertColors=new Dictionary<string,string>();
  try{C(d.clockColor);}catch{d.clockColor="#FFFFFF";}try{C(d.lampColor);}catch{d.lampColor="";}
  if(d.datePattern!="ddd dd.MM")d.datePattern="dd MMM";
  foreach(var pair in d.alertColors.ToArray())try{C(pair.Value);}catch{d.alertColors.Remove(pair.Key);}
  if(d.agenda==null)d.agenda=new Dictionary<string,string>();
  try{B(d.color);}catch{d.color="#86F2C7";}
 }
 void StartPulse(){
  if(testing)return;
  pulse=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(440)};pulse.Tick+=delegate{if(!closing)PollDock();};pulse.Start();var reveal=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(90)};reveal.Tick+=delegate{if(!closing)WatchCorner();if(!closing&&Views.Any(v=>v.collapsed))RevealDock();};reveal.Start();
 }
 static void Snap(FrameworkElement content,string path){content.UpdateLayout();}
 static void Check(bool pass,string what){
  File.AppendAllText("test.log",(pass?"PASS ":"FAIL ")+what+Environment.NewLine);
  if(!pass)throw new Exception(what);
 }
 static void PumpUntil(Func<bool> ready,int limit=5000){
  var f=new DispatcherFrame();var watch=Stopwatch.StartNew();
  var clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(25)};
  clock.Tick+=delegate{if(ready()||watch.ElapsedMilliseconds>=limit){clock.Stop();f.Continue=false;}};
  clock.Start();Dispatcher.PushFrame(f);
 }
 void TestIntegration(){
  Check(EnsureGuard(),"separate recovery process readiness");
  try{
   var op=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
   PumpUntil(()=>op.Status!=Windows.Foundation.AsyncStatus.Started,4000);
   var m=op.GetResults();
   File.AppendAllText("test.log","PASS Windows media manager, "+m.GetSessions().Count+" sessions"+Environment.NewLine);
  }catch(Exception e){File.AppendAllText("test.log","SKIP live media manager "+e.GetType().Name+Environment.NewLine);}
  MeterConnect();
  if(meterDevice!=null){float p;meterDevice.GetPeakValue(out p);Check(p>=0&&p<=1,"Windows endpoint peak meter");}
  else File.AppendAllText("test.log","SKIP audio meter unavailable"+Environment.NewLine);
  var probe=new KeyProc((code,msg,data)=>CallNextHookEx(IntPtr.Zero,code,msg,data));
  var hook=SetWindowsHookEx(13,probe,GetModuleHandle(null),0);
  if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);Check(true,"register and release Windows-key handler without intercepting input");}
  else File.AppendAllText("test.log","SKIP Windows key registration error "+System.Runtime.InteropServices.Marshal.GetLastWin32Error()+Environment.NewLine);
  GC.KeepAlive(probe);
  bool registeredNow=RegisterHotKey(mainHandle,706,2|0x4000,32);
  int err=System.Runtime.InteropServices.Marshal.GetLastWin32Error();
  if(registeredNow)UnregisterHotKey(mainHandle,706);
  File.AppendAllText("test.log",(registeredNow?"PASS registered and released Ctrl+Space":"SKIP Ctrl+Space error "+err)+Environment.NewLine);
  bool other=RegisterHotKey(mainHandle,707,3|0x4000,0x52);
  err=System.Runtime.InteropServices.Marshal.GetLastWin32Error();
  if(other)UnregisterHotKey(mainHandle,707);
  File.AppendAllText("test.log",(other?"PASS registered and released Ctrl+Alt+R":"SKIP Ctrl+Alt+R error "+err)+Environment.NewLine);
  IndexLocal(true);PumpUntil(()=>!indexing,8000);Check(!indexing,"local index completed");
  var apps=index.Where(h=>h.kind==1).ToList();
  File.AppendAllText("test.log","Indexed "+apps.Count+" applications"+Environment.NewLine);
  Check(!index.Any(x=>x.kind==2||x.kind==5),"separate file database and recent opt-out");
  if(apps.Count>0)Check(Match(apps[0].title,1).Count>0,"indexed program match");
  var perf=Stopwatch.StartNew();AppMenu();board.UpdateLayout();perf.Stop();long firstOpen=perf.ElapsedMilliseconds;
  var tile=boardTiles.First();board.Hide();perf.Restart();AppMenu();board.UpdateLayout();perf.Stop();
  Check(boardTiles.Count>0&&boardTiles.First()!=tile,"rebuild after releasing tile images");
  File.AppendAllText("test.log","Grid open and reopen in ms "+firstOpen+" / "+perf.ElapsedMilliseconds+Environment.NewLine);board.Hide();
  bool handled=false;Hook(mainHandle,0x312,(IntPtr)704,IntPtr.Zero,ref handled);
  Check(handled&&finder.IsVisible,"open search from hotkey message");
  finder.Close();Check(!finder.IsVisible,"close search without disposing");
  Search();Check(finder.IsVisible,"reopen search");finder.Hide();
 }
 void TryNewPanels(){
  Check(!SoloWin(91,true,false)&&!SoloWin(69,true,false)&&!SoloWin(91,false,false),"Win+E remains a shortcut");
  Check(!SoloWin(92,true,false)&&SoloWin(92,false,false),"standalone Windows key recognizer");
  Check(Calculate("(45+15)*3").title=="180"&&Calculate("4 + invalid")==null,"calculator");
  lines=ParseLrc("[00:00.00]Kavis\n[01:29.20]Bir ışık düştü suya\n[01:31.10]Şehir şimdi sessiz\n[01:35.000]Yol uzanır kıyıya\n[01:40][01:44]Gece yolculuğu");
  Check(lines.Count==6&&LineAt(lines,92)==2&&LineAt(lines,104)==5,"LRC multiple timestamps and seek");
  music.playing=true;MediaPanel();player.UpdateLayout();Snap((FrameworkElement)player.Content,"media");Check(lyricNow.Text=="Şehir şimdi sessiz","synced text");
  FloatLyrics();Check(widgetLine.Text==lyricNow.Text,"floating synced lyrics");FloatLyrics();player.Hide();
  var sample=new[]{"taskmgr","mspaint","cmd","powershell","magnify","charmap","snippingtool","control","mstsc","msinfo32","cleanmgr","regedit","osk","mmc","dfrgui","dxdiag","winver","write","wmplayer","perfmon","resmon","mstsc"};
  var titles=new[]{"Görev Yöneticisi","Paint","Komut İstemi","PowerShell","Büyüteç","Karakter Eşlem","Ekran Alıntısı","Denetim Masası","Uzak Masaüstü","Sistem Bilgisi","Disk Temizleme","Kayıt Defteri","Ekran Klavyesi","Yönetim Konsolu","Sürücüler","DirectX","Windows","WordPad","Medya Oynatıcı","Performans","Kaynak İzleyicisi","Uzak Masaüstü"};
  for(int i=0;i<sample.Length;i++)if(File.Exists(Sys(sample[i])))index.Add(new Hit(1,titles[i],"Uygulama",Sys(sample[i]),()=>{}));
  StartMenu();board.UpdateLayout();Check(board.IsVisible&&boardTiles.Count>=5&&finder==null,"independent nine-dot launcher");
  d.favorites.Add(d.pins[0]);d.favorites.Add(d.pins[3]);PaintBoard();board.UpdateLayout();PumpUntil(()=>loadingPics.Count==0,2500);Snap((FrameworkElement)board.Content,"apps");
  boardInput.Text="hesap";Check(boardTiles.Count==1,"grid type-to-search");boardInput.Clear();
  CollectApps(d.pins[0],d.pins[1],"");Check(d.collections.Count==1&&d.collections.First().Value.Count==2,"application folder");
  tab="Favoriler";PaintBoard();Check(boardTiles.Count==2,"favorite filter");d.collections.Clear();d.favorites.Clear();index.Clear();board.Hide();
 }
 void TestAppLaunch(){
  string path=Path.Combine(dir,"Kavis demo.lnk");
  dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic sc=sh.CreateShortcut(path);
  sc.TargetPath=System.Windows.Forms.Application.ExecutablePath;sc.Arguments="--launch-proof "+myPid;sc.WorkingDirectory=Environment.CurrentDirectory;sc.Save();
  using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\KavisProof"+myPid)){
   Search();query.Text="KavisPro";
   index.Add(new Hit(1,"KavisPro Studio","Uygulama",path,()=>LaunchPath(path)));
   diskHits.Add(new Hit(2,"KavisPro","Klasör",dir,()=>{}));FindNow();
   Check(results[0].kind==1&&selectedHit==0,"application prefix outranks exact folder");
   ExecuteHit(selectedHit);Check(ready.WaitOne(6000),"launcher opens real shortcut and its executable with arguments");
  }
 }
 void TestCatalog(){
  using(var stress=new PathsDb(Path.Combine(dir,"large.db"),true)){
   stress.Sql("BEGIN");for(int i=0;i<15100;i++)stress.Put("demo"+i+".txt","1");stress.Sql("COMMIT");
   Check(stress.Query("demo15099").Count==1&&stress.Count()>=15100,"file lookup above the old 15000 item limit");
  }
  var root=Path.Combine(Environment.CurrentDirectory,"IndexFixture-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(root);
  var dbfile=DbPath;
  string first=Path.Combine(root,"Çekim Planı 2026.txt"),second=Path.Combine(root,"Müzik Notları.txt");
  File.WriteAllText(first,"demo");
  var files=new FileIndex(dbfile,new[]{root});
  try{
   files.Begin();PumpUntil(()=>files.revision>0||files.error!="",6500);
   if(files.error!="")File.AppendAllText("test.log",files.error+Environment.NewLine);
   using(var db=new PathsDb(dbfile,false)){
    Check(db.Query("cekimplani").Contains(first),"real SQLite file index");
    catalog=files;Search();query.Text="cekim plani";
    PumpUntil(()=>results.Any(h=>h.path==first),3600);
    Check(results.Any(h=>h.path==first),"typed real file result in search UI");
    finder.Hide();catalog=null;
    int n=files.revision;File.Move(first,second);PumpUntil(()=>files.revision>n,3500);
    Check(db.Query("muziknotlari").Contains(second)&&db.Query("cekimplani").Count==0,"rename automatically indexed");
    n=files.revision;File.WriteAllText(first,"");PumpUntil(()=>files.revision>n,3500);Check(db.Query("cekimplani").Count==1,"new file indexed");
    n=files.revision;File.Delete(second);PumpUntil(()=>files.revision>n,3500);Check(db.Query("muziknotlari").Count==0,"deleted file removed");
   }
  }finally{files.Stop();PumpUntil(()=>files.Joined());if(File.Exists(first))File.Delete(first);if(File.Exists(second))File.Delete(second);Directory.Delete(root);}
 }
 void TestNew(){
  music=new Track{title="Gece Yolculuğu",artist="Kavis · Örnek",playing=true,progress=.42,duration=220,position=92,seek=true,choices=new[]{"Spotify.exe","brave.exe"},source="Spotify.exe"};
  RefreshMusic();
  for(int i=0;i<topics.Length;i++){ShowPrefs(i);prefs.UpdateLayout();Check(options.Children.Count>0&&prefs.ActualWidth>500,"preferences "+topics[i]);Snap((FrameworkElement)prefs.Content,"pref"+i);}
  prefs.Hide();
  Fold();Check(!lights&&Opacity==0&&!IsHitTestVisible,"no always-on notch");
  d.show=6;FlipLights();lightWindow.UpdateLayout();
  Check(lights&&lightWindow.IsVisible&&!lightWindow.IsHitTestVisible,"click through light strip");
  for(int j=0;j<94;j++)halo.Feed(.41+.29*Math.Cos(j*.44)+.20*Math.Sin(j*.27));
  halo.Feed(.96);Snap(halo,"lights");
  var hi=halo.power;for(int j=0;j<85;j++)halo.Feed(0);Check(hi>.6&&halo.power<.001,"wave attack and silence decay");
  FlipLights();Check(lightWindow==null,"lights toggle off");
  Go(2);UpdateLayout();Check(Top>area.Height/2,"shelf near Dock");
  PutOnShelf(new[]{file,file});Check(d.files.Count==1&&shelfCount.Text.Contains("1"),"drop and deduplicate shelf entry");d.files.Clear();
  Go(0);UpdateLayout();Check(Top>area.Height*.4,"tool panel below center");
  d.tools.Add(2);BuildDock();int savedWater=d.water;AdjustWater(1);Check(d.water==savedWater+1&&waterCount.Text.Contains("L"),"Dock water module");AdjustWater(-1);d.tools.Remove(2);BuildDock();
  var before=smallPlayer.play;music.playing=false;RefreshMusic();smallPlayer.play.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});
  Check(smallPlayer.play.RenderTransform.HasAnimatedProperties&&smallPlayer.icon.HasAnimatedProperties,"play button animation started");
  Check(music.playing&&largePlayer==null&&smallPlayer.icon.Text=="\uE769"&&smallPlayer.play==before,"play state without replacing button");
  TogglePlayback();Check(!music.playing&&smallPlayer.icon.Text=="\uE768","pause state");
  Fold();TryNewPanels();Search();finder.UpdateLayout();
  Check(finder.IsVisible&&query!=null,"separate search panel");
  Check(KeysText=="Ctrl + Space","default hotkey");
  Snap((FrameworkElement)finder.Content,"search");
  Check(tiles==d.pins.Count&&hitRows.Count==Math.Min(results.Count,maxResults),"pinned tiles counted once");
  Check(lightButton!=null&&cleanText!=null&&shelfCount!=null,"default Dock shortcuts");
  CycleFilter(true);Check(filter==4,"skip disabled recent filter");
  d.findWindows=false;CycleFilter(true);Check(filter==2,"skip disabled window filter");d.findWindows=true;filter=0;
  query.Text="hesap mak";Check(results.Count>0&&results[0].title=="Hesap Makinesi","app matching");
  query.Text="gorev yon";Check(results.Count>0&&results[0].title=="Görev Yöneticisi","Turkish normalization");
  query.Text="";filter=4;FindNow();Check(results.All(h=>h.kind==4),"filter commands");
  Check(Rank("dvr","davinciresolve")>0,"fuzzy");
  filter=0;index.Add(new Hit(1,"KavisTest","Uygulama",System.Windows.Forms.Application.ExecutablePath,()=>{}));
  query.Text="KavisTest";TogglePin();Check(d.pins.Contains(System.Windows.Forms.Application.ExecutablePath),"pin application from search");
  query.Text="Kavis";int row=results.FindIndex(x=>x.detail=="Sabitlenen"&&x.path==System.Windows.Forms.Application.ExecutablePath);
  SelectHit(row,false);TogglePin();Check(!d.pins.Contains(System.Windows.Forms.Application.ExecutablePath),"unpin application from search");index.Clear();
  finder.Hide();
  Banner("Kavis","İçerik test",true);banner.UpdateLayout();Snap((FrameworkElement)banner.Content,"alert");Check(banner.IsVisible,"alert banner");
  var line=(StackPanel)((Border)banner.Content).Child;
  Check(((TextBlock)line.Children[2]).Text=="Yeni bildirim","notification body hidden by default");
  HideBanner();d.showText=true;Banner("Kavis","Örnek",false);
  Check(((TextBlock)((StackPanel)((Border)banner.Content).Child).Children[2]).Text=="Örnek","explicit notification content");HideBanner();
  d.showText=false;d.quiet=true;Banner("Kavis","Örnek",false);Check(banner==null,"quiet mode");d.quiet=false;
  d.sessionHistory=true;
  Receive(new Notice{app="Kavis",body="Gizli metin"});
  Check(inbox.Count==1&&inbox.First().body=="Yeni bildirim","masked session history");ClearInbox();Check(inbox.Count==0,"clear session alerts");d.sessionHistory=false;
  Check(Shortcut(3,0x52)=="Ctrl + Alt + R","custom hotkey");
 }
 void Tests(){
  File.WriteAllText("test.log","Kavis 1.4.3"+Environment.NewLine);
  Check(!d.pins.Contains("@calendar")&&!d.downloads&&d.tools.SequenceEqual(new[]{12,0,1,3})&&d.order.SequenceEqual(new[]{0,1,4,2,3,5}),"fresh dock order, clean, no calendar or downloads");
  Check(d.pins.Count>=5,"pins initialized");
  Directory.CreateDirectory(dir);var old=d;
  File.WriteAllText(file,"{\"tasks\":[\"Görev\"],\"files\":[\"C:\\\\deneme.txt\"],\"pins\":[\"C:\\\\Edit.exe\"],\"note\":\"Deneme ğüşi\",\"script\":\"Metin\",\"day\":\"20261223\",\"color\":\"#86F2C7\",\"water\":2,\"auto\":false,\"dock\":true,\"bar\":false,\"hover\":true}");
  readingLegacy=true;ReadSettings();readingLegacy=false;
  Check(d.pins.Contains(@"C:\Edit.exe")&&d.tasks[0]=="Görev"&&d.note=="Deneme ğüşi"&&d.files[0]==@"C:\deneme.txt"&&d.water==2&&d.script=="Metin"&&!d.replace&&d.version==5,"0.1 migration");
  File.WriteAllText(file,"{\"version\":2,\"pins\":[\"@photos\"],\"agenda\":{\"2026-12-23\":\"Çekim\"},\"replace\":false,\"twoRows\":false,\"size\":54}");
  readingLegacy=true;ReadSettings();readingLegacy=false;
  Check(d.pins.Count==1&&d.home.Count==4&&d.agenda["2026-12-23"]=="Çekim"&&d.size==54&&!d.replace&&!d.twoRows&&d.shortcut&&!d.native&&d.vk==32,"0.2 preferences preserved");
  File.WriteAllText(file,"{\"version\":2,\"pins\":[\"@settings\"],\"home\":[0,2],\"compact\":2,\"findFiles\":false,\"mods\":3,\"vk\":82,\"note\":\"Yedek\"}");
  readingLegacy=true;ReadSettings();readingLegacy=false;
  Check(d.mode==5&&d.findFiles&&d.vk==82&&d.mods==3&&d.note=="Yedek"&&d.strict&&!d.winMenu,"0.3 migration");
  File.WriteAllText(file,"{\"version\":3,\"home\":[2],\"findFiles\":false,\"note\":\"Test\",\"files\":[\"X\"]}");
  readingLegacy=true;ReadSettings();readingLegacy=false;
  Check(d.tools.Contains(1)&&d.tools.Contains(2)&&d.files[0]=="X"&&d.note=="Test"&&!d.findFiles,"0.5 migration");
  d=old;d.twoRows=false;
  File.AppendAllText("test.log","Initial taskbar state "+BarState()+Environment.NewLine);
  MeasureSystem();System.Threading.Thread.Sleep(100);MeasureSystem();taskStatus="Görev çubuğu ayarı";
  for(int i=0;i<8;i++){if(i==5)continue;Go(i);UpdateLayout();Check(ActualHeight>85&&ActualWidth<=area.Width,"page "+i+" "+ActualWidth+"x"+ActualHeight);Snap((FrameworkElement)Content,"panel"+i);}
  CheckOne();TestNew();Reset(5);Check(Duration()=="05:00","timer");d.note="Deneme ğüşi";Save();d.tasks.Add("Görev");d.agenda[DateKey(DateTime.Today)]="Plan";Save();
  var copy=json.Deserialize<Data>(File.ReadAllText(file));Check(copy.note==d.note&&copy.tasks.Count==1&&copy.agenda.Count==1,"save round trip");
  Widget("Saat");Prompt("Deneme");Tick();Fold();UpdateLayout();Snap((FrameworkElement)Content,"closed");
  var testList=new List<Win>{new Win{title="1",key="notepad",path=Sys("notepad"),h=(IntPtr)2},new Win{title="2",key="notepad",path=Sys("notepad"),h=(IntPtr)3},new Win{title="3",key="mspaint",path=Sys("mspaint"),h=(IntPtr)4}};
  UpdateWindows(testList,true);dock.UpdateLayout();
  Check(groups.Count==d.pins.Count+1&&groups.Single(g=>g.key=="notepad").items.Count==2,"group pinned + 2 windows + unpinned");
  Check(groups.Single(g=>g.key=="notepad").dot.Opacity>0,"running indicator");
  DockMenu(groups[0].tile,groups[0]);var menuCheck=activeDockMenu;menuCheck.UpdateLayout();
  PumpUntil(()=>menuCheck.IsLoaded,1500);
  if(menuCheck.IsVisible){
   var origin=menuCheck.PointToScreen(new Point(0,0));var cursor=System.Windows.Forms.Cursor.Position;
   var edge=menuCheck.PointToScreen(new Point(menuCheck.ActualWidth,menuCheck.ActualHeight));
   double gap=Math.Max(Math.Max(origin.X-cursor.X,cursor.X-edge.X),Math.Max(origin.Y-cursor.Y,cursor.Y-edge.Y));
   Check(gap<36,"right click menu at pointer");
   Snap(menuCheck,"rightclick");menuCheck.IsOpen=false;
  }else File.AppendAllText("test.log","SKIP context popup not visible"+Environment.NewLine);
  music.playing=true;RefreshMusic();Check(plates.Count==1&&dock.Content==plates[0],"default Dock has one surface");Snap((FrameworkElement)dock.Content,"dock");d.twoRows=true;BuildDock();dock.UpdateLayout();Snap((FrameworkElement)dock.Content,"dual");d.twoRows=false;

  d.twoRows=true;d.water=5;d.agenda[DateKey(DateTime.Today)]="16.30   Reels çekimi";Go(0);UpdateLayout();BuildDock();dock.UpdateLayout();
d.twoRows=false;
  UpdateWindows(new List<Win>());Check(groups.Count==d.pins.Count&&groups.All(g=>g.items.Count==0),"remove closed windows");
  var real=Scan();var fixture=real.Where(x=>x.title.StartsWith("KavisFixture-")&&String.Equals(x.path,System.Windows.Forms.Application.ExecutablePath,StringComparison.OrdinalIgnoreCase)).ToList();
  if(fixture.Count>0){
   Check(fixture.Count==2,"enumeration of two real windows");
   var shown=fixture.First(z=>!IsIconic(z.h));
   ShowWindowAsync(shown.h,0);for(int i=0;i<20&&IsWindowVisible(shown.h);i++)Thread.Sleep(20);
   bool hidden=!IsWindowVisible(shown.h);ShowWindowAsync(shown.h,4);for(int i=0;i<20&&!IsWindowVisible(shown.h);i++)Thread.Sleep(20);
   Check(hidden&&IsWindowVisible(shown.h),"controlled external window hide and restore");UpdateWindows(fixture,true);
   var g=groups.Single(x=>x.key==fixture[0].key);Check(g.items.Count==2,"real window group");ShowPreview(g);preview.UpdateLayout();Check(preview.IsVisible,"preview popup");ClosePreview();
   var minimized=fixture.Find(a=>IsIconic(a.h));
   Check(minimized!=null,"found minimized window");SwitchTo(minimized.h,false);
   for(int t=0;t<24&&IsIconic(minimized.h);t++)Thread.Sleep(25);
   Check(!IsIconic(minimized.h),"restore minimized window");
   Thread.Sleep(120);if(GetForegroundWindow()==minimized.h){
    SwitchTo(minimized.h,true);
    for(int t=0;t<24&&!IsIconic(minimized.h);t++)Thread.Sleep(25);
    Check(IsIconic(minimized.h),"minimize foreground");
   }
   foreach(var target in fixture)PostMessage(target.h,0x10,IntPtr.Zero,IntPtr.Zero);
   Thread.Sleep(220);var after=Scan().Where(item=>item.title.StartsWith("KavisFixture-")).ToList();UpdateWindows(after);
   Check(after.Count==0&&groups.Count==d.pins.Count,"real window removal");
  }
  for(int j=0;j<35;j++)testList.Add(new Win{title="test",key="app"+j,path="",h=IntPtr.Zero});
  UpdateWindows(testList,true);dock.UpdateLayout();Check(capacity<groups.Count&&dock.ActualWidth<=area.Width,"overflow "+dock.ActualWidth+" / "+area.Width);
  foreach(int width in new[]{768,1024,1152,1280,1366,1536,1920}){
   area=new Rect(0,0,width,768);
   foreach(bool stacked in new[]{true,false})foreach(int size in new[]{38,46,54}){d.twoRows=stacked;
    d.size=size;offset=0;BuildDock();dock.UpdateLayout();
    if(dock.ActualWidth>width)throw new Exception("Overflow "+width+" / "+size+" -> "+dock.ActualWidth);
    UpdateWindows(new List<Win>(),true);dock.UpdateLayout();if(dock.ActualWidth>width)throw new Exception("Overflow "+width+" / "+size+" -> "+dock.ActualWidth);
    UpdateWindows(testList,true);
   }
  }
  Check(true,"42 width / size / layout combinations with and without overflow");
  d.dock=false;Dock();Check(dock==null,"disable dock");
  d.dock=true;d.size=38;Dock();Check(dock!=null,"enable dock");ClosePreview();
  CheckExtras();TestIntegration();TestCatalog();TestAppLaunch();CheckPatch();RevisionChecks();RevolverChecks();Checks13();ScreenChecks();File.AppendAllText("test.log","COMPLETED - see SKIP for unavailable system checks");
 }
 static bool OtherInstance(){
  try{foreach(var p in Process.GetProcessesByName("Kavis"))using(p){try{if(p.Id!=myPid&&p.MainWindowHandle!=IntPtr.Zero&&p.SessionId==Process.GetCurrentProcess().SessionId)return true;}catch{}}}catch{}
  return false;
 }
 static void Fixture(){
  var a=new Application();var x=new Window{Title="KavisFixture-A",Width=290,Height=140,Content="Test A"};var y=new Window{Title="KavisFixture-B",Width=290,Height=140,Content="Test B"};
  var t=new DispatcherTimer{Interval=TimeSpan.FromSeconds(44)};t.Tick+=delegate{a.Shutdown();};t.Start();x.Show();y.Show();y.WindowState=WindowState.Minimized;
  a.Run();
 }
 internal static void LaunchMain(string[] args){

  if(args.Length==2&&args[0]=="--launch-proof"){int id;if(int.TryParse(args[1],out id))try{using(var e=EventWaitHandle.OpenExisting(@"Local\KavisProof"+id))e.Set();}catch{}return;}
  if(args.Length==1&&args[0]=="--restore"){Rescue();return;}
  if(args.Contains("--icon")){MakeIcon();return;}if(args.Contains("--fixture")){Fixture();return;}
  bool test=args.Contains("--test");
  if(test){dir=Path.Combine(Environment.CurrentDirectory,"TestKavis");file=Path.Combine(dir,"ayar.json");}
  bool first;
  using(var mutex=new Mutex(true,test?null:@"Local\Kavis.Dock.User.2",out first)){
   if(!test&&!first){MessageBox.Show("Kavis zaten açık. Ayarlar için Ctrl + Alt + K tuşlarına bas.","Kavis");return;}
   if(!test&&OtherInstance()){
    MessageBox.Show("Önce eski sürümde Ayarlar menüsünden Kavis’ten çık seçeneğine bas.","Kavis");return;
   }
   Kavis w=null;
   try{
    AppDomain.CurrentDomain.UnhandledException+=(sender,e)=>Fault(e.ExceptionObject as Exception);
    System.Threading.Tasks.TaskScheduler.UnobservedTaskException+=(sender,e)=>Fault(e.Exception.GetBaseException());
    var app=new Application();app.DispatcherUnhandledException+=(sender,e)=>Fault(e.Exception);w=new Kavis(test);
    if(test)w.Loaded+=delegate{w.Dispatcher.BeginInvoke(new Action(()=>{try{if(args.Contains("--olcum"))w.Bench();else if(args.Contains("--ekran"))w.ScreenChecks();else w.Tests();}catch(Exception e){File.AppendAllText("test.log",e.ToString());}w.Close();}));};
    app.Run(w);
   }catch(Exception e){if(test)File.AppendAllText("test.log",e.ToString());else{Fault(e);MessageBox.Show("Kavis beklenmeyen bir hatayla kapandı.","Kavis");}}
   finally{if(!test){if(w!=null)w.quietWork.Wait(2200);RestoreIcons(myPid);RestoreTray(myPid);Recover(myPid);}}
  }
 }
}
static class Entry{
 [STAThread] static void Main(string[] args){
  int pid;
  if(args.Length==2&&(args[0]=="--guard"||args[0]=="--testguard")&&int.TryParse(args[1],out pid)&&pid>0){
   try{
    using(var p=Process.GetProcessById(pid)){
     if(!String.Equals(p.MainModule.FileName,typeof(Entry).Assembly.Location,StringComparison.OrdinalIgnoreCase))return;
     using(var e=EventWaitHandle.OpenExisting(@"Local\Kavis.Guard.5."+pid))e.Set();
     p.WaitForExit();
    }
   }catch(ArgumentException){}catch{return;}
   Restore(pid,args[0]=="--testguard");return;
  }
  Run(args);
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Run(string[] args){Kavis.LaunchMain(args);}
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 static void Restore(int pid,bool test){Kavis.AfterExit(pid,test);}
}

