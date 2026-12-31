using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
partial class Kavis {
 static ControlTemplate darkMenu;
 static Style darkItem;
 void MenuLook(ContextMenu menu){
  GuardMenu(menu);
  if(darkMenu==null){
   darkMenu=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
    @"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ContextMenu}'>
      <Border Background='#FC1B1E2B' BorderThickness='1' BorderBrush='#FF444A60' CornerRadius='15' Padding='6'>
       <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled' CanContentScroll='False'><ItemsPresenter/></ScrollViewer>
      </Border></ControlTemplate>");
   darkItem=(Style)System.Windows.Markup.XamlReader.Parse(
    @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type MenuItem}'>
      <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type MenuItem}'>
       <Border Background='Transparent' x:Name='face' CornerRadius='9' Padding='12,8'>
        <ContentPresenter ContentSource='Header' RecognizesAccessKey='False'/>
       </Border>
       <ControlTemplate.Triggers>
        <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='face' Property='Background' Value='#3C5077'/></Trigger>
       </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
     </Style>");
  }
  menu.Template=darkMenu;menu.Resources[typeof(MenuItem)]=darkItem;
  menu.Foreground=Brushes.White;menu.FontSize=13;
 }
 static readonly Dictionary<string,string> menuGlyphs=new Dictionary<string,string>{
  {"Kapat","\uE7E8"},{"Yeniden başlat","\uE72C"},{"Uyku","\uE708"},{"Kilitle","\uE72E"},
  {"Yeni pencere","\uE78B"},{"Yönetici olarak çalıştır","\uE7EF"},{"Dosya konumunu aç","\uED25"},{"Dosya konumu","\uED25"},
  {"Pencereyi kapat","\uE711"},{"Tümünü kapat","\uE711"},{"Görevi sonlandır","\uE71A"},
  {"Sabitlemeyi kaldır","\uE77A"},{"Dock’tan kaldır","\uE77A"},{"Boşalt","\uE74D"},{"Bildirimler","\uEA8F"},{"Çentiği kapat","\uE711"},
  {"Yolu kopyala","\uE8C8"},{"Rafa ekle","\uE710"},{"Favorilere ekle","\uE734"},{"Favorilerden çıkar","\uE8D9"},{"Klasörü dağıt","\uED25"}};
 // Pencere başlıklarında yazıdan simge tahmin edilmez, uygulamanın kendi simgesi verilir.
 static object MenuTitle(string label,ImageSource picture=null){
  string glyph="\uE8A5",known;
  if(menuGlyphs.TryGetValue(label,out known))glyph=known;
  else if(label=="Dock'u düzenle")glyph="\uE70F";else if(label=="Saat tasarımları")glyph="\uE917";else if(label.StartsWith("Studio Light"))glyph="\uE706";
  else if(label.StartsWith("Çekim"))glyph="\uE714";else if(label=="Temizle")glyph="\uE894";else if(label=="Sistem tepsisi")glyph="\uE70E";else if(label=="Aç")glyph="\uE8A7";else if(label.Contains("abitle"))glyph="\uE718";
  else if(label.Contains("taşı"))glyph=label.StartsWith("Sol")?"\uE72B":"\uE72A";
  else if(label.Contains("ışık")||label.Contains("Işık"))glyph="\uE945";
  else if(label.Contains("raf"))glyph="\uE8B7";
  else if(label.Contains("Ara"))glyph="\uE721";else if(label.Contains("araç"))glyph="\uE9E9";
  else if(label=="Uygulamalar")glyph="\uECAA";else if(label=="Açık pencereler")glyph="\uE7C4";else if(label.Contains("ayar"))glyph="\uE713";
  else if(label.Contains("Windows"))glyph="\uE72C";else if(label.Contains("Görev"))glyph="\uE9D9";
  else if(label.EndsWith("çıkar"))glyph="\uE738";else if(label.EndsWith("çık"))glyph="\uE7E8";
  var name=T(label,13);name.MaxWidth=305;name.Margin=new Thickness(12,0,4,0);
  UIElement sign=Symbol(glyph,14,label.EndsWith("çık")||label=="Görevi sonlandır"?"#FF99A0":ice);
  if(picture!=null){sign=new Image{Source=picture,Width=16,Height=16,Margin=new Thickness(-1,0,-1,0)};RenderOptions.SetBitmapScalingMode(sign,BitmapScalingMode.HighQuality);}
  var row=Row(sign,name);row.HorizontalAlignment=HorizontalAlignment.Left;
  return row;
 }
 string[] toolsNames={"Işıklar","Dosya rafı","Su","Arama","Takvim","Odak","Denetim","Bağlantılar","Görevler","Notlar","Teleprompter","Bildirimler","Temizle"};
 string[] signs={"\uE945","\uE8B7","\uE9CA","\uE721","\uE787","\uE916","\uE767","\uE701","\uE73A","\uE70F","\uE8BD","\uEA8F","\uE894"};
 string[] shades={"#C89EFF","#7DD6FF","#65C4FF","#93B6FF","#FDA7AF","#AFA2FF","#6EE2BF","#8BB9FF","#9AEBA4","#F8C283","#FFA7E4","#FFDC7E","#7FEAD4"};
 void ToolAction(int id){
  switch(id){
   case 0:FlipLights();break;
   case 1:Go(2);break;
   case 2:case 5:Go(0);break;
   case 3:Search();break;
   case 4:Go(6);break;
   case 6:Go(3);break;
   case 7:Run("ms-settings:network");break;
   case 12:Go(8);break;
   case 8:Go(1);break;
   case 9:Go(7);break;
   case 10:Go(4);break;
   case 11:ShowPrefs(4);break;
  }
 }
 void TrackLabels(){Each(TrackHere);}
 void TrackHere(){
  if(shelfCount!=null)shelfCount.Text=d.files.Count==0?"Raf":"Raf · "+d.files.Count;
  if(waterCount!=null)waterCount.Text=(d.water*.25).ToString("0.##",tr)+" L";
  if(focusCount!=null)focusCount.Text=Duration();
 }
 void AdjustWater(int by){
  d.water=Math.Max(0,d.water+by);Save();TrackLabels();if(open&&page==0)Draw();
 }
 void PutOnShelf(IEnumerable<string> paths){
  foreach(var p in paths)if(!d.files.Contains(p,StringComparer.OrdinalIgnoreCase))d.files.Add(p);
  Save();TrackLabels();if(open&&page==2)Draw();
 }
 Border ToolButton(int k){
  var label=T(toolsNames[k],10,"#E2E4F1");label.TextAlignment=TextAlignment.Center;label.Margin=new Thickness(0,3,0,0);
  if(k==1)shelfCount=label;if(k==2)waterCount=label;if(k==5)focusCount=label;
  var ico=Symbol(signs[k],18,shades[k]);
  FrameworkElement face=k==6?(FrameworkElement)ControlGlyph(21):ico;
  if(k==2){
   var drop=new System.Windows.Shapes.Path{Data=Geometry.Parse("M9,0 C8,4 2,9 2,13 A7,7 0 0 0 16,13 C16,9 10,4 9,0 Z"),Fill=Fade("#ACE9FF","#489BFF"),Width=15,Height=19,Stretch=Stretch.Fill,HorizontalAlignment=HorizontalAlignment.Center};
   face=drop;
  }else if(k==0){
   var p=Row();int i=0;
   foreach(int n in new[]{7,13,19,10,15,7})p.Children.Add(new Border{Width=2.5,Height=n,CornerRadius=new CornerRadius(3),Background=B(i++<3?"#6EDFFF":"#F989D8"),Margin=new Thickness(1,0,1,0)});
   face=p;
  }
  var b=Tap(Col(face,label),()=>ToolAction(k),k==2?"Su • Tekerlekle 250 ml ekle veya çıkar":k==1?"Dosyaları buraya bırak":toolsNames[k],k==0&&lights?"#66477D98":"#43101324",15,3);
  b.Height=d.size+8;b.Width=k==10?83:k==12?65:59;b.BorderBrush=B("#16FFFFFF");b.BorderThickness=new Thickness(1);
  if(k==0)lightButton=b;
  if(k==1){b.AllowDrop=true;b.DragOver+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Handled=true;e.Effects=DragDropEffects.Copy;}};b.Drop+=(o,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){PutOnShelf((string[])e.Data.GetData(DataFormats.FileDrop));e.Effects=DragDropEffects.Copy;e.Handled=true;}};}
  if(k==12)BindClean(b,ico,label);
  if(k==2)b.MouseWheel+=(o,e)=>{e.Handled=true;AdjustWater(e.Delta>0?1:-1);};
  if(k==6)b.MouseWheel+=(o,e)=>{e.Handled=true;MediaKey((byte)(e.Delta>0?175:174));};
  return b;
 }
 StackPanel[] DockTools(double available,bool stacked,int step){
  var blocks=Enumerable.Range(0,6).Select(i=>Row()).ToArray();var line=blocks[3];
  lightButton=null;shelfCount=waterCount=focusCount=null;
  if(!Enumerable.Range(0,4).Any(Shown))return blocks;
  var strip=Row();strip.VerticalAlignment=VerticalAlignment.Center;
  if(Shown(0)){
   clockHost=Module(null,()=>Go(6),"Takvim");clockHost.MouseRightButtonUp+=(o,e)=>{e.Handled=true;ShowPrefs(9);};clockHost.Width=clockWidth+12;blocks[0].Children.Add(clockHost);PaintClock();
  }
  if(Shown(1)){
   var box=dockMusic=Module(Player(true),MediaPanel,"Oynatıcı ve şarkı sözleri • Tekerlekle sesini ayarla");blocks[1].Children.Add(box);
   box.MouseWheel+=(o,e)=>{e.Handled=true;PlayerWheel(box,e.Delta);};
  }
  if(Shown(3)&&d.dockEnergy)strip.Children.Add(energy=Module(null,()=>Go(0),"Pil"));
  if(Shown(2))blocks[2].Children.Add(stats=Module(Stats(),()=>Go(8),"Bellek kullanımı"));
  if(Shown(3))foreach(int k in d.tools)strip.Children.Add(ToolButton(k));
  if(editing||d.flow.Count>0){blocks[3]=strip;TrackLabels();return blocks;}
  if(strip.Children.Count==0)return blocks;
  TrackLabels();
  double other=0;for(int i=0;i<3;i++){blocks[i].Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));other+=blocks[i].DesiredSize.Width;}
  double limit=Math.Max(65,available-other-(stacked?68:step*5+194));
  strip.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
  double desired=strip.DesiredSize.Width;
  if(desired<=limit){line.Children.Add(strip);return blocks;}
  var v=new ScrollViewer{Content=strip,Width=Math.Max(38,limit),VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden};
  v.PreviewMouseWheel+=(o,e)=>{{v.ScrollToHorizontalOffset(v.HorizontalOffset+(e.Delta>0?-92:92));e.Handled=true;}};
  v.PanningMode=PanningMode.HorizontalOnly;line.Children.Add(v);
  return blocks;
 }
 void Home(){
  var water=Col(T("Su takibi",13,blue),Row(Ring(d.water/8d,60,Math.Round(d.water/8d*100)+"%",blue),T((d.water*250)+" ml",21)),Row(Btn("− 250",()=>AdjustWater(-1)),Btn("+ 250 ml",()=>AdjustWater(1),true)));
  water.Width=218;
  timer=T(Duration(),28);timer.TextAlignment=TextAlignment.Center;
  var focus=Col(T("Odak",13,accent),timer,Row(Btn("5 dk",()=>Reset(5)),Btn("25 dk",()=>Reset(25)),Btn(running?"Duraklat":"Başlat",ToggleTimer,true)));
  Add(Row(water,Line(105),focus),LineH());
  var list=new WrapPanel{Width=576};
  foreach(int id in new[]{0,1,3,4,6,7,8,9,10,11}){
   int k=id;
   var t=Tap(Col(Symbol(signs[k],20,shades[k]),T(toolsNames[k],12)),()=>ToolAction(k),null,"#20FFFFFF",14,7);
   t.Width=109;((TextBlock)((StackPanel)t.Child).Children[1]).TextAlignment=TextAlignment.Center;list.Children.Add(t);
  }Add(list);
 }
 Border LineH(){return new Border{Height=1,Margin=new Thickness(16,12,16,12),Background=B("#19FFFFFF")};}
 void DockPrefs(){
  Heading("Dock araçları");
  Desc("Araçları ekle, kaldır veya sürükleyerek sırala. Raf simgesine dosya bırakabilirsin.");
  var list=new List<UIElement>();
  foreach(int id in d.tools.Concat(Enumerable.Range(0,toolsNames.Length).Except(d.tools)).ToArray()){
   int k=id,pos=d.tools.IndexOf(k);var controls=Row();
   controls.Children.Add(Choice(pos<0?"Ekle":"Kaldır",pos<0,()=>Change(()=>{if(pos<0){d.tools.Add(k);d.removed.Remove("tool:"+k);d.modules=d.toolBlock=true;}else d.tools.Remove(k);},true)));
   var tool=Setting((pos<0?"–":"≡   "+(pos+1).ToString("00"))+"    "+toolsNames[k],"",controls);
   if(pos>=0){
    DragSource(tool,"Kavis.Tool",k);
    tool.Drop+=(s,e)=>{if(!e.Data.GetDataPresent("Kavis.Tool"))return;
     e.Handled=true;int from=(int)e.Data.GetData("Kavis.Tool");
     if(d.tools.Contains(from))Change(()=>{d.tools.Remove(from);d.tools.Insert(pos,from);SortFlow(true);},true);
    };
   }
   list.Add(tool);
  }
  Card(list.ToArray());
 }
}
