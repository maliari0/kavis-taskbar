using System;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Automation;
using System.IO;
partial class Kavis {
 static readonly object quietGate=new object();
 static string QuietPath{get{return Path.Combine(dir,"quiet.restore");}}
 static bool NotificationHost(IntPtr h){
  try{
   int id;GetWindowThreadProcessId(h,out id);
   using(var p=Process.GetProcessById(id)){
    string name=p.ProcessName;
    if(name!="ShellExperienceHost"&&name!="ShellHost"&&name!="ShellExperienceHostBroker")return false;
    return Within(p.MainModule.FileName,Environment.GetFolderPath(Environment.SpecialFolder.Windows));
   }
  }catch{return false;}
 }
 static bool CenterShortcut(){
  foreach(int k in new[]{16,17,18,91,92,78})if(GetAsyncKeyState(k)<0)return false;
  var keys=new[]{new Input{type=1,vk=91,flags=1},new Input{type=1,vk=78},new Input{type=1,vk=78,flags=2},new Input{type=1,vk=91,flags=3}};
  return SendInput(4,keys,40)==4;
 }
 static bool QuietLabel(string name){
  return name.StartsWith("Do not disturb",StringComparison.OrdinalIgnoreCase)||name.StartsWith("Rahatsız etme",StringComparison.OrdinalIgnoreCase)||name.StartsWith("Turn on do not disturb",StringComparison.OrdinalIgnoreCase)||name.StartsWith("Turn off do not disturb",StringComparison.OrdinalIgnoreCase);
 }
 // Only change a readable shell toggle. Never infer state from a translated action label.
 static void ShellQuiet(bool enable,int owner){
  lock(quietGate){
   IntPtr panel=IntPtr.Zero;bool opened=false;
   try{
    if(!enable&&(!File.Exists(QuietPath)||File.ReadAllText(QuietPath)!=owner.ToString()))return;
    if(Convert.ToInt32(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuild","0"))<22000)return;
    if(!NotificationHost(GetForegroundWindow())){
     if(!CenterShortcut())return;
     opened=true;
    }
    for(int i=0;i<12;i++){
     Thread.Sleep(110);
     var hwnd=GetForegroundWindow();
     if(!NotificationHost(hwnd)){if(panel!=IntPtr.Zero)return;continue;}
     panel=hwnd;
     var items=AutomationElement.FromHandle(panel).FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsTogglePatternAvailableProperty,true));
     foreach(AutomationElement item in items){
      if(item.Current.IsOffscreen||!item.Current.IsEnabled||!QuietLabel(item.Current.Name))continue;
      var toggle=(TogglePattern)item.GetCurrentPattern(TogglePattern.Pattern);
      var state=toggle.Current.ToggleState;if(state==ToggleState.Indeterminate||GetForegroundWindow()!=panel)return;
      if((state==ToggleState.On)!=enable){
       if(enable)File.WriteAllText(QuietPath,owner.ToString());
       toggle.Toggle();Thread.Sleep(150);
      }
      if(!enable&&toggle.Current.ToggleState==ToggleState.Off)File.Delete(QuietPath);
      return;
     }
    }
   }catch{}finally{if(opened&&panel!=IntPtr.Zero&&GetForegroundWindow()==panel)CenterShortcut();}
  }
 }
 Task quietWork=Task.FromResult(0);
 void ScheduleQuiet(bool enable){
  quietWork=quietWork.ContinueWith(t=>ShellQuiet(enable,myPid),TaskScheduler.Default);
 }
}