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

 volatile int cleanGeneration;
 Border cleanAction;
 string lastClean="";
 DateTime cleanedAt;
 static string Amount(long bytes){return bytes>=1073741824?(bytes/1073741824d).ToString("0.#",tr)+" GB":bytes>0&&bytes<52429?"<0,1 MB":(bytes/1048576d).ToString("0.#",tr)+" MB";}
 void RefreshClean(){
  Save();if(open&&page==8)Draw();if(prefs!=null&&prefs.IsVisible&&section==10)PaintPrefs();
 }
 class PickerHost:F.IWin32Window {
  public IntPtr Handle{get;private set;}
  public PickerHost(Window w){Handle=new System.Windows.Interop.WindowInteropHelper(w).Handle;}
 }
 void ChooseFolder(){
  if(cleaning||dialog)return;
  dialog=true;
  try{
   using(var dlg=new F.FolderBrowserDialog{Description="Temizle düğmesine bastığında içeriği kalıcı olarak silinecek klasörü seç."}){
    if(dlg.ShowDialog(new PickerHost(prefs!=null&&prefs.IsVisible?prefs:this))!=F.DialogResult.OK)return;
    var path=LocalFolder(dlg.SelectedPath);
    if(!AllowedFolder(path)||TempRoots().Any(t=>Within(t,path)||Within(path,t))||d.cleanup.Any(t=>Within(t,path)||Within(path,t))){
     MessageBox.Show("Bu konum korunuyor, erişilemiyor veya başka bir temizlik klasörüyle çakışıyor.");return;
    }
    if(Confirm("Temizle düğmesine bastığında bu klasörün içeriği kalıcı olarak silinecek. Eklensin mi?\n"+path)){
     d.cleanup.Add(path);d.disabledFolders.Remove(path);RefreshClean();
    }
   }
  }finally{dialog=false;if(open&&page==8)Activate();}
 }
 bool EnabledClean(string path){return path==""?d.temp&&!d.tempRemoved:!d.disabledFolders.Contains(path,StringComparer.OrdinalIgnoreCase);}
 void ToggleFolder(string path,bool remove){
  if(cleaning)return;
  if(path==""){if(remove){d.tempRemoved=true;d.temp=false;}else{d.tempRemoved=false;d.temp=!d.temp;}}
  else if(remove){d.cleanup.Remove(path);d.disabledFolders.Remove(path);}
  else if(EnabledClean(path))d.disabledFolders.Add(path);else d.disabledFolders.RemoveAll(x=>String.Equals(x,path,StringComparison.OrdinalIgnoreCase));
  lastClean="";RefreshClean();
 }
 List<string> CleanList(){
  var paths=new List<string>();if(!d.tempRemoved)paths.Add("");
  foreach(string path in d.cleanup)if(!String.IsNullOrEmpty(path)&&!d.cleanup.Any(t=>t!=path&&(Within(t,path)||Within(path,t))))paths.Add(path);
  return paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
 }
 FrameworkElement FolderRow(string path,TextBlock size){
  bool temp=path=="",enabled=EnabledClean(path);
  var title=CleanLabel(temp?"Kullanıcı Temp":Path.GetFileName(path),13,white,true);title.MaxWidth=224;
  var detail=CleanLabel(temp?"Son 24 saat ve açık dosyalar korunur":path,11,soft);detail.MaxWidth=226;detail.Margin=new Thickness(0,3,0,0);
  size.Width=65;size.TextAlignment=TextAlignment.Right;size.Foreground=B("#C5D4E6");
  var ctl=Row(size,CleanSwitch(enabled,()=>ToggleFolder(path,false)),Circle("\uE711",()=>ToggleFolder(path,true),"Listeden kaldır",21,"#14FFFFFF",9));
  var folder=Box(Symbol("\uE8B7",17,"#9BC7FF"),"#213F91EF",11,7);folder.Margin=new Thickness(2,0,11,0);
  var row=Split(CleanLine(folder,Col(title,detail)),ctl);row.ToolTip=temp?detail.Text:path;row.IsEnabled=!cleaning;row.Margin=new Thickness(8,8,8,8);
  return row;
 }
 void CleanPrefs(){
  Heading("Temizleme klasörleri");
  Desc("Ek klasörlerde 24 saat kuralı yoktur. İçerik kalıcı olarak silinir. Kaldır düğmesi yalnızca listeden çıkarır.");
  var list=CleanList().Select(p=>(UIElement)FolderRow(p,T("",12))).ToList();
  list.Add(CleanButtons());Card(list.ToArray());
  Card(Setting("Alan ve bellek","Önce incele, sonra temizle.",Btn("Paneli aç",()=>{prefs.Hide();Go(8);},true)));
 }
 StackPanel CleanButtons(){
  var row=Row(CleanPill("＋ Klasör ekle",ChooseFolder));if(d.tempRemoved)row.Children.Add(Btn("＋ Temp",()=>ToggleFolder("",false)));return row;
 }
 static long FolderBytes(string path,bool preview,Func<bool> cancel=null){
  if(path!="")return CleanFolder(path,false,preview,cancel);
  long amount=0;
  foreach(var p in TempRoots().Distinct(StringComparer.OrdinalIgnoreCase)){if(cancel!=null&&cancel())break;amount+=CleanFolder(p,true,preview,cancel);}
  return amount;
 }
 async void CleanNow(){
  if(cleaning||testing||!open||page!=8||cleanAction==null||!cleanAction.IsEnabled)return;
  var paths=CleanList().Where(EnabledClean).ToArray();
  if(paths.Length==0)return;
  cleaning=true;Each(StartSpin);var time=Stopwatch.StartNew();long amount=0;
  try{
   Draw();
   amount=await Task.Run(()=>paths.Sum(p=>FolderBytes(p,false,()=>closing)));
   if(time.ElapsedMilliseconds<800)await Task.Delay(800-(int)time.ElapsedMilliseconds);
  }catch(Exception e){Fault(e);}
  finally{cleaning=false;Each(()=>{if(spin!=null)spin.BeginAnimation(RotateTransform.AngleProperty,null);});}
  if(closing)return;lastClean=Amount(amount)+" temizlendi";cleanedAt=DateTime.UtcNow;
  Each(()=>{if(cleanText!=null)cleanText.Text=Amount(amount);});
  if(open&&page==8)Draw();
  await Task.Delay(5000);if(!cleaning)Each(()=>{if(cleanText!=null)cleanText.Text="Temizle";});
 }
 async void MemoryPage(){
  int stamp=cleanGeneration;
  var total=CleanLabel(cleaning?"Temizleniyor…":"Hesaplanıyor…",22,white,true);total.MaxWidth=266;
  var note=CleanLabel(!cleaning&&(DateTime.UtcNow-cleanedAt).TotalMinutes<2?lastClean:"Seçili klasörler taranıyor",12,"#B4CBDA");note.Margin=new Thickness(0,3,0,0);
  bool pressed=false;var action=cleanAction=CleanPill("Temizle",()=>{if(pressed)CleanNow();pressed=false;},true);action.MouseLeftButtonDown+=delegate{pressed=true;};action.MouseLeave+=delegate{pressed=false;};action.IsEnabled=false;action.Opacity=.68;action.Width=112;action.Background=B("#374857");((TextBlock)action.Child).Foreground=B("#DAE5F4");
  var spinner=Shine(48);spinner.Margin=new Thickness(0,0,14,0);var rot=new RotateTransform();spinner.RenderTransformOrigin=new Point(.5,.5);spinner.RenderTransform=rot;
  if(cleaning)rot.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(800)){RepeatBehavior=RepeatBehavior.Forever});
  var hero=Glass(Split(CleanLine(spinner,Col(total,note)),action),20,18,"#FF1B434E","#FF202C45");hero.Margin=new Thickness(0,2,0,15);hero.BorderBrush=B("#358CE8D8");Add(hero);
  var sizes=new Dictionary<string,TextBlock>();
  var folders=Col();var paths=CleanList();
  foreach(var path in paths){var value=Txt(EnabledClean(path)?"…":"—",12,ice,true);sizes.Add(path,value);folders.Children.Add(FolderRow(path,value));}
  if(paths.Count==0)folders.Children.Add(T("Temizlenecek klasör seçilmedi.",12,soft));Add(Split(CleanLabel("Klasörler",15,white,true),CleanButtons()),CleanSection(folders));
  if(paths.Any(x=>x!=""&&EnabledClean(x)))Add(T("Ek klasörlerdeki içerik kalıcı olarak silinir.",12,"#FFCB8D"));
  var ramHead=Split(CleanLabel("Bellek kullanımı",15,white,true),CleanLabel("En yüksek 5 uygulama",12,soft));ramHead.Margin=new Thickness(0,14,0,5);Add(ramHead);
  var rows=Col();Add(CleanSection(rows));
  RenderRam(rows,stamp);
  if(cleaning||testing)return;
  long sum=0;
  foreach(var path in paths.Where(EnabledClean)){
   long bytes=await Task.Run(()=>FolderBytes(path,true,()=>stamp!=cleanGeneration||closing));
   if(stamp!=cleanGeneration||closing)return;
   sizes[path].Text=Amount(bytes);sum+=bytes;
  }
  total.Text=Amount(sum);if((DateTime.UtcNow-cleanedAt).TotalMinutes>=2||lastClean=="")note.Text=sum>0?"Temizlenebilir alan":"Temizlenecek dosya yok";
  action.IsEnabled=sum>0;if(sum>0){action.Opacity=1;action.Background=Fade("#A2F3DF","#72D2CD",45);((TextBlock)action.Child).Foreground=B("#0C2429");}
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct ProcInfo{
  public uint size,usage,id;public IntPtr heap;public uint module,threads,parent;public int priority;public uint flags;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string exe;
 }
 [DllImport("kernel32.dll")]static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32First(IntPtr snapshot,ref ProcInfo item);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32Next(IntPtr snapshot,ref ProcInfo item);
 [DllImport("kernel32.dll",EntryPoint="CloseHandle")]static extern bool ReleaseSnapshot(IntPtr h);
 class RamEntry{public int id;public DateTime born;public long bytes;public string path,name;public List<IntPtr> windows=new List<IntPtr>();}
 static List<RamEntry> MemoryLeaders(){
  var parents=new Dictionary<int,int>();
  var snapshot=CreateToolhelp32Snapshot(2,0);
  if(snapshot!=new IntPtr(-1))try{
   var info=new ProcInfo{size=(uint)Marshal.SizeOf(typeof(ProcInfo))};
   if(Process32First(snapshot,ref info))do{parents[(int)info.id]=(int)info.parent;}while(Process32Next(snapshot,ref info));
  }finally{ReleaseSnapshot(snapshot);}
  var roots=new Dictionary<int,RamEntry>();
  foreach(var w in Scan())try{
   int pid;GetWindowThreadProcessId(w.h,out pid);if(pid==myPid)continue;
   if(!roots.ContainsKey(pid))using(var p=Process.GetProcessById(pid)){
    string path=String.IsNullOrEmpty(w.path)?ImagePath(pid):w.path;
    string name=p.ProcessName;try{var desc=FileVersionInfo.GetVersionInfo(path).FileDescription;if(!String.IsNullOrWhiteSpace(desc))name=desc;}catch{}
    roots[pid]=new RamEntry{id=pid,born=p.StartTime,path=path,name=name};
   }
   roots[pid].windows.Add(w.h);
  }catch{}
  foreach(var proc in Process.GetProcesses())using(proc)try{
   int id=proc.Id;int owner=id;
   for(int n=0;n<64&&!roots.ContainsKey(owner)&&parents.ContainsKey(owner);n++)owner=parents[owner];
   RamEntry app;if(!roots.TryGetValue(owner,out app)||owner!=id&&(String.Equals(app.path,Explorer,StringComparison.OrdinalIgnoreCase)||proc.StartTime<app.born))continue;
   app.bytes+=proc.WorkingSet64;
  }catch{}
  return roots.Values.GroupBy(x=>String.IsNullOrEmpty(x.path)?x.id.ToString():x.path,StringComparer.OrdinalIgnoreCase)
   .Select(g=>{var entry=g.First();entry.bytes=g.Sum(x=>x.bytes);entry.windows=g.SelectMany(x=>x.windows).ToList();return entry;}).OrderByDescending(r=>r.bytes).Take(5).ToList();
 }
 async void RenderRam(StackPanel rows,int stamp){
  try{
   var items=await Task.Run(()=>MemoryLeaders());if(closing||stamp!=cleanGeneration)return;
   foreach(var item in items){

    var logo=new Image{Width=29,Height=29,Source=String.IsNullOrEmpty(item.path)?null:SystemIcon(item.path,32),Margin=new Thickness(5,0,13,0)};
    var button=CleanPill("Kapat",async ()=>{
     foreach(var h in item.windows){int pid;GetWindowThreadProcessId(h,out pid);if(pid!=0&&pid!=myPid&&!String.IsNullOrEmpty(item.path)&&String.Equals(ImagePath(pid),item.path,StringComparison.OrdinalIgnoreCase))PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);}
     await Task.Delay(650);if(stamp==cleanGeneration&&!closing){rows.Children.Clear();RenderRam(rows,stamp);}
    });
    if(rows.Children.Count>0)rows.Children.Add(LineH());
    rows.Children.Add(RamLine(item,items.First().bytes,button,logo));
   }
   if(items.Count==0)rows.Children.Add(T("Açık uygulama bulunamadı.",12,soft));
  }catch(Exception ex){Fault(ex);}
 }
}