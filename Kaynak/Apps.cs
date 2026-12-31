using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Runtime.InteropServices;

partial class Kavis {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct ShellIcon {
  public IntPtr icon;public int index;public uint attr;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHParseDisplayName(string name,IntPtr ctx,out IntPtr pidl,uint attr,IntPtr info);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfo(IntPtr item,uint attr,out ShellIcon info,uint size,uint flags);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 static ImageSource SystemIcon(string path,int px=40){var sharp=Sharp(path,px);if(sharp!=null)return sharp;
  IntPtr id=IntPtr.Zero;var info=new ShellIcon();
  try{
   string item=Path.IsPathRooted(path)?path:@"shell:AppsFolder\"+path;
   if(SHParseDisplayName(item,IntPtr.Zero,out id,0,IntPtr.Zero)!=0)return null;
   SHGetFileInfo(id,0,out info,(uint)Marshal.SizeOf(typeof(ShellIcon)),0x108);
   if(info.icon==IntPtr.Zero)return null;
   var img=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromWidthAndHeight(px,px));img.Freeze();return img;
  }catch{return null;}finally{if(id!=IntPtr.Zero)Marshal.FreeCoTaskMem(id);if(info.icon!=IntPtr.Zero)DestroyIcon(info.icon);}
 }
 Window board;
 TextBox boardInput;
 StackPanel boardTags,boardList;
 ScrollViewer boardScroll;
 TextBlock boardCount;
 string tab="Tümü",groupName="";
 int boardIndex;
 List<Action> boardActs=new List<Action>();
 List<Border> boardTiles=new List<Border>();
 string movingApp;
 const string DragFormat="Kavis.App.5";
 static string Category(Hit h){
  var s=h.match;
  Func<string,bool> has=pattern=>pattern.Split('|').Any(t=>s.Contains(t));
  if(has("resolve|adobe|photoshop|illustrator|premiere|blender|lightroom|capcut|audition|canva|kamera|davinci|paint|fotograf|obsstudio"))return "Tasarım";
  if(has("spotify|music|muzik|video|vlc|media|netflix|youtube|player|tv"))return "Medya";
  if(has("whatsapp|discord|outlook|telegram|posta|teams|mail|zoom|signal|skype|chrome|edge|brave|firefox|opera"))return "İnternet";
  if(has("game|oyun|steam|epic|xbox|rockstar|riot|minecraft|ubisoft"))return "Oyun";
  if(has("word|powerpoint|office|excel|notes|notdefteri|chatgpt|notion|takvim|onenote|todo|hesap"))return "Üretkenlik";
  return "Araçlar";
 }
 void OpenApp(Hit h){
  try{h.act();}catch(Exception ex){if(testing)throw;MessageBox.Show(h.title+" açılamadı. "+ex.Message,"Kavis");return;}
  d.recentApps.Remove(h.path);d.recentApps.Insert(0,h.path);d.recentApps=d.recentApps.Take(24).ToList();Save();
 }
 List<Hit> BoardItems(){
  var list=d.pins.Select(p=>new Hit(1,Label(PinKey(p),p),"Sabitlenen",p,()=>Launch(p))).Concat(index.Where(x=>x.kind==1));
  return list.GroupBy(x=>x.path,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).GroupBy(x=>x.title,StringComparer.CurrentCultureIgnoreCase).Select(g=>g.First()).ToList();
 }
 void AppMenu(){
  AimAtCursor();
  if(Again("board")||board!=null&&board.IsVisible){if(board!=null)board.Hide();return;}
  if(finder!=null&&finder.IsVisible)finder.Hide();
  if(open)Fold();ClosePreview();if(player!=null&&player.IsVisible)player.Hide();
  if(board==null){
   board=new Window();var w=board;StyleWindow(w);w.Title="Kavis • Uygulamalar";
   var title=Txt("Uygulamalar",25,white,true);
   boardCount=Txt("",12,"#A9BBD5");
   var heading=Split(Row(title,T("  "),boardCount),Row(Choice("Kavis Arama",false,()=>{board.Hide();Search();}),Circle("\uE72C",()=>{IndexLocal();PaintBoard();},"Yenile"),Circle("\uE713",()=>{board.Hide();ShowPrefs(3);},"Ayarlar"),Circle("\uE711",w.Hide,"Kapat")));
   ((FrameworkElement)heading.Children[0]).HorizontalAlignment=HorizontalAlignment.Left;
   var input=new Grid{Height=44};var glass=Symbol("\uE721",18,"#A1C9FF");glass.HorizontalAlignment=HorizontalAlignment.Left;glass.Margin=new Thickness(15,0,0,0);input.Children.Add(glass);
   var hint=Txt("Uygulamalarda ara",16,soft);hint.Margin=new Thickness(48,0,0,0);input.Children.Add(hint);
   boardInput=new TextBox{Background=Brushes.Transparent,Foreground=Brushes.White,FontSize=16,CaretBrush=Brushes.White,VerticalContentAlignment=VerticalAlignment.Center,BorderThickness=new Thickness(0),Margin=new Thickness(47,0,40,0)};
   var delay=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(85)};
   delay.Tick+=delegate{delay.Stop();if(w.IsVisible)PaintBoard();};
   boardInput.TextChanged+=delegate{hint.Visibility=boardInput.Text==""?Visibility.Visible:Visibility.Collapsed;gridLimit=28;delay.Stop();if(testing||boardInput.Text=="")PaintBoard();else delay.Start();};
   input.Children.Add(boardInput);
   var close=Circle("\uE894",()=>boardInput.Clear(),"Temizle",29,"#01FFFFFF",15);close.HorizontalAlignment=HorizontalAlignment.Right;input.Children.Add(close);
   var field=Glass(input,16,0,"#8510101F","#70202738");field.Margin=new Thickness(0,15,0,12);
   boardTags=Row();boardTags.HorizontalAlignment=HorizontalAlignment.Left;
   boardList=new StackPanel();boardScroll=new ScrollViewer{Content=boardList,Height=366,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(0,14,0,14)};SlimScroll(boardScroll);
   var footer=Split(Txt("Bir klasör oluşturmak için iki uygulamayı üst üste sürükle.",12,soft),Row(Symbol("\uE765",14,soft),T(" Enter   Aç      Esc   Kapat",12,soft)));
   var p=Col(heading,field,boardTags,boardScroll,new Border{Height=1,Margin=new Thickness(0,0,0,12),Background=B("#1EFFFFFF")},footer);p.Width=842;
   var r=Glass(p,30,24,"#F32D3552","#F911131D");r.Margin=new Thickness(0);var grad=Fade("#F32C364E","#FB11131D",68);grad.GradientStops.Add(new GradientStop(C("#F41E2032"),.56));r.Background=grad;w.Content=r;
   ManagePanel(w);w.Closing+=(o,e)=>{if(!closing&&w!=releasing){e.Cancel=true;w.Hide();}};
   w.Deactivated+=delegate{if(!testing&&!closing&&w.IsVisible&&movingApp==null&&!boardMenu){LostPanel("board");w.Hide();}};
   w.PreviewKeyDown+=(o,e)=>{
    if(delay.IsEnabled&&(e.Key==Key.Enter||e.Key==Key.Down||e.Key==Key.Up)){delay.Stop();PaintBoard();}
    if(e.OriginalSource is TextBox&&e.OriginalSource!=boardInput&&e.Key!=Key.Escape)return;
    if(e.Key==Key.Escape){if(groupName!=""){groupName="";PaintBoard();}else w.Hide();}
    else if(e.Key==Key.Enter&&boardActs.Count>0)Safe(boardActs[boardIndex]);
    else if(e.Key==Key.Down||e.Key==Key.Up||((e.Key==Key.Right||e.Key==Key.Left)&&boardInput.Text=="")){
     int delta=e.Key==Key.Right?1:e.Key==Key.Left?-1:e.Key==Key.Up?-7:7;
     MarkTile(Math.Min(boardActs.Count-1,Math.Max(0,boardIndex+delta)),true);
    }else return;
    e.Handled=true;
   };
  }
  tab="Tümü";groupName="";gridLimit=28;
  if(boardInput.Text!="")boardInput.Clear();else PaintBoard();
  var frame=(FrameworkElement)board.Content;var scale=Math.Min(1,Math.Min((area.Width-32)/900,(area.Height-(d.dock&&!d.auto?Math.Min(180,area.Height*.22):35))/636));
  frame.LayoutTransform=new ScaleTransform(scale,scale);
  board.Show();board.UpdateLayout();
  board.Left=Math.Round(dockPress?PopupX(board.ActualWidth):area.Left+(area.Width-board.ActualWidth)/2);
  double bottom=dock!=null&&!collapsed&&dock.Top-area.Top>board.ActualHeight?dock.Top-10:area.Bottom-16;
  board.Top=Math.Max(area.Top+4,Math.Round(bottom-board.ActualHeight));
  board.Activate();Keyboard.Focus(boardInput);
  if(d.motion&&!testing){
   frame.BeginAnimation(OpacityProperty,new DoubleAnimation(.15,1,TimeSpan.FromMilliseconds(165)));
   var trn=new TranslateTransform();frame.RenderTransform=trn;trn.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(24,0,TimeSpan.FromMilliseconds(230)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  }
 }
 bool boardMenu;
 void MarkTile(int i,bool scroll=false){
  if(i<0||i>=boardTiles.Count||i==boardIndex)return;
  if(boardIndex>=0&&boardIndex<boardTiles.Count)boardTiles[boardIndex].Background=Brushes.Transparent;
  boardIndex=i;boardTiles[i].Background=Fade("#534D709B","#2B546FAD",77);if(scroll)boardTiles[i].BringIntoView();
 }
 void CollectApps(string from,string dest,string folder){
  if(String.IsNullOrEmpty(from)||from==dest)return;
  if(folder==""){
   int i=1;while(d.collections.ContainsKey("Klasör "+i))i++;
   folder="Klasör "+i;d.collections[folder]=new List<string>{dest};
  }
  foreach(var p in d.collections.Values)if(p!=d.collections[folder]){p.Remove(from);if(!String.IsNullOrEmpty(dest))p.Remove(dest);}
  if(!d.collections[folder].Contains(from))d.collections[folder].Add(from);
  foreach(var k in d.collections.Keys.ToArray())if(d.collections[k].Count<2)d.collections.Remove(k);
  Save();groupName="";tab="Tümü";boardInput.Clear();PaintBoard();
 }
 void TileMenu(Border b,Hit h,string folder){
  var menu=new ContextMenu{PlacementTarget=b,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint};MenuLook(menu);boardMenu=true;
  Action<string,Action> item=(s,a)=>{var m=new MenuItem{Header=MenuTitle(s),Padding=new Thickness(10,6,10,6)};m.Click+=delegate{Safe(()=>{a();Save();PaintBoard();});};menu.Items.Add(m);};
  if(h!=null){
   AppActions(item,h.path);bool fav=d.favorites.Contains(h.path);
   item(fav?"Favorilerden çıkar":"Favorilere ekle",()=>{if(fav)d.favorites.Remove(h.path);else d.favorites.Add(h.path);});
   if(CanPin(h)){var pin=d.pins.Find(x=>PinKey(x)==PinKey(h.path));item(pin==null?"Dock’a sabitle":"Dock’tan kaldır",()=>{if(pin==null)d.pins.Add(h.path);else d.pins.Remove(pin);UpdateWindows(wins,true);});}
   if(groupName!="")item("Klasörden çıkar",()=>{var list=d.collections[groupName];list.Remove(h.path);if(list.Count<2){d.collections.Remove(groupName);groupName="";}});
  }else item("Klasörü dağıt",()=>d.collections.Remove(folder));
  menu.Closed+=delegate{boardMenu=false;};menu.IsOpen=true;
 }
 void BoardTile(WrapPanel row,Hit h,string folder,List<Hit> children=null){
  bool isFolder=children!=null;
  FrameworkElement art;
  if(isFolder){
   var icons=new System.Windows.Controls.Primitives.UniformGrid{Rows=2,Columns=2};
   foreach(var x in children.Take(4))icons.Children.Add(new Viewbox{Child=HitIcon(x),Margin=new Thickness(1)});
   art=Glass(icons,13,4,"#52799ACB","#507281A5");art.Width=art.Height=47;
  }else art=new Viewbox{Width=46,Height=46,Child=HitIcon(h)};
  art.UseLayoutRounding=true;art.SnapsToDevicePixels=true;RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
  string title=isFolder?folder:h.title;
  var label=T(title,12);label.Width=107;label.TextAlignment=TextAlignment.Center;label.Margin=new Thickness(0,9,0,0);
  var panel=new Grid();panel.Children.Add(Col(art,label));
  if(!isFolder&&d.favorites.Contains(h.path)){var star=Symbol("\uE735",11,"#FFD586");star.HorizontalAlignment=HorizontalAlignment.Right;star.VerticalAlignment=VerticalAlignment.Top;star.Margin=new Thickness(0,5,9,0);panel.Children.Add(star);}
  int i=boardActs.Count;var tile=Box(panel,"#01FFFFFF",17,1);tile.Width=112;tile.Height=91;tile.Cursor=Cursors.Hand;
  Tip(tile,title);Action run=()=>{if(isFolder){groupName=folder;boardInput.Clear();PaintBoard();}else{board.Hide();OpenApp(h);}};
  boardTiles.Add(tile);boardActs.Add(run);
  Point anchor=new Point();bool pressed=false;
  tile.MouseLeftButtonDown+=(o,e)=>{anchor=e.GetPosition(tile);pressed=true;};
  tile.MouseLeave+=delegate{pressed=false;};
  tile.MouseMove+=(o,e)=>{
   MarkTile(i);
   if(pressed&&!isFolder&&e.LeftButton==MouseButtonState.Pressed&&(e.GetPosition(tile)-anchor).Length>6){
    pressed=false;movingApp=h.path;
    try{DragDrop.DoDragDrop(tile,new DataObject(DragFormat,movingApp),DragDropEffects.Move);}finally{movingApp=null;}
   }
  };
  tile.MouseLeftButtonUp+=delegate{if(pressed){pressed=false;Safe(run);}};
  tile.MouseRightButtonUp+=delegate{TileMenu(tile,h,folder);};
  tile.AllowDrop=true;tile.DragOver+=(o,e)=>{e.Effects=movingApp!=null&&e.Data.GetDataPresent(DragFormat)?DragDropEffects.Move:DragDropEffects.None;e.Handled=true;MarkTile(i);};
  tile.Drop+=(o,e)=>{if(movingApp!=null&&e.Data.GetDataPresent(DragFormat))CollectApps(movingApp,isFolder?null:h.path,folder);e.Handled=true;};
  row.Children.Add(tile);
 }
 int gridLimit=28;
 string boardKey=null;
 void PaintBoard(){
  if(boardList==null)return;
  string stamp=tab+"|"+groupName+"|"+boardInput.Text+"|"+gridLimit+"|"+indexPass+"|"+index.Count+"|"+indexing+"|"+String.Join(";",d.pins)+"|"+String.Join(";",d.favorites)+"|"+String.Join(";",d.recentApps)+"|"+json.Serialize(d.collections);
  if(boardKey==stamp&&boardTiles.Count>0){boardScroll.ScrollToTop();MarkTile(0);return;}
  boardKey=stamp;boardTiles.Clear();boardActs.Clear();boardList.Children.Clear();boardTags.Children.Clear();boardIndex=-1;
  boardScroll.ScrollToTop();var items=BoardItems();
  boardCount.Text=indexing?"Yenileniyor…":items.Count+" uygulama";
  string term=Simple(boardInput.Text);
  var groups=d.collections.ToDictionary(p=>p.Key,p=>items.Where(h=>p.Value.Contains(h.path)).ToList());
  if(groupName!=""&&!groups.ContainsKey(groupName))groupName="";
  if(groupName!="")boardTags.Children.Add(Choice("‹  Geri",true,()=>{groupName="";PaintBoard();}));
  if(groupName=="")foreach(string tag in new[]{"Tümü","Favoriler","Son açılanlar","Tasarım","Medya","İnternet","Oyun","Üretkenlik","Araçlar"}){
   string key=tag;var b=Choice(tag,tag==tab,()=>{tab=key;gridLimit=28;PaintBoard();boardInput.Focus();});b.Padding=new Thickness(4,5,4,5);boardTags.Children.Add(b);
  }else{
   var edit=new TextBox{Text=groupName,Width=214,Background=B("#373E59"),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderThickness=new Thickness(0),FontSize=14,Padding=new Thickness(8,4,8,4)};
   boardTags.Children.Add(edit);
   boardTags.Children.Add(Choice("Adı değiştir",false,()=>{
    string to=edit.Text.Trim();if(to==""||to.Length>48||d.collections.ContainsKey(to))return;
    d.collections[to]=d.collections[groupName];d.collections.Remove(groupName);groupName=to;Save();PaintBoard();
   }));
  }
  var row=new WrapPanel{Width=826};boardList.Children.Add(row);
  if(groupName!="")items=groups[groupName];
  else if(tab=="Favoriler")items=items.Where(h=>d.favorites.Contains(h.path)).ToList();
  else if(tab=="Son açılanlar")items=items.Where(h=>d.recentApps.Contains(h.path)).OrderBy(h=>d.recentApps.IndexOf(h.path)).ToList();
  else if(tab!="Tümü")items=items.Where(h=>Category(h)==tab).ToList();
  else if(term==""){
   foreach(var p in groups.Where(x=>x.Value.Count>1)){BoardTile(row,null,p.Key,p.Value);items.RemoveAll(x=>p.Value.Contains(x));}
  }
  if(term!="")items=items.Where(x=>Rank(term,x.match)>=0).OrderByDescending(x=>Rank(term,x.match)).ToList();
  foreach(var h in items.Take(gridLimit))BoardTile(row,h,"");
  if(items.Count>gridLimit)boardList.Children.Add(Btn("Daha fazla göster",()=>{double last=boardScroll.VerticalOffset;gridLimit+=28;PaintBoard();boardScroll.ScrollToVerticalOffset(last);}));
  if(boardTiles.Count==0)boardList.Children.Add(T(tab=="Favoriler"?"Bir uygulamaya sağ tıklayıp favorilerine ekle.":tab=="Son açılanlar"?"Kavis üzerinden açtığın uygulamalar burada görünür.":"Uygulama bulunamadı.",14,muted));
  MarkTile(0);
 }
}
