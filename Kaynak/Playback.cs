using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Threading.Tasks;
using Windows.Media.Control;

partial class Kavis {
 class PlayerView {
  public TextBlock title,by,icon;
  public Border play,progress,cover;
  public bool mini;
  public double width;
  public ImageSource art;
  public Grid wave;
 }
 PlayerView largePlayer,settingsPlayer;
 FrameworkElement SettingsPlayer(){var other=smallPlayer;var item=Player(true);settingsPlayer=smallPlayer;smallPlayer=other;return (FrameworkElement)item;}
 bool sending;int mediaStamp;
 DateTime protect;
 Grid Bars(double size){
  var g=new Grid{Height=size,Width=size+3,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
  for(int i=0;i<4;i++){
   var b=new Border{Width=2.6,Height=size,Background=B("#FF95BB"),CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(1+i*size/4,0,0,0),RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform(1,.25)};
   g.Children.Add(b);
  }
  return g;
 }
 void AnimateBars(Grid g,bool active){
  if(g==null)return;
  int i=0;foreach(Border b in g.Children){
   var tr=(ScaleTransform)b.RenderTransform;tr.BeginAnimation(ScaleTransform.ScaleYProperty,null);tr.ScaleY=active?.75:.18;
   if(active&&d.motion){
    var anim=new DoubleAnimation(.2,1,TimeSpan.FromMilliseconds(new[]{290,165,375,205}[i++])){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase()};
    // Bu küçük çubuklar için ekranın tam hızı gerekmez, saniyede 20 kare yeter.
    Timeline.SetDesiredFrameRate(anim,20);tr.BeginAnimation(ScaleTransform.ScaleYProperty,anim);
   }
  }
 }
 void PlaySymbol(PlayerView view,bool on,bool animate){
  if(view==null)return;
  var glyph=on?"\uE769":"\uE768";
  if(view.icon.Text==glyph&&animate)return;
  view.icon.Text=glyph;view.play.Background=B(on?"#514A648A":"#26FFFFFF");AnimateBars(view.wave,on);
  if(animate&&d.motion){
   var tr=new ScaleTransform(1,1);view.play.RenderTransformOrigin=new Point(.5,.5);view.play.RenderTransform=tr;
   var pulse=new DoubleAnimation(.66,1,TimeSpan.FromMilliseconds(270)){EasingFunction=new BackEase{Amplitude=.8,EasingMode=EasingMode.EaseOut}};
   tr.BeginAnimation(ScaleTransform.ScaleXProperty,pulse);tr.BeginAnimation(ScaleTransform.ScaleYProperty,pulse);
   view.icon.BeginAnimation(OpacityProperty,new DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(165)));
  }
 }
 void PaintMusic(PlayerView v,bool animate){
  if(v==null)return;
  v.title.Text=String.IsNullOrWhiteSpace(music.title)?"Medya":music.title;
  v.by.Text=String.IsNullOrWhiteSpace(music.artist)?(music.title==""?(mediaIssue!=""?"Erişim yok":"Oynatıcı hazır"):"Windows"):music.artist;
  if(v.art!=music.cover||v.cover.Child==null){v.art=music.cover;v.cover.Child=Album(v.mini?43:86,v.art);}
  v.progress.Background=B(d.waveColor?tint:"#FF99B6");
  v.progress.Width=Math.Max(0,Math.Min(1,music.progress))*(v.width-2);
  PlaySymbol(v,music.playing,animate);
 }
 void RefreshMusic(){PaintMusic(largePlayer,true);Each(()=>PaintMusic(smallPlayer,true));PaintMusic(settingsPlayer,true);}
 void TogglePlayback(){Playback(179);}
 async void Playback(byte key){
  if(sending||closing)return;
  bool toggle=key==179,old=music.playing;
  sending=true;mediaStamp++;var target=music;
  if(toggle&&(target.session!=null||testing)){music.playing=!old;RefreshMusic();RefreshPanel();if(notchOpen||LivePeek)PaintNotch(false);}
  try{
   bool ok=false;bool uncertain=false;
   if(!testing&&target.session!=null&&(d.direct||!d.autoSource))try{
    var session=target.session;
    var cmd=toggle?(old?session.TryPauseAsync():session.TryPlayAsync()):key==177?session.TrySkipPreviousAsync():session.TrySkipNextAsync();
    await AwaitOp(cmd);ok=cmd.GetResults();
   }catch(TimeoutException){uncertain=true;}catch{}
   if(!ok&&!testing){
    if(!uncertain&&d.autoSource)MediaKey(key);
    else{target.playing=old;RefreshMusic();if(playerStatus!=null)playerStatus.Text="Oynatıcı komutu doğrulamadı.";}
   }
  }finally{sending=false;protect=DateTime.UtcNow.AddMilliseconds(340);retryMedia=DateTime.MinValue;}
  if(!testing){await Task.Delay(355);if(!closing)PollMedia();}
 }
 UIElement Player(bool mini){
  var v=new PlayerView{width=mini?85:122,mini=mini};if(mini)smallPlayer=v;else largePlayer=v;
  v.title=T("",mini?12:14);v.title.Width=v.width;v.by=T("",mini?11:12,muted);v.by.Width=v.width;
  if(mini)v.title.Margin=v.by.Margin=new Thickness(5,0,5,0);
  v.play=Circle("\uE768",TogglePlayback,"Oynat veya duraklat",mini?29:34,"#2AFFFFFF",13);
  v.icon=(TextBlock)v.play.Child;
  var controls=Row(Circle("\uE892",()=>Playback(177),"Önceki",mini?24:28,"#16FFFFFF",11),v.play,Circle("\uE893",()=>Playback(176),"Sonraki",mini?24:28,"#16FFFFFF",11));
  var m=Meter(0,v.width-2,"#FF99B6",3);v.progress=(Border)m.Child;
  var data=Col(v.title,v.by,m);if(!mini)data.Children.Add(controls);
  v.cover=Tap(null,MediaPanel,"Oynatıcı ve şarkı sözleri","#01000000",12,0);
  var art=new Grid();art.Children.Add(v.cover);v.wave=Bars(mini?11:16);v.wave.IsHitTestVisible=false;
  var wrap=Box(v.wave,"#BC15101B",5,2);wrap.IsHitTestVisible=false;wrap.HorizontalAlignment=HorizontalAlignment.Right;wrap.VerticalAlignment=VerticalAlignment.Bottom;wrap.Margin=new Thickness(0,0,4,4);art.Children.Add(wrap);
  PaintMusic(v,false);
  return mini?Row(art,data,controls):Row(art,data);
 }
}
