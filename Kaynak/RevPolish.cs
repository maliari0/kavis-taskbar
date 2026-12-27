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
partial class Kavis{
 static readonly string[] skinNames={"Cam","Klasik","Siyah","Şeffaf","Liquid Glass","Frosted","Obsidian","Floating","Minimal","Neon"};
 Border revIcon,needle;
 DateTime subAt;
 bool pressing;
 void PolishButton(Border b,bool center){
  int s=rev.style;if(s<4)return;
  var g=Fade(s==5?"#EB8497AC":s==6?"#FF303238":s==9?"#EB211945":"#D574829C",s==5?"#ED394860":"#F3070B16",83);
  g.GradientStops.Add(new GradientStop(C(s==6?"#FF14151B":s==5?"#DF667789":"#BF30374E"),.24));
  g.GradientStops.Add(new GradientStop(C(s==6?"#FF08090D":"#D3141927"),.81));
  g.GradientStops.Add(new GradientStop(C(s==4?"#CD53607A":"#E5252A36"),.99));
  g.Opacity=rev.opacity*.01;
  b.CornerRadius=new CornerRadius(b.Width/2);
  b.Background=s==8&&!center?B("#4210151B"):(Brush)g;
  b.BorderBrush=Fade(s==9?rev.color:s==8?"#44FFFFFF":"#D9FFFFFF","#17FFFFFF",76);
  if(s==9)b.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=C(rev.color),BlurRadius=11,ShadowDepth=0,Opacity=.56};
 }
 void PointerRing(double mid){
  PolishButton(revHub,true);
  needle=new Border{Width=2*hub,Height=2*hub,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(),IsHitTestVisible=false,Opacity=0,
   Child=new Border{Background=B(rev.color),Width=13,Height=4,VerticalAlignment=VerticalAlignment.Top,CornerRadius=new CornerRadius(3)}};
  Canvas.SetLeft(needle,mid-hub);Canvas.SetTop(needle,mid-hub);revStage.Children.Add(needle);pressing=false;
 }
 void HubFocus(int id){
  string tone;double side=Math.Min(34,hub*.54);
  var pic=id>=0?((Border)revFaces[id]).Child as Image:null;
  UIElement art=pic!=null?(UIElement)new Image{Source=pic.Source,Width=side,Height=side}:id==-2?null:RevArt(id<0?currentRing.center:currentRing.slots[id],side,out tone,true);
  int ms=rev.animation?105:0;
  var faded=revIcon.Child;revIcon.Child=null;
  if(ms>0&&art!=null&&faded!=null&&!(faded is Grid)){
   var holder=new Grid();holder.Children.Add(faded);holder.Children.Add(art);revIcon.Child=holder;
   var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(ms));
   fade.Completed+=delegate{if(revIcon!=null&&revIcon.Child==holder){holder.Children.Clear();revIcon.Child=art;}};
   faded.BeginAnimation(OpacityProperty,fade);
  }else revIcon.Child=art;
  if(art!=null)art.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(ms)));
  revSub.Visibility=id==-2?Visibility.Visible:Visibility.Collapsed;
  needle.Opacity=id<0?0:1;
  if(id>=0){
   ((Border)needle.Child).Background=B(revTones[id]);var rot=(RotateTransform)needle.RenderTransform;
   double target=(id%currentRing.count+rotationRev)*360d/currentRing.count;
   target+=360*Math.Round((rot.Angle-target)/360);
   rot.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(target,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  }
 }
 void ShiftPeers(int id){
  if(!rev.neighbors)return;
  int n=currentRing.count;
  for(int i=0;i<revFaces.Count;i++){
   int step=ModRev(i-id,n);
   double push=id<0||i/n!=id/n?0:step==1?4:step==n-1?-4:0;
   double a=i*2*Math.PI/n;
   var t=(TranslateTransform)((TransformGroup)revFaces[i].RenderTransform).Children[2];
   var span=TimeSpan.FromMilliseconds(rev.animation?105:0);
   t.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(push*Math.Cos(a),span));t.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(push*Math.Sin(a),span));
  }
 }
 void Retract(Window old){
  if(testing||closing||!rev.animation||revStage==null){old.Content=null;old.Close();return;}
  old.IsHitTestVisible=false;var shrink=new ScaleTransform();revStage.RenderTransform=shrink;
  var time=TimeSpan.FromMilliseconds(Math.Min(115,rev.speed));
  var fade=new DoubleAnimation(0,time);fade.Completed+=delegate{old.Content=null;old.Close();};
  shrink.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.74,time));shrink.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(.74,time));revStage.BeginAnimation(OpacityProperty,fade);
 }
}