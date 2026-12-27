using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Media;
using System.IO;
using System.Windows.Media.Imaging;
partial class Kavis {
 static UIElement PaintIcon(string key,int n){
  var canvas=new Canvas{Width=48,Height=48};
  Action<UIElement,double,double> put=(element,x,y)=>{Canvas.SetLeft(element,x);Canvas.SetTop(element,y);canvas.Children.Add(element);};
  Func<double,double,double,string,string,Border> block=(w,h,r,a,b)=>new Border{Width=w,Height=h,CornerRadius=new CornerRadius(r),Background=Fade(a,b)};
  Action<string,string,string> path=(g,a,b)=>put(new System.Windows.Shapes.Path{Data=Geometry.Parse(g),Fill=Fade(a,b)},0,0);
  switch(key){
   case "explorer": case "downloads":
    put(block(48,48,11,"#FEFFFF","#D5E8FF"),0,0);
    path("M7 15 Q7 12 10 12 L19 12 23 16 38 16 Q41 16 41 19 V32 H7 Z","#147DFF","#0745BF");
    put(block(34,19,3,key=="explorer"?"#50B1FF":"#6CD9EF",key=="explorer"?"#0875F4":"#2384AF"),7,18);
    if(key=="downloads"){put(block(15,15,8,"#237694","#165977"),16.5,20);put(Symbol("\uE896",11),18.5,22);}
    break;
   case "photos":
    put(block(48,48,11,"#9EDFFF","#8775FA"),0,0);
    var card=block(27,23,3,"#BFDBFE","#DCEFFF");card.RenderTransform=new RotateTransform(-12,13,11);put(card,9,10);
    put(block(26,23,3,"#FFFFFF","#F0F7FF"),13,14);
    put(block(6,6,3,"#FFD26A","#F8A72C"),18,18);
    path("M15 34 L22 26 L26 30 L31 23 L37 30 V34 Z","#FFBE5D","#EE7038");break;
   case "notepad":
    put(block(48,48,11,"#FFE077","#FF9225"),0,0);put(block(28,32,4,"#FFFFFF","#FEF8EB"),10,8);
    for(int j=0;j<4;j++)put(block(j==3?12:18,2.5,1,"#FFAF38","#FFB032"),15,14+6*j);
    path("M24 41 L25 35 40 20 45 25 30 40 Z","#FD7C45","#D6432D");break;
   case "calc":
    put(block(48,48,11,"#5A6170","#242A3B"),0,0);put(block(28,7,2,"#FFFFFF","#CED7E1"),10,8);
    for(int x=0;x<3;x++)for(int y=0;y<3;y++)put(block(6.5,6.5,4,x==2?"#FFBC51":"#C6D2E3",x==2?"#FF8F11":"#9CAABB"),10+10.6*x,19+8*y);break;
   case "systemsettings":
    put(block(48,48,11,"#B0B9CA","#727D97"),0,0);put(Symbol("\uE713",36),6,6);put(block(13,13,7,"#65BEFF","#3574D5"),17.5,17.5);break;
   case "switch":
    put(block(48,48,11,"#9DAAC1","#555F76"),0,0);
    put(block(30,11,6,"#45E595","#20C37A"),9,10);put(block(9,9,5,"#FFFFFF","#EAF8FC"),29,11);
    put(block(30,11,6,"#272C3C","#464C5F"),9,27);put(block(9,9,5,"#FFFFFF","#D3D6DF"),10,28);break;
   case "trash":
    put(block(48,48,11,"#8791AB","#414960"),0,0);path("M11 12 L37 12 34 38 Q24 42 14 38 Z","#F1F4FF","#AEB9D5");
    put(new Ellipse{Width=26,Height=6,Fill=B("#E3E9F8")},11,9);put(new Ellipse{Width=22,Height=3,Fill=B("#97A6C4")},13,10);break;
   default:
    put(block(48,48,11,"#222C43","#070812"),0,0);
    path("M8 10 H40 V16 C25 16 23 37 8 37 V30 C18 30 19 16 24 16 H8Z","#8AFFDA","#3ABBC8");
    put(block(9,9,5,"#BCD8FF","#9383FF"),28,28);break;
  }
  var shine=new Border{Width=48,Height=48,CornerRadius=new CornerRadius(11),BorderThickness=new Thickness(1),BorderBrush=Fade("#99FFFFFF","#25FFFFFF")};put(shine,0,0);
  return new Viewbox{Child=canvas,Height=n,Width=n};
 }
 static void MakeIcon(){
  var z=(Viewbox)PaintIcon("logo",128);z.Measure(new Size(128,128));z.Arrange(new Rect(0,0,128,128));
  var img=new RenderTargetBitmap(128,128,96,96,PixelFormats.Pbgra32);img.Render(z);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));
  using(var ms=new MemoryStream()){enc.Save(ms);using(var file=new BinaryWriter(File.Create("Kavis.ico"))){
   file.Write((short)0);file.Write((short)1);file.Write((short)1);file.Write((byte)128);file.Write((byte)128);file.Write((short)0);file.Write((short)1);file.Write((short)32);
   file.Write((int)ms.Length);file.Write(22);file.Write(ms.ToArray());
  }}
 }
}
