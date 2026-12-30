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
 int notchTab;
 DispatcherTimer demoEnd,repaintNotch;
 string[] lastSkin=new string[2],skinName={"Benim çentiğim","Benim halkam"};
 string[] styleFields="style size gap speed opacity color animation glow wedge magnet neighbors chain".Split(' ');
 string SnapshotSkin(int k){
  if(k==0)return json.Serialize(nc);
  return json.Serialize(styleFields.ToDictionary(x=>x,x=>typeof(RevOptions).GetField(x).GetValue(rev)));
 }
 void UseSkin(int k,string s,bool undo=false){
  if(String.IsNullOrEmpty(s))return;
  string old=SnapshotSkin(k);
  if(k==0){
   var skin=json.Deserialize<CrestConfig>(s);if(skin==null)return;
   if(!undo){skin.enabled=nc.enabled;skin.effects=nc.effects;skin.delivery=nc.delivery;skin.seconds=nc.seconds;
   skin.middle=nc.middle;skin.hover=nc.hover;skin.full=nc.full;skin.lowPower=nc.lowPower;skin.pace=nc.pace;
   skin.react=nc.react;skin.lit=nc.lit;skin.wave=nc.wave;
   skin.gain=nc.gain;skin.lowGain=nc.lowGain;skin.midGain=nc.midGain;skin.highGain=nc.highGain;}
   d.notch=skin;NotchStart();
  }
  else{var map=json.Deserialize<Dictionary<string,object>>(s);foreach(var x in styleFields)if(map.ContainsKey(x))typeof(RevOptions).GetField(x).SetValue(rev,map[x]);PrepareRev();}
  lastSkin[k]=old;Save();PaintPrefs();
 }
 void StylesPanel(int k){
  if(d.notchPresets==null)d.notchPresets=new Dictionary<string,string>();
  var prefix=k+".";var names=d.notchPresets.Keys.Where(n=>n.StartsWith(prefix)).ToArray();
  Heading("Kayıtlı görünümler");
  var input=RevText(skinName[k],s=>skinName[k]=s,160);input.MaxLength=30;
  Card(Setting("Görünüm adı","Aynı adla kaydedersen güncellenir.",Row(input,Btn("Kaydet",()=>{
   var n=skinName[k].Trim();if(n.Length==0)return;d.notchPresets[prefix+n]=SnapshotSkin(k);Save();PaintPrefs();
  }),Btn("Geri al",()=>UseSkin(k,lastSkin[k],true)))));
  foreach(string name in names)Card(Setting(name.Substring(2),"",Row(Btn("Uygula",()=>UseSkin(k,d.notchPresets[name])),Btn("Sil",()=>{d.notchPresets.Remove(name);Save();PaintPrefs();}))));
 }
 void PeekCrown(bool notice){
  if(demoEnd!=null)demoEnd.Stop();
  if(notice){notchDemo=false;NotchStart();TestNotice("WhatsApp");return;}
  notchDemo=true;NotchStart();
  demoEnd=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
  demoEnd.Tick+=delegate{demoEnd.Stop();notchDemo=false;if(!closing)NotchStart();};demoEnd.Start();
 }
 void SetN(Action a){lastSkin[0]=SnapshotSkin(0);a();NotchStart();}
 Border NS(string label,int value,int min,int max,Action<int> set){
  DateTime last=DateTime.MinValue;
  return FineSlider(label,value,min,max,v=>{
   if((DateTime.UtcNow-last).TotalMilliseconds>420)lastSkin[0]=SnapshotSkin(0);
   last=DateTime.UtcNow;set(v);if(!HasNotch)return;
   if(notchTab==2||notchTab==3)return;
   if(notchTab==1&&label!="Yatay yayılma"&&label!="Dikey yayılma"){CrownFrame(true);return;}
   if(repaintNotch==null){repaintNotch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};repaintNotch.Tick+=delegate{repaintNotch.Stop();if(HasNotch)PaintNotch(false,true);};}
   if(!repaintNotch.IsEnabled)repaintNotch.Start();
  });
 }
 Border NB(string label,bool value,Action toggle){return CheckRow(label,"",value,()=>SetN(toggle));}
 Border NL(string label,string[] values,int id,Action<int> set){
  return Setting(label,"",RevList(values,id,v=>Change(()=>SetN(()=>set(v)))));
 }
 Border ColorN(string name,string value,Action<string> set){
  return Setting(name,value,Circle("",()=>{using(var pick=new F.ColorDialog()){pick.Color=System.Drawing.ColorTranslator.FromHtml(value);
   if(pick.ShowDialog(new PickerHost(prefs))==F.DialogResult.OK)Change(()=>SetN(()=>set("#"+(pick.Color.ToArgb()&0xffffff).ToString("X6"))));
  }},name,28,value));
 }
 void ApplyFeel(int p){
  nc.motion=p==0?28:p==1?48:75;nc.smoke=p==0?65:p==1?78:94;
  nc.particles=p==0?58:p==1?73:96;nc.dot=p==0?42:p==1?54:70;
  nc.reach=p==0?70:p==1?81:97;nc.spread=p==0?32:p==1?41:58;
  nc.mist=p==0?89:p==1?80:67;nc.tempo=p==0?42:p==1?58:74;
  nc.power=p==0?72:p==1?84:94;nc.fade=p==0?880:p==1?750:620;
 }
 void NotchSettings(){
  Card(CheckRow("Çentik","Dock’tan bağımsız çalışır. Genişletmek için tıkla.",nc.enabled,()=>SetN(()=>{notchDemo=false;nc.enabled=!nc.enabled;})));
  var tabs=Row();int i=0;foreach(string x in new[]{"Görünüm","Işıklar","Müzik","Bildirimler"}){
   int t=i++;tabs.Children.Add(Choice(x,t==notchTab,()=>{notchTab=t;PaintPrefs();}));
  }
  tabs.Children.Add(Btn("Önizle",()=>PeekCrown(notchTab==3),true));options.Children.Add(tabs);
  if(notchTab==0){
   Card(CheckRow("Üst kenara yapıştır","Kapalıyken biçimi ve üst boşluğu seçebilirsin.",nc.live,()=>SetN(()=>{nc.live=!nc.live;peekLive=notchOpen=false;})));
   Card(NB("Saati göster",nc.showTime,()=>nc.showTime=!nc.showTime),NB("Tarihi göster",nc.showDate,()=>nc.showDate=!nc.showDate),NB("Saat ve tarihi yer değiştir",nc.reverse,()=>nc.reverse=!nc.reverse));
   if(!nc.live)Card(NL("Biçim",notchStyles,nc.shape,v=>nc.shape=v),NS("Üst boşluk",nc.gap,0,160,v=>nc.gap=v));
   Card(ColorN("Zemin",nc.baseColor,v=>nc.baseColor=v),
    NS("Genişlik",nc.width,112,440,v=>nc.width=v),NS("Yükseklik",nc.height,24,78,v=>nc.height=v),
    NS("Yatay konum",nc.x,0,100,v=>nc.x=v),
    NS("Köşe yarıçapı",nc.radius,0,48,v=>nc.radius=v),NS("Saydamlık",100-nc.opacity,0,88,v=>nc.opacity=100-v),
    NS("Geçiş süresi • ms",nc.speed,0,600,v=>nc.speed=v));
   Card(NB("İmleçle büyüt",nc.hover,()=>{nc.hover=!nc.hover;peekLive=false;}),NB("Orta tıkla Revolver",nc.middle,()=>nc.middle=!nc.middle),
    NB("Tam ekranda gizle",nc.full,()=>nc.full=!nc.full),NB("Pilde kare hızını azalt",nc.lowPower,()=>nc.lowPower=!nc.lowPower),
    NL("Akıcılık",new[]{"Tasarruflu","Dengeli","En akıcı"},nc.pace,v=>nc.pace=v));
  }else if(notchTab==1){
   Card(NB("Çentik ışıkları",nc.lit,()=>nc.lit=!nc.lit),NL("Efekt",fxNames,nc.mode,v=>nc.mode=v),
    NB("Müziğe tepki ver",nc.react,()=>nc.react=!nc.react),NB("Albüm kapağından renk al",nc.album,()=>nc.album=!nc.album),
    NB("Renk geçişleri",nc.cycling,()=>nc.cycling=!nc.cycling),ColorN("Ana renk",nc.color,v=>nc.color=v),ColorN("İkinci renk",nc.second,v=>nc.second=v));
   Card(Setting("Hazır ayarlar","Efekt ve renkler korunur.",Row(Btn("Zarif",()=>Change(()=>SetN(()=>ApplyFeel(0)))),Btn("Dengeli",()=>Change(()=>SetN(()=>ApplyFeel(1)))),Btn("Canlı",()=>Change(()=>SetN(()=>ApplyFeel(2)))))));
   Card(NS("Hareket şiddeti",nc.motion,0,100,v=>nc.motion=v),NS("Duman yoğunluğu",nc.smoke,0,100,v=>nc.smoke=v),
   NS("Yatay yayılma",nc.reach,0,100,v=>nc.reach=v),NS("Kıvılcım miktarı",nc.particles,0,100,v=>nc.particles=v),
   NS("Kıvılcım boyutu",nc.dot,1,100,v=>nc.dot=v),NS("Sönme süresi • ms",nc.fade,250,1800,v=>nc.fade=v));
   Card(NS("Parlaklık",nc.power,0,100,v=>nc.power=v),NS("Dikey yayılma",nc.spread,6,92,v=>nc.spread=v),
    NS("Yumuşaklık",nc.mist,0,100,v=>nc.mist=v),NS("Kalınlık",nc.stroke,1,9,v=>nc.stroke=v),
    NS("Hız",nc.tempo,0,150,v=>nc.tempo=v),NS("Ses hassasiyeti",nc.gain,1,200,v=>nc.gain=v));
  }else if(notchTab==2){
   Card(NB("Ses dalgası",nc.wave,()=>nc.wave=!nc.wave),NB("Oynatıcıda albüm ışığı",nc.artGlow,()=>nc.artGlow=!nc.artGlow));
   Heading("Görsel tepki");
   Card(NS("Bas",nc.lowGain,0,180,v=>nc.lowGain=v),NS("Vokal",nc.midGain,0,180,v=>nc.midGain=v),NS("Tiz",nc.highGain,0,180,v=>nc.highGain=v));
  }else{
   Card(NL("Gösterim",new[]{"Çentik","Klasik balon","Yalnızca ışık"},nc.delivery,v=>{nc.delivery=v;ResetCrownEvents();}),
    NS("Süre • saniye",nc.seconds,2,15,v=>nc.seconds=v),CheckRow("İçeriği göster","Tüm bildirimlerde geçerlidir.",d.showText,()=>{ToggleMessagePrivacy();}),
    Setting("Bildirim erişimi ve renkler","",Btn("Bildirimler",()=>ShowPrefs(4))));
   Heading("Uygulamaya özel efektler");
   foreach(string name in new[]{"WhatsApp","Instagram","Discord","Premiere Pro"}.Concat(inbox.Select(x=>x.app)).Where(x=>!String.IsNullOrEmpty(x)).Distinct().Take(25)){
    string key=Simple(name);int fx;Card(NL(name,new[]{"Genel"}.Concat(fxNames).ToArray(),nc.effects.TryGetValue(key,out fx)?fx+1:0,v=>{if(v==0)nc.effects.Remove(key);else nc.effects[key]=v-1;}));
   }
  }
  StylesPanel(0);
 }
}
