using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading.Tasks;
using F=System.Windows.Forms;

partial class Kavis {
 int revTab,revSlot,revStep;
 string revEditing="";
 Action<uint,uint> recordRev;
 RevPage EditingPage{get{return rev.pages.Find(p=>p.id==revEditing)??rev.pages.First(p=>p.id==rev.home);}}
 void RevSave(bool bind=false){
  if(bind)BindRev();Save();if(prefs!=null&&section==11)PaintPrefs();
 }
 void RevInput(KeyEventArgs e){
  e.Handled=true;var key=e.Key==Key.System?e.SystemKey:e.Key;
  if(key==Key.Escape){recordRev=null;PaintPrefs();return;}
  int k=KeyInterop.VirtualKeyFromKey(key);
  if(k==0||k>=160&&k<=165||k==91||k==92||k>=16&&k<=18)return;
  var cb=recordRev;recordRev=null;cb((uint)Keyboard.Modifiers,(uint)k);
 }
 Border RecordRevButton(string caption,Action<uint,uint> accept){
  Border btn=null;btn=Btn(caption,()=>{recordRev=accept;((TextBlock)btn.Child).Text="Tuşlara bas…";prefs.Focus();});return btn;
 }
 ComboBox RevList(IEnumerable<string> choices,int selected,Action<int> action,double width=194){
  var combo=new ComboBox{ItemsSource=choices.ToArray(),SelectedIndex=selected,Width=width,Height=30,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4),Padding=new Thickness(6,4,4,2)};
  combo.SelectionChanged+=delegate{if(combo.SelectedIndex>=0)action(combo.SelectedIndex);};return combo;
 }
 TextBox RevText(string value,Action<string> update,double width=260){
  var text=Edit(value??"",36);text.Width=width;text.TextWrapping=TextWrapping.NoWrap;
  text.TextChanged+=delegate{update(text.Text);dirty=true;};return text;
 }
 string PickRev(string filter){
  var dlg=new Microsoft.Win32.OpenFileDialog{Filter=filter};
  return dlg.ShowDialog(prefs)==true?dlg.FileName:null;
 }
 // The row caption and the launcher use the same Hit. No WPF field binding.
 static List<Hit> ProgramMatches(IEnumerable<Hit> source,string text){
  string term=Simple(text);
  if(term.Length==0&&!String.IsNullOrWhiteSpace(text))return new List<Hit>();
  var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  return source.Where(h=>h!=null&&h.kind==1&&!String.IsNullOrWhiteSpace(h.title)&&
    !String.IsNullOrWhiteSpace(h.path)&&(IsExecutable(h.path)||h.path.Contains("!"))&&paths.Add(h.path))
   .Select(h=>new{app=h,score=Rank(term,h.match)})
   .Where(x=>x.score>0).OrderByDescending(x=>x.score)
   .ThenBy(x=>x.app.title,StringComparer.CurrentCultureIgnoreCase).Select(x=>x.app).ToList();
 }
 static bool AssignProgram(RevStep a,Hit h){
  if(h==null||h.kind!=1||String.IsNullOrWhiteSpace(h.title)||String.IsNullOrWhiteSpace(h.path)||(!IsExecutable(h.path)&&!h.path.Contains("!")))return false;
  a.target=h.path;a.label=h.title;return true;
 }
 Action refreshProgramPicker;
 Border ProgramRow(Hit h){
  var icon=new Border{Width=36,Height=36,Margin=new Thickness(2,0,13,0)};
  icon.Loaded+=delegate{if(icon.Child==null)icon.Child=HitIcon(h);};
  var title=Txt(h.title,14,white,true);
  var detail=Txt(h.path,11,soft);detail.ToolTip=h.path;
  title.ToolTip=h.title;
  var text=Col(title,detail);
  var grid=new DockPanel();DockPanel.SetDock(icon,System.Windows.Controls.Dock.Left);
  grid.Children.Add(icon);grid.Children.Add(text);
  var row=Box(grid,"#04FFFFFF",12,9);row.Tag=h;row.Cursor=Cursors.Hand;
  row.BorderThickness=new Thickness(1);row.BorderBrush=Brushes.Transparent;
  row.Margin=new Thickness(0,2,6,2);
  return row;
 }
 void ChooseProgram(RevStep a){
  if(refreshProgramPicker!=null)return;
  var chooser=new Window{Owner=prefs,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  StyleWindow(chooser);chooser.Title="Revolver • Uygulama seç";
  var search=Edit("",38);search.TextWrapping=TextWrapping.NoWrap;search.MaxLength=160;
  search.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;search.Background=Brushes.Transparent;
  var heading=Txt("Uygulama seç",21,white,true);
  var head=Split(heading,Circle("\uE711",chooser.Close,"Kapat",30));
  heading.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)chooser.DragMove();};
  var hint=Txt("Uygulama ara",14,soft);hint.Margin=new Thickness(14,0,0,0);hint.IsHitTestVisible=false;
  var editor=new Grid();editor.Children.Add(hint);editor.Children.Add(search);
  var input=new DockPanel();var lens=Symbol("\uE721",17,ice);lens.Margin=new Thickness(12,0,0,0);
  input.Children.Add(lens);input.Children.Add(editor);
  var field=Box(input,"#12FFFFFF",14,0);
  field.BorderBrush=B("#35FFFFFF");field.BorderThickness=new Thickness(1);field.Margin=new Thickness(0,16,0,12);
  var items=new StackPanel{VerticalAlignment=VerticalAlignment.Top};
  var scroll=new ScrollViewer{Content=items,Height=Math.Min(342,Math.Max(180,SystemParameters.WorkArea.Height-255)),
   VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  SlimScroll(scroll);
  var count=Txt("",12,soft);
  var rows=new List<Border>();var matches=new List<Hit>();int selected=-1;
  Action done=()=>{
   if(selected<0||selected>=rows.Count)return;
   var hit=rows[selected].Tag as Hit;
   if(hit!=matches[selected]||!AssignProgram(a,hit))return;
   chooser.DialogResult=true;
  };
  var accept=Btn("Seç",done,true,87);
  Action<int> select=id=>{
   if(selected>=0&&selected<rows.Count){
    rows[selected].Background=B("#04FFFFFF");rows[selected].BorderBrush=Brushes.Transparent;
   }
   selected=id>=0&&id<rows.Count?id:-1;
   accept.IsEnabled=selected>=0;accept.Opacity=accept.IsEnabled?1:.38;
   if(selected<0)return;
   var row=rows[selected];row.Background=B("#334F89D4");row.BorderBrush=B("#706B9CEB");row.BringIntoView();
  };
  Action more=()=>{
   int end=Math.Min(matches.Count,rows.Count+16);
   while(rows.Count<end){
    int id=rows.Count;var row=ProgramRow(matches[id]);
    row.MouseEnter+=delegate{if(selected!=id)row.Background=B("#13FFFFFF");};
    row.MouseLeave+=delegate{if(selected!=id)row.Background=B("#04FFFFFF");};
    row.MouseLeftButtonDown+=(s,e)=>{
     e.Handled=true;bool again=selected==id;select(id);
     if(again&&e.ClickCount==2)done();
    };
    rows.Add(row);items.Children.Add(row);
   }
  };
  Action refresh=()=>{
   hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
   select(-1);rows.Clear();items.Children.Clear();scroll.ScrollToTop();
   matches=ProgramMatches(index.Concat(programAlternates),search.Text);count.Text=indexing?"Uygulamalar taranıyor…":matches.Count+" uygulama";
   if(matches.Count==0){
    var msg=Txt(indexing?"Liste hazırlanıyor…":"Eşleşen uygulama bulunamadı",14,soft,true);
    msg.HorizontalAlignment=HorizontalAlignment.Center;msg.Margin=new Thickness(0,60,0,0);items.Children.Add(msg);
   }else more();
  };
  scroll.ScrollChanged+=delegate{if(scroll.ScrollableHeight-scroll.VerticalOffset<80&&rows.Count<matches.Count)more();};
  search.TextChanged+=delegate{refresh();};
  chooser.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Escape){e.Handled=true;chooser.Close();return;}
   if(e.Key==Key.Enter){e.Handled=true;done();return;}
   if(e.Key!=Key.Up&&e.Key!=Key.Down)return;e.Handled=true;
   int next=selected<0?0:selected+(e.Key==Key.Down?1:-1);
   if(next>=0&&next<matches.Count){if(next>=rows.Count)more();select(next);}
  };
  var footer=Split(count,Row(Btn("İptal",chooser.Close),accept));footer.Margin=new Thickness(0,12,0,0);
  var content=Col(head,field,scroll,footer);content.Width=Math.Min(486,SystemParameters.WorkArea.Width-62);
  chooser.Content=Glass(content,22,20,"#FF202633","#FF13151D");
  chooser.Loaded+=delegate{search.Focus();};
  refreshProgramPicker=refresh;
  try{refresh();if(chooser.ShowDialog()==true)RevSave();}
  finally{refreshProgramPicker=null;}
 }
 void RevSlotFile(RevStep a,string path){
  if(!File.Exists(path)&&!Directory.Exists(path))return;
  a.type=IsExecutable(path)&&File.Exists(path)?1:2;a.target=path;a.icon="";a.label="";
 }
 FrameworkElement SlotPad(RevPage page,int id,double side){
  var item=id<0?page.center:page.slots[id];string tone;
  var art=RevArt(item,side*.62,out tone);
  var box=Box(art,id==revSlot?"#52408D82":"#382E425D",side/2,1);
  box.Width=box.Height=side;box.BorderThickness=new Thickness(id==revSlot?2:1);box.BorderBrush=B(id==revSlot?rev.color:"#35FFFFFF");box.Margin=new Thickness(0);
  box.ToolTip=(id<0?"Merkez":(id+1).ToString())+" • "+RevName(item);box.Cursor=Cursors.Hand;
  DragSource(box,"Kavis.RevSlot",id);
  box.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;revSlot=id;revStep=0;PaintPrefs();};
  box.DragOver+=(s,e)=>{e.Handled=true;e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:e.Data.GetDataPresent("Kavis.RevSlot")?DragDropEffects.Move:DragDropEffects.None;};
  box.Drop+=(s,e)=>{
   e.Handled=true;
   if(e.Data.GetDataPresent(DataFormats.FileDrop)){
    var paths=(string[])e.Data.GetData(DataFormats.FileDrop);
    if(paths.Length==0)return;
    if(id<0)RevSlotFile(page.center,paths[0]);else for(int i=0;i<paths.Length&&i+id<page.count*(page.dual?2:1);i++)RevSlotFile(page.slots[id+i],paths[i]);
    e.Effects=DragDropEffects.Copy;
   }else if(e.Data.GetDataPresent("Kavis.RevSlot")){
    object data=e.Data.GetData("Kavis.RevSlot");if(!(data is int))return;int from=(int)data;if(from< -1||from>=24)return;
    SwapRev(page,from,id);
   }
   revSlot=id;revStep=0;RevSave();
  };
  return box;
 }
 static void SwapRev(RevPage p,int from,int to){
  var a=from<0?p.center:p.slots[from];var b=to<0?p.center:p.slots[to];
  if(from<0)p.center=b;else p.slots[from]=b;if(to<0)p.center=a;else p.slots[to]=a;
 }
 void RingEditor(RevPage p){
  var stage=new Canvas{Width=314,Height=314,Margin=new Thickness(5)};
  int total=p.count*(p.dual?2:1);
  for(int j=0;j<(p.dual?2:1);j++){
   double r=p.dual?(j==0?76:128):114;
   var circle=new System.Windows.Shapes.Ellipse{Width=2*r,Height=2*r,Stroke=B("#465D728C"),StrokeThickness=1};
   Canvas.SetLeft(circle,157-r);Canvas.SetTop(circle,157-r);stage.Children.Add(circle);
  }
  for(int i=-1;i<total;i++){
   double dist=i<0?0:p.dual?(i<p.count?76:128):114;
   double side=i<0?59:Math.Min(52,2*dist*Math.Sin(Math.PI/p.count)-4);
   var loc=PolarRev(157,dist,i*360d/p.count);var pad=SlotPad(p,i,side);
   Canvas.SetLeft(pad,loc.X-side/2);Canvas.SetTop(pad,loc.Y-side/2);stage.Children.Add(pad);
  }
  var selected=revSlot<0?p.center:p.slots[revSlot];
  var name=Txt(RevName(selected),17,white,true);name.MaxWidth=213;name.TextTrimming=TextTrimming.CharacterEllipsis;
  var title=Txt(revSlot<0?"MERKEZ":(revSlot>=p.count?"DIŞ HALKA":"İÇ HALKA")+"    /    "+(revSlot%p.count+1).ToString("00"),11,rev.color,true);
  var select=RevList(revKinds.Take(8),selected.type,v=>{selected.type=v;selected.target=selected.label="";selected.key=selected.mods=0;revStep=0;RevSave();},206);
  var label=RevText(selected.label,x=>{selected.label=x;name.Text=RevName(selected);},206);label.MaxLength=64;
  var sideBar=Col(title,name,Txt("İşlem",12,soft),select,Txt("Görünen ad",12,soft),label,Row(Btn("Simge seç",()=>{
   var icon=PickRev("Simge|*.png;*.jpg;*.jpeg;*.ico;*.bmp");if(icon!=null){selected.icon=icon;RevSave();}
  }),Btn("Sıfırla",()=>{selected.icon="";RevSave();})),Btn("Yuvayı boşalt",()=>{if(revSlot<0)p.center=new RevSlot();else p.slots[revSlot]=new RevSlot();RevSave();}));
  sideBar.Width=224;sideBar.VerticalAlignment=VerticalAlignment.Center;
  Card(Row(stage,sideBar));
  if(selected.type==4&&selected.key==0)Desc("Bu yuvayı kullanmak için uygulamadaki tuş bağını seç.");
  if(selected.type==7)MacroEditor(selected);else StepEditor(selected);
  Desc("Bir yuvayı seç, simgeleri sürükleyip yer değiştir veya Gezgin’den dosya bırak. Ortadaki düğmeyi de değiştirebilirsin. Küçültülen halkadaki diğer yuvalar korunur.");
 }
 void StepEditor(RevStep a){
  if(a.type==1)Card(Setting("Uygulama",a.target,Row(Btn("Listeden seç",()=>ChooseProgram(a)),Btn("Gözat",()=>{
   string file=PickRev("Uygulama|*.exe;*.lnk;*.appref-ms");if(file!=null){a.target=file;a.label=Path.GetFileNameWithoutExtension(file);RevSave();}
  }))));
  else if(a.type==2)Card(Setting("Dosya veya klasör",a.target,Row(Btn("Dosya",()=>{var path=PickRev("Dosya|*.*");if(path!=null){a.target=path;RevSave();}}),Btn("Klasör",()=>{using(var dlg=new F.FolderBrowserDialog()){if(dlg.ShowDialog(new PickerHost(prefs))==F.DialogResult.OK){a.target=dlg.SelectedPath;RevSave();}}}))));
  else if(a.type==3)Card(Setting("Adres","https:// veya http://",RevText(a.target,s=>a.target=s.Trim(),335)));
  else if(a.type==4)Card(Setting("Klavye kısayolu","Menünün açıldığı pencereye iletilir.",RecordRevButton(a.key==0?"Tuş seç":Shortcut(a.mods,a.key),(m,k)=>{a.mods=m;a.key=k;RevSave();})));
  else if(a.type==5)Card(Setting("İşlev","",RevList(revTools,Array.IndexOf(revTools,a.target),v=>{a.target=revTools[v];RevSave();},265)));
  else if(a.type==6){
   var pages=rev.pages.Where(p=>p!=EditingPage).ToArray();
   Card(Setting("Alt menü","Dönmek için sağ tıkla.",Row(RevList(pages.Select(p=>p.name),Array.FindIndex(pages,p=>p.id==a.target),v=>{a.target=pages[v].id;RevSave();}),Btn("＋ Oluştur",()=>{
    var sub=NewRev("Alt menü "+rev.pages.Count);sub.center=FuncSlot("Geri");a.target=sub.id;revEditing=sub.id;revSlot=0;RevSave();
   }))));
  }else if(a.type==8)Card(FineSlider("Bekle • milisaniye",a.delay,0,60000,v=>a.delay=v),Setting("Hızlı seçim","",Row(Btn("0,5 sn",()=>{a.delay=500;RevSave();}),Btn("1 sn",()=>{a.delay=1000;RevSave();}),Btn("3 sn",()=>{a.delay=3000;RevSave();}))));
 }
 void MacroEditor(RevSlot slot){
  Heading("Makro adımları");
  Desc("Adımlar sırayla çalışır. Bekleme sırasında Esc ile durdurabilirsin. Tuşlar yalnızca başlangıçtaki pencere odaktayken gönderilir.");
  var list=new List<UIElement>();
  for(int i=0;i<slot.steps.Count;i++){
   int pos=i;var a=slot.steps[i];
   var title=T((i+1).ToString("00")+"    "+RevName(a),13,pos==revStep?rev.color:white);title.MaxWidth=350;
   var line=Tap(title,()=>{revStep=pos;PaintPrefs();},null,pos==revStep?"#283D977F":"#10FFFFFF",9,6);
   var controls=Row();
   Action<int> move=to=>{slot.steps.RemoveAt(pos);slot.steps.Insert(to,a);revStep=to;RevSave();};
   if(pos>0)controls.Children.Add(Circle("\uE70E",()=>move(pos-1),"Yukarı",25));
   if(pos+1<slot.steps.Count)controls.Children.Add(Circle("\uE70D",()=>move(pos+1),"Aşağı",25));
   controls.Children.Add(Circle("\uE711",()=>{slot.steps.RemoveAt(pos);revStep=Math.Max(0,pos-1);RevSave();},"Sil",25));
   var r=Split(line,controls);r.Margin=new Thickness(12,4,12,4);list.Add(r);
  }
  var add=Row();foreach(int kind in new[]{1,2,3,4,5,8}){
   int k=kind;add.Children.Add(Choice("＋ "+(k==2?"Dosya":k==3?"Web":revKinds[k]),false,()=>{slot.steps.Add(new RevStep{type=k});revStep=slot.steps.Count-1;RevSave();}));
  }
  list.Add(add);Card(list.ToArray());
  if(slot.steps.Count>0){revStep=Math.Min(revStep,slot.steps.Count-1);Heading("Adım "+(revStep+1));StepEditor(slot.steps[revStep]);}
 }
 RevPage NewRev(string title){var p=new RevPage{name=title};p.Prepare();rev.pages.Add(p);return p;}
 void ChooseRev(RevPage p){revEditing=p.id;revSlot=revStep=0;RevSave();}
 void ExampleRev(bool ps){
  var p=NewRev(ps?"Photoshop":"Premiere Pro");p.exe=ps?"Photoshop.exe":"Adobe Premiere Pro.exe";
  var names=ps?new[]{"Fırça","Silgi","Katmanı çoğalt","Serbest dönüştürme","Dışa aktar","Geri al"}:new[]{"Razor","Ripple Delete","Dışa aktar","Geri al","Seçim","Oynat / duraklat"};
  int[] keys=ps?new[]{66,69,74,84,87,90}:new[]{67,46,77,90,86,32};
  int[] mods=ps?new[]{0,0,2,2,7,2}:new[]{0,4,2,2,0,0};
  p.count=6;for(int i=0;i<6;i++)p.slots[i]=new RevSlot{type=4,label=names[i],mods=(uint)mods[i],key=(uint)keys[i]};
  if(!ps){p.count=8;p.slots[6]=new RevSlot{type=4,label="Nest"};p.slots[7]=new RevSlot{type=4,label="Adjustment Layer"};}
  ChooseRev(p);
 }
 void RevSettings(){
  PrepareRev();var page=EditingPage;revEditing=page.id;
  if(revSlot>=page.count*(page.dual?2:1))revSlot=0;
  var hint=rev.trigger==0?Shortcut(rev.mods,rev.key):Shortcut(rev.mods,32).Replace("Space",new[]{"","Sol tık","Sağ tık","Orta tık","Yan 1","Yan 2"}[rev.trigger]);
  Card(CheckRow("Revolver",hint+"   ·   "+(rev.enabled?revStatus:"Kapalı"),rev.enabled,()=>{rev.enabled=!rev.enabled;BindRev();}));
  var tabs=Row();string[] names={"Halka ve makrolar","Görünüm","Tetikleyiciler","Profiller"};
  for(int i=0;i<4;i++){int t=i;tabs.Children.Add(Choice(names[i],revTab==i,()=>{revTab=t;PaintPrefs();scroller.ScrollToTop();}));}
  options.Children.Add(tabs);
  Card(Setting("Düzenlenen halka",page.id==rev.home?"Varsayılan":page.exe,Row(RevList(rev.pages.Select(p=>p.name),rev.pages.IndexOf(page),v=>ChooseRev(rev.pages[v])),Btn("＋ Yeni",()=>ChooseRev(NewRev("Halka "+(rev.pages.Count+1)))),Btn("Önizle",()=>ShowRev(page,F.Cursor.Position,GetForegroundWindow(),false,false,true),true))));
  if(revTab==0){RingEditor(page);return;}
  if(revTab==1){
   Card(SelectRow("Simge sayısı","Her halka için",page.count,new[]{4,6,8,10,12},new[]{"4","6","8","10","12"},v=>page.count=v),CheckRow("Çift halka","İkinci halkada ek yuvalar açılır.",page.dual,()=>page.dual=!page.dual));
   Card(Setting("Yüzey","",RevList(skinNames,rev.style,v=>{lastSkin[1]=SnapshotSkin(1);rev.style=v;RevSave();})),
    CheckRow("Manyetik seçim","Bağımsız düğmelerde yön seçimi",rev.magnet,()=>rev.magnet=!rev.magnet),
    CheckRow("Komşu düğmeler hareket etsin","",rev.neighbors,()=>rev.neighbors=!rev.neighbors),
    CheckRow("Üzerinde bekleyerek alt menü aç","440 ms",rev.chain,()=>rev.chain=!rev.chain),
    CheckRow("Dilimli tekerlek","Kapalıyken simgeler bağımsız görünür.",rev.wedge,()=>rev.wedge=!rev.wedge),
    CheckRow("Simge renginde parlama","",rev.glow,()=>rev.glow=!rev.glow),
    Setting("Vurgu rengi","",Circle("",()=>{using(var dlg=new F.ColorDialog()){if(dlg.ShowDialog(new PickerHost(prefs))==F.DialogResult.OK){rev.color="#"+(dlg.Color.ToArgb()&0xffffff).ToString("X6");RevSave();}}},"Renk seç",28,rev.color)));
   Card(FineSlider("Simge boyutu",rev.size,28,68,v=>rev.size=v),FineSlider("Merkezden uzaklık",rev.gap,8,86,v=>rev.gap=v),FineSlider("Saydamlık",100-rev.opacity,0,85,v=>rev.opacity=100-v),CheckRow("Açılış ve dönüş animasyonu","",rev.animation,()=>rev.animation=!rev.animation),FineSlider("Animasyon süresi • ms",rev.speed,50,450,v=>rev.speed=v));StylesPanel(1);return;
  }
  if(revTab==2){
   Card(SelectRow("Kullanım","",rev.sticky?1:0,new[]{0,1},new[]{"Basılı tut ve bırak","Tıkla ve seç"},v=>rev.sticky=v==1),
    Setting("Tetikleyici","",RevList(new[]{"Klavye","Sol tık","Sağ tık","Orta tık","Yan tuş 1","Yan tuş 2"},rev.trigger,v=>{rev.trigger=v;if(v!=0)rev.mods&=7;if(v<3&&rev.mods==0)rev.mods=1;RevSave(true);})));
   if(rev.trigger==0)Card(Setting("Klavye","En az bir değiştirici kullan.",RecordRevButton(Shortcut(rev.mods,rev.key),(m,k)=>{if(m!=0){rev.mods=m;rev.key=k;}RevSave(true);})));
   else{
    var keys=Row();foreach(uint flag in new uint[]{1,2,4}){
     uint f=flag;keys.Children.Add(Choice(f==1?"Alt":f==2?"Ctrl":"Shift",(rev.mods&f)!=0,()=>{uint next=(rev.mods^f)&7;if(next!=0||rev.trigger>=3)rev.mods=next;RevSave(true);}));
    }
    Card(Setting("Birlikte basılacak tuşlar","Sol ve sağ tık için en az bir tuş seç.",keys));
   }
   Desc("Tekerlek seçimi değiştirir. Hızlı seçimde animasyonu beklemeden işaret edip bırak. Tetikleyiciyi tekrarla veya Esc ile kapat. Alt menüden sağ tıkla geri dön.");return;
  }
  Card(CheckRow("Uygulamaya göre değiştir","Eşleşme yoksa varsayılan halka kullanılır.",rev.automatic,()=>rev.automatic=!rev.automatic),
   Setting("Profil adı","",RevText(page.name,x=>page.name=x,225)),
   Setting("Uygulama","EXE adı veya boş bırak.",Row(RevText(page.exe,x=>page.exe=x.Trim(),198),Btn("Seç",()=>{var path=PickRev("Uygulama|*.exe");if(path!=null){page.exe=Path.GetFileName(path);RevSave();}}))),
   Setting("Varsayılan halka","",Btn(page.id==rev.home?"Seçili":"Varsayılan yap",()=>{rev.home=page.id;RevSave();},rev.home==page.id)));
  Card(Setting("Örnek profiller","Premiere’de Nest ve Adjustment Layer için kendi kısayolunu seç.",Row(Btn("Photoshop",()=>ExampleRev(true)),Btn("Premiere Pro",()=>ExampleRev(false)))));
  if(rev.pages.Count>1)Card(Setting("Profili sil","Bu halkaya verilen bağlantılar da temizlenir.",Btn("Sil",()=>{
   if(!Confirm(page.name+" silinsin mi?"))return;rev.pages.Remove(page);foreach(var p in rev.pages)foreach(var a in p.slots.Concat(new[]{p.center}))if(a.type==6&&a.target==page.id){a.type=0;a.target="";}PrepareRev();ChooseRev(EditingPage);
  })));
 }
}