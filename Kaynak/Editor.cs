using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading.Tasks;
using F=System.Windows.Forms;
partial class Kavis {

 const string moveFormat="Kavis.EditSlot";
 Window editor;
 bool editing,sliding;
 string layoutName="";
 readonly Stack<string> undoDock=new Stack<string>();
 static readonly string[] layoutFields=("position zones order twoRows modules dotTime dockSong dockStats dockEnergy appBlock systemBlock toolBlock downloads tools pins appOrder flow removed size dockScale spacing radius gap pad clear glass dockColor surfaceOpacity zoom wallTint wallPower screens clockFace clockFont clockColor datePattern clock24 second neon albumGlow cursorGlow").Split(' ');
 string Snapshot(Data x){
  return json.Serialize(layoutFields.ToDictionary(k=>k,k=>typeof(Data).GetField(k).GetValue(x)));
 }
 void LoadLayout(string data){
  var copy=json.Deserialize<Data>(data);
  foreach(string name in layoutFields){
   // Eski sürümde kaydedilmiş düzenler yeni alanları içermez, onlara dokunulmaz.
   if((name=="screens"||name.StartsWith("wall"))&&!data.Contains("\""+name+"\":"))continue;
   var f=typeof(Data).GetField(name);f.SetValue(d,f.GetValue(copy));}
  NormalizeParts();
 }
 void Remember(){if(undoDock.Count==100){var last=undoDock.Take(99).Reverse().ToArray();undoDock.Clear();foreach(string x in last)undoDock.Push(x);}undoDock.Push(Snapshot(d));}
 void Reflow(){
  Save();UpdateWindows(wins,true);if(editing)PaintEditor();
  if(prefs!=null&&prefs.IsVisible)PaintPrefs();
 }
 void StartEdit(){
  if(editing){editor.Activate();return;}
  if(DockOff(view))current=null;if(dock==null){d.dock=true;Dock();}
  Fold();DismissCompanions();ClosePreview();if(prefs!=null)prefs.Hide();
  undoDock.Clear();editing=true;editorView=view;collapsed=false;
  editor=new Window();StyleWindow(editor);editor.Title="Kavis • Dock'u düzenle";
  editor.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape)FinishEdit();};
  editor.Closed+=delegate{editor=null;if(editing)FinishEdit();};
  BuildDock();PaintEditor();editor.Show();editor.UpdateLayout();LocateEditor();
 }
 void FinishEdit(){
  editing=false;sliding=false;undoDock.Clear();var w=editor;editor=null;if(w!=null)w.Close();
  if(!closing){Save();UpdateWindows(wins,true);if(prefs!=null&&prefs.IsVisible)PaintPrefs();}
 }
 void AttachPinDrop(Border glass){
  glass.AllowDrop=true;
  glass.DragOver+=(s,e)=>{
   if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
   var paths=(string[])e.Data.GetData(DataFormats.FileDrop);
   e.Effects=paths.Any(CanDockFile)?((e.AllowedEffects&DragDropEffects.Link)!=0?DragDropEffects.Link:DragDropEffects.Copy):DragDropEffects.None;e.Handled=true;
  };
  glass.Drop+=(s,e)=>{
   if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
   e.Handled=true;e.Effects=DragDropEffects.None;
   var files=((string[])e.Data.GetData(DataFormats.FileDrop)).Where(CanDockFile).ToArray();if(files.Length==0)return;
   if(editing)Remember();foreach(var path in files){
    if(!d.pins.Contains(path,StringComparer.OrdinalIgnoreCase))d.pins.Add(path);
    d.removed.Remove("app:"+PinKey(path));
   }
   d.appBlock=true;Reflow();
  };
 }
 static bool CanDockFile(string file){
  return (file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||file.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))&&File.Exists(file);
 }
 void LocateEditor(){Within(editorView??mainView,LocateEditorHere);}
 void LocateEditorHere(){
  if(editor==null||dock==null||!editor.IsVisible)return;
  editor.Left=Math.Max(area.Left+4,Math.Min(area.Right-editor.ActualWidth-4,dock.Left+(dock.ActualWidth-editor.ActualWidth)/2));
  editor.Top=Math.Max(area.Top+4,dock.Top-editor.ActualHeight-6);
 }
 void UndoLayout(){if(undoDock.Count>0){LoadLayout(undoDock.Pop());Reflow();}}
 void DefaultDock(){
  var x=new Data{tools=new List<int>{12,0,1,3},downloads=false,order=new List<int>{0,1,4,2,3,5},zones=new[]{0,0,2,2,1,2},pins=InitialPins().ToList()};
  Remember();LoadLayout(Snapshot(x));Reflow();
 }
 int SlotPart(string key){
  if(key=="clock")return 0;if(key=="music")return 1;if(key=="stats")return 2;
  if(key.StartsWith("app:")||key=="more")return 4;
  if(key=="tray"||key=="trash"||key=="downloads"||key=="tool:6"&&!d.tools.Contains(6))return 5;
  if(key.StartsWith("tool:")||key=="battery")return 3;
  return -1;
 }
 void SortFlow(bool toolsOnly=false){
  if(d.flow.Count==0)return;
  Func<string,bool> include=k=>toolsOnly?k.StartsWith("tool:")&&SlotPart(k)==3:SlotPart(k)>=0;
  var sorted=new Queue<string>(d.flow.Where(include).OrderBy(k=>toolsOnly?d.tools.IndexOf(int.Parse(k.Substring(5))):d.order.IndexOf(SlotPart(k))));
  for(int i=0;i<d.flow.Count;i++)if(include(d.flow[i]))d.flow[i]=sorted.Dequeue();
 }
 void EnableSlot(string key,bool on){
  d.removed.Remove(key);
  var look=(editorView??mainView).look;int own=SlotPart(key);
  if(look!=null&&own>=0){
   if(on&&!look.parts.Contains(own))look.parts.Add(own);
   if(own<3){if(!on)look.parts.Remove(own);return;}
  }
  switch(key){
   case "clock":d.dotTime=on;break;
   case "music":d.dockSong=on;break;
   case "stats":d.dockStats=on;break;
   case "battery":d.dockEnergy=on;break;
   case "downloads":d.downloads=on;break;
   default:
    if(key.StartsWith("tool:")&&key!="tool:6"){
     int n=int.Parse(key.Substring(5));if(!on)d.tools.Remove(n);else if(!d.tools.Contains(n))d.tools.Add(n);
    }else if(!on&&!key.StartsWith("sep:"))d.removed.Add(key);
    break;
  }
  if(!on)return;
  int part=SlotPart(key);
  if(part>=0&&part<4)d.modules=true;
  if(part==3)d.toolBlock=true;if(part==4)d.appBlock=true;if(part==5)d.systemBlock=true;
 }
 void MoveSlot(string key,string before,bool remove=false){
  if(key==before||!editing)return;
  Remember();
  if(key=="separator")key="sep:"+Guid.NewGuid().ToString("N");
  var list=(d.flow.Count>0?d.flow:sequence).Where(k=>k!="more").ToList();
  foreach(var k in sequence)if(k!="more"&&!list.Contains(k))list.Add(k);
  list.Remove(key);EnableSlot(key,!remove);
  if(!remove){int i=before==null?-1:list.IndexOf(before);list.Insert(i<0?list.Count:i,key);}
  if(list.Count==0)list.Add("empty");
  d.flow=list;d.appOrder=list.Where(k=>k.StartsWith("app:")).Select(k=>k.Substring(4)).ToList();
  var toolIds=list.Where(k=>k.StartsWith("tool:")).Select(k=>int.Parse(k.Substring(5))).Where(k=>d.tools.Contains(k));
  d.tools=toolIds.Concat(d.tools).Distinct().ToList();
  Reflow();
 }
 string dragging;
 void SlotDrag(FrameworkElement face,string key,bool shelf){
  Point? start=null;
  face.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(face);e.Handled=true;};
  face.MouseMove+=(s,e)=>{
   if(e.LeftButton!=MouseButtonState.Pressed||!start.HasValue||(e.GetPosition(face)-start.Value).Length<5)return;
   start=null;dragging=key;
   try{DragDrop.DoDragDrop(face,new DataObject(moveFormat,key),DragDropEffects.Move);}finally{dragging=null;}
  };
  face.MouseLeftButtonUp+=(s,e)=>{if(start.HasValue&&shelf)MoveSlot(key,null);start=null;e.Handled=true;};
 }
 void SlotTarget(FrameworkElement face,string key){
  face.AllowDrop=true;
  face.DragOver+=(s,e)=>{if(dragging==null)return;e.Handled=true;e.Effects=DragDropEffects.Move;face.Opacity=.62;};
  face.DragLeave+=delegate{face.Opacity=1;};
  face.Drop+=(s,e)=>{
   face.Opacity=1;if(dragging==null)return;e.Handled=true;
   string before=key;
   if(key!=null&&e.GetPosition(face).X>face.ActualWidth*.5)before=sequence.ElementAtOrDefault(sequence.IndexOf(key)+1);
   if(key!=dragging)MoveSlot(dragging,before);
  };
 }
 FrameworkElement Wobble(string key,FrameworkElement face){
  var pad=new Grid{Background=Brushes.Transparent,Margin=new Thickness(2,8,2,0),MinWidth=24,VerticalAlignment=VerticalAlignment.Center,Cursor=Cursors.SizeAll};
  face.IsHitTestVisible=false;pad.Children.Add(face);
  if(key.StartsWith("app:")){
   var group=groups.FirstOrDefault(g=>"app:"+g.key==key);
   if(group!=null)pad.MouseRightButtonUp+=(s,e)=>{e.Handled=true;DockMenu(group.tile,group);};
  }
  var rotation=new RotateTransform();pad.RenderTransform=rotation;pad.RenderTransformOrigin=new Point(.5,.5);
  rotation.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(-1.15,1.15,TimeSpan.FromMilliseconds(135+sequence.IndexOf(key)%4*15)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});
  var cross=Circle("\uE711",()=>MoveSlot(key,null,true),"Kaldır",18,"#EF555866",9);
  cross.Margin=new Thickness(0,-8,-2,0);cross.HorizontalAlignment=HorizontalAlignment.Right;cross.VerticalAlignment=VerticalAlignment.Top;
  cross.MouseLeftButtonDown+=(s,e)=>e.Handled=true;
  pad.Children.Add(cross);SlotDrag(pad,key,false);SlotTarget(pad,key);
  return pad;
 }
 void Compose(StackPanel line,StackPanel lower,StackPanel[] blocks,Border start,Border power){
  line.Children.Clear();if(lower!=line)lower.Children.Clear();
  var pair=(StackPanel)start.Parent;pair.Children.Clear();
  var controls=new Dictionary<string,FrameworkElement>();
  controls["start"]=start;controls["power"]=power;
  var natural=new List<string>{"start","power"};
  int prev=-1;
  foreach(var k in d.order){
   var items=blocks[k].Children.Cast<FrameworkElement>().ToArray();blocks[k].Children.Clear();
   if(items.Length==0)continue;
   if(prev>=0&&(d.zones[prev]!=d.zones[k]||k>=4||prev>=4)&&d.flow.Count==0)natural.Add("sep:"+k);
   prev=k;
   int j=0;
   foreach(var item in items){
    string id=parts[k];
    if(k<3)id=new[]{"clock","music","stats"}[k];
    if(k==3)id=item==energy?"battery":"tool:"+d.tools[j++];
    if(k==4){var group=groups.FirstOrDefault(g=>g.tile==item);id=group==null?"more":"app:"+group.key;}
    if(k==5)id=item.Name=="control"?"tool:6":item.Name;
    controls[id]=item;natural.Add(id);
   }
  }
  var tail=Row();SystemEnd(tail);
  var ends=tail.Children.Cast<FrameworkElement>().ToArray();tail.Children.Clear();
  if(ends.Length>0){controls["tray"]=ends[0];natural.Add("tray");}
  var keys=d.flow.Count==0?natural.ToList():d.flow.ToList();
  foreach(var key in natural)if(!keys.Contains(key)){
   int at=keys.FindLastIndex(x=>SlotPart(x)==SlotPart(key));
   keys.Insert(at<0?keys.Count:at+1,key);
  }
  sequence=keys.Where(x=>!d.removed.Contains(x)&&(controls.ContainsKey(x)||x.StartsWith("sep:"))).Distinct().ToList();
  bool together=!editing&&sequence.Contains("start")&&sequence.IndexOf("power")==sequence.IndexOf("start")+1;
  foreach(string id in sequence){
   if(together&&id=="power")continue;
   FrameworkElement face=id.StartsWith("sep:")?Divider():controls[id];
   if(together&&id=="start")face=Col(start,power);
   var target=(SlotPart(id)>=4||id.StartsWith("sep:")&&SlotPart(sequence.ElementAtOrDefault(sequence.IndexOf(id)+1)??"")>=4)?lower:line;
   target.Children.Add(editing&&id!="more"?Wobble(id,face):face);
  }
  if(ends.Length==2&&!editing&&sequence.Count>0)lower.Children.Add(ends[1]);
  if(sequence.Count==0)line.Children.Add(new Border{Width=156,Height=44,Background=Brushes.Transparent,Child=T(editing?"Buraya bırak":"Dock • Sağ tık",12,soft)});
 }
 FrameworkElement EditScale(string text,int value,int min,int max,Action<int> set){
  var caption=Txt(text+"  "+value,12,soft);
  var slider=new Slider{Minimum=min,Maximum=max,Value=value,Width=132,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
  slider.PreviewMouseLeftButtonDown+=delegate{Remember();sliding=true;};
  slider.LostMouseCapture+=delegate{sliding=false;LocateEditor();Save();};slider.PreviewMouseLeftButtonUp+=delegate{sliding=false;LocateEditor();};
  slider.ValueChanged+=delegate{if(!sliding)Remember();int n=(int)slider.Value;set(n);caption.Text=text+"  "+n;BuildDock();dirty=true;};
  var stack=Col(caption,slider);stack.Margin=new Thickness(8,5,8,4);return stack;
 }
 void PaintEditor(){
  if(editor==null)return;
  var shelf=new WrapPanel{Width=784,Margin=new Thickness(0,4,0,5)};
  Action<string,string> offer=(id,name)=>{
   if(sequence.Contains(id))return;
   var box=Box(T(name,12),"#29485D79",12,5);box.MaxWidth=200;box.ToolTip=name;box.Cursor=Cursors.Hand;SlotDrag(box,id,true);shelf.Children.Add(box);
  };
  offer("start","Uygulamalar");offer("power","Güç");offer("clock","Saat");offer("music","Müzik");offer("stats","CPU ve RAM");offer("battery","Pil");
  for(int i=0;i<toolsNames.Length;i++)offer("tool:"+i,toolsNames[i]);
  offer("downloads","İndirilenler");offer("trash","Çöp");offer("tray","Sistem tepsisi");offer("separator","＋ Ayraç");
  foreach(var g in groups)offer("app:"+g.key,g.label);
  shelf.Children.Add(Btn("＋ Uygulama",()=>{Pick(true);if(editor!=null)PaintEditor();}));
  var scroll=new ScrollViewer{Content=shelf,MaxHeight=124,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};SlimScroll(scroll);
  var header=Split(Txt("Dock’u düzenle",20,white,true),Row(Btn("Geri al",UndoLayout),Btn("Varsayılana dön",DefaultDock),Btn("Bitti",FinishEdit,true,80)));
  var sliders=Row(EditScale("Ölçek %",(editorView??mainView).look==null?d.dockScale:(editorView??mainView).look.scale,50,130,v=>Within(editorView??mainView,()=>ScaleHere=v)),EditScale("Simge",d.size,32,72,v=>d.size=v),EditScale("Aralık",d.spacing,2,24,v=>d.spacing=v),EditScale("Köşe",d.radius,0,100,v=>d.radius=v),EditScale("Saydamlık",100-d.surfaceOpacity,0,90,v=>d.surfaceOpacity=100-v));
  var nameBox=Edit(layoutName,36);nameBox.Width=155;nameBox.MaxLength=36;nameBox.TextChanged+=delegate{layoutName=nameBox.Text;};
  var chooser=new ComboBox{Width=156,Height=28,VerticalAlignment=VerticalAlignment.Center,ItemsSource=d.layouts.Keys.ToList(),Text="Düzen seç"};
  chooser.SelectionChanged+=delegate{string id=chooser.SelectedItem as string;if(id==null)return;Remember();LoadLayout(d.layouts[id]);layoutName=id;Reflow();};
  var styles=Row(Choice("Klasik",!d.glass,()=>{Remember();d.glass=false;Reflow();}),Choice("Cam",d.glass,()=>{Remember();d.glass=true;Reflow();}),Btn("Renk",()=>{
   using(var color=new F.ColorDialog()){if(color.ShowDialog()==F.DialogResult.OK){Remember();d.dockColor="#"+(color.Color.ToArgb()&0xffffff).ToString("X6");Reflow();}}
  }),Btn("Rengi sıfırla",()=>{Remember();d.dockColor="";Reflow();}));
  var presets=Row(T("Düzen adı",12,soft),nameBox,Btn("Kaydet",()=>{string id=layoutName.Trim();if(id==""){nameBox.Focus();return;}if(d.layouts.ContainsKey(id)&&!Confirm("Kayıtlı düzen güncellensin mi?"))return;d.layouts[id]=Snapshot(d);Save();PaintEditor();},true),T("   Düzen seç",12,soft),chooser);
  var pane=Col(header,Txt("Ekle   ·   Tıkla veya Dock’a sürükle",13,ice),scroll,LineH(),sliders,styles,presets);
  pane.Width=804;var frame=Glass(pane,22,16,"#FF252B3C","#FF10121B");frame.LayoutTransform=new ScaleTransform(Math.Min(1,area.Width/862),Math.Min(1,area.Width/862));editor.Content=frame;
  if(editor.IsVisible){editor.UpdateLayout();LocateEditor();}
 }
}