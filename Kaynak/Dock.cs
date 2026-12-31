using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
using F=System.Windows.Forms;
partial class Kavis {
 class Group {public string key,path,label;public bool pinned; public List<Win> items=new List<Win>();public Border dot;public Border tile;}
 List<Win> wins=new List<Win>();
 bool hiddenFull,inMenu;
 DispatcherTimer pulse,hoverPreview,leavePreview;
 Window preview;
 Group highlighted;
 readonly Dictionary<string,string> resolved=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 static string Sys(string exe){return Path.Combine(Environment.SystemDirectory,exe+".exe");}
 static string Explorer{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");}}
 static string[] InitialPins(){return new[]{Explorer,"@photos",Sys("notepad"),Sys("calc"),"@settings"};}
 string PinKey(string path){
  if(path.StartsWith("@"))return path=="@settings"?"systemsettings":path=="@photos"?"photos":path;
  if(!path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))return KeyOf(path);
  string result;if(resolved.TryGetValue(path,out result))return result;
  try{dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=sh.CreateShortcut(path);string target=link.TargetPath;Marshal.ReleaseComObject(link);Marshal.ReleaseComObject(sh);if(!String.IsNullOrEmpty(target))return resolved[path]=KeyOf(target);}catch{}
  return resolved[path]=KeyOf(path);
 }
 static string Label(string key,string path){
  switch(key){case "explorer":return "Dosya Gezgini";case "@calendar":return "Takvim";case "notepad":return "Not Defteri";case "systemsettings":return "Ayarlar";case "calc":return "Hesap Makinesi";case "photos":return "Fotoğraflar";}
  return String.IsNullOrEmpty(path)?key:Path.GetFileNameWithoutExtension(path);
 }
 void Launch(string path){
  switch(path){case "@calendar":Go(6);break;case "@settings":Run("ms-settings:");break;case "@photos":Run("ms-photos:");break;default:if(IsExecutable(path))LaunchPath(path);else Run(path);break;}
 }
 List<Group> BuildGroups(List<Win> list){
  var result=new List<Group>();
  foreach(string path in d.pins){
   string key=PinKey(path);if(result.Any(g=>g.key==key))continue;
   result.Add(new Group{path=path,key=key,pinned=true,label=Label(key,path)});
  }
  foreach(var win in list){
   var found=result.Find(g=>g.key==win.key);
   if(found==null){found=new Group{path=win.path,key=win.key,label=win.path==""?win.title:Label(win.key,win.path)};result.Add(found);}
   found.items.Add(win);
  }
  return result.OrderBy(g=>{int i=d.appOrder.IndexOf(g.key);return i<0?int.MaxValue:i;}).ToList();
 }
 void UpdateWindows(List<Win> list,bool force=false){wins=list;Each(()=>{if(force||!FullHere)RefreshOne(list,force);});}
 void RefreshOne(List<Win> list,bool force){
  if(dock==null)return;list=WindowsHere(list);
  var ordered=list.OrderBy(x=>{int i=groups.FindIndex(g=>g.key==x.key);return i<0?int.MaxValue:i;}).ThenBy(x=>x.h.ToInt64()).ToList();
  string sig=String.Join("|",ordered.Select(x=>x.key+"="+x.h));
  if(force||sig!=signature){
   signature=sig;ClosePreview();groups=BuildGroups(ordered);BuildOne();
  }else{
   foreach(var g in groups)foreach(var w in g.items){var newer=list.Find(x=>x.h==w.h);if(newer!=null)w.title=newer.title;}
  }
  var fg=GetForegroundWindow();
  foreach(var g in groups){bool active=g.items.Any(x=>x.h==fg);if(active)ReadBadge(g);if(g.dot==null)continue;g.dot.Width=active?13:4;g.dot.Background=active?B(accent):Brushes.White;}
 }
 void Dock(){
  if(activeDockMenu!=null)activeDockMenu.IsOpen=false;ClosePreview();CloseStages(false);DropStages();
  Each(()=>{ReleaseSpace();if(dock!=null)dock.Close();dock=null;stats=energy=dockMusic=null;dots=null;offset=0;collapsed=false;});
  SyncViews();
  if(!d.dock){if(editing){editing=false;editor.Close();}if(studio)RedrawRims();smallPlayer=null;SyncBar();return;}
  Each(()=>{if(!DockOff(view))OpenDock();});SyncBar();
  UpdateWindows(testing?wins:Scan(),true);Each(()=>{if(dock==null)return;if(!capturing)dock.Show();PositionOne();});
 }
 void OpenDock(){
  var v=view;
  dock=new Window();StyleWindow(dock);dock.Background=null;dock.ShowActivated=false;Inactive(dock);
  dock.WindowStartupLocation=WindowStartupLocation.Manual;dock.Left=area.Left;dock.Top=area.Top;
  var source=HwndSource.FromHwnd(new WindowInteropHelper(dock).Handle);source.AddHook(Hook);
  // WM_NCHITTEST fare olaylarından önce gelir. Tıklamalar hep doğru ekrana işlenir.
  source.AddHook(delegate(IntPtr h,int msg,IntPtr a,IntPtr b,ref bool done){if(msg==0x84)Aim(v);return IntPtr.Zero;});
  dock.PreviewDragEnter+=delegate{Aim(v);};
  InstallClicks(dock);dock.SizeChanged+=delegate{Within(v,()=>{if(!testing)PlaceOne();PositionOne();});};
  dock.MouseEnter+=delegate{Within(v,()=>{if(collapsed){collapsed=false;PositionOne();}});};
  dock.MouseLeave+=delegate{Within(v,()=>Magnify(null));};
  dock.PreviewMouseWheel+=(o,e)=>{if(Keyboard.Modifiers!=ModifierKeys.Control)return;e.Handled=true;ScaleHere=DragScale(ScaleHere,e.Delta>0?5:-5);dirty=true;BuildDock();};
  dock.MouseWheel+=(o,e)=>Within(v,()=>{if(dockGroups.Count>capacity){offset=Math.Min(Math.Max(0,dockGroups.Count-capacity),Math.Max(0,offset+(e.Delta<0?1:-1)));BuildOne();}});
  dockBottom=area.Bottom-2;
 }
 void PositionDock(){Each(PositionOne);}
 void PositionOne(){
  if(dock==null)return;
  dock.Left=area.Left+Math.Round((area.Width-dock.ActualWidth)*d.position/2);
  bool peek=view.main&&Peeking;Slide(Math.Round(dockBottom-dock.ActualHeight-d.gap-(peek?56:0)),peek);
  if(editor!=null&&!sliding)LocateEditor();if(studio&&view.main)RedrawRims();
  dock.Opacity=collapsed||FullHere?0:1;dock.IsHitTestVisible=!collapsed&&!FullHere;
 }
 void PollDock(){
  if(testing||closing)return;
  PollOverflow();bool screenFull=(d.hideFull||HasNotch&&nc.full||notchFull)&&Full(mainView);bool full=d.hideFull&&screenFull;
  if(nc.enabled&&notchFull!=(nc.full&&screenFull)){notchFull=nc.full&&screenFull;NotchStart();}
  if(hiddenFull!=full){
   hiddenFull=full;bool here=panelView==null||panelView==mainView;if(full)HideBanner();
   Within(mainView,()=>{if(dock!=null&&d.neon)BuildOne();});
   if(here){Opacity=full||!open?0:1;IsHitTestVisible=!full&&open;}
   UpdateLights();Within(mainView,PositionOne);if(full&&here){ClosePreview();Fold();}
  }
  foreach(var v in sideViews.ToArray()){
   bool covered=d.hideFull&&Full(v);if(v.full==covered)continue;
   v.full=covered;Within(v,PositionOne);if(covered&&open&&panelView==v)Fold();
  }
  if(editing)return;
  if(Views.Any(v=>v.dock!=null&&!(v.main?hiddenFull:v.full))||open&&page==3)UpdateWindows(Scan());
  RevealDock();
 }
 void RevealDock(){Each(RevealOne);}
 void RevealOne(){
  if(!editing&&!resizing&&!FullHere&&dock!=null&&d.auto&&!dock.IsMouseOver&&preview==null&&!inMenu){
   var p=F.Cursor.Position;var scale=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
   bool nearby=p.X/scale>dock.Left&&p.X/scale<dock.Left+dock.ActualWidth&&p.Y/scale>=dockBottom-14&&p.Y/scale<=dockBottom+2;
   if(collapsed==nearby){collapsed=!nearby;PositionOne();}
  }
 }
 void UpdateModules(){Each(UpdateOne);}
 void UpdateOne(){PaintClock();AccentDeck();
  if(dots!=null)dots.Set(running?Duration():Clock());
  if(stats!=null)stats.Child=Stats();
  if(energy!=null){
   var p=F.SystemInformation.PowerStatus;var val=p.BatteryLifePercent;
   bool battery=(int)p.BatteryChargeStatus!=255&&(int)p.BatteryChargeStatus!=128&&val>=0&&val<=1;
   energy.Child=battery?Ring(val,42,Math.Round(val*100)+"","#4DEC8D"):Ring(1,42,"AC","#58BDFF");
   energy.ToolTip=battery?"Pil":"Şebeke gücü";
  }
 }
 Border Module(UIElement content,Action run,string tip){
  var b=Tap(content,run,tip,"#9B0B0C13",16,4);b.Height=d.size+15;b.VerticalAlignment=VerticalAlignment.Center;
  b.BorderBrush=B("#18FFFFFF");b.BorderThickness=new Thickness(1);return b;
 }
 bool DoubleRow{get{return d.modules && d.twoRows;}}

 static readonly string[] parts={"Saat","Müzik","CPU ve RAM","Araçlar","Uygulamalar","Sistem simgeleri"};
 void NormalizeParts(){
  if(d.zones==null||d.zones.Length!=6)d.zones=d.reverse?new[]{2,2,2,2,0,1}:new[]{0,0,0,0,1,2};
  d.zones=d.zones.Select(i=>Math.Min(2,Math.Max(0,i))).ToArray();
  d.order=(d.order??new List<int>()).Where(i=>i>=0&&i<6).Concat(Enumerable.Range(0,6)).Distinct().OrderBy(i=>d.zones[i]).ToList();
 }
 void SetZone(int part,int z){d.zones[part]=z;d.order.Remove(part);d.order.Add(part);NormalizeParts();}
 void MovePart(int part,int by){
  int a=d.order.IndexOf(part),b=a+by;if(b<0||b>=6)return;
  d.zones[part]=d.zones[d.order[b]];d.order.RemoveAt(a);d.order.Insert(b,part);
 }
 void PartPrefs(){
  Heading("Bölüm sırası");Desc("Sıralamak için satırı sürükle. Açıp kapatmak için tıkla.");
  var entries=new List<UIElement>();
  foreach(int part in d.order){
   int k=part;int pos=d.order.IndexOf(k);
   bool enabled=ShownMain(k);
   var entry=CheckRow("≡    "+parts[k],"",enabled,()=>{
    switch(k){case 0:d.dotTime=!enabled;break;case 1:d.dockSong=!enabled;break;case 2:d.dockStats=!enabled;break;case 3:d.toolBlock=!enabled;break;case 4:d.appBlock=!enabled;break;case 5:d.systemBlock=!enabled;break;}
    if(!enabled&&k<4&&!d.modules){d.modules=true;d.dotTime=k==0;d.dockSong=k==1;d.dockStats=k==2;d.toolBlock=k==3;}
   },true);
   var cells=(Grid)entry.Child;var toggle=(FrameworkElement)cells.Children[1];cells.Children.Remove(toggle);
   var tools=Row();for(int i=0;i<3;i++){int z=i;tools.Children.Add(Choice(new[]{"Sol","Orta","Sağ"}[z],d.zones[k]==z,()=>Change(()=>{SetZone(k,z);SortFlow();},true)));}
   tools.Children.Add(toggle);Grid.SetColumn(tools,1);cells.Children.Add(tools);
   DragSource(entry,"Kavis.Part",k);
   entry.Drop+=(s,e)=>{if(!e.Data.GetDataPresent("Kavis.Part"))return;e.Handled=true;
    int from=(int)e.Data.GetData("Kavis.Part");if(!d.order.Contains(from))return;
    Change(()=>{var slots=d.order.Select(i=>d.zones[i]).ToArray();d.order.Remove(from);d.order.Insert(pos,from);for(int i=0;i<6;i++)d.zones[d.order[i]]=slots[i];SortFlow();},true);
   };entries.Add(entry);
  }
  Card(entries.ToArray());
 }
 void ShowOverflow(Border b){
  if(Again("more"))return;
  ClosePreview();var menu=activeDockMenu=new ContextMenu{PlacementTarget=b,Placement=System.Windows.Controls.Primitives.PlacementMode.Top,MaxHeight=area.Height*.65};
  MenuLook(menu);
  foreach(var group in dockGroups.Where((g,i)=>i<offset||i>=offset+capacity).OrderByDescending(g=>g.items.Count)){
   var g=group;
   if(g.items.Count==0){var entry=new MenuItem{Header=T(g.label,13)};entry.Click+=delegate{Safe(()=>Launch(g.path));};menu.Items.Add(entry);}
   foreach(var win in g.items){var item=win;var title=T("●  "+item.title,13);title.MaxWidth=350;var entry=new MenuItem{Header=title};entry.Click+=delegate{SwitchTo(item.h,false);};menu.Items.Add(entry);}
  }
  TrackMenu(menu,"more");menu.Closed+=delegate{activeDockMenu=null;inMenu=false;};inMenu=true;menu.IsOpen=true;
 }
 void BuildDock(){Each(BuildOne);}
 void BuildOne(){
  if(dock==null)return;
  FindLook();ClosePreview();gripCount=0;clockHost=null;oldClock="";plates.Clear();smallPlayer=null;zoomItems.Clear();stats=energy=dockMusic=null;dots=null;
  var line=Row();var step=d.size+d.spacing;
  double available=area.Width/DockScale-60;
  double used=step*4+92;
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Rows=3,Columns=3,Width=20,Height=20};
  for(int i=0;i<9;i++)grid.Children.Add(new Border{Margin=new Thickness(1),CornerRadius=new CornerRadius(4),Background=Brushes.White});
  var start=Tap(grid,StartMenu,"Uygulamalar","#01000000",5,2);start.Margin=new Thickness(1);
  Border plus=null;plus=Circle("\uE7E8",()=>PowerMenu(plus),"Güç",22,"#29FFFFFF",12);
  line.Children.Add(Col(start,plus));
  bool stacked=DoubleRow;
  NormalizeParts();var blocks=DockTools(available,stacked,step);
  var sys=blocks[5];UpdateOne();
  if(Shown(5)&&(!Shown(3)||!d.tools.Contains(6)))sys.Children.Add(DockItem(ControlGlyph(d.size),"Denetim",()=>Go(3)));
  if(Shown(5)&&d.downloads)sys.Children.Add(DockItem(PaintIcon("downloads",d.size),"İndirilenler",()=>Run("shell:Downloads")));
  if(Shown(5))sys.Children.Add(Trash());
  int sn=sys.Children.Count;
  if(sn>0){((FrameworkElement)sys.Children[--sn]).Name="trash";if(d.downloads)((FrameworkElement)sys.Children[--sn]).Name="downloads";if(sn>0)((FrameworkElement)sys.Children[0]).Name="control";}
  var inf=new Size(double.PositiveInfinity,double.PositiveInfinity);
  line.Measure(inf);used=60+(stacked?0:line.DesiredSize.Width);
  foreach(int k in d.order)if(!stacked||k>=4){blocks[k].Measure(inf);used+=blocks[k].DesiredSize.Width;}
  dockGroups=groups.Where(g=>!d.removed.Contains("app:"+g.key)).ToList();
  capacity=Math.Max(1,(int)((available-used)/step));
  if(dockGroups.Count>capacity)capacity=Math.Max(1,(int)((available-used-50)/step));
  if(editing)capacity=Math.Max(1,dockGroups.Count);
  offset=Math.Max(0,Math.Min(dockGroups.Count-capacity,offset));
  icons=blocks[4];
  foreach(var g in groups){g.tile=null;g.dot=null;}
  foreach(var group in dockGroups.Skip(offset).Take(Shown(4)?capacity:0)){
   var g=group;var tile=DockItem(Graphic(g),g.label,()=>ClickGroup(g),g.items.Count>0,g);
   g.tile=tile;Badge(g);icons.Children.Add(tile);
  }
  if(Shown(4)&&dockGroups.Count>capacity){
   Border more=null;more=Tap(T("+"+(dockGroups.Count-capacity),13),()=>ShowOverflow(more),"Diğer uygulamalar ve açık pencereler","#42384860",13,4);
   more.VerticalAlignment=VerticalAlignment.Center;icons.Children.Add(more);
  }
  var lower=stacked?Row():line;
  if(editing||d.flow.Count>0)Compose(line,lower,blocks,start,plus);
  else{
  int prev=-1,below=-1;
  foreach(int k in d.order){
   if(blocks[k].Children.Count==0)continue;
   bool second=stacked&&k>=4;var target=second?lower:line;int last=second?below:prev;
   if(last>=0&&(d.zones[k]!=d.zones[last]||last>=4||k>=4))target.Children.Add(Divider());
   target.Children.Add(blocks[k]);if(second)below=k;else prev=k;
  }
  SystemEnd(lower);}
  var surface=stacked?(UIElement)(d.order[0]>=4?Col(lower,line):Col(line,lower)):line;
  var glass=Glass(surface,d.size*.49,4,d.clear?"#9A484956":"#E03A3C49",d.clear?"#AF1B1D28":"#F51B1C24");
  glass.Padding=new Thickness(10,4,10,4);glass.Margin=new Thickness(2,stacked?2:Headroom,2,2);
  AttachPinDrop(glass);
  if(editing)SlotTarget(glass,null);
  Deck(glass);dock.Content=glass;
  var root=(FrameworkElement)dock.Content;root.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
  double fit=Math.Min(DockScale,(area.Width-8)/root.DesiredSize.Width);if(fit!=1)root.LayoutTransform=new ScaleTransform(fit,fit);
  ((FrameworkElement)dock.Content).MouseRightButtonUp+=(s,e)=>{if(!e.Handled){e.Handled=true;DockMenu(glass,null);}};
  dock.UpdateLayout();PositionOne();
 }
 UIElement Graphic(Group g){
  int n=d.size;
  switch(g.key){
   case "explorer":return PaintIcon(g.key,n);
   case "@calendar":var date=Art(n,"","#FFFFFF","#E1E8FF");var day=T(DateTime.Now.ToString("ddd",tr).ToUpper(tr),n*.205,"#EB5255");var num=T(DateTime.Now.Day+"",n*.43,"#1A2132");day.Margin=num.Margin=new Thickness(0);day.TextAlignment=num.TextAlignment=TextAlignment.Center;date.Child=Col(day,num);return date;
   case "photos":return PaintIcon(g.key,n);
   case "notepad":return PaintIcon(g.key,n);
   case "calc":return PaintIcon(g.key,n);
   case "systemsettings":return PaintIcon(g.key,n);
  }
  var src=IconFor(g.path,g.items.Count>0?g.items[0].h:IntPtr.Zero,Math.Min(96,(int)Math.Ceiling(d.size*1.35)));
  if(src==null)return Art(n,"\uECAA","#6477D3","#292956");
  var img=new Image{Source=src,Width=n*.86,Height=n*.86,VerticalAlignment=VerticalAlignment.Center};RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
  var back=Glass(img,n*.24,0,"#42FFFFFF","#11FFFFFF");back.Width=back.Height=n;back.Margin=new Thickness(0);return back;
 }
 Border DockItem(UIElement graphic,string label,Action click,bool active=false,Group group=null){
  var face=new Border{Child=graphic,Width=d.size,Height=d.size,VerticalAlignment=VerticalAlignment.Center,RenderTransformOrigin=new Point(.5,.98),RenderTransform=new ScaleTransform(1,1)};
  var dot=new Border{Width=4,Height=4,CornerRadius=new CornerRadius(3),Background=Brushes.White,Opacity=active?.92:0,VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center};
  var g=new Grid{Height=d.size+18,Width=d.size+d.spacing};g.Children.Add(face);g.Children.Add(dot);
  var b=new Border{Child=g,Background=Brushes.Transparent,Cursor=Cursors.Hand,Tag=face};zoomItems.Add(b);
  if(group==null||!active||!d.preview)Tip(b,label);
  if(group!=null){group.dot=dot;AppDrag(b,group);
   b.MouseRightButtonUp+=(o,e)=>{e.Handled=true;DockMenu(b,group);};
  }
  b.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Safe(click);};
  b.MouseEnter+=delegate{Magnify(b);if(active&&d.preview)Hover(group);else ClosePreview();};
  b.MouseLeave+=delegate{if(hoverPreview!=null)hoverPreview.Stop();ArmLeave();};
  return b;
 }
 void Magnify(Border target){
  int center=target==null?-10:zoomItems.IndexOf(target);
  for(int i=0;i<zoomItems.Count;i++){
   int dist=Math.Abs(i-center);var item=zoomItems[i];var face=(Border)item.Tag;
   Panel.SetZIndex(item,dist==0?4:dist==1?3:1);
   double value=dist==0?d.zoom/100d:dist==1?1+(d.zoom-100)/320d:1;
   var ani=new DoubleAnimation(value,TimeSpan.FromMilliseconds(145)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
   face.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty,ani);face.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty,ani);
  }
 }
 void ClickGroup(Group g){if(g.items.Count<=1)ReadBadge(g);
  if(g.items.Count==0){
   if(d.motion&&g.tile!=null){var y=new TranslateTransform();g.tile.RenderTransform=y;y.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,-9,TimeSpan.FromMilliseconds(155)){AutoReverse=true,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});}
   Launch(g.path);return;}
  if(g.items.Count>1&&preview!=null&&preview.IsVisible&&highlighted==g){ClosePreview();return;}
  if(g.items.Count==1){ClosePreview();SwitchTo(g.items[0].h,true);return;}
  ShowPreview(g);
 }
 void StartMenu(){AppMenu();}
 ContextMenu activeDockMenu;
 void DockMenu(Border target,Group g){
  if(activeDockMenu!=null)activeDockMenu.IsOpen=false;ClosePreview();var menu=activeDockMenu=new ContextMenu{Padding=new Thickness(5),MinWidth=210,MaxHeight=Math.Max(180,area.Height*.69),Background=B("#1B1E2A"),Foreground=Brushes.White,BorderBrush=B("#42495A")};
  MenuLook(menu);
  Action<string,Action> add=(label,click)=>{var m=new MenuItem{Header=MenuTitle(label),Padding=new Thickness(9,6,9,6)};m.Click+=delegate{Safe(click);};menu.Items.Add(m);};
  if(g!=null){
   foreach(var win in g.items){var item=win;string title=item.title.Length>55?item.title.Substring(0,53)+"…":item.title;add(title,()=>SwitchTo(item.h,false));((MenuItem)menu.Items[menu.Items.Count-1]).Header=MenuTitle(title,IconFor(String.IsNullOrEmpty(item.path)?g.path:item.path,item.h,32));}
   if(!String.IsNullOrEmpty(g.path)){
    add("Yeni pencere",()=>Launch(g.path));add(g.pinned?"Sabitlemeyi kaldır":"Dock’a sabitle",()=>{if(g.pinned)d.pins.Remove(g.path);else d.pins.Add(g.path);Save();UpdateWindows(wins,true);});
    AppActions(add,g.path);
   }
   WindowActions(g,add);
  }else{
   add("Dock'u düzenle",StartEdit);add("Dock ayarları",()=>ShowPrefs(1));add("Saat tasarımları",()=>ShowPrefs(9));add("Tüm ayarlar",()=>ShowPrefs(7));
   menu.Items.Add(new Separator());add(lights?"Işıkları kapat":"Işıkları aç",FlipLights);
   add(studio?"Studio Light kapat":"Studio Light aç",()=>{lampFull=false;studio=!studio;UpdateLights();});add(shooting?"Çekim modunu kapat":"Çekim modu",ToggleShoot);add("Temizle",()=>Go(8));
   menu.Items.Add(new Separator());add("Dosya rafı",()=>Go(2));add("Dock araçları",()=>Go(0));add("Açık pencereler",Overview);add("Uygulamalar",AppMenu);add("Arama",Search);
   menu.Items.Add(new Separator());add("Sistem tepsisi",TrayAccess);add("Görev Yöneticisi",()=>Run(Sys("taskmgr")));add("Windows çubuğunu geri getir",ReturnWindows);add("Kavis’ten çık",Close);
  }
  menu.PlacementTarget=target;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
  inMenu=true;menu.Closed+=delegate{if(activeDockMenu==menu){inMenu=false;activeDockMenu=null;}};menu.IsOpen=true;
 }


 [StructLayout(LayoutKind.Sequential)]struct ThumbInfo{
  public int flags;public R dest,src;public byte opacity;public int visible,client;
 }
 [DllImport("dwmapi.dll")]static extern int DwmRegisterThumbnail(IntPtr dst,IntPtr src,out IntPtr token);
 [DllImport("dwmapi.dll")]static extern int DwmQueryThumbnailSourceSize(IntPtr token,out System.Drawing.Size size);
 [DllImport("dwmapi.dll")]static extern int DwmUpdateThumbnailProperties(IntPtr token,ref ThumbInfo p);
 [DllImport("dwmapi.dll")]static extern int DwmUnregisterThumbnail(IntPtr token);
 void ClosePreview(){
  if(hoverPreview!=null)hoverPreview.Stop();if(leavePreview!=null)leavePreview.Stop();highlighted=null;
  if(preview!=null){var old=preview;preview=null;old.Close();}
 }
 void ArmLeave(){
  if(leavePreview==null){leavePreview=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(360)};leavePreview.Tick+=delegate{leavePreview.Stop();if(preview!=null&&!preview.IsMouseOver&&(highlighted==null||highlighted.tile==null||!highlighted.tile.IsMouseOver))ClosePreview();};}
  leavePreview.Stop();leavePreview.Start();
 }
 void Hover(Group g){
  if(highlighted==g&&preview!=null)return;ClosePreview();
  hoverPreview=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(380)};
  hoverPreview.Tick+=delegate{hoverPreview.Stop();if(!inMenu&&g.tile!=null&&g.tile.IsMouseOver)Safe(()=>ShowPreview(g));};hoverPreview.Start();
 }
 void ShowPreview(Group g,int start=0){
  ClosePreview();if(dock==null||g.items.Count==0||g.tile==null||!g.tile.IsLoaded)return;highlighted=g;
  var w=new Window{Title="Kavis · "+g.label,WindowStyle=WindowStyle.None,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Topmost=true,ShowActivated=false,Background=B("#1B1E28"),SizeToContent=SizeToContent.WidthAndHeight};
  preview=w;Inactive(w);
  var row=Row();int count=Math.Max(1,(int)((area.Width-110)/228));
  var tokens=new List<IntPtr>();
  var targets=new Dictionary<Border,Win>();
  if(start>0)row.Children.Add(Circle("\uE76B",()=>ShowPreview(g,start-count),"Önceki"));
  foreach(var win in g.items.Skip(start).Take(count)){
   var item=win;var name=T(item.title,12);name.Width=164;
   var close=Circle("\uE711",()=>{ClosePreview();PostMessage(item.h,0x10,IntPtr.Zero,IntPtr.Zero);},"Pencereyi kapat",22,"#18FFFFFF",10);
   var canvas=Box(T(IsIconic(item.h)?"Simge durumunda":g.label,12,muted),"#141721",6,3);canvas.Width=204;canvas.Height=112;
   targets.Add(canvas,item);var card=Tap(Col(Row(name,close),canvas),()=>{ClosePreview();SwitchTo(item.h,false);},item.title,"#242835",10,4);row.Children.Add(card);
  }
  if(start+count<g.items.Count)row.Children.Add(Circle("\uE76C",()=>ShowPreview(g,start+count),"Sonraki"));
  w.Content=Box(row,"#1B1E28",0,3);w.MouseLeave+=delegate{ArmLeave();};
  w.Closed+=delegate{foreach(var token in tokens)DwmUnregisterThumbnail(token);};
  w.Loaded+=delegate{if(preview!=w||dock==null||g.tile==null||!g.tile.IsLoaded){if(preview==w)ClosePreview();return;}
   var mat=PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice;
   w.Left=Math.Max(area.Left+3,Math.Min(area.Right-w.ActualWidth-3,dock.Left+g.tile.TranslatePoint(new Point(g.tile.ActualWidth/2,0),dock).X-w.ActualWidth/2));w.Top=dock.Top-w.ActualHeight+4;
   foreach(var kv in targets){
    IntPtr token;if(DwmRegisterThumbnail(new WindowInteropHelper(w).Handle,kv.Value.h,out token)!=0)continue;
    tokens.Add(token);System.Drawing.Size size;if(DwmQueryThumbnailSourceSize(token,out size)!=0||size.Width<1||size.Height<1)continue;
    var pt=kv.Key.TranslatePoint(new Point(0,0),w);
    double scale=Math.Min(204d/size.Width,112d/size.Height);
    double width=scale*size.Width,height=scale*size.Height;
    int x=(int)Math.Round((pt.X+(204-width)/2)*mat.M11),y=(int)Math.Round((pt.Y+(112-height)/2)*mat.M22);
    var p=new ThumbInfo{flags=1|4|8,visible=1,opacity=255,dest=new R{l=x,t=y,r=x+(int)(width*mat.M11),b=y+(int)(height*mat.M22)}};
    if(DwmUpdateThumbnailProperties(token,ref p)==0){kv.Key.Child=null;if(testing)File.AppendAllText("test.log","PASS DWM thumbnail registered"+Environment.NewLine);}
   }
  };
  w.Show();
 }
}
