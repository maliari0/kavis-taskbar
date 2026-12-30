using System;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows;
partial class Kavis {
 int AlertMode(string app){int v;return d.alertModes.TryGetValue(Simple(app).Contains("premiere")?"premierepro":Simple(app),out v)?v:d.notifyMode;}
 readonly System.Collections.Generic.Dictionary<string,string> iconColors=new System.Collections.Generic.Dictionary<string,string>();
 string AppColor(string app,string appId=null){
  string key=Simple(app),v;if(key.Contains("premiere"))key="premierepro";if(d.alertColors.TryGetValue(key,out v))return v;
  if(iconColors.TryGetValue(key,out v))return v;
  try{
   var match=index.FirstOrDefault(x=>x.kind==1&&(x.match==key||(!string.IsNullOrEmpty(appId)&&x.path==appId)));
   var target=groups.FirstOrDefault(g=>Simple(g.key)==key||Simple(g.label)==key);
   string path=match!=null?match.path:target!=null?target.path:appId;
   if(!String.IsNullOrEmpty(path)){
    var img=SystemIcon(path) as System.Windows.Media.Imaging.BitmapSource;
    if(img!=null){if(iconColors.Count>=32)iconColors.Clear();return iconColors[key]=Vivid(img);}
   }
  }catch{}
  if(key.Contains("whatsapp"))return "#25D366";
  if(key.Contains("instagram"))return "#F13784";
  if(key.Contains("premiere"))return "#9999FF";
  if(key.Contains("discord"))return "#6674FF";
  if(key.Contains("telegram"))return "#24A1DE";
  if(key.Contains("spotify"))return "#1ED760";
  if(key.Contains("youtube"))return "#FF354B";
  return d.color;
 }
 void OpenNotice(Notice n){
  if(testing)return;
  try{object action;
   if(n.toast!=null&&!n.toast.Current.IsOffscreen&&n.toast.TryGetCurrentPattern(InvokePattern.Pattern,out action)){((InvokePattern)action).Invoke();return;}
  }catch{}
  string key=Simple(n.app);
  try{
   var w=Scan().FirstOrDefault(x=>Simple(x.key)==key);
   if(w!=null){SwitchTo(w.h,false);return;}
   if(!String.IsNullOrEmpty(n.id)&&n.id.Contains("!")){ActivatePackage(n.id);return;}
   var app=index.FirstOrDefault(x=>x.kind==1&&x.match==key);
   if(app!=null){app.act();return;}
  }catch{}
  byte code=65;
  try{if(int.Parse((string)Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuild","0"))>=22000)code=78;}catch{}
  keybd_event(91,0,0,UIntPtr.Zero);keybd_event(code,0,0,UIntPtr.Zero);keybd_event(code,0,2,UIntPtr.Zero);keybd_event(91,0,2,UIntPtr.Zero);
 }
 readonly System.Collections.Generic.Dictionary<string,string> unread=new System.Collections.Generic.Dictionary<string,string>();
 void ReadBadge(Group g){if(unread.Remove(g.key))BadgeAll(g.key);}
 void BadgeAll(string key){Each(()=>{foreach(var g in groups)if(g.key==key)Badge(g);});}
 void Badge(Group g){
  if(g.tile==null)return;var p=(Grid)g.tile.Child;
  if(p.Children.Count>2)p.Children.RemoveAt(2);
  string color;if(unread.TryGetValue(g.key,out color))p.Children.Add(new Border{Width=9,Height=9,CornerRadius=new CornerRadius(6),Background=B(color),VerticalAlignment=VerticalAlignment.Top,HorizontalAlignment=HorizontalAlignment.Right,IsHitTestVisible=false});
 }
 static string Vivid(System.Windows.Media.Imaging.BitmapSource src){
  var img=new System.Windows.Media.Imaging.FormatConvertedBitmap(src,System.Windows.Media.PixelFormats.Bgra32,null,0);
  var px=new byte[img.PixelWidth*img.PixelHeight*4];img.CopyPixels(px,img.PixelWidth*4,0);
  int best=-1,index=0;
  for(int i=0;i<px.Length;i+=4){
   int hi=Math.Max(px[i],Math.Max(px[i+1],px[i+2])),lo=Math.Min(px[i],Math.Min(px[i+1],px[i+2]));
   int score=(hi-lo)*px[i+3]*(256+hi);
   if(score>best){best=score;index=i;}
  }
  return best==0?Palette(src):String.Format("#{0:X2}{1:X2}{2:X2}",px[index+2],px[index+1],px[index]);
 }
 void TestNotice(string app){
  RouteNotice(new Notice{app=app,body="Örnek bildirim",id="preview"},true);
 }
 void RouteNotice(Notice n,bool preview=false){
  if(shooting||closing||d.quiet||hiddenFull)return;
  int mode=AlertMode(n.app);
  if(mode==3)return;
  if(!preview){
  var all=Views.SelectMany(v=>v.groups).ToList();var target=all.FirstOrDefault(x=>Simple(x.key)==Simple(n.app)||Simple(x.label)==Simple(n.app));
  if(target==null){var hit=index.FirstOrDefault(x=>x.kind==1&&(x.match==Simple(n.app)||!String.IsNullOrEmpty(n.id)&&n.id==x.path));if(hit!=null)target=all.FirstOrDefault(x=>x.path==hit.path||x.key==PinKey(hit.path));}
  if(target!=null&&mode!=3){unread[target.key]=AppColor(n.app,n.id);BadgeAll(target.key);}
  }
  bool edge=mode==0||mode==2;
  if(HasNotch&&nc.delivery!=1){
   HideBanner();QueueCrown(n,mode==0,edge);return;
  }
  if(edge)Signal(AppColor(n.app,n.id));
  if(mode==1||mode==2)Banner(n.app,n.body,preview,preview?null:(Action)(()=>OpenNotice(n)));
 }
 string[] notices={"Işık","Baloncuk","İkisi","Sessiz"};
 void AlertPrefs(){
  Heading("Bildirim ışığı");
  Card(SelectRow("Varsayılan","",d.notifyMode,new[]{0,1,2,3},notices,v=>d.notifyMode=v));
  foreach(var name in new[]{"WhatsApp","Instagram","Premiere Pro","Discord","Telegram"}.Concat(inbox.Select(x=>x.app)).Distinct().Take(12)){
   string app=name,key=Simple(app).Contains("premiere")?"premierepro":Simple(app);
   var mode=Choice(d.alertModes.ContainsKey(key)?notices[AlertMode(app)]+"  ▾":"Varsayılan  ▾",false,()=>{});
   var menu=new ContextMenu();MenuLook(menu);
   for(int m=0;m<=4;m++){int v=m;var item=new MenuItem{Header=T(m==4?"Varsayılan":notices[m],13)};item.Click+=delegate{Change(()=>{if(v==4)d.alertModes.Remove(key);else d.alertModes[key]=v;});};menu.Items.Add(item);}
   mode.MouseLeftButtonDown+=(o,e)=>{menu.PlacementTarget=mode;menu.IsOpen=true;e.Handled=true;};
   Card(Setting(app,"",Row(Circle("",()=>{using(var dlg=new System.Windows.Forms.ColorDialog()){if(dlg.ShowDialog()==System.Windows.Forms.DialogResult.OK)Change(()=>d.alertColors[key]="#"+(dlg.Color.ToArgb()&0xffffff).ToString("X6"));}},"Işık rengi",24,AppColor(app)),mode,Choice("Dene",false,()=>TestNotice(app)))));
  }
 }
}
