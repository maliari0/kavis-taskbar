using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
// Dock düğmesine ikinci tıklama açtığı paneli kapatır.
// Fareye basmak paneli odak kaybıyla kapatabilir, düğme ise bırakınca çalışır. O anda panel kapalı görünür ve
// yeniden açılırdı. Bu yüzden basma anında neyin açık olduğu (ya da az önce kapandığı) hatırlanır.
partial class Kavis {
 string pressKey,lostKey;DateTime lostAt;bool pressed;
 string ShownKey(){
  if(open)return "go"+page;
  if(player!=null&&player.IsVisible)return "player";
  if(finder!=null&&finder.IsVisible)return "finder";
  if(board!=null&&board.IsVisible)return "board";
  return null;
 }
 // Panel kullanıcı başka yere bastığı için kapanıyor.
 void LostPanel(string key){lostKey=key;lostAt=DateTime.UtcNow;}
 void PressDown(){
  pressKey=ShownKey()??((DateTime.UtcNow-lostAt).TotalMilliseconds<250?lostKey:null);
  lostKey=null;pressed=true;
 }
 // Panel penceresi basma anında gizlenirse Windows basmayı dock'a hiç iletmez, yalnızca bırakma gelir.
 void PressUp(){
  if(!pressed&&pressKey==null)pressKey=lostKey;
  pressed=false;lostKey=null;dockPress=true;
 }
 // Bu tıklama başladığında aynı panel açıktı: kapat, yeniden açma.
 bool Again(string key){
  if(!dockPress)return false;
  bool same=pressKey==key;pressKey=null;return same;
 }
 // Menü, dışına basıldığı anda kapanmaya başlar. Closed olayı animasyondan sonra, çoğu zaman bırakmadan da geç gelir.
 void TrackMenu(ContextMenu menu,string key){
  var state=System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ContextMenu.IsOpenProperty,typeof(ContextMenu));
  EventHandler changed=null;
  changed=delegate{if(menu.IsOpen)return;state.RemoveValueChanged(menu,changed);LostPanel(key);};
  state.AddValueChanged(menu,changed);
 }
 // Gerçek tıklamanın sırası: panel odağı kaybeder, sonra basma, en son bırakma işlenir.
 void Click(Action run,Action lose=null,bool swallowed=false){
  if(lose!=null)lose();if(!swallowed)PressDown();PressUp();try{run();}finally{dockPress=false;pressKey=null;}
 }
 void MenuChecks(){
  var labels=new List<string>();Action<string,Action> note=(label,act)=>labels.Add(label);
  AppActions(note,Explorer);labels.AddRange(new[]{"Kapat","Yeniden başlat","Uyku","Kilitle","Yeni pencere","Dock’a sabitle","Sabitlemeyi kaldır","Dock’tan kaldır","Pencereyi kapat","Tümünü kapat","Görevi sonlandır","Aç","Boşalt","Çentik ayarları","Bildirimler","Çentiği kapat","Dosya konumu","Yolu kopyala","Rafa ekle","Favorilere ekle","Favorilerden çıkar","Klasörden çıkar","Klasörü dağıt"});
  GlyphTypeface face;new Typeface(new FontFamily("Segoe MDL2 Assets"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal).TryGetGlyphTypeface(out face);
  foreach(var label in labels){var sign=((TextBlock)((StackPanel)MenuTitle(label)).Children[0]).Text;Check(sign!="\uE8A5"&&face!=null&&face.CharacterToGlyphMap.ContainsKey(sign[0]),"menu icon for "+label);}
  Check(((StackPanel)MenuTitle("Görev",IconFor(Explorer,IntPtr.Zero,32))).Children[0] is Image,"window entries show the application icon");
  if(Environment.GetEnvironmentVariable("KAVIS_RESIM")!=null){
   var list=new StackPanel{Background=B("#1B1E2B"),Width=260};list.Children.Add((UIElement)MenuTitle("Dosya Gezgini",IconFor(Explorer,IntPtr.Zero,32)));foreach(var label in labels.Distinct())list.Children.Add((UIElement)MenuTitle(label));
   foreach(FrameworkElement x in list.Children)x.Margin=new Thickness(12,7,0,7);list.Measure(new Size(260,2000));list.Arrange(new Rect(list.DesiredSize));
   var pic=new System.Windows.Media.Imaging.RenderTargetBitmap(520,(int)list.ActualHeight*2,192,192,PixelFormats.Pbgra32);pic.Render(list);
   var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(pic));using(var f=System.IO.File.Create("menu.png"))png.Save(f);
  }
 }
 void ToggleChecks(){
  MenuChecks();
  foreach(int n in new[]{8,3,2}){
   int k=n;if(open)Fold();lostKey=null;
   Click(()=>Go(k));Check(open&&page==k,"click opens panel "+k);
   Click(()=>Go(k));Check(!open,"second click closes panel "+k);
   Click(()=>Go(k));Check(open,"third click opens panel again "+k);
   Click(()=>Go(k),()=>OnDeactivated(EventArgs.Empty));Check(!open,"panel "+k+" stays closed when the press itself closed it");
  }
  Click(()=>Go(8));Click(()=>Go(3),()=>OnDeactivated(EventArgs.Empty));Check(open&&page==3,"another button switches panels");
  Fold();LostPanel("go3");lostAt=DateTime.UtcNow.AddSeconds(-1);Click(()=>Go(3));Check(open,"panel closed earlier opens normally");Fold();
  var steps=new Tuple<string,Action,Func<Window>>[]{Tuple.Create("player",(Action)MediaPanel,(Func<Window>)(()=>player)),Tuple.Create("finder",(Action)Search,(Func<Window>)(()=>finder)),Tuple.Create("board",(Action)AppMenu,(Func<Window>)(()=>board))};
  foreach(var x in steps){
   var s=x;lostKey=null;
   Click(s.Item2);Check(s.Item3().IsVisible,s.Item1+" opens");
   Click(s.Item2);Check(!s.Item3().IsVisible,s.Item1+" closes on second click");
   Click(s.Item2);Click(s.Item2,()=>{LostPanel(s.Item1);s.Item3().Hide();});Check(!s.Item3().IsVisible,s.Item1+" stays closed when the press itself closed it");
   Click(s.Item2);Click(s.Item2,()=>{LostPanel(s.Item1);s.Item3().Hide();},true);Check(!s.Item3().IsVisible,s.Item1+" stays closed when Windows swallows the press");
   Click(s.Item2);Check(s.Item3().IsVisible,s.Item1+" opens again afterwards");s.Item3().Hide();
  }
  foreach(bool hidden in new[]{false,true}){
   var probe=new ContextMenu{PlacementTarget=clockHost};probe.Items.Add(new MenuItem{Header="x"});TrackMenu(probe,"power");probe.IsOpen=true;PumpUntil(()=>false,60);
   quickOpen=false;Click(()=>PowerMenu(clockHost),()=>probe.IsOpen=false,hidden);Check(!quickOpen,"second click closes power menu"+(hidden?" when Windows swallows the press":""));
  }
 }
}
