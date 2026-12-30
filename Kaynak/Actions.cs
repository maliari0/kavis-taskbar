using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading.Tasks;
using F=System.Windows.Forms;
partial class Kavis {

 bool Confirm(string prompt){return MessageBox.Show(prompt,"Kavis",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;}
 bool quickOpen;
 void Quick(FrameworkElement target,Action<Action<string,Action>> fill,string key=null){
  var menu=new ContextMenu{PlacementTarget=target,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint};
  MenuLook(menu);fill((label,fn)=>{var m=new MenuItem{Header=MenuTitle(label),Padding=new Thickness(8,5,8,5)};m.Click+=delegate{Safe(fn);};menu.Items.Add(m);});
  if(key!=null)TrackMenu(menu,key);quickOpen=true;menu.Closed+=delegate{quickOpen=false;};menu.IsOpen=true;
 }
 void PowerMenu(Border b){
  if(Again("power"))return;
  Quick(b,add=>{
   add("Kapat",()=>{if(Confirm("Bilgisayar kapatılsın mı?"))Process.Start(Sys("shutdown"),"/s /t 0");});
   add("Yeniden başlat",()=>{if(Confirm("Bilgisayar yeniden başlatılsın mı?"))Process.Start(Sys("shutdown"),"/r /t 0");});
   add("Uyku",()=>F.Application.SetSuspendState(F.PowerState.Suspend,false,false));
   add("Kilitle",()=>LockWorkStation());
  },"power");
 }
 void LocationOf(string path){Process.Start(Explorer,"/select,\""+path+"\"");}
 void AppActions(Action<string,Action> add,string path){
  if(String.IsNullOrEmpty(path)||!Path.IsPathRooted(path))return;
  if(path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)){
   try{
    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=shell.CreateShortcut(path);
    string target=link.TargetPath;
    Marshal.ReleaseComObject(link);Marshal.ReleaseComObject(shell);
    if(!String.IsNullOrEmpty(target)&&File.Exists(target)){
     add("Yönetici olarak çalıştır",()=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true,Verb="runas"}));
     add("Dosya konumunu aç",()=>LocationOf(target));return;
    }
   }catch{}
  }
  if(new[]{".exe",".lnk",".appref-ms"}.Contains(Path.GetExtension(path).ToLowerInvariant()))
   add("Yönetici olarak çalıştır",()=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true,Verb="runas"}));
  add("Dosya konumunu aç",()=>LocationOf(path));
 }
 bool EndEnabled(){
  if((Keyboard.Modifiers&ModifierKeys.Shift)!=0)return true;
  try{return Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings","TaskbarEndTask",0))==1;}catch{return false;}
 }
 void WindowActions(Group g,Action<string,Action> add){
  if(g.items.Count==0)return;
  var w=g.items[0];add("Pencereyi kapat",()=>PostMessage(w.h,16,IntPtr.Zero,IntPtr.Zero));
  if(g.items.Count>1)add("Tümünü kapat",()=>{foreach(var v in g.items)PostMessage(v.h,16,IntPtr.Zero,IntPtr.Zero);});
  if(g.key=="explorer"||String.IsNullOrEmpty(w.path)||!EndEnabled())return;
  int pid;GetWindowThreadProcessId(w.h,out pid);
  if(pid==myPid||String.Equals(Path.GetFileName(w.path),"explorer.exe",StringComparison.OrdinalIgnoreCase))return;
  add("Görevi sonlandır",()=>{
   if(!Confirm(g.label+" zorla sonlandırılsın mı? Kaydedilmemiş değişiklikler kaybolur."))return;
   int now;GetWindowThreadProcessId(w.h,out now);if(now!=pid)return;
   using(var p=Process.GetProcessById(pid))if(!p.ProcessName.Equals("explorer",StringComparison.OrdinalIgnoreCase)&&String.Equals(p.MainModule.FileName,w.path,StringComparison.OrdinalIgnoreCase))p.Kill();
  });
 }
 const string appDrag="Kavis.AppIndex";
 DockView dragFrom;
 void DragSource(FrameworkElement b,string format,int id){
  Point? start=null;
  b.PreviewMouseLeftButtonDown+=(s,e)=>start=e.GetPosition(b);
  b.PreviewMouseLeftButtonUp+=delegate{start=null;};
  b.MouseMove+=(s,e)=>{
   if(!start.HasValue||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(b)-start.Value).Length<7)return;
   start=null;ClosePreview();dragFrom=view;DragDrop.DoDragDrop(b,new DataObject(format,id),DragDropEffects.Move);
  };
  b.AllowDrop=true;
 }
 void AppDrag(Border b,Group group){
  DragSource(b,appDrag,groups.IndexOf(group));
  b.MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle){e.Handled=true;Safe(()=>Launch(group.path));}};
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(520)};
  timer.Tick+=delegate{timer.Stop();if(b.IsLoaded&&group.items.Count>0)SwitchTo(group.items[0].h,false);};
  b.DragLeave+=delegate{timer.Stop();};
  b.DragOver+=(s,e)=>{
   e.Handled=true;e.Effects=DragDropEffects.None;
   if(e.Data.GetDataPresent(appDrag))e.Effects=DragDropEffects.Move;
   else if(e.Data.GetDataPresent(DataFormats.FileDrop)){if(group.items.Count>0&&!timer.IsEnabled)timer.Start();if(((string[])e.Data.GetData(DataFormats.FileDrop)).Any(CanDockFile))e.Handled=false;}
  };
  b.Drop+=(s,e)=>{
   timer.Stop();if(!e.Data.GetDataPresent(appDrag))return;e.Handled=true;
   int a=(int)e.Data.GetData(appDrag),z=groups.IndexOf(group);
   if(dragFrom!=null&&dragFrom!=view){string from=a>=0&&a<dragFrom.groups.Count?dragFrom.groups[a].key:"";a=groups.FindIndex(g=>g.key==from);}
   if(a<0||a>=groups.Count||z<0)return;
   var keys=groups.Select(g=>g.key).ToList();var key=keys[a];keys.RemoveAt(a);keys.Insert(z,key);
   d.appOrder=keys.Concat(d.appOrder.Except(keys)).ToList();if(d.flow.Count>0){string moved="app:"+key,at="app:"+group.key;if(!d.flow.Contains(at))d.flow=sequence.ToList();d.flow.Remove(moved);int i=d.flow.IndexOf(at);if(i>=0)d.flow.Insert(i+(a<z?1:0),moved);else d.flow.Add(moved);}Save();UpdateWindows(wins,true);
  };
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHEmptyRecycleBin(IntPtr hwnd,string root,uint flags);
 Border Trash(){
  var b=DockItem(PaintIcon("trash",d.size),"Geri Dönüşüm Kutusu",()=>Run("shell:RecycleBinFolder"));
  b.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Quick(b,add=>{
   add("Aç",()=>Run("shell:RecycleBinFolder"));
   add("Boşalt",()=>{if(Confirm("Geri Dönüşüm Kutusu kalıcı olarak boşaltılsın mı?"))SHEmptyRecycleBin(IntPtr.Zero,null,1);});
  });};
  b.AllowDrop=true;
  b.DragOver+=(s,e)=>{e.Handled=true;e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Move:DragDropEffects.None;};
  b.Drop+=(s,e)=>{
   e.Handled=true;e.Effects=DragDropEffects.None;if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
   foreach(string path in (string[])e.Data.GetData(DataFormats.FileDrop))Safe(()=>{
    if(new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed||Path.GetPathRoot(path)==path)return;
    if(File.Exists(path))Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,Microsoft.VisualBasic.FileIO.UIOption.AllDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
    else if(Directory.Exists(path))Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path,Microsoft.VisualBasic.FileIO.UIOption.AllDialogs,Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
   });
  };
  return b;
 }
 void Slide(double y,bool peek){
  double old=dock.Top;dock.Top=y;
  if(raised==peek)return;raised=peek;
  var time=TimeSpan.FromMilliseconds(d.motion?210:0);
  if(arrow!=null)arrow.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(peek?180:0,time));
  if(studio){var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(230)};refresh.Tick+=delegate{refresh.Stop();if(studio)RedrawRims();};refresh.Start();}
  if(!Double.IsNaN(old))dock.BeginAnimation(Window.TopProperty,new DoubleAnimation(old,y,time){FillBehavior=FillBehavior.Stop,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
 }
 void SystemEnd(StackPanel p){
  if(!Shown(5))return;
  var up=Circle("\uE70E",TrayAccess,"Sistem tepsisi",26,"#16FFFFFF",14);
  up.Child.RenderTransformOrigin=new Point(.5,.5);up.Child.RenderTransform=arrow=new RotateTransform(raised?180:0);
  p.Children.Add(up);
  var edge=Tap(new Border{Height=d.size,Width=9},()=>{dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));try{shell.ToggleDesktop();}finally{Marshal.ReleaseComObject(shell);}},"Masaüstünü göster","#01000000",0,0);edge.Margin=new Thickness(0,0,-10,0);edge.Padding=new Thickness(4,0,8,0);p.Children.Add(edge);
 }
}