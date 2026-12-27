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
 bool peekLive,wantPeek;
 DispatcherTimer holdLive;
 bool LiveSong{get{return music.playing||!String.IsNullOrWhiteSpace(music.title);}}
 bool LivePeek{get{return peekLive&&!notchOpen&&crownEvent==null;}}
 void LiveHover(bool over){
  if(holdLive!=null)holdLive.Stop();
  if(!nc.hover||notchOpen||!HasNotch)return;
  wantPeek=over;
  if(holdLive==null){
   holdLive=new DispatcherTimer();
   holdLive.Tick+=delegate{
    holdLive.Stop();if(crown==null||!nc.hover||notchOpen||peekLive==wantPeek||crownEvent!=null&&wantPeek)return;
    peekLive=wantPeek;PaintNotch(true);
   };
  }
  holdLive.Interval=TimeSpan.FromMilliseconds(over?210:280);holdLive.Start();
 }
 Track lastLive;DateTime liveSeen;
 Border liveFill;TextBlock elapsedLive,remainingLive;
 int shownSec,shownRest;
 bool slidingLive;
 Track LiveTrack(){
  if(LiveSong&&(!String.IsNullOrWhiteSpace(music.title)||lastLive==null||music.source!=lastLive.source)){
   lastLive=music;liveSeen=DateTime.UtcNow;
  }
  if((DateTime.UtcNow-liveSeen).TotalSeconds>5)lastLive=null;
  return lastLive??music;
 }
 string LiveKey(){
  if(!notchOpen&&!LivePeek)return Clock()+DateTime.Today.DayOfYear;
  var a=LiveTrack();
  return "player"+a.title+a.artist+a.playing+a.id+a.color+(a.cover==null?0:a.cover.GetHashCode())+peekLive+notchOpen+a.seek+(a.duration>0);
 }
 void UpdateLiveTime(double ratio=-1){
  if(liveFill==null||slidingLive&&ratio<0)return;
  var a=LiveTrack();double duration=a.duration;
  double pos=ratio>=0?duration*ratio:a==music?CurrentPosition():a.position;
  double progress=duration>0?pos/duration:a.progress;
  liveFill.Width=342*Math.Min(1,Math.Max(0,progress));
  int sec=duration>0?(int)pos:-1,rest=duration>0?(int)Math.Max(0,duration-pos):-1;
  if(sec!=shownSec){elapsedLive.Text=duration>0?Stamp(pos):"–:––";shownSec=sec;}
  if(rest!=shownRest){remainingLive.Text=duration>0?"−"+Stamp(Math.Max(0,duration-pos)):"–:––";shownRest=rest;}
 }
 FrameworkElement LiveText(string text,double width,double size,bool bold,string color){
  var t=CleanLabel(text,size,color,bold);t.Width=width;t.TextTrimming=TextTrimming.CharacterEllipsis;
  t.TextWrapping=TextWrapping.NoWrap;t.ToolTip=text;t.VerticalAlignment=VerticalAlignment.Center;return t;
 }
 FrameworkElement LiveContent(bool expanded){
  if(!expanded&&!LivePeek){
   string time=nc.showTime?Clock():"",date=nc.showDate?DateTime.Now.ToString("d MMM",tr):"";
   var left=LiveText(nc.reverse?date:time,58,14,true,"#F8FAFF");
   var right=LiveText(nc.reverse?time:date,58,14,true,"#F8FAFF");
   ((TextBlock)left).TextAlignment=TextAlignment.Center;((TextBlock)right).TextAlignment=TextAlignment.Center;
   var r=Row();if(((TextBlock)left).Text!="")r.Children.Add(left);
   if(nc.wave)r.Children.Add(Wavelet());
   if(((TextBlock)right).Text!="")r.Children.Add(right);
   return r;
  }
  var a=LiveTrack();
  double side=expanded?63:39;
  var cover=Album(side,a.cover);
  cover.Margin=new Thickness(3,0,12,0);
  var lines=Col(LiveText(a.title==""?"Müzik":a.title,expanded?226:143,expanded?16:13,true,white),
   LiveText(a.artist==""?(a.title==""?"Medya bekleniyor":SourceName(a.source)):a.artist,expanded?226:143,12,false,"#BCC1D0"));
  var controls=Row(Circle("\uE892",()=>Playback(177),"Önceki",32,"#01FFFFFF",15),
   Circle(a.playing?"\uE769":"\uE768",TogglePlayback,"Oynat / duraklat",expanded?42:32,"#30FFFFFF",17),
   Circle("\uE893",()=>Playback(176),"Sonraki",32,"#01FFFFFF",15));
  if(!expanded)return Row(cover,lines,controls);
  var rail=new Grid{Width=342,Height=22,Background=Brushes.Transparent,Margin=new Thickness(0,5,0,2)};
  var line=new Border{Height=4,CornerRadius=new CornerRadius(2),Background=B("#35FFFFFF")};
  line.Child=liveFill=new Border{HorizontalAlignment=HorizontalAlignment.Left,Width=342*Math.Min(1,Math.Max(0,music.progress)),Height=4,CornerRadius=new CornerRadius(2),Background=Fade(nc.color,nc.second,0)};
  rail.Children.Add(line);
  shownSec=shownRest=-2;elapsedLive=CleanLabel("",11,soft);remainingLive=CleanLabel("",11,soft);
  remainingLive.HorizontalAlignment=HorizontalAlignment.Right;UpdateLiveTime();
  if(a.seek&&a.duration>0){
   Func<MouseEventArgs,double> ratio=e=>Math.Max(0,Math.Min(1,e.GetPosition(rail).X/342));
   rail.Cursor=Cursors.Hand;
   rail.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;slidingLive=rail.CaptureMouse();UpdateLiveTime(ratio(e));};
   rail.MouseMove+=(s,e)=>{if(slidingLive)UpdateLiveTime(ratio(e));};
   rail.LostMouseCapture+=delegate{slidingLive=false;};
   rail.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;if(!slidingLive)return;double f=ratio(e);slidingLive=false;rail.ReleaseMouseCapture();if(music.id==a.id&&music.seek){UpdateLiveTime(f);Seek(music.duration*f);}};
  }
  var footer=new Grid{Width=342};footer.Children.Add(elapsedLive);footer.Children.Add(controls);footer.Children.Add(remainingLive);
  return Col(Row(cover,lines,nc.wave?Wavelet():new Border{Width=40}),rail,footer);
 }
 double ReactiveGain(double activity){
  return Math.Max(0,Math.Min(1,(activity*.87+kick*nc.lowGain*.0045+treble*nc.highGain*.0009)*nc.gain*.01));
 }
}