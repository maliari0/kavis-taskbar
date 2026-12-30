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

 [DllImport("kernel32.dll")]static extern uint SetThreadExecutionState(uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
 static IntPtr DesktopIcons(){
  IntPtr list=IntPtr.Zero;
  EnumWindows((h,p)=>{
   string cls=ClassOf(h);if(cls!="Progman"&&cls!="WorkerW")return true;
   var view=FindWindowEx(h,IntPtr.Zero,"SHELLDLL_DefView",null);
   if(view!=IntPtr.Zero)list=FindWindowEx(view,IntPtr.Zero,"SysListView32",null);
   return list==IntPtr.Zero;
  },IntPtr.Zero);return list;
 }
 static string IconRecord{get{return Path.Combine(dir,"desktop.restore");}}
 static void RestoreIcons(int pid){
  try{
   if(!File.Exists(IconRecord))return;
   var a=File.ReadAllLines(IconRecord);
   if(a.Length!=3||pid!=0&&a[0]!=pid.ToString())return;
   var h=DesktopIcons();if(h==IntPtr.Zero)return;
   int explorer;GetWindowThreadProcessId(h,out explorer);
   if(h.ToString()==a[1]&&explorer.ToString()==a[2]&&!ShowWindowAsync(h,4))return;
   File.Delete(IconRecord);
  }catch{}
 }
 bool shooting;
 void EndShoot(){
  if(!shooting)return;shooting=false;SetThreadExecutionState(0x80000000);RestoreIcons(myPid);ScheduleQuiet(false);
 }
 void ToggleShoot(){
  if(testing)return;if(shooting){EndShoot();return;}
  if(!EnsureGuard()){MessageBox.Show("Geri yükleme yardımcısı başlatılamadı.");return;}
  var h=DesktopIcons();
  if(h!=IntPtr.Zero&&IsWindowVisible(h)){
   int pid;GetWindowThreadProcessId(h,out pid);
   Directory.CreateDirectory(dir);File.WriteAllLines(IconRecord,new[]{myPid.ToString(),h.ToString(),pid.ToString()});ShowWindowAsync(h,0);
  }
  shooting=true;SilenceAlerts();ScheduleQuiet(true);SetThreadExecutionState(0x80000003);
 }
 static bool Snipping(){
  bool visible=false;
  EnumWindows((h,p)=>{
   if(!IsWindowVisible(h))return true;
   try{
    var cls=ClassOf(h);if(cls=="ScreenClippingHost"||cls=="ScreenClippingWindow"){visible=true;return false;}
    R rect;if(!GetWindowRect(h,out rect)||rect.r-rect.l<350||rect.b-rect.t<250)return true;
    int id;GetWindowThreadProcessId(h,out id);
    using(var proc=Process.GetProcessById(id)){
     if(proc.ProcessName.Equals("ScreenClippingHost",StringComparison.OrdinalIgnoreCase)||proc.ProcessName.Equals("SnippingTool",StringComparison.OrdinalIgnoreCase)&&GetForegroundWindow()==h)visible=true;
    }
   }catch{}return !visible;
  },IntPtr.Zero);return visible;
 }
 [DllImport("user32.dll")]static extern uint GetClipboardSequenceNumber();
 bool capturing;
 async void Capture(){
  if(testing||capturing)return;
  capturing=true;Fold();ClosePreview();Each(()=>{if(dock!=null)dock.Hide();});
  try{
   await Task.Delay(240);uint seq=GetClipboardSequenceNumber();Run("ms-screenclip:");
   bool seen=false;int absent=0;
   for(int i=0;!closing;i++){
    await Task.Delay(150);
    if(GetAsyncKeyState(27)<0)break;
    if(GetClipboardSequenceNumber()!=seq){try{if(Clipboard.ContainsImage())break;}catch(COMException){}}
    if(Snipping()){seen=true;absent=0;}else if(GetAsyncKeyState(1)>=0&&++absent>(seen?3:100))break;
   }
  }catch(Exception ex){Fault(ex);}finally{capturing=false;if(!closing)Each(()=>{if(dock!=null){dock.Show();PositionOne();}});}
 }
}
