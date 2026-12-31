using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using F=System.Windows.Forms;
partial class Kavis {
 Window prefs;
 TextBox prefQuery;
 StackPanel matchesPane;
 static readonly string[] prefTerms={
  "Renkler|Kanatlar genişliği|Tepki|Kıvılcımlar|Bildirim baloncukları|Ekranın üstünde göster|Müzik ışıkları|Parlaklık|Çizgi kalınlığı|Yumuşaklık|Duman yoğunluğu|Hareket yumuşatma|Kenarlar|Dalga boyutu|Akıcılık|Gelişmiş",
  "Dock’u düzenle|Windows görev çubuğu|Dock|Windows çubuğunun yerini al|Alt kenarda da gizle|Windows tuşu|Alt + Tab|Win + V|Bellek tasarrufu|Açık pencereler ekranı|Ekran köşesi|Uygulamalar paneli|Windows ayarı|Dock için alan ayır|Dock’u otomatik gizle|Yerleşim|Saydam yüzey|Pencere önizlemeleri|Büyütme|Kısayollar|Pil veya şebeke|İndirilenler|Sabit uygulamalar|Varsayılan simgeler|Dock düzeni|Dock ölçeği|Bütün ekranlarda göster|Bu ekranda Dock|Her ekranda kendi pencereleri|Alt boşluk|Pencere aralığı|Simge boyutu|Simge aralığı|Köşe yarıçapı|Yüzey ve ışık|Stil|Gezen neon|Albüm parlaması|Fareyi takip eden ışık|Dock hizası|Bölüm sırası|Dock araçları|Saydamlık|Cam|Klasik|Düzenle|Hizalama",
  "Oynatıcı|Kaynak ve zaman çizgisi|Albüm renkleri|Medya denetimi|Doğrudan medya kontrolü|Albüm kapağı|Oynatma animasyonları|Dock’ta oynatıcı|Zamanlı şarkı sözleri|LRCLIB ile ara|LRC klasörü|Masaüstünde sözler|Uygulama sesleri|Çıkış cihazı|Ekran parlaklığı|Wi-Fi|Bluetooth|Ekran alıntısı",
  "Arama paneli|Son açılan uygulamalar|Kavis Arama|Dosya dizini|Uygulamalar|Dock’a yakın aç|Açık pencereler|Kaynaklar|Dosya ve klasörler|Tüm sabit diskler|Son kullanılanlar|Ek klasör|Dosya araması",
  "Bildirim kaynağı|Windows bildirim izni|Görünen bildirimleri yansıt|Üst baloncuk|Bluetooth uyarısı|Mesaj içeriği|Oturum geçmişi|Sessiz mod|Görünme süresi|Örnek bildirim|Windows bildirimleri|Bildirim ışığı|Varsayılan|WhatsApp|Discord|Instagram",
  "Genel kısayollar|Uygulamalar|Arama kısayolu|Aramayı aç / kapat|Varsayılan arama kısayolu|Ayarlar|Panel içi|Sonuçlarda gezin|Filtreyi değiştir|Seçileni aç|Dock’a sabitle / Dock’tan kaldır|Paneli kapat|Kısayollar",
  "Masaüstü araçları|Açık araçlar|Hızlı erişim|Saat aracı|Tarih|Not|Odak|Su",
  "Görünüm|Vurgu rengi|Hareket efektleri|Tam ekranda gizle|Windows duvar kâğıdı|Kavis 1.4.3|Kayıt klasörü|İzinler ve veriler|Hata bildir|Oturum açınca başlat|Kavis izinlerini kaldır|Kişisel ayarlar|Yerel ayarları sıfırla|Başlangıç",
  "Studio Light|Renk sıcaklığı|Özel renk|Yerleşim|Işık gücü|Genişlik|Tam ekranda açık kalsın|Yumuşak kenarlar|Sol|Sağ|Işık ve karartma ekranı|Tam ekran ışığı|Stüdyo ışığı",
  "Saat rengi|Saniye|24 saat|Yazı tipi|Tarih|Analog|Dijital",
  "Temizleme klasörleri|Alan ve bellek|Temizle|Klasör ekle|Bellek|Temp",
  "Revolver|Halka|Makro|Tetikleyiciler|Uygulama profilleri|Çift halka|Dilimli tekerlek",
  "Çentik|Kapsül|MacBook|Çentik ışıkları|Aurora|Çentik müziği|Çentik bildirimi"
 };
 IEnumerable<T> Visuals<T>(DependencyObject node) where T:DependencyObject{
  if(node is T)yield return (T)node;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)foreach(var item in Visuals<T>(VisualTreeHelper.GetChild(node,i)))yield return item;
 }
 void FindPref(int tab,string label){
  if(tab==12)notchTab=label=="Çentik bildirimi"?3:label=="Çentik müziği"?2:label=="Aurora"||label=="Çentik ışıkları"?1:0;
  if(tab==11)revTab=Simple(label).Contains("profil")?3:label=="Tetikleyiciler"?2:label=="Çift halka"||label=="Dilimli tekerlek"?1:0;
  binding=false;section=tab;matchesPane.Children.Clear();PaintPrefs();scroller.ScrollToTop();prefs.UpdateLayout();
  if(tab==0)foreach(var exp in Visuals<Expander>(options).ToList())exp.IsExpanded=true;
  prefs.UpdateLayout();string key=Simple(label);
  if(tab==1&&(key=="saydamlik"||key=="duzenle"))key="dockuduzenle";
  if(tab==1&&key=="hizalama")key="dockhizasi";
  if(tab==10&&(key=="temp"||key=="bellek"))key=key=="temp"?"temp":"alanvebellek";
  var text=Visuals<TextBlock>(options).FirstOrDefault(t=>Simple(t.Text).Contains(key));
  if(text!=null){text.BringIntoView();text.Foreground=B(accent);text.FontWeight=FontWeights.Bold;}
  foreach(var item in rail.Children.OfType<Border>())if((int)item.Tag==tab)item.BringIntoView();
 }
 void PrefMatches(bool enter=false){
  matchesPane.Children.Clear();var query=Simple(prefQuery.Text);if(query=="")return;
  var results=Enumerable.Range(0,topics.Length).SelectMany(i=>new[]{topics[i]}.Concat(prefTerms[i].Split('|')).Concat(i==1?toolsNames:i==0?shows:i==9?clockNames:new string[0]).Distinct().Select(term=>new{tab=i,label=term,key=Simple(term)}))
   .Where(x=>x.key.Contains(query)).OrderBy(x=>Simple(topics[x.tab])==query?-1:x.key==query?0:x.key.StartsWith(query)?1:2).ThenBy(x=>x.key.Length).Take(5).ToList();
  if(results.Count==0){matchesPane.Children.Add(T("Eşleşme bulunamadı",12,soft));return;}
  var first=results[0];
  if(enter||first.key==query){FindPref(first.tab,first.label);return;}
  foreach(var result in results){
   var match=result;matchesPane.Children.Add(Tap(Split(T(match.label,13),T(topics[match.tab],12,ice)),()=>FindPref(match.tab,match.label),null,"#253F526A",9,4));
  }
 }
 
 StackPanel rail,options;
 ScrollViewer scroller;
 TextBlock prefTitle;
 int section;
 string[] topics={"Işıklar","Dock","Denetim ve medya","Arama","Bildirimler","Kısayollar","Masaüstü araçları","Genel","Studio Light","Saat","Temizle","Revolver","Çentik"};
 string[] symbols={"\uE91B","\uECAA","\uE8D6","\uE721","\uEA8F","\uE765","\uE9E9","\uE790","\uE706","\uE917","\uE894","\uE91B","\uE73E"};
 const string ice="#9CBFFF",light="#F3F6FF",soft="#A9AFBE";
 static TextBlock Txt(string text,double size=14,string color=light,bool bold=false){
  var t=T(text,size,color);t.FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal;t.Margin=new Thickness(0,2,0,2);return t;
 }
 static Grid Split(FrameworkElement l,FrameworkElement r){
  var grid=new Grid();
  grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  l.VerticalAlignment=r.VerticalAlignment=VerticalAlignment.Center;
  r.HorizontalAlignment=HorizontalAlignment.Right;Grid.SetColumn(r,1);grid.Children.Add(l);grid.Children.Add(r);return grid;
 }
 static Style scrollStyle;
 static void SlimScroll(ScrollViewer scroll){
  if(scrollStyle==null)scrollStyle=(Style)System.Windows.Markup.XamlReader.Parse(
   @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type ScrollBar}'>
    <Setter Property='Width' Value='10'/>
    <Setter Property='MinWidth' Value='10'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='{x:Type ScrollBar}'>
     <Grid Background='Transparent' Margin='1,3'>
      <Track x:Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True' ViewportSize='{TemplateBinding ViewportSize}' Maximum='{TemplateBinding Maximum}' Minimum='{TemplateBinding Minimum}' Value='{Binding Value, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}'>
       <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
       <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='{x:Type Thumb}'>
        <Border x:Name='bar' CornerRadius='4' Margin='1,0' Background='#445D7192'/>
        <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bar' Property='Background' Value='#9B99AFCD'/></Trigger></ControlTemplate.Triggers>
       </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
       <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
      </Track>
     </Grid>
    </ControlTemplate></Setter.Value></Setter>
   </Style>");
  scroll.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=scrollStyle;
 }
 void ShowPrefs(int n=0){
  AimAtCursor();
  if(editing)FinishEdit();
  if(dockPress&&prefs!=null&&prefs.IsVisible&&section==n){prefs.Hide();return;}
  CloseStages(false);if(open)Fold();ClosePreview();if(board!=null&&board.IsVisible)board.Hide();if(finder!=null&&finder.IsVisible)finder.Hide();
  section=n;binding=false;
  if(prefs==null){
   var w=new Window();prefs=w;StyleWindow(w);w.Title="Kavis Ayarları";w.ShowInTaskbar=true;w.Topmost=false;
   w.IsVisibleChanged+=delegate{if(!w.IsVisible)recordRev=null;};w.PreviewKeyDown+=(o,e)=>{if(recordRev!=null)RevInput(e);else if(binding)RecordKey(o,e);else if(e.Key==Key.Escape)w.Hide();};
   ManagePanel(w);w.Closing+=(o,e)=>{if(!closing&&w!=releasing){e.Cancel=true;w.Hide();}};
   var left=new DockPanel{Width=207};
   var logo=Row(PaintIcon("logo",39),Col(T("Kavis",20),T("AYARLAR    /    1.4.3",10,soft)));
   logo.HorizontalAlignment=HorizontalAlignment.Left;logo.Margin=new Thickness(18,24,0,26);
   DockPanel.SetDock(logo,System.Windows.Controls.Dock.Top);left.Children.Add(logo);
   var quit=Tap(Row(Symbol("\uE7E8",14,soft),T("Kavis’ten çık",13,soft)),Close,null,"#0FFFFFFF",13,9);quit.Margin=new Thickness(16,12,16,18);
   DockPanel.SetDock(quit,System.Windows.Controls.Dock.Bottom);left.Children.Add(quit);
   rail=new StackPanel{Margin=new Thickness(10,0,10,0)};var nav=new ScrollViewer{Content=rail,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};SlimScroll(nav);left.Children.Add(nav);
   var leftBox=new Border{Child=left,Background=Fade("#202332","#171921"),CornerRadius=new CornerRadius(22,0,0,22)};
   var main=new DockPanel{Width=663,Margin=new Thickness(0)};
   prefTitle=Txt("",25,white,true);
   var top=Split(prefTitle,Row(Circle("\uE921",()=>w.WindowState=WindowState.Minimized,"Küçült",29,"#14FFFFFF",12),Circle("\uE711",w.Hide,"Kapat",29,"#14FFFFFF",12)));
   top.Margin=new Thickness(28,17,22,10);
   DockPanel.SetDock(top,System.Windows.Controls.Dock.Top);main.Children.Add(top);
   prefQuery=Edit("",35);prefQuery.Width=385;prefQuery.TextWrapping=TextWrapping.NoWrap;prefQuery.ToolTip="Ayar ara";
   matchesPane=Col();var searchArea=Col(Row(Symbol("\uE721",16,ice),T("Ayar ara",13,soft),prefQuery,Circle("\uE711",()=>prefQuery.Clear(),"Temizle",24)),matchesPane);
   searchArea.Margin=new Thickness(27,0,25,7);DockPanel.SetDock(searchArea,System.Windows.Controls.Dock.Top);main.Children.Add(searchArea);
   prefQuery.TextChanged+=delegate{PrefMatches();};prefQuery.KeyDown+=(o,e)=>{if(e.Key==Key.Enter){e.Handled=true;PrefMatches(true);}};
   options=new StackPanel{Width=593,Margin=new Thickness(0,0,0,18),HorizontalAlignment=HorizontalAlignment.Left};
   scroller=new ScrollViewer{Content=options,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(28,0,6,6)};
   SlimScroll(scroller);main.Children.Add(scroller);
   var both=Row(leftBox,main);both.Height=665;
   var wrap=Glass(both,23,0,"#15171F","#101117");wrap.Margin=new Thickness(0);w.Content=wrap;
   wrap.MouseLeftButtonDown+=(o,e)=>{if(e.GetPosition(w).Y<64&&e.GetPosition(w).X<w.ActualWidth-107&&e.LeftButton==MouseButtonState.Pressed)w.DragMove();};
   w.Tag=both;
  }
  prefQuery.Clear();
  if(prefs.WindowState==WindowState.Minimized)prefs.WindowState=WindowState.Normal;
  double scale=Math.Min(1,Math.Min((area.Width-32)/875,(area.Height-40)/669));
  ((FrameworkElement)prefs.Tag).LayoutTransform=new ScaleTransform(scale,scale);
  PaintPrefs();scroller.ScrollToTop();bool first=!prefs.IsVisible;
  prefs.Show();prefs.UpdateLayout();
  if(first){prefs.Top=area.Top+Math.Max(3,(area.Height-prefs.ActualHeight)/2);prefs.Left=area.Left+(area.Width-prefs.ActualWidth)/2;}
  prefs.Activate();
 }
 void Change(Action update,bool rebuild=false){
  update();Save();if(rebuild)Dock();Draw();PaintPrefs();
 }
 void Heading(string name){
  var t=Txt(name,13,ice,true);t.Margin=new Thickness(3,14,0,7);options.Children.Add(t);
 }
 void Card(params UIElement[] rows){
  var p=new StackPanel();
  foreach(var x in rows){if(p.Children.Count!=0)p.Children.Add(new Border{Height=1,Background=B("#10FFFFFF"),Margin=new Thickness(15,0,15,0)});p.Children.Add(x);}
  var b=Glass(p,15,0,"#232631","#1B1D26");b.BorderBrush=B("#15FFFFFF");b.Margin=new Thickness(0,3,0,4);options.Children.Add(b);
 }
 Border Setting(string label,string sub,FrameworkElement ctl){
  var a=Col(Txt(label,14,white,true));
  if(!String.IsNullOrEmpty(sub)){var small=Txt(sub,12,soft);small.TextWrapping=TextWrapping.Wrap;small.TextTrimming=TextTrimming.None;a.Children.Add(small);}
  var grid=Split(a,ctl);grid.Margin=new Thickness(15,10,13,10);
  return new Border{Child=grid,Background=Brushes.Transparent,MinHeight=51};
 }
 Border CheckRow(string name,string detail,bool on,Action toggle,bool rebuild=false){
  var track=new Border{Width=38,Height=22,CornerRadius=new CornerRadius(14),Background=B(on?"#669BFA":"#474A55"),Padding=new Thickness(3),
   Child=new Border{Width=16,CornerRadius=new CornerRadius(10),Background=Brushes.White,HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left}};
  var row=Setting(name,detail,track);row.Cursor=Cursors.Hand;row.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Safe(()=>Change(toggle,rebuild));};return row;
 }
 Border Choice(string s,bool on,Action click){return Tap(T(s,12,on?white:soft),click,null,on?"#3B5D94":"#16FFFFFF",9,5);}
 Border SelectRow(string name,string detail,int current,int[] vals,string[] text,Action<int> set,bool rebuild=false){
  var items=Row();for(int i=0;i<vals.Length;i++){int v=vals[i];items.Children.Add(Choice(text[i],current==v,()=>Change(()=>set(v),rebuild)));}
  return Setting(name,detail,items);
 }
 void Desc(string s){
  var t=Txt(s,13,soft);t.TextWrapping=TextWrapping.Wrap;t.TextTrimming=TextTrimming.None;t.Margin=new Thickness(2,3,6,6);options.Children.Add(t);
 }
 void PaintPrefs(){
  recordRev=null;if(prefs==null)return;
  settingsPlayer=null;rail.Children.Clear();options.Children.Clear();prefTitle.Text=topics[section];
  foreach(int i in new[]{1,12,11,9,0,8,10,2,4,3,5,6,7}){
   int k=i;bool active=k==section;
   var r=Row(k==9?(UIElement)new Viewbox{Width=17,Height=17,Child=new Dial{Width=42,Height=42,now=new DateTime(2000,1,1,10,10,0),ink=B(active?"#A4C9FF":soft)}}:Symbol(symbols[k],17,active?"#A4C9FF":soft),T("  "+topics[k],14,active?white:"#BCD0DF"));r.HorizontalAlignment=HorizontalAlignment.Left;
   var item=Tap(r,()=>{binding=false;prefQuery.Clear();section=k;PaintPrefs();scroller.ScrollToTop();},null,active?"#384964":"#01FFFFFF",12,9);
   item.Padding=new Thickness(12,6,6,6);item.Margin=new Thickness(2,2,2,2);item.Tag=k;rail.Children.Add(item);
  }
  switch(section){
   case 11:RevSettings();break;case 12:NotchSettings();break;
   case 10:CleanPrefs();break;
   case 8:StudioPage();break;
   case 9:ClockGallery();break;
   case 0:
    LightChoices();
    Card(SelectRow("Renkler","",d.lightStyle,new[]{0,1,2,3},new[]{"Neon","Okyanus","Gün batımı","Kutup"},x=>d.lightStyle=x),
     SelectRow("Kanatlar genişliği","",d.lightScale,new[]{70,85,100,120},new[]{"%70","%85","%100","%120"},x=>{d.lightScale=x;UpdateLights();}),
     SelectRow("Tepki","",d.sensitivity,new[]{50,90,135},new[]{"Yumuşak","Normal","Güçlü"},x=>d.sensitivity=x),
     CheckRow("Kıvılcımlar","",d.sparkles,()=>d.sparkles=!d.sparkles));
    Heading("Bildirim baloncukları");
    Card(Setting("Ekranın üstünde göster","Işıklar kapalıyken de çalışır.",Choice("Bildirimler",false,()=>ShowPrefs(4))));
    break;
   case 1:
    Card(Setting("Dock’u düzenle","Öğeleri sürükle ve düzenleri kaydet.",Btn("Düzenle",StartEdit,true)));LayoutPrefs();DockPrefs();
    Heading("Windows görev çubuğu");
    Card(CheckRow("Dock","Uygulamaları ve açık pencereleri göster.",d.dock,()=>d.dock=!d.dock,true),
     CheckRow("Bütün ekranlarda göster",System.Windows.Forms.Screen.AllScreens.Length>1?"Her ekranda tam işlevli bir Dock açar.":"Şu an tek ekran bağlı.",d.multi,()=>d.multi=!d.multi,true),
     CheckRow("Her ekranda kendi pencereleri","Dock yalnızca bulunduğu ekrandaki açık pencereleri gösterir.",d.ownWindows,()=>d.ownWindows=!d.ownWindows,true),
     CheckRow("Windows çubuğunun yerini al","Çıkarken önceki Windows ayarını geri yüklemeyi dener.",d.replace,()=>d.replace=!d.replace,true),
     CheckRow("Alt kenarda da gizle","Dock olan ekranlarda çubuğu gizler. Kapalıyken Windows otomatik gizlemeyi kullanır.",d.strict,()=>{d.strict=!d.strict;trayFault=false;},true),
     SelectRow("Windows tuşu",WinText,WinChoice,new[]{0,1,2},new[]{"Başlat menüsü","Uygulamalar","Açık pencereler"},x=>WinChoice=x,true),
     CheckRow("Alt + Tab","Bütün pencereleri Kavis kartlarıyla gösterir. Tam ekran oyunlarda Windows’unki çalışır.",d.altTab,()=>d.altTab=!d.altTab,true),
     CheckRow("Win + V","Windows pano geçmişini Kavis panelinde gösterir. Kavis kopyalananları ayrıca saklamaz.",d.clipMenu,()=>d.clipMenu=!d.clipMenu,true),
     Setting("Açık pencereler ekranı","Dock’a sağ tıklayarak da açılır.",Choice("Göster",true,()=>{prefs.Hide();Overview();})),
     SelectRow("Ekran köşesi","Fareyi köşeye götürünce açık pencereleri gösterir. İki ekranın birleştiği köşede çalışmaz.",Math.Max(0,Math.Min(2,d.corner)),new[]{0,1,2},new[]{"Kapalı","Sol üst","Sağ üst"},x=>d.corner=x),
     Setting("Uygulamalar paneli","Dokuz nokta ile de açılır.",Choice("Göster",true,()=>{prefs.Hide();AppMenu();})),
     Setting("Windows ayarı",taskStatus,Choice("Aç",false,()=>Run("ms-settings:taskbar"))),
     CheckRow("Bellek tasarrufu","Ekran kartı yerine işlemciyle çizer, bellek kullanımını yaklaşık yarıya indirir. Animasyonlar takılırsa kapat.",d.lightMemory,()=>{d.lightMemory=!d.lightMemory;SyncDrawing();}),
     CheckRow("Dock için alan ayır","Büyütülmüş pencerelerin alt sınırını ayarlar.",d.reserve,()=>d.reserve=!d.reserve,true),
     CheckRow("Dock’u otomatik gizle","Alt kenara yaklaştığında göster.",d.auto,()=>d.auto=!d.auto,true));
    ScreenPrefs();
    Heading("Duvar kâğıdı");
    Card(CheckRow("Rengini duvar kâğıdından al","Hareketli duvar kâğıtlarını da izler. Dock için elle renk seçtiysen o renk kalır.",d.wallTint,()=>{d.wallTint=!d.wallTint;WatchWall();},true),
     FineSlider("Renk gücü (%)",d.wallPower,0,100,x=>{d.wallPower=x;BuildDock();}));
    Heading("Yerleşim");
    Card(CheckRow("Saydam yüzey","",d.clear,()=>d.clear=!d.clear,true),
     CheckRow("Pencere önizlemeleri","",d.preview,()=>d.preview=!d.preview,true),
     SelectRow("Büyütme","",d.zoom,new[]{100,120,140,155},new[]{"Kapalı","1,2×","1,4×","1,55×"},x=>d.zoom=x,true),
     Setting("Kısayollar","EXE veya LNK dosyası seç.",Choice("Sabitle",true,()=>Pick(true))));
    Card(CheckRow("Pil veya şebeke","",d.dockEnergy,()=>d.dockEnergy=!d.dockEnergy,true),
     CheckRow("İndirilenler","Sistem simgelerinde göster.",d.downloads,()=>d.downloads=!d.downloads,true));
    Heading("Sabit uygulamalar");
    foreach(string pin in d.pins.ToArray()){string p=pin;Card(Setting(Label(PinKey(p),p),"",Choice("Kaldır",false,()=>Change(()=>d.pins.Remove(p),true))));}
    Card(Setting("Varsayılan simgeler","",Choice("Geri yükle",false,()=>{if(MessageBox.Show(prefs,"Sabit uygulamalar varsayılan listeye dönsün mü?","Kavis",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Change(()=>d.pins=InitialPins().ToList(),true); })));
    break;
   case 2:
    Card(Setting("Ekran parlaklığı","Wi-Fi, Bluetooth, ses ve ekran alıntısı",Btn("Denetimi aç",()=>{prefs.Hide();Go(3);})));Heading("Oynatıcı");
    Card(Setting("Kaynak ve zaman çizgisi","Otomatik veya belirli bir uygulamayı seç.",Choice("Oynatıcıyı aç",true,()=>{prefs.Hide();MediaPanel();})),
     CheckRow("Albüm renkleri","Oynatıcıda ve ilerleme çubuğunda kullan.",d.waveColor,()=>{d.waveColor=!d.waveColor;RefreshMusic();RefreshPanel();}));
    Card(Setting("Medya denetimi",mediaIssue!=""?mediaIssue:music.title==""?"Windows oynatıcısı bekleniyor.":music.title,SettingsPlayer()),
     CheckRow("Doğrudan medya kontrolü","Desteklenmediğinde Windows medya tuşlarını kullanır.",d.direct,()=>d.direct=!d.direct),
     CheckRow("Albüm kapağı","Kapalıyken Kavis görseli kullanılır.",d.artwork,()=>{d.artwork=!d.artwork;mediaStamp++;music.cover=null;tint="#9BCAFF";RefreshMusic();RefreshPanel();}),
     CheckRow("Oynatma animasyonları","Simge geçişi ve hareketli ses çubukları.",d.motion,()=>d.motion=!d.motion,true),
     CheckRow("Dock’ta oynatıcı","Yer varsa medya modülü görünür.",d.dockSong,()=>d.dockSong=!d.dockSong,true));
    Heading("Zamanlı şarkı sözleri");
    Card(CheckRow("LRCLIB ile ara","Etkinleştirirsen yeni şarkının adı ve sanatçısı LRCLIB’e gönderilir. Önce yerel dosyalar kontrol edilir.",d.onlineLrc,()=>{d.onlineLrc=!d.onlineLrc;SyncLyrics(true);}),
     Setting("LRC klasörü",d.lyricsFolder==""?"Sanatçı - Şarkı.lrc veya Şarkı.lrc":d.lyricsFolder,
      Row(Choice("Seç",false,()=>{using(var picker=new F.FolderBrowserDialog()){if(picker.ShowDialog()==F.DialogResult.OK)Change(()=>{d.lyricsFolder=picker.SelectedPath;SyncLyrics(true);});}}),Choice("Kaldır",false,()=>Change(()=>{d.lyricsFolder="";SyncLyrics(true);})))),
     Setting("Masaüstünde sözler","Tutamacından sürükleyerek taşı.",Choice("Aç / kapat",false,FloatLyrics)));
    Heading("Uygulama sesleri");var sessions=Col();AppLevels(sessions);Card(sessions);Heading("Çıkış cihazı");var outputs=Col(Btn("Windows ses ayarları",()=>Run("ms-settings:sound")));if(!testing)Outputs(outputs);Card(outputs);
    break;
   case 3:
    Desc("Uygulamalar paneli ve Kavis Arama ayrı çalışır. Dosya adı ve yolu bu bilgisayarda saklanır. Dosya içerikleri taranmaz.");
    Heading("Arama paneli");
    Card(Setting("Son açılan uygulamalar","Yalnızca Kavis içinden açılan son 24 uygulama.",Choice("Temizle",false,()=>Change(()=>d.recentApps.Clear()))),
     Setting("Kavis Arama",d.shortcut?searchRegistered||testing?KeysText:"Kısayol kaydedilemedi":"Kısayol kapalı",Row(Choice("Kısayollar",false,()=>ShowPrefs(5)),Choice("Aramayı aç",true,Search))),
     Setting("Dosya dizini",IndexLabel(),Choice("Yenile",false,()=>{RefreshCatalog();IndexLocal();PaintPrefs();})),
     Setting("Uygulamalar",indexing?"Taranıyor…":BoardItems().Count+" uygulama",Choice("Paneli aç",false,()=>{prefs.Hide();AppMenu();})),
     CheckRow("Dock’a yakın aç","Kapalıyken ekranın üst yarısında açılır.",d.lowSearch,()=>d.lowSearch=!d.lowSearch),
     CheckRow("Açık pencereler","Başlığa göre ara ve pencereye geç.",d.findWindows,()=>d.findWindows=!d.findWindows));
    Heading("Kaynaklar");
    Card(CheckRow("Dosya ve klasörler","Masaüstü, Belgeler, müzik, video, resim ve indirilenler. Kapatınca yerel dosya dizini silinir.",d.findFiles,()=>{d.findFiles=!d.findFiles;RefreshCatalog();}),
     CheckRow("Tüm sabit diskler","Gizli öğeler, sistem ve program klasörleri hariç. Değişiklikleri anlık izler, 30 dakikada bir tarar.",d.allDisks,()=>{d.allDisks=!d.allDisks;RefreshCatalog();}),
     CheckRow("Son kullanılanlar","Windows’un son kullanılan dosya kısayollarını ekler.",d.recent,()=>{d.recent=!d.recent;index.Clear();IndexLocal();}),
     Setting("Ek klasör",String.IsNullOrWhiteSpace(d.findFolder)?"İsteğe bağlı":d.findFolder,Row(Choice("Seç",true,()=>{using(var picker=new F.FolderBrowserDialog()){if(picker.ShowDialog()==F.DialogResult.OK)Change(()=>{d.findFolder=picker.SelectedPath;d.findFiles=true;RefreshCatalog();});}}),Choice("Sil",false,()=>Change(()=>{d.findFolder="";RefreshCatalog();})))));
    break;
   case 4:
    Desc("Yansıtma isteğe bağlıdır. Bildirimler dosyaya yazılmaz ve başka bir yere gönderilmez. Windows’un kendi bildirimleri görünmeye devam eder.");
    InboxPanel();Heading("Bildirim kaynağı");
    Card(Setting("Windows bildirim izni",notifyStatus,Choice(d.native?"Kapat":"İzin iste",d.native,()=>{if(d.native)Change(()=>{d.native=false;StopAlerts();});else EnableNative(true);})),
     CheckRow("Görünen bildirimleri yansıt","Deneysel. Windows’un ekrandaki bildirim kartlarını erişilebilirlik arayüzünden okur.",d.banners,()=>{StopAlerts();d.native=false;d.banners=!d.banners;}));
    AlertPrefs();Heading("Üst baloncuk");
    Card(CheckRow("Bluetooth uyarısı","Yeni bağlanan desteklenen cihazlar",d.btHud,()=>{d.btHud=!d.btHud;lastDevices=null;}));
    Card(CheckRow("Mesaj içeriği","Kapalıyken yalnızca uygulama adı ve yeni bildirim uyarısı görünür.",d.showText,()=>{ToggleMessagePrivacy();}),
     CheckRow("Oturum geçmişi","Son sekiz bildirimi bellekte tutar. Çıkınca veya kapatınca temizlenir.",d.sessionHistory,()=>{d.sessionHistory=!d.sessionHistory;ClearInbox();}),
     CheckRow("Sessiz mod","Diğer uygulamalardan gelen uyarıları göstermez.",d.quiet,()=>{d.quiet=!d.quiet;if(d.quiet)SilenceAlerts();}),
     SelectRow("Görünme süresi","",d.seconds,new[]{2,4,6,10},new[]{"2 sn","4 sn","6 sn","10 sn"},x=>d.seconds=x),
     Setting("Örnek bildirim","Seçili bildirim ve ışık ayarlarını dener.",Choice("Test et",true,()=>TestNotice("Kavis"))),
     Setting("Windows bildirimleri","",Choice("Ayarları aç",false,()=>Run("ms-settings:notifications"))));
    break;
   case 5:
    Heading("Genel kısayollar");
    Card(Setting("Uygulamalar",d.winMenu&&!d.winTasks?"Windows tuşu veya dokuz nokta":"Dokuz nokta",Choice("Dock ayarları",false,()=>ShowPrefs(1))));
    Card(CheckRow("Arama kısayolu","",d.shortcut,()=>{d.shortcut=!d.shortcut;BindSearch(d.mods,d.vk);}),
     Setting("Aramayı aç / kapat",binding?"Yeni kombinasyona bas. Esc iptal eder.":KeysText,Choice(binding?"Dinleniyor…":"Değiştir",binding,()=>{binding=!binding;PaintPrefs();prefs.Focus();})),
     Setting("Varsayılan arama kısayolu","Ctrl + Space",Choice("Geri yükle",false,()=>Change(()=>{d.shortcut=true;if(BindSearch(2,32)){d.mods=2;d.vk=32;}}))),
     Setting("Ayarlar","",Txt(hotkey||testing?"Ctrl + Alt + K":"Windows bu kısayolu kaydetmedi.",13,ice)));
    if(keyError!="")Desc(keyError);
    Heading("Panel içi");
    Card(Setting("Sonuçlarda gezin","",Txt("↑   ↓   /   PgUp   PgDn",13,ice)),Setting("Filtreyi değiştir","",Txt("Tab   /   Shift + Tab",13,ice)),Setting("Seçileni aç","",Txt("Enter",13,ice)),Setting("Dock’a sabitle / Dock’tan kaldır","EXE ve LNK dosyaları",Txt("Ctrl + P",13,ice)),Setting("Paneli kapat","",Txt("Esc",13,ice)));
    break;
   case 6:
    Heading("Masaüstü araçları");
    var box=new WrapPanel{Width=555,Margin=new Thickness(7)};
    foreach(var s in new[]{"Saat","Tarih","Su","Görevler","Not","Durum","Odak","Sistem"}){string name=s;var b=Choice("+  "+name,false,()=>Widget(name));b.Width=129;b.Height=43;box.Children.Add(b);}
    Card(box,Setting("Açık araçlar","Konumlar otomatik kaydedilir",Choice("Tümünü kapat",false,()=>{foreach(var z in widgets.ToArray())z.Close();})));
    Heading("Hızlı erişim");
    foreach(int n in new[]{4,2,7,6,3}){int k=n;Card(Setting(names[k],"",Choice("Aç",true,()=>{prefs.Hide();Go(k);})));}break;
   case 7:Permissions();
    Heading("Görünüm");
    var colors=Row();foreach(string c in new[]{"#86F2C7","#A9B9FF","#FFB080","#FF99BE","#FFDC79","#69CFFF"}){var v=c;colors.Children.Add(Circle(c==d.color?"\uE73E":"",()=>Change(()=>d.color=v,true),"Vurgu",28,c,14,"#1A2233"));}
    Card(Setting("Vurgu rengi","",colors),CheckRow("Hareket efektleri","Pencere, bildirim ve medya animasyonları.",d.motion,()=>d.motion=!d.motion,true),
     CheckRow("Tam ekranda gizle","Tam ekranda Dock ve müzik ışıkları gizlenir.",d.hideFull,()=>d.hideFull=!d.hideFull),
     Setting("Windows duvar kâğıdı","",Choice("Resim seç",false,Wallpaper)));
    Heading("Kavis 1.4.3");
    Desc("Ayarlar, notlar ve görevler bu bilgisayarda saklanır.");
    Card(Setting("Kayıt klasörü","",Choice("Aç",false,()=>Run(dir))));
    break;
  }
 }
}
