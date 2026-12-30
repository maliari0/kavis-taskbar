using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text;
using System.Windows.Input;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Net;
using System.Windows.Media.Animation;
using System.Diagnostics;

partial class Kavis {
 string tint="#9BCAFF",mediaIssue="";
 static string Palette(BitmapSource art){
  try{
   var pixels=new FormatConvertedBitmap(art,PixelFormats.Bgra32,null,0);
   int len=pixels.PixelWidth*pixels.PixelHeight;if(len<1||len>500000)return "#9BCAFF";
   var data=new byte[len*4];pixels.CopyPixels(data,pixels.PixelWidth*4,0);
   int r=0,g=0,b=0,n=0;
   for(int i=0;i<data.Length;i+=56){
    if(data[i+3]<200)continue;
    r+=data[i+2];g+=data[i+1];b+=data[i];n++;
   }
   if(n>0)return String.Format("#{0:X2}{1:X2}{2:X2}",103+r/n*3/5,103+g/n*3/5,103+b/n*3/5);
  }catch{}return "#9BCAFF";
 }
 class Lyric {public double at;public string text;}
 static List<Lyric> ParseLrc(string content){
  var all=new List<Lyric>();double shift=0;
  var m=Regex.Match(content,@"\[offset:([+-]?\d+)\]",RegexOptions.IgnoreCase);
  if(m.Success)double.TryParse(m.Groups[1].Value,out shift);
  foreach(string row in content.Split('\n')){
   var tags=Regex.Matches(row,@"\[(\d{1,4}):(\d{1,2})(?:[\.:](\d{1,3}))?\]");
   if(tags.Count==0)continue;
   var end=tags[tags.Count-1];string words=row.Substring(end.Index+end.Length).Trim();
   foreach(Match stamp in tags){
    double seconds=int.Parse(stamp.Groups[1].Value)*60+int.Parse(stamp.Groups[2].Value)+int.Parse(stamp.Groups[3].Value.PadRight(3,'0'))/1000d-shift/1000d;
    all.Add(new Lyric{at=seconds,text=words==""?"♪":words});
   }
  }
  return all.OrderBy(x=>x.at).ToList();
 }
 static int LineAt(IList<Lyric> lines,double now){
  int lo=0,hi=lines.Count;
  while(lo<hi){int mid=(lo+hi)/2;if(lines[mid].at<=now)lo=mid+1;else hi=mid;}return lo-1;
 }
 class LrcReply {public string syncedLyrics{get;set;}public string artistName{get;set;}public string trackName{get;set;}public double duration{get;set;}}
 static string GetLyrics(string song,string artist,double duration){
  if(String.IsNullOrWhiteSpace(song)||String.IsNullOrWhiteSpace(artist)||song.Length>240||artist.Length>160)return null;
  var url="https://lrclib.net/api/search?track_name="+Uri.EscapeDataString(song)+"&artist_name="+Uri.EscapeDataString(artist);
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var req=(HttpWebRequest)WebRequest.Create(url);req.UserAgent="Kavis/0.5 (Windows desktop player)";req.Timeout=8000;req.ReadWriteTimeout=7500;req.AllowAutoRedirect=false;
  using(var res=req.GetResponse())using(var rd=new StreamReader(res.GetResponseStream(),Encoding.UTF8)){
   var list=new JavaScriptSerializer().Deserialize<LrcReply[]>(rd.ReadToEnd());
   var best=list.Where(x=>!String.IsNullOrWhiteSpace(x.syncedLyrics)&&Simple(song)==Simple(x.trackName)&&Simple(artist)==Simple(x.artistName)&&(duration<=0||Math.Abs(x.duration-duration)<5)).OrderBy(x=>Math.Abs(x.duration-duration)).FirstOrDefault();
   return best==null?null:best.syncedLyrics;
  }
 }
 static string LoadLocal(string folder,string title,string artist){
  if(String.IsNullOrEmpty(folder)||!Directory.Exists(folder)||title=="")return null;
  foreach(var name in new[]{artist+" - "+title,title}){
   if(name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)continue;
   var p=Path.Combine(folder,name+".lrc");if(File.Exists(p)&&new FileInfo(p).Length<1000000)return File.ReadAllText(p);
  }return null;
 }
 int fetchNo;
 string lyricTrack=null,lyricInfo="Şarkı seç",nameOfSource="";
 List<Lyric> lines=new List<Lyric>();
 async void SyncLyrics(bool force){
  if(!force&&lyricTrack==music.id)return;
  lyricTrack=music.id;int id=++fetchNo;lines.Clear();
  string title=music.title,artist=music.artist,folder=d.lyricsFolder;bool net=d.onlineLrc;double duration=music.duration;
  lyricInfo=title==""?"Oynatıcıdan müzik bekleniyor":net?"Sözler aranıyor…":"Bir .lrc dosyası seç veya çevrimiçi aramayı aç.";
  TickLyrics();
  if(title==""||testing||(folder==""&&!net))return;
  try{
   string words=await Task.Run(()=>LoadLocal(folder,title,artist));
   if(id!=fetchNo||closing)return;
   bool local=words!=null;
   if(words==null&&net&&d.onlineLrc)words=await Task.Run(()=>GetLyrics(title,artist,duration));
   if(id!=fetchNo||closing)return;
   if(words!=null)lines=ParseLrc(words);
   if(lines.Count>0)lyricInfo=local?"Yerel LRC":"LRCLIB";
   else if(net)lyricInfo=artist==""?"Oynatıcı sanatçı bilgisini paylaşmadı.":"Eşleşen zamanlı söz bulunamadı.";
  }catch{if(id==fetchNo)lyricInfo="Sözler alınamadı. Yeniden dene veya LRC seç.";}
  TickLyrics();
 }
 void ChooseLyrics(){
  var pick=new Microsoft.Win32.OpenFileDialog{Filter="Zamanlı şarkı sözleri|*.lrc"};
  dialog=true;try{if(pick.ShowDialog(player)!=true)return;}finally{dialog=false;}
  if(new FileInfo(pick.FileName).Length>1000000)throw new IOException("LRC dosyası çok büyük.");
  var data=ParseLrc(File.ReadAllText(pick.FileName));
  if(data.Count==0)throw new IOException("Bu dosyada zaman etiketi bulunamadı.");
  fetchNo++;lines=data;lyricTrack=music.id;lyricInfo="Yerel LRC";TickLyrics();
 }
 Window player,lyricWidget;
 Border playerArt,playerButton,playerFrame;
 TextBlock playerSong,playerArtist,playerStatus,lyricPast,lyricNow,lyricNext,timeLeft,timeRight,widgetLine,widgetNext;
 Slider seekSlider;bool draggingSeek,settingSeek;
 StackPanel sourceRow;
 List<string> currentIds=new List<string>();
 void InitMedia(){PollMedia();}
 static string SourceName(string id){
  if(String.IsNullOrEmpty(id))return "Otomatik";
  var n=id.Split('!')[0].Split('_')[0];if(n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))n=n.Substring(0,n.Length-4);
  if(n.IndexOf("spotify",StringComparison.OrdinalIgnoreCase)>=0)return "Spotify";
  if(n.Length>0)n=Char.ToUpperInvariant(n[0])+n.Substring(1);return n.Length>19?n.Substring(0,18)+"…":n;
 }
 void PickSource(string id){
  d.autoSource=id=="";d.preferredSource=id;Save();mediaStamp++;
  nameOfSource=null;retryMedia=DateTime.MinValue;protect=DateTime.MinValue;
  if(!testing){music=new Track{choices=music.choices};RefreshMusic();RefreshPanel();SyncLyrics(false);PollMedia();}
 }
 static string Stamp(double time){
  int n=(int)Math.Max(0,Math.Min(time,359999));
  return (n/60)+":"+(n%60).ToString("00");
 }
 double CurrentPosition(){
  double value=music.position;
  if(music.playing&&music.moment!=DateTime.MinValue)value+=(DateTime.UtcNow-music.moment).TotalSeconds*music.speed;
  return Math.Max(0,music.duration>0?Math.Min(value,music.duration):value);
 }
 async void Seek(double to){
  if(music.session==null||!music.seek||music.duration<=0||sending)return;
  var track=music;sending=true;mediaStamp++;
  try{
   var op=track.session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(to+track.start).Ticks);
   await AwaitOp(op);if(op.GetResults()){track.position=to;track.moment=DateTime.UtcNow;}
  }catch{}finally{sending=false;protect=DateTime.UtcNow.AddMilliseconds(300);retryMedia=DateTime.MinValue;}
 }
 void TickLyrics(){
  if((player==null||!player.IsVisible)&&lyricWidget==null)return;
  double pos=CurrentPosition();int i=LineAt(lines,pos);
  string current=i>=0?lines[i].text:lines.Count>0?"♪":mediaIssue!=""?"Windows medya oturumu açılamadı. Otomatik modda medya tuşlarını kullanabilirsin.":lyricInfo;
  string next=i+1<lines.Count?lines[i+1].text:"";
  if(lyricWidget!=null){widgetLine.Text=current;widgetNext.Text=next;}
  if(player==null||!player.IsVisible)return;
  lyricPast.Text=i>0?lines[i-1].text:"";lyricNext.Text=next;
  if(lyricNow.Text!=current){
   lyricNow.Text=current;
   if(d.motion&&!testing)lyricNow.BeginAnimation(OpacityProperty,new DoubleAnimation(.15,1,TimeSpan.FromMilliseconds(220)));
  }
  timeLeft.Text=Stamp(draggingSeek?seekSlider.Value:pos);timeRight.Text=music.duration>0?Stamp(music.duration):"–:––";
  if(!draggingSeek){settingSeek=true;seekSlider.Maximum=Math.Max(1,music.duration);seekSlider.Value=pos;settingSeek=false;}
 }
 void RefreshPanel(){
  if(player==null||!player.IsVisible)return;
  playerSong.Text=music.title==""?"Medya":music.title;playerArtist.Text=music.artist==""?SourceName(music.source):music.artist;
  playerStatus.Text=mediaIssue!=""?mediaIssue:(music.source==""?(d.autoSource?"Kaynak bekleniyor":"Seçili uygulama kapalı"):SourceName(music.source))+(music.seek?"   ·   Zaman çizgisi":"");
  if(playerArt.Tag!=music.cover||playerArt.Child==null){playerArt.Tag=music.cover;playerArt.Child=Album(136,music.cover);}
  var symbol=(TextBlock)playerButton.Child;string glyph=music.playing?"\uE769":"\uE768";
  if(symbol.Text!=glyph){
   symbol.Text=glyph;if(d.motion&&!testing)symbol.BeginAnimation(OpacityProperty,new DoubleAnimation(.18,1,TimeSpan.FromMilliseconds(165)));
  }
  playerButton.Background=B(d.waveColor?tint:accent);lyricNow.Foreground=playerButton.Background;
  seekSlider.IsEnabled=music.seek&&music.duration>0;
  if(nameOfSource!=d.preferredSource||sourceRow.Children.Count==0||!currentIds.SequenceEqual(music.choices)){
   sourceRow.Children.Clear();nameOfSource=d.preferredSource;currentIds=music.choices.ToList();
   foreach(var entry in new[]{""}.Concat(currentIds).Concat(new[]{d.preferredSource}).Distinct()){
    var id=entry;sourceRow.Children.Add(Choice(SourceName(id),d.preferredSource==id,()=>PickSource(id)));
   }
  }
  TickLyrics();
 }
 static TextBlock SongText(double size,string color,double height,double width){
  var t=Txt("",size,color,true);t.Width=width;t.MaxHeight=height;t.TextWrapping=TextWrapping.Wrap;t.TextAlignment=TextAlignment.Center;return t;
 }
 void FloatLyrics(){
  if(lyricWidget!=null){lyricWidget.Close();return;}
  var w=new Window();lyricWidget=w;StyleWindow(w);w.Title="Kavis • Sözler";
  widgetLine=SongText(19,white,60,455);widgetNext=SongText(13,muted,38,455);
  var close=Circle("\uE711",w.Close,"Kapat",22);
  var grip=Symbol("\uE76F",14,muted);grip.Cursor=Cursors.SizeAll;grip.MouseLeftButtonDown+=delegate{w.DragMove();};
  w.Content=Glass(Row(grip,Col(widgetLine,widgetNext),close),20,12,"#E0292A38","#E00E101B");
  w.Closed+=delegate{lyricWidget=null;};w.Show();w.UpdateLayout();w.Top=mainArea.Height*.68;w.Left=(mainArea.Width-w.ActualWidth)/2;TickLyrics();
 }
 void MediaPanel(){
  AimAtCursor();
  if(Again("player")||dockPress&&player!=null&&player.IsVisible){if(player!=null)player.Hide();return;}
  ClosePreview();if(open)Fold();
  if(player==null){
   var w=new Window();player=w;StyleWindow(w);w.Title="Kavis • Şimdi çalıyor";w.Deactivated+=delegate{if(!testing&&!dialog&&!closing&&w.IsVisible){LostPanel("player");w.Hide();}};
   ManagePanel(w);w.Closing+=(o,e)=>{if(!closing&&w!=releasing){e.Cancel=true;w.Hide();}};
   w.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape)w.Hide();};
   playerStatus=Txt("",12,soft);
   var left=Row(Symbol("\uE8D6",18,accent),T("Şimdi çalıyor",18));
   left.HorizontalAlignment=HorizontalAlignment.Left;
   var nav=Split(left,Row(playerStatus,Circle("\uE713",()=>{w.Hide();ShowPrefs(2);},"Medya ayarları",29),Circle("\uE711",w.Hide,"Kapat",29)));
   nav.MouseLeftButtonDown+=(o,e)=>{if(e.GetPosition(w).X<w.ActualWidth-110)w.DragMove();};
   sourceRow=Row();sourceRow.HorizontalAlignment=HorizontalAlignment.Left;
   var row=new ScrollViewer{Content=sourceRow,MaxHeight=56,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(0,12,0,15)};
   playerArt=new Border{HorizontalAlignment=HorizontalAlignment.Center};
   playerSong=SongText(17,white,49,235);playerSong.Margin=new Thickness(0,9,0,2);playerArtist=SongText(13,soft,22,235);
   playerButton=Circle("\uE768",TogglePlayback,"Oynat veya duraklat",43,accent,18,"#151827");
   var play=Row(Circle("\uE892",()=>Playback(177),"Önceki",33),playerButton,Circle("\uE893",()=>Playback(176),"Sonraki",33));play.Margin=new Thickness(0,9,0,0);
   seekSlider=new Slider{Minimum=0,Maximum=1,Width=224,IsMoveToPointEnabled=true,Margin=new Thickness(0,9,0,0)};
   seekSlider.PreviewMouseLeftButtonDown+=delegate{draggingSeek=true;};
   seekSlider.AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler((o,e)=>{if(draggingSeek){draggingSeek=false;Seek(seekSlider.Value);}}),true);
   seekSlider.LostMouseCapture+=delegate{if(draggingSeek){draggingSeek=false;Seek(seekSlider.Value);}};
   seekSlider.PreviewKeyUp+=delegate{if(!settingSeek)Seek(seekSlider.Value);};
   timeLeft=Txt("",11,soft);timeRight=Txt("",11,soft);
   var timeRow=Split(timeLeft,timeRight);timeRow.Width=220;
   var musicSide=Col(playerArt,playerSong,playerArtist,seekSlider,timeRow,play);musicSide.Width=253;
   lyricNow=SongText(21,white,101,333);lyricPast=SongText(15,"#97A0B8",47,333);lyricNext=SongText(15,"#97A0B8",47,333);
   lyricNow.Margin=new Thickness(0,19,0,19);
   var buttons=Row(Choice("LRC aç",false,ChooseLyrics),Choice("LRCLIB",false,()=>{
    if(!d.onlineLrc){if(MessageBox.Show(player,"Bu ve sonraki şarkıların adı ve sanatçı bilgisi, sözleri bulmak için LRCLIB’e gönderilsin mi? Medya ayarlarından istediğin zaman kapatabilirsin.","Şarkı sözleri",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;d.onlineLrc=true;Save();}
    SyncLyrics(true);
   }),Choice("Yüzen sözler",false,FloatLyrics));
   buttons.VerticalAlignment=VerticalAlignment.Bottom;
   var part=new Grid{Width=365,Height=305};var title=Txt("ŞARKI SÖZLERİ",11,soft,true);title.VerticalAlignment=VerticalAlignment.Top;title.HorizontalAlignment=HorizontalAlignment.Center;
   part.Children.Add(title);part.Children.Add(Col(lyricPast,lyricNow,lyricNext));part.Children.Add(buttons);
   playerFrame=Glass(Col(nav,row,Row(musicSide,Line(289),part)),29,22,"#FC292D46","#FD11121B");w.Content=playerFrame;
  }
  double ratio=Math.Min(1,Math.Min((area.Width-36)/710,(area.Height-64)/485));playerFrame.LayoutTransform=new ScaleTransform(ratio,ratio);
  player.Show();RefreshPanel();player.UpdateLayout();player.Left=PopupX(player.ActualWidth);player.Top=Math.Max(area.Top+8,(dockPress&&dock!=null?dock.Top:area.Top+area.Height*.77)-player.ActualHeight-9);player.Activate();
 }
}
