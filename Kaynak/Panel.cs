using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Threading;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;
partial class Kavis {
 static readonly System.Globalization.CultureInfo tr=new System.Globalization.CultureInfo("tr-TR");
 const string blue="#70B4FF";
 Border shell;


 
 DateTime selected=DateTime.Today;
 string[] names={"Dock araçları","Görevler","Dosya rafı","Denetim merkezi","Teleprompter","Ayarlar","Takvim","Notlar","Temizle"};
 string[] glyphs={"\uE80F","\uE73A","\uE8B7","\uE9E9","\uE8BD","\uE713","\uE787","\uE70F","\uE950"};
 Border PageButton(int n){
  return Circle(glyphs[n],()=>Go(n),names[n],30,page==n?"#3F74B2":"#1AFFFFFF",14);
 }
 void Draw(){
  cleanGeneration++;cleanAction=null;
  largePlayer=null;root.Children.Clear();timer=null;
  shell.CornerRadius=new CornerRadius(24);shell.Background=Fade("#FA202536","#FC10121C",74);
  shell.Padding=open?new Thickness(14,10,14,14):new Thickness(0);
  if(!open){Opacity=0;IsHitTestVisible=false;root.Children.Add(new Border{Width=2,Height=2});return;}
  if(page==3){ControlPage();Center();return;}
  double width=page==8?518:596;
  var head=new Grid{Width=width,Height=39};
  var title=Row(page==8?(UIElement)Shine(26):Symbol(glyphs[page],17,accent),T(names[page],16));title.HorizontalAlignment=HorizontalAlignment.Left;title.Margin=new Thickness(9,0,0,0);head.Children.Add(title);
  var right=Row();
  right.Children.Add(Circle("\uE711",Fold,"Kapat",27,"#14FFFFFF",11));
  right.HorizontalAlignment=HorizontalAlignment.Right;head.Children.Add(right);
  root.Children.Add(head);
  body=new StackPanel{Width=page==8?width-14:width,Margin=new Thickness(4,6,4,0)};
  var scroll=new ScrollViewer{Content=body,MaxHeight=Math.Max(130,area.Height-267),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  SlimScroll(scroll);root.Children.Add(scroll);
  switch(page){case 8:MemoryPage();break;case 0:Home();break;case 1:Tasks();break;case 2:Shelf();break;case 4:Script();break;case 6:CalendarPage();break;case 7:Notes();break;}
  double ratio=Math.Min(1,(area.Width-52)/(width+30));root.LayoutTransform=new ScaleTransform(ratio,ratio);Center();
  if(!testing&&d.motion){body.BeginAnimation(OpacityProperty,new DoubleAnimation(.5,1,TimeSpan.FromMilliseconds(180)));var shift=new TranslateTransform();body.RenderTransform=shift;shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-7,0,TimeSpan.FromMilliseconds(210)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});}
 }
 void ToggleTimer(){if(remaining<=0)remaining=1500;running=!running;until=DateTime.Now.AddSeconds(remaining);Draw();}
 Border Tab(string label,bool active,Action click){
  var b=Tap(T(label,12),click,null,active?"#334E70":"#1DFFFFFF",18,3);b.Width=86;((TextBlock)b.Child).TextAlignment=TextAlignment.Center;return b;
 }
 string DateKey(DateTime day){return day.ToString("yyyy-MM-dd");}
 void CalendarPage(){
  var month=new DateTime(selected.Year,selected.Month,1);var cal=Col(Row(Circle("\uE76B",()=>{selected=selected.AddMonths(-1);Draw();},"Önceki ay"),T(month.ToString("MMMM yyyy",tr),17),Circle("\uE76C",()=>{selected=selected.AddMonths(1);Draw();},"Sonraki ay")));
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=7,Width=299};
  foreach(string s in new[]{"Pt","Sa","Ça","Pe","Cu","Ct","Pa"}){var t=T(s,12,muted);t.TextAlignment=TextAlignment.Center;grid.Children.Add(t);}
  for(int i=0;i<((int)month.DayOfWeek+6)%7;i++)grid.Children.Add(new Border());
  for(int i=1;i<=DateTime.DaysInMonth(month.Year,month.Month);i++){
   var day=month.AddDays(i-1);var t=T(i+"",13,day==DateTime.Today?accent:white);t.TextAlignment=TextAlignment.Center;
   var b=Tap(t,()=>{selected=day;Draw();},day.ToShortDateString(),day==selected?"#406497":"#14FFFFFF",9,3);
   if(d.agenda.ContainsKey(DateKey(day))){b.BorderThickness=new Thickness(0,0,0,2);b.BorderBrush=B(blue);}
   grid.Children.Add(b);
  }
  cal.Children.Add(grid);var key=DateKey(selected);var edit=Edit(d.agenda.ContainsKey(key)?d.agenda[key]:"",180);edit.Width=228;
  edit.TextChanged+=delegate{if(String.IsNullOrWhiteSpace(edit.Text))d.agenda.Remove(key);else d.agenda[key]=edit.Text;dirty=true;};
  Add(Row(cal,Line(220),Col(T(selected.ToString("d MMMM dddd",tr),15),T("Günün planı",12,muted),edit,Btn("Bugüne dön",()=>{selected=DateTime.Today;Draw();}))));
 }
 void Notes(){
  var note=Edit(d.note,219);note.TextChanged+=delegate{d.note=note.Text;dirty=true;};Add(T("Hızlı not",18),note,T("Değişiklikler bu bilgisayarda kaydedilir.",12,muted));
 }
}
