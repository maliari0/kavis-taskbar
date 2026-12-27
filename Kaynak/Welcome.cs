using System;
using System.IO;
using System.Windows;
using System.Linq;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
partial class Kavis {
 Window welcome;
 void SetSafeDefaults(){
  StopRev();if(d.revolver!=null)d.revolver.enabled=false;
  d.winMenu=d.replace=d.findFiles=d.allDisks=d.native=d.banners=d.recent=d.onlineLrc=d.btHud=false;
  d.dock=true;
 }
 void Boot(){
  if(tray!=null)tray.ContextMenuStrip.Enabled=true;InitShell();Dock();StartPulse();
  if(!testing){BeginDesktop();BindRev();IndexLocal();foreach(var placement in d.widgets.ToArray())if(placement!=null)Widget(placement.type,placement);if(d.rememberLights){lights=true;UpdateLights();}NotchStart();if(d.native)EnableNative(true);}
 }
 void Welcome(){
  var w=new Window();StyleWindow(w);welcome=w;w.ShowInTaskbar=true;w.Title="Kavis • Hoş geldin";
  var intro=Col(Txt("KAVİS    /    1.4.3",12,ice,true),Txt("Masaüstünü kendin seç",26,white,true),Txt("Tüm seçenekler isteğe bağlı. Daha sonra Ayarlar’dan değiştirebilirsin.",13,soft));
  var rows=new StackPanel{Margin=new Thickness(0,15,0,16)};
  var checks=new List<bool>();
  Action<string,string> ask=(title,sub)=>{
   int index=checks.Count;checks.Add(false);
   var dot=new Border{Width=16,Height=16,CornerRadius=new CornerRadius(10),Background=Brushes.White,HorizontalAlignment=HorizontalAlignment.Left};
   var toggle=new Border{Width=38,Height=22,CornerRadius=new CornerRadius(14),Background=B("#474A55"),Padding=new Thickness(3),Child=dot};
   Action flip=()=>{bool on=checks[index]=!checks[index];toggle.Background=B(on?"#669BFA":"#474A55");dot.HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left;};
   var r=Setting(title,sub,toggle);r.Cursor=System.Windows.Input.Cursors.Hand;r.Focusable=true;r.MouseLeftButtonUp+=(o,e)=>{flip();e.Handled=true;};
   r.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Space){flip();e.Handled=true;}};
   var box=Glass(r,13,0,"#283046","#1B2032");box.Margin=new Thickness(0,3,0,3);rows.Children.Add(box);
  };
  ask("Windows görev çubuğunu gizle","Birincil ekranda Kavis’i kullan. Çıkışta önceki görünüm geri yüklenir.");
  ask("Windows tuşuyla uygulamaları aç","Tek başına Windows tuşunu algılar. Yazılan metni kaydetmez.");
  ask("Sabit disklerde dosya ara","Yerel dizinde dosya adlarını ve yollarını tutar. İçerikler taranmaz.");
  ask("Windows bildirimlerine erişim iste","Windows izin verirse yeni bildirimleri gösterir. Mesaj metni gizlidir.");
  ask("Çevrimiçi şarkı sözlerini ara","Parça ve sanatçı adını LRCLIB’e gönderir.");
  ask("Oturum açınca Kavis’i başlat","Geçerli kullanıcı için bu Kavis.exe dosyasını açar.");
  var shortcut=new ComboBox{Width=171,ItemsSource=new[]{"Alt + Space","Ctrl + Alt + Space","Ctrl + Shift + K","Ctrl + Space","Kapalı"},SelectedIndex=1};
  rows.Children.Add(Setting("Arama kısayolu","Ayarlar’dan değiştirebilirsin.",shortcut));
  Action<bool> finish=accept=>{
   int pick=shortcut.SelectedIndex;d.shortcut=pick!=4;d.mods=new uint[]{1,3,6,2,2}[pick];d.vk=pick==2?75u:32u;
   if(testing)return;
   d.replace=accept&&checks[0];d.strict=true;
   d.winMenu=accept&&checks[1];d.findFiles=d.allDisks=accept&&checks[2];
   d.native=accept&&checks[3];d.onlineLrc=accept&&checks[4];
   if(accept&&checks[5])Startup(true);
   d.setup=true;Save();Boot();w.Close();welcome=null;
  };
  var p=Col(intro,rows,Split(Btn("İzin vermeden devam et",()=>finish(false),false,224),Btn("Seçimlerimle başla",()=>finish(true),true)));
  p.Width=522;p.LayoutTransform=new ScaleTransform(Math.Min(1,area.Height/820),Math.Min(1,area.Height/820));
  w.Content=Glass(p,26,24,"#222942","#10131D");w.WindowStartupLocation=WindowStartupLocation.CenterScreen;
  w.Closed+=delegate{if(!d.setup&&!testing&&!closing)Close();};w.Show();w.Activate();
 }
 const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 bool OnLogin(){
  try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(runKey))return k!=null&&k.GetValue("Kavis")!=null;}catch{return false;}
 }
 void Startup(bool on){
  if(testing)return;
  try{using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(runKey)){
   if(on)k.SetValue("Kavis","\""+System.Windows.Forms.Application.ExecutablePath+"\"");else k.DeleteValue("Kavis",false);
  }}catch{MessageBox.Show("Otomatik başlangıç değiştirilemedi.","Kavis");}
 }
 void Revoke(){
  if(testing||MessageBox.Show("Kavis izinlerini ve yerel dosya dizinini sıfırla?","Kavis",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  SetSafeDefaults();Startup(false);StopAlerts();RefreshCatalog();index.Clear();IndexLocal();SyncLyrics(true);Save();Dock();PaintPrefs();
 }
 bool overflowWasVisible;
 bool OverflowVisible(){
  foreach(string cls in new[]{"NotifyIconOverflowWindow","TopLevelWindowForOverflowXamlIsland"}){
   var h=FindWindow(cls,null);int cloak;
   if(h!=IntPtr.Zero&&IsWindowVisible(h)&&(DwmGetWindowAttribute(h,14,out cloak,4)!=0||cloak==0))return true;
  }
  return false;
 }
 void PollOverflow(){
  if(trayUntil==DateTime.MinValue)return;
  if(OverflowVisible()){overflowWasVisible=true;return;}
  if(overflowWasVisible){
   overflowWasVisible=false;trayUntil=DateTime.UtcNow;
   if(!Peeking){trayUntil=DateTime.MinValue;VerifyTray();PositionDock();}
  }
 }
 DateTime trayUntil;
 bool Peeking{get{
  if(trayUntil==DateTime.MinValue)return false;
  if(DateTime.UtcNow<trayUntil)return true;
  R r;var pt=System.Windows.Forms.Cursor.Position;var bar=FindWindow("Shell_TrayWnd",null);
  if(IsWindowVisible(bar)&&GetWindowRect(bar,out r)&&pt.X>=r.l&&pt.X<r.r&&pt.Y>=r.t&&pt.Y<r.b){trayUntil=DateTime.UtcNow.AddSeconds(1);return true;}
  return false;
 }}
 async void TrayAccess(){
  if(testing)return;
  if(Peeking){trayUntil=DateTime.MinValue;VerifyTray();PositionDock();return;}
  overflowWasVisible=false;trayUntil=DateTime.UtcNow.AddSeconds(14);ClosePreview();
  var h=FindWindow("Shell_TrayWnd",null);if(h==IntPtr.Zero){trayUntil=DateTime.MinValue;return;}
  if(ownedTray==h)ShowWindowAsync(h,4);
  if(dock!=null)PositionDock();
  await Task.Delay(250);if(closing||!Peeking)return;
  bool opened=await Task.Run(()=>{
   try{
    var host=AutomationElement.FromHandle(h);
    var match=host.FindFirst(TreeScope.Descendants,new OrCondition(
     
     new PropertyCondition(AutomationElement.ClassNameProperty,"SystemTray.ChevronIconView"),
     new PropertyCondition(AutomationElement.AutomationIdProperty,"SystemTrayChevron")));
    if(match!=null&&(match.Current.ClassName.IndexOf("Chevron",StringComparison.OrdinalIgnoreCase)>=0||match.Current.AutomationId=="SystemTrayChevron")){
     object obj;if(match.TryGetCurrentPattern(InvokePattern.Pattern,out obj)){((InvokePattern)obj).Invoke();return true;}
    }
   }catch{}
   return false;
  });
  if(!opened&&!closing&&Peeking&&(!d.strict||!d.replace)){MediaKeyTray();}
 }
 void MediaKeyTray(){
  // Windows' own tray focus shortcut.
  keybd_event(91,0,0,UIntPtr.Zero);keybd_event(66,0,0,UIntPtr.Zero);keybd_event(66,0,2,UIntPtr.Zero);keybd_event(91,0,2,UIntPtr.Zero);
 }
 void CloseExtras(){
  EndNotch();AudioOff();CloseRims();if(shade!=null)shade.Close();
 }
}
