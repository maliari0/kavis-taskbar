using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using G=System.Drawing;
using F=System.Windows.Forms;
// Açık pencereler ekranı. Her ekranda o ekranın pencereleri canlı olarak dizilir, dock üstte ve kullanılabilir kalır.
partial class Kavis {
 class StageCard {
  public Win win;public Border face,pane;public Grid head;
  public Rect home;              // başlık dahil kart, pencereye göre (DIP)
  public Size size;              // pencerenin görünen boyutu (piksel)
  public R crop,from,to;public bool cropped,moves;
  public IntPtr token;
 }
 class Stage {
  public DockView v;public Window w;public Canvas field;public Image wall;public Border edge,find;public List<StageCard> cards=new List<StageCard>();public int pick=-1;
  public Rect area;public bool drawn,cloaked;
 }
 List<Stage> stages;DispatcherTimer stageTimer;EventHandler stageMotion;IntPtr stageBefore;
 static readonly Dictionary<string,ImageSource> backdrops=new Dictionary<string,ImageSource>();
 const double CardHead=36,CardGap=18,CardPad=6;
 bool StageOpen{get{return stages!=null;}}

 // Kartların başlık dahil yerleri. Bütün pencerelerin sığdığı en büyük satır yüksekliği seçilir.
 static Rect[] Arrange(IList<Size> sizes,double width,double height){
  if(sizes.Count==0)return new Rect[0];
  Func<Size,double,double> wide=(s,h)=>Math.Max(Math.Min(150,h*1.5),Math.Max(.45,Math.Min(2.8,s.Width/Math.Max(1,s.Height)))*h)+CardPad*2;
  Func<double,List<List<int>>> wrap=h=>{
   var rows=new List<List<int>>();double x=0;
   for(int i=0;i<sizes.Count;i++){
    double w=wide(sizes[i],h);
    if(rows.Count==0||x+CardGap+w>width){rows.Add(new List<int>());x=w;}else x+=CardGap+w;
    rows[rows.Count-1].Add(i);
   }
   return rows;
  };
  double low=12,high=Math.Max(13,height*.66),extra=CardHead+CardPad*2;
  for(int k=0;k<26;k++){
   double h=(low+high)/2;var rows=wrap(h);
   if(rows.Count*(h+extra)+(rows.Count-1)*CardGap<=height&&sizes.All(s=>wide(s,h)<=width))low=h;else high=h;
  }
  var lines=wrap(low);var result=new Rect[sizes.Count];
  double y=Math.Max(0,(height-lines.Count*(low+extra)-(lines.Count-1)*CardGap)/2);
  foreach(var line in lines){
   double x=(width-line.Sum(i=>wide(sizes[i],low))-(line.Count-1)*CardGap)/2;
   foreach(int i in line){double w=wide(sizes[i],low);result[i]=new Rect(x,y,w,low+extra);x+=w+CardGap;}
   y+=low+extra+CardGap;
  }
  return result;
 }
 // Windows 10 ve 11 pencere kenarına görünmez bir pay ekler. Önizlemede bu pay kesilir.
 [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int DwmFrame(IntPtr h,int attr,out R r,int n);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int n);
 [StructLayout(LayoutKind.Sequential)]struct WindowPos{public IntPtr h,after;public int x,y,cx,cy,flags;}

 static bool FrontFull(){
  var h=GetForegroundWindow();return h!=IntPtr.Zero&&Covers(h,F.Screen.FromHandle(h).Bounds);
 }
 List<Win> StageWindows(DockView v,List<Win> all){
  return stageAlt||sideViews.Count==0?all:all.Where(w=>F.Screen.FromHandle(w.h).DeviceName==v.device).ToList();
 }
 void Overview(){
  if(StageOpen){CloseStages(true);return;}
  if(editing)return;
  if(finder!=null&&finder.IsVisible)finder.Hide();if(board!=null&&board.IsVisible)board.Hide();if(player!=null&&player.IsVisible)player.Hide();
  if(activeDockMenu!=null)activeDockMenu.IsOpen=false;if(open)Fold();ClosePreview();
  var where=Views.Where(v=>!(v.main?hiddenFull:v.full)).ToArray();if(where.Length==0)return;
  stageBefore=GetForegroundWindow();var all=testing?wins:Scan();stages=new List<Stage>();
  foreach(var v in where)stages.Add(TakeStage(v));
  foreach(var s in stages)FillStage(s,StageWindows(s.v,all),d.motion&&!testing);
  AimAtCursor();var first=stages.FirstOrDefault(s=>s.v==view)??stages[0];
  foreach(var s in stages.Where(x=>x!=first).Concat(new[]{first}))ShowStage(s);
  foreach(var s in stages)Attach(s);
  first.w.Activate();first.w.Focus();
  Reveal();PlayStages();
  stageTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};stageTimer.Tick+=delegate{SyncStages();};stageTimer.Start();
  if(!testing)PaintBackdrops(stages);
 }
 Stage BuildStage(DockView v){
  var s=new Stage{v=v,area=v.area};
  var w=s.w=new Window{Title="Kavis • Açık pencereler",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,ShowActivated=false,
   Background=B("#10131C"),FontFamily=new FontFamily("Segoe UI"),UseLayoutRounding=true,WindowStartupLocation=WindowStartupLocation.Manual,Left=v.area.Left,Top=v.area.Top,Width=v.area.Width,Height=v.area.Height,Focusable=true};
  ImageSource back;backdrops.TryGetValue(v.device,out back);
  s.wall=new Image{Source=back,Stretch=Stretch.Fill};RenderOptions.SetBitmapScalingMode(s.wall,BitmapScalingMode.LowQuality);
  s.field=new Canvas();
  var find=s.find=Tap(Row(Symbol("\uE721",15,"#C6D8F5"),T("Aramak için yazmaya başla",13,"#D5DEEE")),()=>StageSearch(""),null,"#33FFFFFF",18,5);
  find.HorizontalAlignment=HorizontalAlignment.Center;find.VerticalAlignment=VerticalAlignment.Top;find.Margin=new Thickness(0,StageTop-52,0,0);find.Width=260;
  var all=new Grid();all.Children.Add(s.wall);all.Children.Add(s.field);all.Children.Add(find);
  s.edge=new Border{BorderBrush=B(accent),BorderThickness=new Thickness(4),Background=B("#1486F2C7"),IsHitTestVisible=false,Visibility=Visibility.Collapsed};all.Children.Add(s.edge);w.Content=all;
  w.SourceInitialized+=delegate{
   var h=new WindowInteropHelper(w).Handle;Cloak(s,true);
   // Ekran, dock'un hemen altında kalır. Tıklanınca da dock'un üstüne çıkmaz.
   HwndSource.FromHwnd(h).AddHook((IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled)=>{
    if(msg==0x46&&v.dock!=null){
     var p=(WindowPos)Marshal.PtrToStructure(lp,typeof(WindowPos));
     if((p.flags&4)==0){p.after=new WindowInteropHelper(v.dock).Handle;Marshal.StructureToPtr(p,lp,false);}
    }
    return IntPtr.Zero;
   });
  };
  // İlk kare hazır olmadan pencere görünmez, böylece açılışta boş bir ekran yanıp sönmez.
  w.ContentRendered+=delegate{s.drawn=true;if(StageOpen&&stages.Contains(s))Cloak(s,false);};
  w.MouseLeftButtonUp+=delegate{if(DateTime.UtcNow>=stageCalm)CloseStages(true);};
  w.PreviewKeyDown+=(o,e)=>{if(StageKey(s,e.Key))e.Handled=true;};
  w.TextInput+=(o,e)=>{if(e.Text.Length>0&&e.Text.All(c=>!Char.IsControl(c)&&!Char.IsWhiteSpace(c))){e.Handled=true;Safe(()=>StageSearch(e.Text));}};
  w.Deactivated+=delegate{if(!testing)Dispatcher.BeginInvoke(new Action(()=>{if(!StageOpen||stageFinding||stages.Any(x=>x.w.IsActive))return;if(DateTime.UtcNow<stageHold)s.w.Activate();else CloseStages(false);}));};
  return s;
 }
 // Kapanan ekranın boş hali görünmez olarak hazır bekler. Sonraki açılışta yalnızca kartlar çizilir.
 readonly Dictionary<DockView,Stage> spare=new Dictionary<DockView,Stage>();DispatcherTimer warmTimer;bool poolTest;
 bool Pooling{get{return !closing&&(!testing||poolTest);}}
 void Cloak(Stage s,bool on){
  int n=on?1:0;s.cloaked=on&&!testing;if(!testing)DwmSetWindowAttribute(new WindowInteropHelper(s.w).Handle,13,ref n,4);
 }
 Stage TakeStage(DockView v){
  Stage s;if(!spare.TryGetValue(v,out s))return BuildStage(v);
  spare.Remove(v);if(s.area==v.area)return s;
  s.w.Close();return BuildStage(v);
 }
 void ShowStage(Stage s){
  if(!s.w.IsVisible)s.w.Show();
  else SetWindowPos(new WindowInteropHelper(s.w).Handle,new IntPtr(-1),0,0,0,0,1|2|0x10);
 }
 // Hazır bekleyen ekran, yeni kartlar çizildikten sonra görünür. Yeni kurulan ekranı ContentRendered açar.
 void Reveal(){
  var ready=stages.Where(s=>s.drawn).ToList();if(ready.Count==0)return;
  var now=stages;int tick=0;EventHandler wait=null;
  wait=delegate{if(++tick<3&&stages==now)return;CompositionTarget.Rendering-=wait;if(stages==now)foreach(var s in ready)Cloak(s,false);};
  CompositionTarget.Rendering+=wait;
 }
 void KeepStage(Stage s){
  if(!Pooling||!Views.Contains(s.v)||spare.ContainsKey(s.v)){s.w.Close();return;}
  s.field.Children.Clear();s.cards.Clear();s.pick=-1;s.field.Opacity=1;s.find.Visibility=Visibility.Visible;s.edge.Visibility=Visibility.Collapsed;
  // Gizlemek odağı Windows'un seçtiği pencereye bırakır.
  s.w.Hide();spare[s.v]=s;WarmLater(600);
 }
 void WarmLater(int ms){
  if(!Pooling||testing)return;
  if(warmTimer==null){warmTimer=new DispatcherTimer(DispatcherPriority.Background);warmTimer.Tick+=delegate{warmTimer.Stop();WarmStages();};}
  warmTimer.Stop();warmTimer.Interval=TimeSpan.FromMilliseconds(ms);warmTimer.Start();
 }
 void WarmStages(){
  if(StageOpen||closing||testing)return;
  if(d.dock&&d.winMenu&&d.winTasks||d.altTab||d.corner!=0){
   var made=new List<Stage>();foreach(var v in Views)if(!spare.ContainsKey(v)&&v.area.Width>0)made.Add(spare[v]=BuildStage(v));
   if(made.Count>0)PaintBackdrops(made);
  }
  foreach(var s in spare.Values)if(!s.w.IsVisible){if(s.drawn)Cloak(s,true);s.w.Show();}
 }
 void DropStages(){foreach(var s in spare.Values.ToArray())s.w.Close();spare.Clear();WarmLater(2500);}
 const double StageTop=108;
 double StageBottom(DockView v){
  double used=v.dock==null?24:v.area.Bottom-v.dock.Top;
  return Math.Max(24,Math.Min(v.area.Height*.3,Double.IsNaN(used)?100:used+6));
 }
 void FillStage(Stage s,List<Win> list,bool moves){
  Detach(s);s.field.Children.Clear();s.cards.Clear();s.pick=-1;
  double dpi=DeviceScale();
  foreach(var item in list){
   var c=new StageCard{win=item,size=new Size(16,10)};R r,frame;
   if(!IsIconic(item.h)&&GetWindowRect(item.h,out r)&&r.r>r.l&&r.b>r.t){
    c.size=new Size(r.r-r.l,r.b-r.t);c.moves=moves;
    if(DwmFrame(item.h,9,out frame,16)==0){
     int a=frame.l-r.l,b=frame.t-r.t,x=r.r-frame.r,y=r.b-frame.b;
     if(new[]{a,b,x,y}.All(n=>n>=0&&n<=24)&&a+b+x+y>0){c.crop=new R{l=a,t=b,r=r.r-r.l-x,b=r.b-r.t-y};c.cropped=true;c.size=new Size(c.crop.r-c.crop.l,c.crop.b-c.crop.t);r=frame;}
    }
    int left=(int)Math.Round(s.v.area.Left*dpi),top=(int)Math.Round(s.v.area.Top*dpi);
    c.from=new R{l=r.l-left,t=r.t-top,r=r.r-left,b=r.b-top};
   }
   s.cards.Add(c);
  }
  double side=Math.Max(24,s.v.area.Width*.035),bottom=StageBottom(s.v);
  var spots=Arrange(s.cards.Select(c=>c.size).ToList(),s.v.area.Width-side*2,Math.Max(120,s.v.area.Height-StageTop-bottom));
  for(int i=0;i<spots.Length;i++){var c=s.cards[i];var p=spots[i];p.Offset(side,StageTop);c.home=p;DrawCard(s,c,i);}
  if(s.cards.Count==0){
   var none=Col(Symbol("\uE7C4",30,"#A9BBD5"),T("Bu ekranda açık pencere yok",17,"#D5DEEE"));none.Width=s.v.area.Width;
   foreach(FrameworkElement x in none.Children)x.HorizontalAlignment=HorizontalAlignment.Center;
   Canvas.SetTop(none,s.v.area.Height*.42);s.field.Children.Add(none);
  }
 }
 void DrawCard(Stage s,StageCard c,int index){
  var icon=IconFor(c.win.path,c.win.h,48);
  var name=T(c.win.title,12.5);name.HorizontalAlignment=HorizontalAlignment.Left;name.Margin=new Thickness(icon==null?4:30,0,32,0);
  var close=Circle("\uE711",()=>CloseCard(c),"Pencereyi kapat",24,"#26FFFFFF",10);close.HorizontalAlignment=HorizontalAlignment.Right;close.VerticalAlignment=VerticalAlignment.Center;close.Margin=new Thickness(0);
  c.head=new Grid{Height=CardHead};
  if(icon!=null)c.head.Children.Add(new Image{Source=icon,Width=18,Height=18,Margin=new Thickness(5,0,0,0),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center});
  c.head.Children.Add(name);c.head.Children.Add(close);
  // Canlı görüntü bu alanın üstüne çizilir. Görüntü yoksa simge görünür.
  var rest=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  if(icon!=null)rest.Children.Add(new Image{Source=icon,Width=40,Height=40});
  if(IsIconic(c.win.h)){var t=T("Simge durumunda",11.5,muted);t.HorizontalAlignment=HorizontalAlignment.Center;rest.Children.Add(t);}
  c.pane=new Border{Background=B("#55141721"),CornerRadius=new CornerRadius(7),Child=rest,Height=Math.Max(0,c.home.Height-CardHead-CardPad*2)};
  c.face=new Border{Width=c.home.Width,Height=c.home.Height,Padding=new Thickness(CardPad-2),CornerRadius=new CornerRadius(13),BorderThickness=new Thickness(2),Cursor=Cursors.Hand,Child=Panels(c.head,c.pane)};
  System.Windows.Automation.AutomationProperties.SetName(c.face,c.win.title);
  Canvas.SetLeft(c.face,c.home.X);Canvas.SetTop(c.face,c.home.Y);
  // Ekran farenin altında açılınca Alt + Tab seçimi değişmez, fare oynayınca değişir.
  c.face.MouseEnter+=delegate{if(!stageAlt||F.Cursor.Position!=altMouse)PickCard(s,index);};
  c.face.MouseLeftButtonDown+=(o,e)=>{if(!stageAlt&&CarryGrip(close,e.OriginalSource as DependencyObject)){e.Handled=true;CarryReady(s,c);}};
  c.face.MouseMove+=delegate{CarryMove(c);};
  c.face.LostMouseCapture+=delegate{if(carried==c)CarryEnd();};
  c.face.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;if(!CarryDrop(c))Safe(()=>OpenCard(c));};
  c.face.MouseDown+=(o,e)=>{if(e.ChangedButton==MouseButton.Middle){e.Handled=true;Safe(()=>CloseCard(c));}};
  MarkCard(c,false);s.field.Children.Add(c.face);
 }
 static StackPanel Panels(params UIElement[] items){var p=new StackPanel();foreach(var x in items)p.Children.Add(x);return p;}
 void MarkCard(StageCard c,bool on){c.face.Background=B(on?"#E0303A52":"#A01B1F2C");c.face.BorderBrush=B(on?accent:"#22FFFFFF");}
 void PickCard(Stage s,int i){
  foreach(var other in stages??new List<Stage>())if(other!=s&&other.pick>=0){MarkCard(other.cards[other.pick],false);other.pick=-1;}
  if(s.pick>=0&&s.pick<s.cards.Count)MarkCard(s.cards[s.pick],false);
  s.pick=i>=0&&i<s.cards.Count?i:-1;if(s.pick>=0)MarkCard(s.cards[s.pick],true);
 }
 // Yön tuşlarında o yöndeki en yakın kart.
 static int Nearest(IList<Rect> all,int from,Key key){
  if(all.Count==0)return -1;if(from<0)return 0;
  var a=new Point(all[from].X+all[from].Width/2,all[from].Y+all[from].Height/2);int best=from;double score=Double.MaxValue;
  for(int i=0;i<all.Count;i++){
   if(i==from)continue;var b=new Point(all[i].X+all[i].Width/2,all[i].Y+all[i].Height/2);double x=b.X-a.X,y=b.Y-a.Y;
   bool level=Math.Abs(y)<1,ok=key==Key.Left?level&&x<0:key==Key.Right?level&&x>0:key==Key.Up?y<-1:y>1;if(!ok)continue;
   double n=level?Math.Abs(x):Math.Abs(y)*10+Math.Abs(x);if(n<score){score=n;best=i;}
  }
  return best;
 }
 bool StageKey(Stage s,Key key){
  if(key==Key.Escape){if(carrying){CarryEnd();return true;}CloseStages(true);return true;}
  if(key==Key.Enter){if(s.pick>=0)Safe(()=>OpenCard(s.cards[s.pick]));return true;}
  if(key==Key.Delete){if(s.pick>=0)Safe(()=>CloseCard(s.cards[s.pick]));return true;}
  if(key==Key.Tab){if(s.cards.Count>0)PickCard(s,(s.pick+((Keyboard.Modifiers&ModifierKeys.Shift)!=0?Math.Max(0,s.cards.Count-1):1)+s.cards.Count)%s.cards.Count);return true;}
  if(key==Key.Left||key==Key.Right||key==Key.Up||key==Key.Down){PickCard(s,Nearest(s.cards.Select(c=>c.home).ToList(),s.pick,key));return true;}
  return false;
 }
 void OpenCard(StageCard c){
  if(!StageOpen)return;
  if(!testing)SwitchTo(c.win.h,false);CloseStages(false);
 }
 // Kaydetme sorusu gibi bir şey çıkarsa pencere kapanmaz. O zaman soru görülsün diye pencereye geçilir.
 void CloseCard(StageCard c){
  if(testing)return;
  PostMessage(c.win.h,0x10,IntPtr.Zero,IntPtr.Zero);
  var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1100)};
  wait.Tick+=delegate{wait.Stop();if(StageOpen&&stages.Any(s=>s.cards.Contains(c))&&IsWindow(c.win.h)&&IsWindowVisible(c.win.h))OpenCard(c);};wait.Start();
 }
 void StageSearch(string text){
  if(!StageOpen)return;
  if(finder!=null&&finder.IsVisible)finder.Hide();
  StopMotion();stageFinding=true;Search();
  if(finder==null||!finder.IsVisible){stageFinding=false;ShadeStages();return;}
  finder.Top=area.Top+StageTop-62;ShadeStages();
  if(text!=""){query.Text=text;query.CaretIndex=text.Length;}
 }
 // Arama, açık pencerelerin üstünde çalışır. Kapanınca kartlara dönülür, başka yere geçilince ekran da kapanır.
 bool stageFinding,finderLost;DateTime stageCalm;
 void ShadeStages(){
  if(!StageOpen)return;
  foreach(var s in stages){s.field.Opacity=stageFinding?.3:1;s.find.Visibility=stageFinding?Visibility.Hidden:Visibility.Visible;}
  if(!testing)PlaceThumbs(1);
 }
 void StageReturn(){
  bool lost=finderLost;finderLost=false;if(!stageFinding)return;
  stageFinding=false;stageCalm=DateTime.UtcNow.AddMilliseconds(400);ShadeStages();if(testing)return;
  Dispatcher.BeginInvoke(new Action(()=>{
   if(!StageOpen||stageFinding||stages.Any(s=>s.w.IsActive))return;
   if(lost)CloseStages(false);else{var s=stages.FirstOrDefault(x=>x.v==view)??stages[0];s.w.Activate();s.w.Focus();}
  }));
 }
 void SyncStages(){
  if(!StageOpen||testing||carried!=null)return;
  var all=Scan();
  foreach(var s in stages){
   var now=StageWindows(s.v,all);
   if(new HashSet<IntPtr>(now.Select(x=>x.h)).SetEquals(s.cards.Select(c=>c.win.h)))continue;
   // Kalan kartlar yerlerini korusun diye eski sıra sürdürülür.
   var order=s.cards.Select(c=>c.win.h).ToList();int at=s.pick;var chosen=at>=0?order[at]:IntPtr.Zero;
   StopMotion();FillStage(s,now.OrderBy(x=>{int i=order.IndexOf(x.h);return i<0?int.MaxValue:i;}).ToList(),false);s.w.UpdateLayout();Attach(s);
   if(at>=0&&s.cards.Count>0){int same=s.cards.FindIndex(c=>c.win.h==chosen);PickCard(s,same>=0?same:Math.Min(at,s.cards.Count-1));}
  }
  PlaceThumbs(1);
 }
 void Attach(Stage s){
  s.w.UpdateLayout();var source=PresentationSource.FromVisual(s.w);if(source==null)return;
  double dpi=source.CompositionTarget.TransformToDevice.M11;var host=new WindowInteropHelper(s.w).Handle;
  // Sonra eklenen üstte çizilir: en öndeki pencere en son eklenir.
  foreach(var c in Enumerable.Reverse(s.cards)){
   if(IsIconic(c.win.h)||DwmRegisterThumbnail(host,c.win.h,out c.token)!=0){c.token=IntPtr.Zero;continue;}
   double w=c.home.Width-CardPad*2,h=c.home.Height-CardHead-CardPad*2;
   double k=Math.Min(1/dpi,Math.Min(w/c.size.Width,h/c.size.Height)),tw=c.size.Width*k,th=c.size.Height*k;
   double x=c.home.X+CardPad+(w-tw)/2,y=c.home.Y+CardPad+CardHead+(h-th)/2;
   c.to=new R{l=(int)Math.Round(x*dpi),t=(int)Math.Round(y*dpi),r=(int)Math.Round((x+tw)*dpi),b=(int)Math.Round((y+th)*dpi)};
   c.pane.Child=null;c.pane.Background=Brushes.Transparent;
  }
 }
 static R Between(R a,R b,double p){
  Func<int,int,int> mix=(x,y)=>(int)Math.Round(x+(y-x)*p);
  return new R{l=mix(a.l,b.l),t=mix(a.t,b.t),r=mix(a.r,b.r),b=mix(a.b,b.b)};
 }
 void PlaceThumbs(double p){
  foreach(var s in stages)foreach(var c in s.cards)if(c.token!=IntPtr.Zero){
   var info=new ThumbInfo{flags=1|4|8|(c.cropped?2:0),visible=1,opacity=(byte)(stageFinding?70:255),src=c.crop,dest=c.moves?Between(c.from,c.to,p):c.to};
   DwmUpdateThumbnailProperties(c.token,ref info);
  }
 }
 // Pencereler ekrandaki yerlerinden kartlara doğru kayar. Yalnızca Windows'un çizdiği canlı görüntüler oynar, Kavis tek kare çizer.
 void PlayStages(){
  if(!d.motion||testing){PlaceThumbs(1);return;}
  PlaceThumbs(0);
  var clock=System.Diagnostics.Stopwatch.StartNew();var born=System.Diagnostics.Stopwatch.StartNew();
  stageMotion=delegate{
   if(!StageOpen){StopMotion();return;}
   // Hareket, ekran gerçekten göründüğünde başlar.
   if(stages.Any(s=>s.cloaked)&&born.ElapsedMilliseconds<500){clock.Restart();return;}
   double t=Math.Min(1,clock.ElapsedMilliseconds/210d),p=1-Math.Pow(1-t,3);
   PlaceThumbs(p);
   if(t>=1)StopMotion();
  };
  CompositionTarget.Rendering+=stageMotion;
 }
 void StopMotion(){
  if(stageMotion!=null)CompositionTarget.Rendering-=stageMotion;stageMotion=null;
  if(StageOpen)foreach(var s in stages)s.field.Opacity=stageFinding?.3:1;
 }
 static void Detach(Stage s){foreach(var c in s.cards)if(c.token!=IntPtr.Zero){DwmUnregisterThumbnail(c.token);c.token=IntPtr.Zero;}}
 void CloseStages(bool back){
  if(!StageOpen)return;
  CarryEnd();StopMotion();var old=stages;stages=null;stageAlt=false;altList=null;
  if(stageFinding){stageFinding=false;if(finder!=null&&finder.IsVisible)finder.Hide();}if(stageTimer!=null)stageTimer.Stop();stageTimer=null;
  if(back&&!testing&&stageBefore!=IntPtr.Zero&&IsWindow(stageBefore)&&!IsIconic(stageBefore))SetForegroundWindow(stageBefore);
  foreach(var s in old){Detach(s);KeepStage(s);}
 }
 // Duvar kâğıdının bulanık hali. Son görüntü hemen kullanılır, yenisi arkada hazırlanır.
 async void PaintBackdrops(List<Stage> now){
  try{
   var areas=now.Select(s=>s.v.bounds).ToArray();
   // Açılış animasyonuyla yarışmasın. İlk açılışta resim henüz yoktur, o zaman beklenmez.
   if(now.All(s=>s.wall.Source!=null)){await Task.Delay(400);}
   var made=await Task.Run(()=>Backdrops(areas));
   for(int i=0;i<now.Count;i++)if(made[i]!=null&&!SamePicture(backdrops.ContainsKey(now[i].v.device)?backdrops[now[i].v.device]:null,made[i])){backdrops[now[i].v.device]=made[i];now[i].wall.Source=made[i];}
  }catch(Exception e){Fault(e);}
 }
 // Duvar kâğıdı değişmediyse ekran boşuna yeniden çizilmez.
 static bool SamePicture(ImageSource a,ImageSource b){
  var x=a as BitmapSource;var y=b as BitmapSource;if(x==null||y==null||x.PixelWidth!=y.PixelWidth||x.PixelHeight!=y.PixelHeight)return false;
  int row=x.PixelWidth*4;var p=new byte[row*x.PixelHeight];var q=new byte[p.Length];x.CopyPixels(p,row,0);y.CopyPixels(q,row,0);
  for(int i=0;i<p.Length;i+=53)if(i%4!=3&&Math.Abs(p[i]-q[i])>3)return false;return true;
 }
 static ImageSource[] Backdrops(G.Rectangle[] areas){
  var h=WallWindow();R r;
  if(h!=IntPtr.Zero&&GetWindowRect(h,out r)&&r.r-r.l>0&&r.b-r.t>0)
   using(var shot=new G.Bitmap(r.r-r.l,r.b-r.t,G.Imaging.PixelFormat.Format32bppRgb)){
    bool ok;using(var g=G.Graphics.FromImage(shot)){var dc=g.GetHdc();try{ok=PrintWindow(h,dc,2);}finally{g.ReleaseHdc(dc);}}
    if(ok){
     var found=areas.Select(a=>{a.Offset(-r.l,-r.t);return Tone(shot,a).HasValue?Blurred(shot,a):null;}).ToArray();
     if(found.Any(x=>x!=null))return found;
    }
   }
  string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Windows\Themes\TranscodedWallpaper");
  if(File.Exists(path))using(var stream=new MemoryStream(File.ReadAllBytes(path)))using(var img=new G.Bitmap(stream)){
   var one=Blurred(img,new G.Rectangle(0,0,img.Width,img.Height));return areas.Select(a=>one).ToArray();
  }
  return new ImageSource[areas.Length];
 }
 static ImageSource Blurred(G.Bitmap img,G.Rectangle part){
  using(var tiny=new G.Bitmap(48,27,G.Imaging.PixelFormat.Format32bppRgb))using(var big=new G.Bitmap(480,270,G.Imaging.PixelFormat.Format32bppRgb)){
   Action<G.Bitmap,G.Bitmap,G.Rectangle> copy=(from,to,area)=>{
    using(var g=G.Graphics.FromImage(to))using(var edge=new G.Imaging.ImageAttributes()){
     g.InterpolationMode=G.Drawing2D.InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=G.Drawing2D.PixelOffsetMode.HighQuality;edge.SetWrapMode(G.Drawing2D.WrapMode.TileFlipXY);
     g.DrawImage(from,new G.Rectangle(0,0,to.Width,to.Height),area.X,area.Y,area.Width,area.Height,G.GraphicsUnit.Pixel,edge);
    }
   };
   copy(img,tiny,part);copy(tiny,big,new G.Rectangle(0,0,48,27));
   // Karartma resme işlenir. Ekranda ayrı bir katman olsa her çizimde bütün ekran yeniden karıştırılırdı.
   using(var g=G.Graphics.FromImage(big))using(var shade=new G.SolidBrush(G.Color.FromArgb(0x7A,9,11,18)))g.FillRectangle(shade,0,0,480,270);
   var bits=big.LockBits(new G.Rectangle(0,0,480,270),G.Imaging.ImageLockMode.ReadOnly,G.Imaging.PixelFormat.Format32bppRgb);
   try{var result=BitmapSource.Create(480,270,96,96,PixelFormats.Bgr32,null,bits.Scan0,bits.Stride*270,bits.Stride);result.Freeze();return result;}finally{big.UnlockBits(bits);}
  }
 }
 // Ayar: Windows tuşu tek başına basılınca ne yapar?
 int WinChoice{get{return !d.winMenu?0:d.winTasks?2:1;}set{d.winMenu=value>0;d.winTasks=value==2;}}
 string WinText{get{return !d.winMenu?"Tuş, Windows’un Başlat menüsünü açar.":keyLoop!=null&&winHook==IntPtr.Zero?winStatus:(d.winTasks?"Açık pencereleri gösterir.":"Uygulamalar panelini açar.")+" Başlat menüsü için Ctrl + Esc. Win + E gibi kısayollar değişmez.";}}
 void WinKeyPressed(){if(d.winTasks)Overview();else AppMenu();}

 void StageChecks(){
  CarryChecks();SwitcherChecks();ClipChecks();
  string xml="<Package xmlns='x'><Applications><Application Id='Main' Executable='a/One.exe'/><Application Id='Other' Executable='Two.exe'/></Applications></Package>";
  Check(StoreEntry(xml,@"a\one.exe")=="Main"&&StoreEntry(xml,"Two.exe")=="Other"&&StoreEntry(xml,"Three.exe")=="Main"&&StoreEntry("<bozuk","a")==null,"store application is found in its package");
  Check(StoreId(@"C:\WhatsApp.Root.exe")==null&&StoreId(@"C:\Program Files\WindowsApps\eksik")==null&&StoreId(Explorer)==null&&StoreId("Paket_x!App")==null,"other programs keep their own icon");
  foreach(var area in new[]{new Size(1780,850),new Size(1340,680)})foreach(int n in new[]{1,2,5,12,40}){
   var sizes=Enumerable.Range(0,n).Select(i=>i%4==3?new Size(500,900):new Size(1920,1000)).ToList();var spots=Arrange(sizes,area.Width,area.Height);
   bool inside=spots.All(r=>r.X>=-1&&r.Y>=-1&&r.Right<=area.Width+1&&r.Bottom<=area.Height+1),apart=true;
   for(int i=0;i<n;i++)for(int j=0;j<i;j++){var x=Rect.Intersect(spots[i],spots[j]);if(!x.IsEmpty&&x.Width>1&&x.Height>1)apart=false;}
   Check(spots.Length==n&&inside&&apart,"window grid "+n+" in "+area.Width);
  }
  Check(Arrange(new Size[0],900,500).Length==0,"empty window grid");
  var grid=new List<Rect>{new Rect(0,0,10,10),new Rect(20,0,10,10),new Rect(0,20,10,10),new Rect(20,20,10,10)};
  Check(Nearest(grid,-1,Key.Right)==0&&Nearest(grid,0,Key.Right)==1&&Nearest(grid,1,Key.Down)==3&&Nearest(grid,3,Key.Left)==2&&Nearest(grid,2,Key.Up)==0&&Nearest(grid,0,Key.Left)==0,"arrow keys between windows");
  bool menu=d.winMenu,tasks=d.winTasks;var keep=wins;
  WinChoice=0;Check(!d.winMenu&&WinChoice==0,"Windows key left to Windows");WinChoice=1;Check(d.winMenu&&!d.winTasks,"Windows key opens applications");
  Check(!new Data().winMenu&&!new Data().winTasks,"open windows key is off by default");
  WinChoice=2;Check(WinChoice==2,"Windows key opens windows");
  wins=new List<Win>{new Win{h=mainHandle,title="Bir",path="",key="bir"},new Win{h=mainHandle,title="İki",path="",key="iki"},new Win{h=mainHandle,title="Üç",path="",key="uc"}};
  WinKeyPressed();Check(StageOpen&&stages[0].cards.Count==3&&stages[0].w.IsVisible,"open windows screen shows every window");
  var s=stages[0];Check(s.cards.All(c=>c.home.Bottom<=s.v.dock.Top-s.v.area.Top+1),"window cards stay above the dock");
  PickCard(s,-1);StageKey(s,Key.Right);Check(s.pick==0,"first arrow selects");StageKey(s,Key.Tab);Check(s.pick==1,"tab moves selection");
  WinKeyPressed();Check(!StageOpen,"second press closes the screen");
  Overview();StageKey(stages[0],Key.Escape);Check(!StageOpen,"escape closes the screen");
  Overview();stages[0].pick=0;StageKey(stages[0],Key.Enter);Check(!StageOpen,"enter opens the window and closes the screen");
  Overview();StageSearch("k");Check(StageOpen&&stageFinding&&finder.IsVisible&&query.Text=="k"&&query.CaretIndex==1,"typing searches above the open windows");
  finder.Hide();Check(StageOpen&&!stageFinding&&stages[0].field.Opacity==1,"leaving search returns to the open windows");
  StageSearch("k");query.Text="";Check(StageOpen&&!finder.IsVisible,"clearing the text returns to the open windows");
  StageSearch("k");WinKeyPressed();Check(!StageOpen&&!finder.IsVisible,"Windows key closes search and open windows together");
  Overview();Dock();Check(!StageOpen,"rebuilding docks closes the screen");
  poolTest=true;Overview();var kept=stages[0];CloseStages(true);Check(spare.ContainsValue(kept)&&!kept.w.IsVisible&&kept.cards.Count==0,"closed screen is kept ready without windows");
  Overview();Check(stages[0]==kept&&kept.w.IsVisible&&kept.cards.Count==3&&kept.field.Children.Count==3,"kept screen is used again");CloseStages(false);
  kept.area=new Rect(0,0,5,5);Overview();Check(stages[0]!=kept,"screen of another size is built again");CloseStages(false);DropStages();Check(spare.Count==0,"kept screens are released");poolTest=false;
  wins=new List<Win>();Overview();Check(StageOpen&&stages[0].field.Children.Count==1,"empty screen has a message");CloseStages(false);
  using(var img=new G.Bitmap(200,100)){var b=Blurred(img,new G.Rectangle(0,0,100,100)) as BitmapSource;Check(b!=null&&b.PixelWidth==480&&b.IsFrozen,"blurred backdrop");
   using(var g=G.Graphics.FromImage(img))g.Clear(G.Color.Orange);Check(SamePicture(b,b)&&!SamePicture(null,b)&&!SamePicture(b,Blurred(img,new G.Rectangle(0,0,100,100))),"unchanged wallpaper is not drawn again");}
  wins=keep;d.winMenu=menu;d.winTasks=tasks;UpdateWindows(wins,true);
 }
}
