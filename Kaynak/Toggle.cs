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
 string menuKey;
 string ShownKey(){
  if(menuKey!=null)return menuKey;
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
  if(!pressed&&pressKey==null&&(DateTime.UtcNow-lostAt).TotalMilliseconds<1500)pressKey=lostKey;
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
  changed=delegate{if(menu.IsOpen){menuKey=key;return;}if(menuKey==key)menuKey=null;state.RemoveValueChanged(menu,changed);LostPanel(key);};
  state.AddValueChanged(menu,changed);
 }
 // Dock öne geçmeyen bir penceredir: başka bir uygulama öndeyken Windows dışarıdaki tıklamayı menüye haber vermez.
 // Bu yüzden menü açıkken görünmez bir pencere öne alınır ve dışarıya basılıp basılmadığına bakılır.
 // Menünün kendisi öne alınmaz: WPF klavye odağını değiştirir ve menüyü hemen kapatır. Görünmez pencere de aynı sebeple ayrı iş parçacığındadır.
 IntPtr menuAnchor;
 IntPtr MenuAnchor(){
  if(menuAnchor!=IntPtr.Zero)return menuAnchor;
  var ready=new System.Threading.ManualResetEventSlim();
  new System.Threading.Thread(()=>{
   menuAnchor=FogCreate(0x80,"Static","Kavis • Menü",unchecked((int)0x80000000),-32000,-32000,1,1,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
   if(menuAnchor!=IntPtr.Zero)ShowWindowAsync(menuAnchor,8);ready.Set();System.Windows.Threading.Dispatcher.Run();
  }){IsBackground=true,Name="Kavis.Menu"}.Start();ready.Wait();return menuAnchor;
 }
 static bool Outside(R r,int x,int y){return x<r.l||x>=r.r||y<r.t||y>=r.b;}
 void GuardMenu(ContextMenu menu){
  IntPtr self=IntPtr.Zero,before=IntPtr.Zero;bool raised=false;int[] buttons={1,2,4};
  var state=System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ContextMenu.IsOpenProperty,typeof(ContextMenu));
  var watch=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(30)};
  watch.Tick+=delegate{
   // Öne geçme başka iş parçacığında olduğundan bir an gecikebilir.
   var front=GetForegroundWindow();raised|=front!=IntPtr.Zero&&front==menuAnchor;
   if(raised&&(GetAsyncKeyState(27)&0x8000)!=0){menu.IsOpen=false;return;}
   bool press=false;foreach(int b in buttons)press|=GetAsyncKeyState(b)!=0;
   var p=System.Windows.Forms.Cursor.Position;R r;if(press&&GetWindowRect(self,out r)&&Outside(r,p.X,p.Y)){menu.IsOpen=false;return;}
   int pid;if(front==IntPtr.Zero||!raised&&front==before)return;
   GetWindowThreadProcessId(front,out pid);if(pid!=myPid)menu.IsOpen=false;
  };
  EventHandler closing=null;closing=delegate{
   if(menu.IsOpen)return;state.RemoveValueChanged(menu,closing);watch.Stop();
   // Önceki pencere, kullanıcı başka bir yere geçmediyse yeniden öne gelir.
   if(raised&&GetForegroundWindow()==menuAnchor&&IsWindow(before)&&!IsIconic(before))BringFront(before);
  };
  menu.Opened+=delegate{
   var source=PresentationSource.FromVisual(menu) as System.Windows.Interop.HwndSource;if(testing||source==null||!menu.IsOpen)return;
   self=source.Handle;before=GetForegroundWindow();state.AddValueChanged(menu,closing);int pid;GetWindowThreadProcessId(before,out pid);
   raised=pid!=myPid&&BringFront(MenuAnchor());
   foreach(int b in buttons)GetAsyncKeyState(b);watch.Start();
  };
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
  var spot=new R{l=10,t=10,r=50,b=50};Check(!Outside(spot,10,49)&&Outside(spot,50,20)&&Outside(spot,20,9),"press outside a menu is recognised");
  LostPanel("power");lostAt=DateTime.UtcNow.AddSeconds(-5);pressed=false;pressKey=null;PressUp();Check(!Again("power"),"menu closed long ago does not swallow a click");dockPress=false;pressKey=null;
  var held=new ContextMenu();MenuLook(held);TrackMenu(held,"held");held.IsOpen=true;Check(ShownKey()=="held","open menu is known to the dock");held.IsOpen=false;Check(ShownKey()!="held","closed menu is forgotten");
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
