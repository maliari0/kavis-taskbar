using System.Windows.Media.Animation;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading;
using System.Text;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Globalization;

partial class Kavis {
 class Hit {
  public string title,detail,path,match,glyph;
  public int kind;
  public Action act;
  public Hit(int category,string name,string subtitle,string source,Action run,string icon=null){
   title=name;detail=subtitle;path=source;kind=category;act=run;match=Simple(name);glyph=icon;
  }
 }
 Window finder;TextBox query;StackPanel found,filters;ScrollViewer resultScroll;
 List<Hit> programAlternates=new List<Hit>();
 List<Hit> index=new List<Hit>(),live=new List<Hit>(),results=new List<Hit>();
 List<Border> hitRows=new List<Border>();
 int filter,selectedHit,indexPass,maxResults,tiles;
 bool binding,searchRegistered,indexing;
 Border pinAction;
 string keyError="";
 static string Simple(string s){
  return new string((s??"").Replace('ı','i').Replace('İ','I').Normalize(NormalizationForm.FormD).ToLowerInvariant()
   .Where(x=>Char.IsLetterOrDigit(x)).ToArray());
 }
 static int Rank(string term,string name){
  if(term=="")return 1;
  if(term==name)return 100000;
  int pos=name.IndexOf(term,StringComparison.Ordinal);
  if(pos>=0)return (pos==0?80000:60000)-pos*5-name.Length;
  int j=0,first=-1,prev=-1,bonus=0;
  for(int i=0;i<name.Length;i++)if(name[i]==term[j]){
   if(first<0)first=i;if(prev>=0&&i==prev+1)bonus+=45;prev=i;
   if(++j==term.Length)return 20000-first*3-i+bonus;
  }
  return -1;
 }
 static string Shortcut(uint mods,uint key){
  string s=((mods&2)>0?"Ctrl + ":"")+((mods&1)>0?"Alt + ":"")+((mods&4)>0?"Shift + ":"")+((mods&8)>0?"Win + ":"");
  return s+(key==32?"Space":KeyInterop.KeyFromVirtualKey((int)key).ToString());
 }
 string KeysText{get{return Shortcut(d.mods,d.vk);}}
 bool BindSearch(uint mods,uint key){
  keyError="";
  if(testing)return true;
  if(searchRegistered){UnregisterHotKey(mainHandle,704);searchRegistered=false;}
  if(!d.shortcut)return true;
  searchRegistered=RegisterHotKey(mainHandle,704,mods|0x4000,key);
  if(!searchRegistered){int err=Marshal.GetLastWin32Error();
   keyError=Shortcut(mods,key)+(err==1409?" kullanımda. Başka bir kombinasyon seç.":err==5?" için Windows genel kısayol izni vermedi.":" kısayolu Windows’a kaydedilemedi ("+err+").");
   if(mods!=d.mods||key!=d.vk)searchRegistered=RegisterHotKey(mainHandle,704,d.mods|0x4000,d.vk);
   return false;
  }
  return true;
 }
 void RecordKey(object sender,KeyEventArgs e){
  if(!binding)return;e.Handled=true;
  var k=e.Key==Key.System?e.SystemKey:e.Key;
  if(k==Key.Escape){binding=false;keyError="";PaintPrefs();return;}
  uint mods=(uint)Keyboard.Modifiers;
  if(mods==0||k==Key.LeftAlt||k==Key.RightAlt||k==Key.LeftCtrl||k==Key.RightCtrl||k==Key.LeftShift||k==Key.RightShift||k==Key.LWin||k==Key.RWin)return;
  uint vk=(uint)KeyInterop.VirtualKeyFromKey(k);
  if(vk==0)return;
  binding=false;
  bool previous=d.shortcut;d.shortcut=true;
  if(BindSearch(mods,vk)){d.mods=mods;d.vk=vk;Save();}
  else if(!previous){d.shortcut=false;string err=keyError;BindSearch(d.mods,d.vk);keyError=err;}
  PaintPrefs();
 }
 void IndexLocal(bool check=false){
  if((testing&&!check)||closing)return;
  int ticket=++indexPass;
  bool recent=d.recent;
  indexing=true;
  var worker=new Thread(()=>{
   var list=new List<Hit>();var alternates=new List<Hit>();var unique=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   Action<string,int,int> collect=null;
   collect=(path,depth,kind)=>{
    if(depth<0||String.IsNullOrWhiteSpace(path)||closing||ticket!=indexPass)return;
    try{
     foreach(var name in Directory.EnumerateFileSystemEntries(path)){
      if(closing||ticket!=indexPass)return;
      try{
       var f=File.GetAttributes(name);
       if((f&(FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint))!=0)continue;
       var target=name;string ext=Path.GetExtension(name).ToLowerInvariant();
       bool directory=(f&FileAttributes.Directory)!=0;
       if(directory){collect(name,depth-1,kind);continue;}if(kind==1&&IsFolderLink(target))continue;
       if(kind==1&&ext!=".exe"&&ext!=".lnk"&&ext!=".appref-ms")continue;
       string label=ext==".lnk"||kind==1?Path.GetFileNameWithoutExtension(name):Path.GetFileName(name);
       if(String.IsNullOrWhiteSpace(label))continue;
       if(!unique.Add(kind==1?"a:"+label:name)){
        if(kind==1)alternates.Add(new Hit(1,label,"Uygulama",target,null));
        continue;
       }
       list.Add(new Hit(kind,label,kind==1?"Uygulama":kind==5?"Son kullanılan":Path.GetFileName(path),target,()=>{if(kind==1)LaunchPath(target);else Run(target);},directory?"\uE8B7":null));
      }catch{}
     }
    }catch{}
   };
   try{
    collect(Environment.GetFolderPath(Environment.SpecialFolder.Programs),8,1);
    collect(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),8,1);
    try{
     dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
     dynamic apps=sh.NameSpace("shell:AppsFolder");
     if(apps!=null)foreach(dynamic app in apps.Items()){
      try{
       string label=app.Name;string id=app.Path;
       if(!String.IsNullOrWhiteSpace(label)&&!String.IsNullOrWhiteSpace(id)&&id.Contains("!")&&!id.Contains("\"")){
        if(!unique.Add("a:"+label)){alternates.Add(new Hit(1,label,"Windows uygulaması",id,null));continue;}
        string appId=id;list.Add(new Hit(1,label,"Windows uygulaması",appId,()=>ActivatePackage(appId),"\uECAA"));
       }
      }catch{}
     }
    }catch{}
    if(d.findFiles)collect(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),0,1);
    if(d.findFiles)collect(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),0,1);
    if(recent)collect(Environment.GetFolderPath(Environment.SpecialFolder.Recent),0,5);

   }finally{
    if(!closing&&!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(()=>{
     if(ticket!=indexPass)return;indexing=false;index=list;programAlternates=alternates;if(refreshProgramPicker!=null)refreshProgramPicker();
     if(finder!=null&&finder.IsVisible)FindNow();if(board!=null&&board.IsVisible)PaintBoard();
     if(prefs!=null&&prefs.IsVisible&&section==3&&!binding)PaintPrefs();
    }));
   }
  });
  worker.SetApartmentState(ApartmentState.STA);worker.IsBackground=true;worker.Start();
 }
 void SeedLive(){
  live.Clear();
  foreach(var pin in d.pins){var p=pin;string key=PinKey(p);live.Add(new Hit(1,Label(key,p),"Sabitlenen",p,()=>Launch(p)));}
  if(d.findWindows)foreach(var item in (testing?wins:Scan())){
   var a=item;live.Add(new Hit(3,a.title,"Açık pencere",a.path,()=>SwitchTo(a.h,false)));
  }
  foreach(int k in new[]{5,4,7,6,1,2,3,0}){int p=k;live.Add(new Hit(4,"Kavis · "+names[k],"Panel","",()=>Go(p),glyphs[k]));}
  foreach(string file in d.files){var f=file;live.Add(new Hit(2,Path.GetFileName(f),"Dosya rafı",f,()=>Run(f)));}
  live.Add(new Hit(4,"Müzik ışıkları","Dock","",FlipLights,"\uE945"));
  live.Add(new Hit(4,"Uygulamalar","Kavis","",AppMenu,"\uECAA"));
  live.Add(new Hit(4,"Şarkı sözleri","Medya","",MediaPanel,"\uE8D6"));
  live.Add(new Hit(4,"Bluetooth","Windows","",()=>Run("ms-settings:bluetooth"),"\uE702"));
  live.Add(new Hit(4,"Wi-Fi","Windows","",()=>Run("ms-settings:network-wifi"),"\uE701"));
  live.Add(new Hit(4,"Ses ayarları","Windows","",()=>Run("ms-settings:sound"),"\uE767"));
  live.Add(new Hit(4,"Ekran alıntısı","Araç","",Capture,"\uE722"));
  live.Add(new Hit(4,"25 dakika odak","Sayaç","",()=>{Reset(25);ToggleTimer();},"\uE916"));
  live.Add(new Hit(4,"Oynat veya duraklat","Medya","",TogglePlayback,"\uE768"));
  live.Add(new Hit(4,"Windows ayarları","Sistem","",()=>Run("ms-settings:"),"\uE713"));
  live.Add(new Hit(4,"Görev Yöneticisi","Sistem",Sys("taskmgr"),()=>Run("taskmgr.exe")));
 }
 List<Hit> Match(string input,int category){
  string term=Simple(input);
  return live.Concat(index).Concat(diskHits).Where(x=>category==0||x.kind==category||(category==2&&x.kind==5))
    .Select(x=>new{h=x,n=Score(x,term)})
    .Where(x=>x.n>=0)
    .OrderByDescending(x=>x.n)
    .ThenBy(x=>term==""&&x.h.detail=="Sabitlenen"?"":x.h.title,StringComparer.CurrentCultureIgnoreCase)
    .Select(x=>x.h).GroupBy(x=>x.kind==1?"app:"+x.match:x.kind+"|"+x.title+"|"+x.path).Select(x=>x.First()).ToList();
 }
 bool AvailableFilter(int i){return (i!=3||d.findWindows)&&(i!=5||d.recent);}
 void CycleFilter(bool back){
  do{filter=(filter+(back?5:1))%6;}while(!AvailableFilter(filter));
  maxResults=28;FindNow();
 }
 void Search(){
  AimAtCursor();
  if(board!=null&&board.IsVisible)board.Hide();
  if(Again("finder")||finder!=null&&finder.IsVisible){if(finder!=null)finder.Hide();return;}if(player!=null&&player.IsVisible)player.Hide();
  if(open)Fold();ClosePreview();filter=0;maxResults=28;SeedLive();
  if(finder==null){
   var w=new Window();finder=w;StyleWindow(w);w.Title="Kavis Arama";w.Background=null;
   var top=new Grid{Margin=new Thickness(10,8,10,5)};
   var icon=Symbol("\uE721",22,"#97C6FF");icon.HorizontalAlignment=HorizontalAlignment.Left;top.Children.Add(icon);
   var placeholder=T("Uygulama, pencere, dosya veya komut ara",18,"#9397A9");placeholder.Margin=new Thickness(40,0,0,0);top.Children.Add(placeholder);
   query=new TextBox{FontSize=18,Foreground=Brushes.White,CaretBrush=B(accent),Background=Brushes.Transparent,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(0),Height=42,Margin=new Thickness(40,0,74,0)};
   query.TextChanged+=delegate{placeholder.Visibility=query.Text==""?Visibility.Visible:Visibility.Hidden;if(query.Text==""&&stageFinding&&w.IsVisible){w.Hide();return;}maxResults=28;FetchFiles();FindNow();};top.Children.Add(query);
   var esc=Tap(T("Esc",12,muted),w.Hide,"Kapat","#20FFFFFF",8,4);esc.HorizontalAlignment=HorizontalAlignment.Right;top.Children.Add(esc);
   filters=Row();filters.HorizontalAlignment=HorizontalAlignment.Left;
   found=new StackPanel();resultScroll=new ScrollViewer{Content=found,Height=Math.Min(368,Math.Max(150,area.Height-310)),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   SlimScroll(resultScroll);
   var bottom=new Grid{Margin=new Thickness(5,4,5,0)};var hint=T("↑ ↓   Seç       ↵   Aç       Tab   Filtre",12,muted);bottom.Children.Add(hint);
   pinAction=Choice("Dock’a sabitle",false,TogglePin);
   var tools=Row(pinAction,Circle("\uE72C",()=>{IndexLocal();RefreshCatalog();FindNow();},"Yenile",26),Circle("\uE713",()=>{w.Hide();ShowPrefs(3);},"Arama ayarları",26));tools.HorizontalAlignment=HorizontalAlignment.Right;bottom.Children.Add(tools);
   var content=Col(top,filters,new Border{Height=1,Margin=new Thickness(5,7,5,6),Background=B("#20FFFFFF")},resultScroll,bottom);content.Width=Math.Min(674,area.Width-62);
   var frame=Glass(content,24,14,"#FA252635","#FC101117");frame.Background=Fade("#FC262A38","#FC111219",68);w.Content=frame;
   ManagePanel(w);w.Closing+=(o,e)=>{if(!closing&&w!=releasing){e.Cancel=true;w.Hide();}};
   w.Deactivated+=delegate{if(!quickOpen&&!testing&&!closing&&w.IsVisible){LostPanel("finder");finderLost=true;w.Hide();}};
   w.IsVisibleChanged+=delegate{if(!w.IsVisible)StageReturn();};
   w.PreviewKeyDown+=(o,e)=>{
    if(e.Key==Key.Escape)w.Hide();
    else if(e.Key==Key.P&&Keyboard.Modifiers==ModifierKeys.Control)TogglePin();
    else if(e.Key==Key.Enter)ExecuteHit(selectedHit);
    else if(e.Key==Key.Tab)CycleFilter(Keyboard.Modifiers==ModifierKeys.Shift);
    else if(query.Text==""&&selectedHit>=0&&selectedHit<tiles&&(e.Key==Key.Left||e.Key==Key.Right))SelectHit(Math.Max(0,Math.Min(tiles-1,selectedHit+(e.Key==Key.Right?1:-1))),false);
    else if(e.Key==Key.Down||e.Key==Key.Up||e.Key==Key.PageDown||e.Key==Key.PageUp){
     int delta=e.Key==Key.Down?1:e.Key==Key.Up?-1:e.Key==Key.PageDown?5:-5;
     int n=Math.Min(results.Count-1,Math.Max(0,selectedHit+delta));
     if(e.Key==Key.Down&&selectedHit<tiles&&results.Count>tiles)n=tiles;
     if(n>=hitRows.Count){maxResults+=28;FindNow();}
     SelectHit(n,true);
    }else return;e.Handled=true;
   };
  }
  query.Clear();FindNow();finder.Show();finder.UpdateLayout();
  finder.Left=area.Left+Math.Round((area.Width-finder.ActualWidth)/2);finder.Top=area.Top+Math.Max(4,(area.Height-finder.ActualHeight)*(d.lowSearch?.72:.32));
  finder.Activate();query.Focus();Keyboard.Focus(query);
  if(!testing){finder.BeginAnimation(OpacityProperty,new DoubleAnimation(.3,1,TimeSpan.FromMilliseconds(130)));Dispatcher.BeginInvoke(new Action(()=>{if(finder!=null&&finder.IsVisible)Keyboard.Focus(query);}),DispatcherPriority.Input);}
 }
 void ExecuteHit(int i){if(i<0||i>=results.Count)return;var h=results[i];CloseStages(false);finder.Hide();if(h.kind==1)OpenApp(h);else Safe(h.act);}
 bool CanPin(Hit h){return h.detail=="Sabitlenen"||((h.kind==1||h.kind==3)&&!String.IsNullOrEmpty(h.path)&&Path.IsPathRooted(h.path)&&(h.path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)||h.path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)));}
 void TogglePin(){
  if(selectedHit<0||selectedHit>=results.Count)return;
  var h=results[selectedHit];if(!CanPin(h))return;
  string key=PinKey(h.path);
  var saved=d.pins.Find(s=>PinKey(s)==key);
  if(saved!=null)d.pins.Remove(saved);else d.pins.Add(h.path);
  Save();UpdateWindows(wins,true);SeedLive();FindNow();query.Focus();
  if(prefs!=null&&prefs.IsVisible&&section==1)PaintPrefs();
 }
 void SelectHit(int n,bool scroll){
  if(n<0||n>=hitRows.Count)return;
  if(selectedHit>=0&&selectedHit<hitRows.Count)hitRows[selectedHit].Background=selectedHit<tiles?B("#0EFFFFFF"):Brushes.Transparent;
  selectedHit=n;
  if(CanPin(results[n])){
   string key=PinKey(results[n].path);
   ((TextBlock)pinAction.Child).Text=d.pins.Any(x=>PinKey(x)==key)?"Dock’tan kaldır":"Dock’a sabitle";
   pinAction.Visibility=Visibility.Visible;pinAction.ToolTip="Ctrl + P";
  }else pinAction.Visibility=Visibility.Collapsed;
  hitRows[n].Background=Fade("#4E6492DE","#303E659B",0);if(scroll)hitRows[n].BringIntoView();
 }
 readonly Dictionary<string,ImageSource> iconCache=new Dictionary<string,ImageSource>();
 UIElement HitIcon(Hit h){
  if(h.detail=="Sabitlenen"&&h.path.StartsWith("@")){
   var g=new Group{key=PinKey(h.path),path=h.path};return new Viewbox{Child=Graphic(g),Width=34,Height=34};
  }
  if((h.glyph==null||h.kind==1)&&h.kind!=2&&h.kind!=5&&!String.IsNullOrEmpty(h.path)){
   return FastIcon(h);
  }
  return Art(33,h.glyph??(h.kind==2||h.kind==5?"\uE8A5":"\uECAA"),"#495575","#262B40");
 }
 void FindNow(){
  string[] labels={"Tümü","Uygulamalar","Dosyalar","Pencereler","Komutlar","Son"};
  filters.Children.Clear();
  for(int j=0;j<labels.Length;j++){int i=j;if(!AvailableFilter(i))continue;
   var b=Tap(T(labels[i],12,filter==i?white:muted),()=>{filter=i;maxResults=28;FindNow();query.Focus();},null,filter==i?"#485482C3":"#01FFFFFF",13,4);filters.Children.Add(b);}
  found.Children.Clear();hitRows.Clear();results=Match(query.Text,filter);if(filter==0||filter==4){var calc=Calculate(query.Text);if(calc!=null)results.Insert(0,calc);}
  selectedHit=-1;tiles=0;pinAction.Visibility=Visibility.Collapsed;resultScroll.ScrollToTop();
  if(results.Count==0){var empty=T(indexing?"Uygulamalar taranıyor…":fileSearchPending?"Dosyalarda aranıyor…":d.findFiles&&catalog!=null&&catalog.busy?"Dizin oluşturuluyor…":"Sonuç bulunamadı",16,muted);empty.Margin=new Thickness(20,32,10,10);found.Children.Add(empty);return;}
  if(query.Text==""&&filter==0){
   int maxTiles=Math.Max(1,Math.Min(6,(int)((area.Width-90)/104)));
   var pinned=results.TakeWhile(x=>x.detail=="Sabitlenen").Take(maxTiles).ToList();
   tiles=pinned.Count;
   if(tiles>0){
    var header=Txt("Sabitlenenler",12,ice,true);header.Margin=new Thickness(6,1,0,6);found.Children.Add(header);
    var row=Row();row.HorizontalAlignment=HorizontalAlignment.Left;
    foreach(var item in pinned){
     int indexOf=hitRows.Count;var label=T(item.title,11);label.TextAlignment=TextAlignment.Center;label.Width=94;label.Margin=new Thickness(0,6,0,0);
     var tile=Tap(Col(HitIcon(item),label),()=>ExecuteHit(indexOf),item.title,"#0EFFFFFF",15,4);
     tile.MouseRightButtonUp+=(sender,ev)=>{ev.Handled=true;Quick(tile,add=>{add("Aç",()=>ExecuteHit(indexOf));AppActions(add,item.path);});};
     tile.Padding=new Thickness(4,10,4,8);
     tile.MouseMove+=delegate{if(selectedHit!=indexOf)SelectHit(indexOf,false);};row.Children.Add(tile);hitRows.Add(tile);
    }
    found.Children.Add(row);
    var next=Txt("Pencereler, uygulamalar ve komutlar",12,ice,true);next.Margin=new Thickness(6,10,0,5);found.Children.Add(next);
   }
  }
  for(int j=tiles;j<Math.Min(results.Count,maxResults);j++){
   int i=j;var h=results[i];
   var g=new Grid{Height=45,Margin=new Thickness(6,0,9,0)};
   var face=(FrameworkElement)HitIcon(h);face.HorizontalAlignment=HorizontalAlignment.Left;face.VerticalAlignment=VerticalAlignment.Center;g.Children.Add(face);
   var name=T(h.title,14);name.Margin=new Thickness(48,0,169,0);g.Children.Add(name);
   var detail=T(h.kind==2&&h.detail!="Dosya rafı"?(Directory.Exists(h.path)?"Klasör":"Dosya"):h.detail,12,muted);detail.Width=145;detail.TextAlignment=TextAlignment.Right;detail.HorizontalAlignment=HorizontalAlignment.Right;g.Children.Add(detail);
   var line=Tap(g,()=>ExecuteHit(i),String.IsNullOrEmpty(h.path)?h.title:h.path,"#01FFFFFF",12,1);
   if((h.kind==2||h.kind==5||h.kind==1)&&!String.IsNullOrEmpty(h.path))line.MouseRightButtonUp+=(o,evt)=>{
    evt.Handled=true;Quick(line,add=>{add("Aç",()=>{CloseStages(false);finder.Hide();if(h.kind==1)OpenApp(h);else h.act();});
     if(h.kind==1)AppActions(add,h.path);else{add("Dosya konumu",()=>LocationOf(h.path));add("Yolu kopyala",()=>Clipboard.SetText(h.path));add("Rafa ekle",()=>PutOnShelf(new[]{h.path}));}
    });};
   line.MouseMove+=delegate{if(selectedHit!=i&&Mouse.LeftButton==MouseButtonState.Released)SelectHit(i,false);};hitRows.Add(line);found.Children.Add(line);
  }
  if(results.Count>maxResults)found.Children.Add(Btn("Daha fazla göster",()=>{int old=maxResults;maxResults+=28;FindNow();SelectHit(old,true);}));
  SelectHit(0,false);
 }
}
