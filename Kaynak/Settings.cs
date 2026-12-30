using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
partial class Kavis {
 Border RangeRow(string title,int val,int min,int max,Action<int> update){
  var s=new Slider{Minimum=min,Maximum=max,Value=val,Width=185,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
  var label=Txt(val+"",13,ice);label.Width=40;
  s.ValueChanged+=delegate{label.Text=((int)s.Value).ToString();};
  s.PreviewMouseLeftButtonUp+=delegate{Dispatcher.BeginInvoke(new Action(()=>Change(()=>update((int)s.Value),true)));};
  s.KeyUp+=delegate{Change(()=>update((int)s.Value),true);};
  return Setting(title,"",Row(s,label));
 }

 Border FineSlider(string name,int start,int min,int max,Action<int> apply){
  var label=Txt(start.ToString(),13,ice,true);label.Width=35;label.TextAlignment=TextAlignment.Right;
  var bar=new Slider{Minimum=min,Maximum=max,Value=start,IsSnapToTickEnabled=true,TickFrequency=1,Width=268,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};
  bar.ValueChanged+=delegate{int v=(int)bar.Value;label.Text=v.ToString();apply(v);dirty=true;};
  return Setting(name,"",Row(bar,label));
 }
 void StudioPage(){
  Card(CheckRow("Studio Light","Kameranın karşısında ekranı ışık kaynağı olarak kullan.",studio,()=>{lampFull=false;studio=!studio;UpdateLights();}));
  var samples=new System.Windows.Controls.Primitives.UniformGrid{Columns=6};
  foreach(int kelvin in new[]{2200,3200,4200,5000,5600,6500}){
   int k=kelvin;bool selected=d.warmth==k&&d.lampColor=="";
   var swatch=new Border{Height=31,CornerRadius=new CornerRadius(9),Background=new SolidColorBrush(Kelvin(k))};
   var label=Txt(k+" K",12,selected?white:soft,true);label.TextAlignment=TextAlignment.Center;
   samples.Children.Add(Tap(Col(swatch,label),()=>Change(()=>{d.lampColor="";d.warmth=k;UpdateLights();}),null,selected?"#45608B":"#202533",13,7));
  }
  Heading("Renk sıcaklığı");options.Children.Add(samples);
  Card(Setting("Özel renk","",Choice(d.lampColor==""?"Renk seç":d.lampColor,d.lampColor!="",()=>{
   using(var picker=new System.Windows.Forms.ColorDialog()){if(picker.ShowDialog()==System.Windows.Forms.DialogResult.OK)Change(()=>{d.lampColor="#"+(picker.Color.ToArgb()&0xffffff).ToString("X6");UpdateLights();});}
  })),SelectRow("Yerleşim","",d.lampTop?1:0,new[]{0,1},new[]{"Çerçeve","Yalnız üst"},x=>{d.lampTop=x==1;UpdateLights();}),
   FineSlider("Işık gücü",d.studioLevel,1,100,x=>{d.studioLevel=x;RedrawRims();}),
   FineSlider("Genişlik",d.lampWidth,12,280,x=>{d.lampWidth=x;ResizeStudio();}),
   CheckRow("Tam ekranda açık kalsın","Yalnızca Studio Light için.",d.keepStudio,()=>{d.keepStudio=!d.keepStudio;UpdateLights();}),
   CheckRow("Yumuşak kenarlar","",d.lampSoft,()=>{d.lampSoft=!d.lampSoft;RedrawRims();}));
  if(!d.lampTop)Card(FineSlider("Sol",d.leftLamp,0,100,x=>{d.leftLamp=x;RedrawRims();}),FineSlider("Sağ",d.rightLamp,0,100,x=>{d.rightLamp=x;RedrawRims();}));
  var screens=System.Windows.Forms.Screen.AllScreens;
  if(screens.Length>1)Card(SelectRow("Işık ve karartma ekranı","",monitor,Enumerable.Range(0,screens.Length).ToArray(),Enumerable.Range(1,screens.Length).Select(i=>i.ToString()).ToArray(),i=>{int level=dim;Wash(100);monitor=i;Wash(level);UpdateLights();}));
  Card(Setting("Tam ekran ışığı","Kapatmak için ekrana tıkla.",Choice("Başlat",true,()=>{studio=lampFull=true;UpdateLights();})));
 }
 string[] finishes={"Net","İpek","Duman","Hayalet"};
 void Finish(int i){
  d.softness=new[]{0,56,84,100}[i];d.haze=new[]{0,27,88,66}[i];d.stroke=new[]{100,48,9,0}[i];
  d.brightness=new[]{90,67,49,19}[i];d.drift=new[]{0,44,78,94}[i];d.thickness=new[]{3,2,2,1}[i];d.sparkles=i<2;
 }
 Image previewLight;
 void RenderSample(){
  if(previewLight==null)return;
  var visual=new DrawingVisual();
  using(var g=visual.RenderOpen()){
   g.DrawRectangle(Fade("#18223B","#080D1C",40),null,new Rect(0,0,585,86));
   if(d.show==6){
    var example=new Halo(d);example.Measure(new Size(920,144));example.Arrange(new Rect(0,0,920,144));
    for(int i=0;i<90;i++)example.Feed(.3+.28*Math.Sin(i*.26));
    g.DrawRectangle(new VisualBrush(example),null,new Rect(0,0,585,86));
   }else PaintRim(g,0,585,86,0,585,d.show,true);
  }
  var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(585,86,96,96,PixelFormats.Pbgra32);bmp.Render(visual);previewLight.Source=bmp;
 }
 void LightFinish(){
  previewLight=new Image{Width=585,Height=86,Clip=new RectangleGeometry(new Rect(0,0,585,86),16,16)};
  RenderSample();options.Children.Add(previewLight);
  Card(CheckRow("Müzik ışıkları",shows[d.show]+"  ·  Üstte örnek vuruş",lights,FlipLights));
  var list=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
  for(int j=0;j<4;j++){
   int i=j;var title=Txt(finishes[i],14,white,true);title.TextAlignment=TextAlignment.Center;
   var sub=Txt(new[]{"Keskin çizgi","İnce dalga","Dağınık ışık","Varla yok arası"}[i],12,"#C4CDE7");sub.TextAlignment=TextAlignment.Center;
   var tile=Tap(Col(title,sub),()=>Change(()=>{Finish(i);UpdateLights();}),null,"#252D45",13,7);
   if(d.haze==new[]{0,27,88,66}[i]&&d.stroke==new[]{100,48,9,0}[i]&&d.softness==new[]{0,56,84,100}[i]){tile.BorderBrush=B("#8EC1FF");tile.BorderThickness=new Thickness(1);}
   tile.Background=Fade(new[]{"#295675","#364877","#59477B","#384255"}[i],"#212435",70);
   list.Children.Add(tile);
  }
  options.Children.Add(list);
  var advanced=new StackPanel();advanced.Children.Add(FineSlider("Parlaklık",d.brightness,1,100,x=>{d.brightness=x;RenderSample();}));
  Card(FineSlider("Çizgi kalınlığı",d.stroke,0,100,x=>{d.stroke=x;RenderSample();}),
   FineSlider("Yumuşaklık",d.softness,0,100,x=>{d.softness=x;RenderSample();}),
   FineSlider("Duman yoğunluğu",d.haze,0,100,x=>{d.haze=x;RenderSample();}),
   FineSlider("Hareket yumuşatma",d.drift,0,100,x=>d.drift=x));
  var sliders=options.Children[options.Children.Count-1];options.Children.Remove(sliders);advanced.Children.Add(sliders);
  options.Children.Add(new Expander{Header=Txt("Gelişmiş",15,ice,true),Content=advanced,Margin=new Thickness(4,10,4,8),Foreground=Brushes.White});
 }
 void LightChoices(){
  Desc("Bas ışığı vurur, orta frekanslar çizgiyi dalgalandırır, tizler parıltı bırakır. Sistem çıkışı kullanılır. Mikrofon ve kayıt yok.");
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  for(int i=0;i<10;i++){
   int k=i;var tile=Tap(Col(Txt((k+1).ToString("00")+"    "+shows[k],15,d.show==k?white:ice,true),Txt(notes[k],12,soft)),()=>Change(()=>{d.show=k;UpdateLights();}),null,d.show==k?"#3D5888":"#22293C",13,10);
   tile.Margin=new Thickness(3);grid.Children.Add(tile);
  }
  options.Children.Add(grid);LightFinish();
  Card(SelectRow("Kenarlar","Dalga ve Kanatlar üstte kalır.",d.edges,new[]{15,1,10,5},new[]{"Çerçeve","Üst","Yanlar","Üst + alt"},x=>{d.edges=x;UpdateLights();}),
   SelectRow("Dalga boyutu","",d.thickness,new[]{1,2,3,5},new[]{"İpek","İnce","Orta","Geniş"},x=>{d.thickness=x;UpdateLights();}),
   SelectRow("Akıcılık","Pilde en fazla 15 kare/sn.",d.fps,new[]{15,30,45,60},new[]{"15","30","45","60"},x=>{d.fps=x;UpdateLights();}));
 }
 void LayoutPrefs(){NormalizeParts();PartPrefs();
  Heading("Dock düzeni");Desc("Dock üzerindeki ince çizgiyi yukarı veya aşağı sürükleyerek veya Dock üzerinde Ctrl + tekerlek ile boyutu değiştirebilirsin.");
  Card(SelectRow("Yerleşim","",d.twoRows?1:0,new[]{0,1},new[]{"Tek sıra","Çift sıra"},x=>d.twoRows=x==1,true),
   RangeRow("Dock ölçeği (%)",d.dockScale,50,130,x=>d.dockScale=x),RangeRow("Alt boşluk",d.gap,0,40,x=>d.gap=x),RangeRow("Pencere aralığı",d.pad,0,30,x=>d.pad=x),RangeRow("Simge boyutu",d.size,32,72,x=>d.size=x),RangeRow("Simge aralığı",d.spacing,2,24,x=>d.spacing=x),RangeRow("Köşe yarıçapı",d.radius,0,100,x=>d.radius=x));
  Heading("Yüzey ve ışık");
  Card(SelectRow("Stil","",d.glass?1:0,new[]{0,1},new[]{"Klasik","Cam"},x=>d.glass=x==1,true),
   CheckRow("Gezen neon","",d.neon,()=>d.neon=!d.neon,true),CheckRow("Albüm parlaması","",d.albumGlow,()=>d.albumGlow=!d.albumGlow,true),CheckRow("Fareyi takip eden ışık","",d.cursorGlow,()=>d.cursorGlow=!d.cursorGlow,true));
  Card(SelectRow("Dock hizası","Ekrandaki konum",d.position,new[]{0,1,2},new[]{"Sol","Orta","Sağ"},x=>d.position=x,true));
 }
 void ClockGallery(){
  var gallery=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  for(int i=0;i<10;i++){
   int k=i;bool on=d.clockFace==i&&d.dotTime&&d.modules;
   var name=Txt(clockNames[k],12,on?"#B2DAFF":soft,true);
   var top=Split(name,Symbol(on?"\uE73E":"",14,ice));
   var sample=new Viewbox{Height=42,MaxWidth=240,Child=ClockDesign(i),StretchDirection=StretchDirection.DownOnly};
   var tile=Tap(Col(top,sample),()=>Change(()=>{d.clockFace=k;d.modules=d.dotTime=true;},true),clockNames[i],on?"#253755":"#202331",14,9);
   tile.BorderThickness=new Thickness(1);tile.BorderBrush=B(on?"#88BDFF":"#13FFFFFF");gallery.Children.Add(tile);
  }
  options.Children.Add(gallery);
  var colors=Row();foreach(string c in new[]{"#F5F6FC","#91F1CA","#8BD6FF","#FF89B7","#FFBC74"}){string v=c;colors.Children.Add(Circle(c==d.clockColor?"\uE73E":"",()=>Change(()=>d.clockColor=v,true),"Renk",26,c,14,"#152238"));}
  Card(Setting("Saat rengi","",colors),CheckRow("Saniye","",d.second,()=>d.second=!d.second,true),CheckRow("24 saat","",d.clock24,()=>d.clock24=!d.clock24,true),
   SelectRow("Yazı tipi","",d.clockFont,new[]{0,1,2},fonts,x=>d.clockFont=x,true),
   SelectRow("Tarih","",d.datePattern=="dd MMM"?0:1,new[]{0,1},new[]{"23 Ara","Çar 23.12"},x=>d.datePattern=x==0?"dd MMM":"ddd dd.MM",true));
 }
 void Permissions(){
  Heading("İzinler ve veriler");
  Card(Setting("Hata bildir","Düzenleyebileceğin yerel bir rapor hazırlar. Otomatik gönderim yok.",Choice("Rapor hazırla",false,()=>{
   string path=Path.Combine(dir,"Kavis-rapor-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt");
   Directory.CreateDirectory(dir);File.WriteAllLines(path,new[]{"Kavis 1.4.3", "Windows "+Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuild","?"),"Ekran "+area.Width+" × "+area.Height,"Hatalar (UTC)",RecentFaults(),"Işık "+shows[d.show],"Sorunu nasıl tekrar edebilirim?","","Beklenen davranış","","Ne oldu?"});Run(path);
  })));
  Card(CheckRow("Oturum açınca başlat","",OnLogin(),()=>Startup(!OnLogin())),
   Setting("Kavis izinlerini kaldır","Windows erişimini ayrıca Windows ayarlarından yönet.",Choice("Kaldır",false,Revoke)),
   Setting("Kişisel ayarlar","Yedek notları ve dosya yollarını içerir.",Row(Choice("Dışa aktar",false,()=>Backup(false)),Choice("İçe aktar",false,()=>Backup(true)))),
   Setting("Yerel ayarları sıfırla","Notlar ve görevler de silinir.",Choice("Sıfırla",false,()=>ResetData(new Data()))));
 }
 void Backup(bool read){
  Microsoft.Win32.FileDialog dlg=read?(Microsoft.Win32.FileDialog)new Microsoft.Win32.OpenFileDialog():new Microsoft.Win32.SaveFileDialog{FileName="Kavis.json"};
  dlg.Filter="Kavis (*.json)|*.json";if(dlg.ShowDialog()!=true)return;
  if(read){var x=json.Deserialize<Data>(File.ReadAllText(dlg.FileName));if(x!=null&&x.version==5){x.cleanup=new System.Collections.Generic.List<string>();ResetData(x);}else MessageBox.Show("Uyumlu ayar yedeği bekleniyor.");}
  else File.WriteAllText(dlg.FileName,json.Serialize(d));
 }
 void ResetData(Data x){
  if(testing||MessageBox.Show("Yerel ayarlar ve notlar değişecek. Kavis kapanacak. Devam edilsin mi?","Kavis",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  if(x.version==0){x.tools=new System.Collections.Generic.List<int>{12,0,1,3};x.downloads=false;x.order=new System.Collections.Generic.List<int>{0,1,4,2,3,5};x.zones=new[]{0,0,2,2,1,2};}
  Startup(false);StopAlerts();d=x;d.setup=false;SetSafeDefaults();RefreshCatalog();Save();Close();
 }
}

