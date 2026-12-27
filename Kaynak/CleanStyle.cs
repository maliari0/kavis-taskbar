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
 static StackPanel CleanLine(params UIElement[] children){
  var panel=Row(children);panel.HorizontalAlignment=HorizontalAlignment.Left;panel.VerticalAlignment=VerticalAlignment.Center;return panel;
 }
 static TextBlock CleanLabel(string s,double font=13,string ink="#F5F7FF",bool bold=false){
  var t=Txt(s,font,ink,bold);t.HorizontalAlignment=HorizontalAlignment.Left;t.TextAlignment=TextAlignment.Left;t.Margin=new Thickness(0);return t;
 }
 static Border Shine(double size){
  var shape=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 14,5 Q 15,15 24,16 Q 15,17 14,27 Q 13,17 4,16 Q 13,15 14,5 Z M 25,0 Q 25,6 31,6 Q 25,7 25,13 Q 24,7 19,6 Q 24,6 25,0 Z M 5,0 L 6,3 9,4 6,5 5,8 4,5 1,4 4,3 Z"),Fill=Fade("#F3FFFF","#8BEDE6",58),Stretch=Stretch.Uniform,Width=size*.6,Height=size*.6};
  return new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size*.32),Child=shape,Background=Fade("#605BDFD2","#2624709D",70),BorderBrush=B("#478BEBEC"),BorderThickness=new Thickness(1)};
 }
 Border CleanPill(string title,Action fn,bool primary=false){
  var t=Txt(title,13,primary?"#0C2429":"#EAF1FF",true);t.TextAlignment=TextAlignment.Center;
  var b=Tap(t,fn,null,primary?"#8DE9DC":"#19FFFFFF",22,0);
  b.Height=primary?40:30;b.Margin=new Thickness(0);b.Padding=new Thickness(primary?20:13,0,primary?20:13,0);
  b.BorderThickness=new Thickness(1);b.BorderBrush=B(primary?"#85FFFFFF":"#13FFFFFF");return b;
 }
 Border CleanSwitch(bool on,Action fn){
  var knob=new Border{Width=16,Height=16,HorizontalAlignment=on?HorizontalAlignment.Right:HorizontalAlignment.Left,CornerRadius=new CornerRadius(9),Background=on?B("#113234"):Brushes.White};
  var track=Tap(knob,fn,on?"Klasörü devre dışı bırak":"Klasörü etkinleştir",on?"#83E5D4":"#484D5D",12,3);
  track.Height=22;track.Width=38;track.Margin=new Thickness(8,0,10,0);return track;
 }
 Border CleanSection(UIElement inside){
  var b=Box(inside,"#0CFFFFFF",17,4);b.Margin=new Thickness(0,4,0,2);b.BorderThickness=new Thickness(1);b.BorderBrush=B("#10FFFFFF");return b;
 }
 Grid RamLine(RamEntry item,long highest,Border button,Image logo){
  string title=item.name;
  if(title.EndsWith(".Root",StringComparison.OrdinalIgnoreCase))title=title.Substring(0,title.Length-5);
  var name=CleanLabel(title,13,white,true);name.MaxWidth=203;name.ToolTip=item.name;
  var line=new Border{Height=3,Width=146,CornerRadius=new CornerRadius(2),Background=B("#1FFFFFFF"),Margin=new Thickness(0,6,0,0),HorizontalAlignment=HorizontalAlignment.Left};
  line.Child=new Border{Background=Fade("#79DCD0","#7CA9FF",0),Width=146*Math.Min(1,item.bytes/(double)Math.Max(1,highest)),HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(2)};
  var amount=CleanLabel(Amount(item.bytes),13,"#C5D4E6",true);amount.Width=86;amount.TextAlignment=TextAlignment.Right;amount.Margin=new Thickness(0,0,17,0);
  var grid=Split(CleanLine(logo,Col(name,line)),Row(amount,button));grid.Margin=new Thickness(8,6,9,6);return grid;
 }
}