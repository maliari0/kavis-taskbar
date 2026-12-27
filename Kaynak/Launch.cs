using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

partial class Kavis {
 [ComImport,Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]class ActivatorApp{}
 [ComImport,Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface LaunchManager {
  [PreserveSig]int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)]string id,[MarshalAs(UnmanagedType.LPWStr)]string args,uint flags,out uint pid);
 }
 static void ActivatePackage(string id){
  object instance=new ActivatorApp();
  try{
   uint pid;int result=((LaunchManager)instance).ActivateApplication(id,null,0,out pid);
   if(result<0)Marshal.ThrowExceptionForHR(result);
  }finally{Marshal.ReleaseComObject(instance);}
 }
 static bool IsExecutable(string path){
  string ext=Path.GetExtension(path);
  return String.Equals(ext,".exe",StringComparison.OrdinalIgnoreCase)||String.Equals(ext,".lnk",StringComparison.OrdinalIgnoreCase)||String.Equals(ext,".appref-ms",StringComparison.OrdinalIgnoreCase);
 }
 static void LaunchPath(string path){
  if(!File.Exists(path))throw new FileNotFoundException("Uygulama bulunamadı. Arama dizinini yenile.\n"+path);
  var info=new ProcessStartInfo{FileName=path,UseShellExecute=true,Verb="open"};
  if(path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))info.WorkingDirectory=Path.GetDirectoryName(path);
  using(Process started=Process.Start(info)){}
 }
 static bool IsFolderLink(string file){
  if(!file.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))return false;
  object sh=null,link=null;
  try{
   sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   link=((dynamic)sh).CreateShortcut(file);
   string p=((dynamic)link).TargetPath;
   return !String.IsNullOrEmpty(p)&&!p.StartsWith(@"\\")&&Directory.Exists(p);
  }catch{return false;}finally{if(link!=null)Marshal.ReleaseComObject(link);if(sh!=null)Marshal.ReleaseComObject(sh);}
 }
 static int Score(Hit h,string term){
  int n=Rank(term,h.match);
  if(term=="")return h.detail=="Sabitlenen"?100:h.kind==3?60:h.kind==1?40:0;
  bool app=h.kind==1;
  if(app&&h.path!=null){
   string alias=Simple(Path.GetFileNameWithoutExtension(h.path));
   if(alias!=h.match)n=Math.Max(n,Rank(term,alias)-8);
  }
  if(n<0)return -1;
  if(app&&n>50000)n+=71000;
  if(h.kind==4&&n>=79000)n+=25000;
  if(h.kind==3)n+=100;
  if(h.detail=="Sabitlenen")n+=60;
  return n;
 }
 // Shell icon lookup runs on one STA. The UI thread only receives frozen images.
 class PicJob{public int px;public string path;public List<WeakReference> views=new List<WeakReference>();}
 readonly Queue<PicJob> pendingPics=new Queue<PicJob>();
 readonly Dictionary<string,PicJob> loadingPics=new Dictionary<string,PicJob>(StringComparer.OrdinalIgnoreCase);
 bool readingPics;
 FrameworkElement FastIcon(Hit h){
  int pixels=(int)Math.Ceiling(46*PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11);
  ImageSource existing;
  if(iconCache.TryGetValue(h.path,out existing)&&(!(existing is System.Windows.Media.Imaging.BitmapSource)||((System.Windows.Media.Imaging.BitmapSource)existing).PixelWidth>=pixels)){
   if(existing!=null)return new Image{Source=existing,Width=34,Height=34};
   return Art(33,"\uECAA","#465575","#1E243A");
  }
  var target=new Border{Width=34,Height=34,Child=Art(33,"\uECAA","#465575","#1E243A")};
  PicJob job;
  if(!loadingPics.TryGetValue(h.path,out job)){
   job=new PicJob{path=h.path,px=pixels};loadingPics.Add(h.path,job);
   lock(pendingPics){pendingPics.Enqueue(job);if(!readingPics){
    readingPics=true;var t=new Thread(PictureWorker){IsBackground=true,Priority=ThreadPriority.BelowNormal};
    t.SetApartmentState(ApartmentState.STA);t.Start();
   }}
  }
  job.views.Add(new WeakReference(target));return target;
 }
 void PictureWorker(){
  while(!closing){
   PicJob job;
   lock(pendingPics){if(pendingPics.Count==0){readingPics=false;return;}job=pendingPics.Dequeue();}
   ImageSource result=SystemIcon(job.path,job.px)??IconFor(job.path,IntPtr.Zero,job.px,false);
   if(closing||Dispatcher.HasShutdownStarted)return;
   Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
    PicJob current;if(!loadingPics.TryGetValue(job.path,out current)||current!=job)return;loadingPics.Remove(job.path);
    if(iconCache.Count>=48)iconCache.Clear();iconCache[job.path]=result;
    if(result!=null)foreach(var weak in job.views){
     var b=weak.Target as Border;if(b!=null)b.Child=new Image{Source=result,Width=34,Height=34};
    }
   }));
  }
 }
}
