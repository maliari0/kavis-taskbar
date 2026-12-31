using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Collections.Generic;
using D=Windows.ApplicationModel.DataTransfer;
// Win + V. Windows'un kendi pano geçmişini Kavis görünümünde gösterir. Kavis kopyalananları ayrıca saklamaz.
partial class Kavis {
 class CopyItem{public D.ClipboardHistoryItem item;public string text="",match="";public ImageSource image;public DateTime at;public Border row;}
 Window clips;TextBox clipQuery;StackPanel clipList;ScrollViewer clipScroll;
 readonly List<CopyItem> clipAll=new List<CopyItem>();List<CopyItem> clipShown=new List<CopyItem>();
 int clipPick,clipLoad;IntPtr clipBefore;string clipState="";
 void ClipPanel(){
  if(clips!=null&&clips.IsVisible){clips.Hide();return;}
  CloseStages(false);AimAtCursor();
  if(finder!=null&&finder.IsVisible)finder.Hide();if(board!=null&&board.IsVisible)board.Hide();if(player!=null&&player.IsVisible)player.Hide();if(open)Fold();ClosePreview();
  clipBefore=GetForegroundWindow();if(clips==null)BuildClips();
  clipAll.Clear();clipState="Yükleniyor…";clipPick=0;clipQuery.Clear();PaintClips();
  clips.Show();clips.UpdateLayout();clips.Left=area.Left+Math.Round((area.Width-clips.ActualWidth)/2);clips.Top=area.Top+Math.Max(4,(area.Height-clips.ActualHeight)*.4);
  if(!testing)BringFront(new WindowInteropHelper(clips).Handle);clips.Activate();clipQuery.Focus();if(!testing)LoadClips();
 }
 void BuildClips(){
  var w=clips=new Window();StyleWindow(w);w.Title="Kavis Pano";w.Background=null;
  var top=new Grid{Margin=new Thickness(10,4,10,5)};
  var icon=Symbol("\uE77F",20,"#97C6FF");icon.HorizontalAlignment=HorizontalAlignment.Left;top.Children.Add(icon);
  var hint=T("Kopyaladıklarında ara",16,"#9397A9");hint.Margin=new Thickness(38,0,0,0);top.Children.Add(hint);
  clipQuery=new TextBox{FontSize=16,Foreground=Brushes.White,CaretBrush=B(accent),Background=Brushes.Transparent,BorderThickness=new Thickness(0),VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(0),Height=38,Margin=new Thickness(38,0,60,0)};
  clipQuery.TextChanged+=delegate{hint.Visibility=clipQuery.Text==""?Visibility.Visible:Visibility.Hidden;clipPick=0;PaintClips();};top.Children.Add(clipQuery);
  var esc=Tap(T("Esc",12,muted),w.Hide,"Kapat","#20FFFFFF",8,4);esc.HorizontalAlignment=HorizontalAlignment.Right;top.Children.Add(esc);
  clipList=new StackPanel();clipScroll=new ScrollViewer{Content=clipList,Height=Math.Min(420,Math.Max(150,area.Height-300)),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};SlimScroll(clipScroll);
  var bottom=T("↵   Yapıştır       Ctrl + ↵   Yalnızca kopyala       Delete   Sil",12,muted);
  var content=Col(top,new Border{Height=1,Margin=new Thickness(5,3,5,6),Background=B("#20FFFFFF")},clipScroll,bottom);content.Width=Math.Min(520,area.Width-62);
  var frame=Glass(content,24,14,"#FA252635","#FC101117");frame.Background=Fade("#FC262A38","#FC111219",68);w.Content=frame;
  ManagePanel(w);w.Closing+=(o,e)=>{if(!closing&&w!=releasing){e.Cancel=true;w.Hide();}};
  w.Deactivated+=delegate{if(!testing&&!closing&&w.IsVisible)w.Hide();};
  // Kopyalananlar panel kapalıyken bellekte tutulmaz.
  w.IsVisibleChanged+=delegate{if(!w.IsVisible){clipLoad++;clipAll.Clear();clipShown.Clear();clipList.Children.Clear();}};
  w.PreviewKeyDown+=(o,e)=>{if(ClipKey(e.Key,Keyboard.Modifiers))e.Handled=true;};
 }
 bool ClipKey(Key key,ModifierKeys mods){
  if(key==Key.Escape){clips.Hide();ClipBack();return true;}
  if(key==Key.Down||key==Key.Up||key==Key.PageDown||key==Key.PageUp){PickClip(clipPick+(key==Key.Down?1:key==Key.Up?-1:key==Key.PageDown?5:-5),true);return true;}
  if(key==Key.Enter){if(clipPick<clipShown.Count)Safe(()=>UseClip(clipShown[clipPick],(mods&ModifierKeys.Control)==0));return true;}
  if(key==Key.Delete&&clipQuery.CaretIndex==clipQuery.Text.Length&&clipQuery.SelectionLength==0){if(clipPick<clipShown.Count)Safe(()=>DropClip(clipShown[clipPick]));return true;}
  return false;
 }
 // Windows, pano geçmişini yalnızca öndeki pencereye verir.
 async void LoadClips(){
  int ticket=++clipLoad;
  try{
   for(int i=0;i<20&&GetForegroundWindow()!=new WindowInteropHelper(clips).Handle;i++){await Task.Delay(25);if(ticket!=clipLoad)return;}
   if(!D.Clipboard.IsHistoryEnabled()){clipState="off";PaintClips();return;}
   var ask=D.Clipboard.GetHistoryItemsAsync();await AwaitOp(ask);if(ticket!=clipLoad)return;
   var got=ask.GetResults();
   if(got.Status!=D.ClipboardHistoryItemsResultStatus.Success){clipState=got.Status==D.ClipboardHistoryItemsResultStatus.ClipboardHistoryDisabled?"off":"Windows pano geçmişini vermedi. Paneli kapatıp yeniden aç.";PaintClips();return;}
   foreach(var item in got.Items){
    var c=new CopyItem{item=item,at=item.Timestamp.LocalDateTime};
    try{
     if(item.Content.Contains(D.StandardDataFormats.Text)){var t=item.Content.GetTextAsync();await AwaitOp(t);SetClipText(c,t.GetResults());}
     else if(item.Content.Contains(D.StandardDataFormats.Bitmap)){c.image=await ClipImage(item.Content);c.text="Resim";c.match="resim";}
     else continue;
    }catch(Exception e){Fault(e);continue;}
    if(ticket!=clipLoad)return;clipAll.Add(c);if(clipAll.Count==8)PaintClips();
   }
   clipState="";PaintClips();
  }catch(Exception e){Fault(e);if(ticket==clipLoad){clipState="Pano geçmişi okunamadı.";PaintClips();}}
 }
 static void SetClipText(CopyItem c,string s){
  s=s??"";c.match=Simple(s.Length>20000?s.Substring(0,20000):s);s=s.Trim();
  var lines=s.Split('\n').Select(x=>x.Trim()).Where(x=>x!="").Take(3);s=String.Join("\n",lines);c.text=s.Length>260?s.Substring(0,260)+"…":s==""?"(boşluk)":s;
 }
 static async Task<ImageSource> ClipImage(D.DataPackageView view){
  var ask=view.GetBitmapAsync();await AwaitOp(ask);var opened=ask.GetResults().OpenReadAsync();await AwaitOp(opened);
  using(var stream=opened.GetResults())using(var reader=new Windows.Storage.Streams.DataReader(stream)){
   var load=reader.LoadAsync((uint)stream.Size);await AwaitOp(load);var bytes=new byte[load.GetResults()];reader.ReadBytes(bytes);
   using(var ms=new MemoryStream(bytes)){var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.DecodePixelHeight=110;img.StreamSource=ms;img.EndInit();img.Freeze();return img;}
  }
 }
 static string ClipAge(DateTime at,DateTime now){
  var t=now-at;return t.TotalMinutes<1?"şimdi":t.TotalHours<1?(int)t.TotalMinutes+" dk":at.Date==now.Date?at.ToString("HH:mm"):at.ToString("d MMM",tr);
 }
 void PaintClips(){
  if(clipList==null)return;
  string term=Simple(clipQuery.Text);clipShown=clipAll.Where(c=>term==""||c.match.Contains(term)).ToList();clipList.Children.Clear();
  if(clipShown.Count==0){
   if(clipState=="off"){
    var why=T("Windows pano geçmişi kapalı. Açınca bundan sonra kopyaladıkların burada görünür.",14,muted);why.TextWrapping=TextWrapping.Wrap;why.Margin=new Thickness(18,28,18,12);clipList.Children.Add(why);
    var go=Btn("Pano ayarlarını aç",()=>{clips.Hide();Run("ms-settings:clipboard");},true);go.HorizontalAlignment=HorizontalAlignment.Center;clipList.Children.Add(go);
   }else{var none=T(clipState!=""?clipState:term!=""?"Sonuç bulunamadı":"Henüz bir şey kopyalanmadı",15,muted);none.Margin=new Thickness(18,28,10,10);clipList.Children.Add(none);}
   return;
  }
  for(int i=0;i<clipShown.Count;i++){
   var c=clipShown[i];int n=i;var line=new Grid();
   if(c.image!=null)line.Children.Add(new Image{Source=c.image,MaxHeight=84,MaxWidth=360,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(6,4,0,4)});
   else{var t=T(c.text,13.5);t.TextWrapping=TextWrapping.Wrap;t.MaxHeight=60;t.FontWeight=FontWeights.Normal;t.HorizontalAlignment=HorizontalAlignment.Left;t.Margin=new Thickness(6,3,62,3);line.Children.Add(t);}
   var age=T(ClipAge(c.at,DateTime.Now),11,muted);age.HorizontalAlignment=HorizontalAlignment.Right;age.VerticalAlignment=VerticalAlignment.Top;line.Children.Add(age);
   c.row=new Border{Child=line,CornerRadius=new CornerRadius(11),Padding=new Thickness(6),Margin=new Thickness(2,1,8,1),Background=Brushes.Transparent,Cursor=Cursors.Hand};
   System.Windows.Automation.AutomationProperties.SetName(c.row,c.text);
   c.row.MouseMove+=delegate{if(clipPick!=n)PickClip(n,false);};c.row.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Safe(()=>UseClip(c,true));};
   clipList.Children.Add(c.row);
  }
  PickClip(clipPick,false);
 }
 void PickClip(int n,bool scroll){
  if(clipShown.Count==0){clipPick=0;return;}
  if(clipPick<clipShown.Count&&clipShown[clipPick].row!=null)clipShown[clipPick].row.Background=Brushes.Transparent;
  clipPick=Math.Max(0,Math.Min(clipShown.Count-1,n));var row=clipShown[clipPick].row;row.Background=Fade("#4E6492DE","#303E659B",0);if(scroll)row.BringIntoView();
 }
 void ClipBack(){if(!testing&&clipBefore!=IntPtr.Zero&&IsWindow(clipBefore)&&!IsIconic(clipBefore))BringFront(clipBefore);}
 async void UseClip(CopyItem c,bool paste){
  try{
   if(!testing&&D.Clipboard.SetHistoryItemAsContent(c.item)!=D.SetHistoryItemAsContentStatus.Success){clipState="";clipAll.Remove(c);PaintClips();return;}
   var to=clipBefore;clips.Hide();ClipBack();if(!paste||testing||to==IntPtr.Zero)return;
   // Yanlış yere yapıştırmamak için önceki pencerenin öne gelmesi beklenir.
   for(int i=0;i<24&&GetForegroundWindow()!=to;i++)await Task.Delay(25);
   if(GetForegroundWindow()!=to||new[]{16,17,18,91,92}.Any(k=>GetAsyncKeyState(k)<0))return;
   await Task.Delay(40);
   SendInput(4,new[]{new Input{type=1,vk=17},new Input{type=1,vk=0x56},new Input{type=1,vk=0x56,flags=2},new Input{type=1,vk=17,flags=2}},40);
  }catch(Exception e){Fault(e);}
 }
 void DropClip(CopyItem c){
  if(!testing&&!D.Clipboard.DeleteItemFromHistory(c.item))return;
  clipAll.Remove(c);PaintClips();
 }
 void ClipChecks(){
  ClipPanel();Check(clips.IsVisible&&clipQuery.IsVisible,"clipboard panel opens");
  foreach(var s in new[]{"Merhaba dünya","  https://ornek.test/sayfa  ","bir\n\n iki\nüç\ndört"}){var c=new CopyItem{at=DateTime.Now};SetClipText(c,s);clipAll.Add(c);}clipState="";PaintClips();
  Check(clipShown.Count==3&&clipShown[2].text=="bir\niki\nüç"&&clipPick==0,"copied texts are listed, newest first");
  ClipKey(Key.Down,ModifierKeys.None);ClipKey(Key.Down,ModifierKeys.None);ClipKey(Key.Down,ModifierKeys.None);Check(clipPick==2,"arrows stay inside the clipboard list");
  clipQuery.Text="DUNYA";Check(clipShown.Count==1&&clipShown[0].text=="Merhaba dünya","clipboard search ignores accents");
  clipQuery.Text="yok böyle";Check(clipShown.Count==0&&clipList.Children.Count==1,"empty clipboard search has a message");ClipKey(Key.Enter,ModifierKeys.None);Check(clips.IsVisible,"enter without a result does nothing");
  clipQuery.Text="";ClipKey(Key.Delete,ModifierKeys.None);Check(clipAll.Count==2,"delete removes the selected copy");
  ClipKey(Key.Enter,ModifierKeys.None);Check(!clips.IsVisible&&clipAll.Count==0,"choosing a copy closes the panel and forgets the list");
  ClipPanel();clipState="off";PaintClips();Check(clipList.Children.Count==2,"turned off history offers the Windows setting");ClipPanel();Check(!clips.IsVisible,"second press closes the clipboard");
  var long1=new CopyItem();SetClipText(long1,new string('a',5000));Check(long1.text.Length==261,"long copies are shortened on screen only");
  var now=new DateTime(2026,1,2,15,0,0);Check(ClipAge(now,now)=="şimdi"&&ClipAge(now.AddMinutes(-5),now)=="5 dk"&&ClipAge(now.AddHours(-3),now)=="12:00","age of a copy");
 }
}
