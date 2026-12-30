using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using System.IO;

partial class Kavis {
 UserNotificationListener listener;
 string notifyStatus="Windows erişimi kapalı";
 bool checkingAlerts,primed;
 HashSet<uint> seen=new HashSet<uint>();
 HashSet<string> shownBanners=new HashSet<string>();
 Window banner;
 DispatcherTimer dismissal;
 int notifyVersion,reconnects;
 DateTime retryAlerts;
 void ToggleMessagePrivacy(){
  d.showText=!d.showText;ClearInbox();
  // Keep only opaque UI identities so a privacy change cannot replay a toast.
 }

 void AlertStatus(string message){
  if(notifyStatus==message)return;
  notifyStatus=message;if(prefs!=null&&prefs.IsVisible&&section==4)PaintPrefs();
 }
 readonly List<Notice> inbox=new List<Notice>();
 void ClearInbox(){ResetCrownEvents();
  inbox.Clear();HideBanner();
  if(prefs!=null&&prefs.IsVisible&&section==4)PaintPrefs();
 }
 void InboxPanel(){
  if(!d.sessionHistory||inbox.Count==0)return;
  Heading("Bu oturumdaki bildirimler");
  var rows=new List<UIElement>();
  foreach(var n in inbox)
   rows.Add(Setting(n.app,n.body,Choice(n.time+"   ↗",false,()=>OpenNotice(n))));
  rows.Add(Setting("Yalnızca Kavis listesini temizle","",Choice("Temizle",false,ClearInbox)));
  Card(rows.ToArray());
 }
 void Receive(Notice n){if(shooting)return;
  if(d.quiet||hiddenFull||closing)return;
  if(AlertMode(n.app)==3)return;if(d.sessionHistory){
   var item=new Notice{id=n.id,toast=n.toast,app=n.app,body=d.showText&&!String.IsNullOrWhiteSpace(n.body)?n.body:"Yeni bildirim",time=Clock()};
   if(item.body.Length>220)item.body=item.body.Substring(0,218)+"…";
   inbox.Insert(0,item);
   if(inbox.Count>8)inbox.RemoveAt(8);
   if(prefs!=null&&prefs.IsVisible&&section==4)PaintPrefs();
  }
  RouteNotice(n);
 }
 void StopAlerts(){ResetCrownEvents();
  notifyVersion++;retryAlerts=DateTime.MinValue;reconnects=0;seen.Clear();shownBanners.Clear();primed=false;listener=null;inbox.Clear();
  HideBanner();notifyStatus="Windows erişimi kapalı";
 }
 async void EnableNative(bool ask){
  StopAlerts();int id=notifyVersion;
  try{
   var l=UserNotificationListener.Current;
   var access=l.GetAccessStatus();
   if(ask&&access!=UserNotificationListenerAccessStatus.Allowed){
    var req=l.RequestAccessAsync();
    while(req.Status==Windows.Foundation.AsyncStatus.Started){await Task.Delay(120);if(id!=notifyVersion||closing)return;}
    access=req.GetResults();
   }
   if(id!=notifyVersion||closing)return;
   if(access==UserNotificationListenerAccessStatus.Allowed){
    listener=l;d.native=true;d.banners=false;notifyStatus="Windows erişimi açık";
   }else{d.native=false;notifyStatus="Windows izin vermedi. “Görünen bildirimleri yansıt” seçeneğini deneyebilirsin.";}
  }catch{d.native=false;notifyStatus="Windows bildirim erişimi kullanılamıyor. “Görünen bildirimleri yansıt” seçeneğini deneyebilirsin.";}
  if(!testing)Save();if(prefs!=null&&prefs.IsVisible&&section==4)PaintPrefs();
 }
 class Notice {public string app,body,time,id,identity;public AutomationElement toast;}
 // Only inspect visible toast containers in the Windows shell after explicit opt-in.
 static List<Notice> ReadVisibleToasts(bool content){
  var list=new List<Notice>();var hosts=new List<IntPtr>();
  EnumWindows((h,unused)=>{
   try{
    if(!IsWindowVisible(h))return true;
    string c=ClassOf(h);
    if(c!="Windows.UI.Core.CoreWindow"&&c!="Xaml_WindowedPopupClass"&&c!="Windows.UI.Composition.DesktopWindowContentBridge"&&c!="Microsoft.UI.Content.PopupWindowSiteBridge")return true;
    int pid;GetWindowThreadProcessId(h,out pid);string name=KeyOf(ImagePath(pid));
    if(name!="shellexperiencehost"&&name!="shellhost")return true;
    int cloak;if(DwmGetWindowAttribute(h,14,out cloak,4)==0&&cloak!=0)return true;
    hosts.Add(h);
   }catch{}return true;
  },IntPtr.Zero);
  foreach(var h in hosts.Take(6)){
   try{
    var container=AutomationElement.FromHandle(h);
    var rule=new OrCondition(new PropertyCondition(AutomationElement.ClassNameProperty,"ToastView"),
     new PropertyCondition(AutomationElement.AutomationIdProperty,"ToastView"),
     new PropertyCondition(AutomationElement.AutomationIdProperty,"ToastContent"),
     new PropertyCondition(AutomationElement.ClassNameProperty,"ToastContentPresenter"));
    var toast=container.FindFirst(TreeScope.Subtree,rule);
    if(toast==null||toast.Current.IsOffscreen)continue;
    var texts=toast.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));
    string app="Windows";var lines=new List<string>();
    foreach(AutomationElement t in texts){
     string key=t.Current.AutomationId??"";
     if(key.IndexOf("AppName",StringComparison.OrdinalIgnoreCase)>=0||key.IndexOf("Attribution",StringComparison.OrdinalIgnoreCase)>=0){if(!String.IsNullOrWhiteSpace(t.Current.Name))app=t.Current.Name;}
     else if(content&&!String.IsNullOrWhiteSpace(t.Current.Name))lines.Add(t.Current.Name);
    }
    string identity=h.ToString();
    try{identity+=":"+String.Join(".",toast.GetRuntimeId());}catch{}
    list.Add(new Notice{toast=toast,identity=identity,app=app,body=String.Join("  ·  ",lines.Distinct().Take(2))});
   }catch{}
  }
  return list;
 }
 async void PollAlerts(){
  if(testing||closing||checkingAlerts||DateTime.UtcNow<retryAlerts||(!d.native&&!d.banners))return;
  int id=notifyVersion;checkingAlerts=true;
  try{
   if(d.native){
    if(listener==null){
     var current=UserNotificationListener.Current;
     if(current.GetAccessStatus()!=UserNotificationListenerAccessStatus.Allowed){
      d.native=false;dirty=true;AlertStatus("Windows erişimi kapalı. Görünen bildirimleri yansıt seçeneğini deneyebilirsin.");return;
     }
     listener=current;
    }
    var request=listener.GetNotificationsAsync(NotificationKinds.Toast);await AwaitOp(request);
    if(id!=notifyVersion||closing)return;
    var feed=request.GetResults().OrderBy(n=>n.CreationTime).ToArray();
    reconnects=0;AlertStatus("Windows erişimi açık");
    var cutoff=DateTimeOffset.Now.AddSeconds(-12);
    var fresh=feed.Where(n=>!seen.Contains(n.Id)&&n.CreationTime>cutoff).ToArray();
    seen=new HashSet<uint>(feed.Select(n=>n.Id));
    if(primed)foreach(var next in fresh){try{
     string body="";
     if(d.showText){
      var binding=next.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
      if(binding!=null)body=String.Join("  ·  ",binding.GetTextElements().Select(e=>e.Text).Take(2));
     }
     Receive(new Notice{id=next.AppInfo.AppUserModelId,app=next.AppInfo.DisplayInfo.DisplayName,body=body});
    }catch(Exception ex){Fault(ex);}}
    primed=true;
   }else if(d.banners){
    bool text=d.showText;
    var update=await Task.Run(()=>ReadVisibleToasts(text));
    if(id!=notifyVersion||closing||text!=d.showText)return;
    var fresh=update.Where(x=>!shownBanners.Contains(x.app+"\t"+x.identity)).ToList();
    shownBanners=new HashSet<string>(update.Select(x=>x.app+"\t"+x.identity));
    reconnects=0;AlertStatus("Görünen bildirimleri yansıtma açık");
    foreach(var next in fresh)Receive(next);
   }
  }catch{if(id==notifyVersion&&!closing){
   listener=null;reconnects=Math.Min(5,reconnects+1);retryAlerts=DateTime.UtcNow.AddSeconds(1<<reconnects);
   AlertStatus("Bildirim bağlantısı kesildi. Yeniden deneniyor.");
  }}
  finally{checkingAlerts=false;}
 }
 void HideBanner(){
  if(dismissal!=null)dismissal.Stop();if(banner!=null){banner.Close();banner=null;}
 }
 void Banner(string source,string message,bool test,Action click=null){if(shooting)return;
  if(!test&&(d.quiet||hiddenFull||closing))return;
  HideBanner();var w=new Window();banner=w;StyleWindow(w);w.ShowActivated=false;Inactive(w);
  string body=d.showText&&!String.IsNullOrWhiteSpace(message)?message.Replace('\n',' ').Replace('\r',' '):"Yeni bildirim";
  var name=T(source,13,AppColor(source));name.MaxWidth=147;
  var line=T(body,13);line.MaxWidth=Math.Max(120,Math.Min(420,mainArea.Width-285));
  var frame=Glass(Row(Symbol("\uEA8F",16,accent),name,line,Circle("\uE711",HideBanner,"Kapat",23,"#1AFFFFFF",10)),18,8,"#FF202331","#FF0D0E13");
  frame.Cursor=System.Windows.Input.Cursors.Hand;frame.CornerRadius=new CornerRadius(28);frame.Margin=new Thickness(0);
  frame.MouseLeftButtonUp+=delegate{HideBanner();if(click!=null)click();};
  w.Content=frame;w.Top=lights?Math.Round(45*d.lightScale/100d)+8:10;w.SizeChanged+=delegate{w.Left=Math.Round((mainArea.Width-w.ActualWidth)/2);};
  w.Show();w.UpdateLayout();if(d.motion&&!testing){frame.BeginAnimation(OpacityProperty,new DoubleAnimation(.1,1,TimeSpan.FromMilliseconds(165)));var lift=new TranslateTransform();frame.RenderTransform=lift;lift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-14,0,TimeSpan.FromMilliseconds(240)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});}
  dismissal=new DispatcherTimer{Interval=TimeSpan.FromSeconds(Math.Max(1,d.seconds))};dismissal.Tick+=delegate{HideBanner();};dismissal.Start();
 }
}
