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

 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern uint GetLongPathName(string path,System.Text.StringBuilder name,uint length);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,EntryPoint="CreateFileW")]static extern Microsoft.Win32.SafeHandles.SafeFileHandle OpenClean(string path,uint access,uint share,IntPtr sec,uint disposition,uint flags,IntPtr template);
 [DllImport("kernel32.dll")]static extern bool SetFileInformationByHandle(Microsoft.Win32.SafeHandles.SafeFileHandle handle,int kind,ref int flag,uint length);
 static string LocalFolder(string path){
  try{
   if(String.IsNullOrWhiteSpace(path)||!System.Text.RegularExpressions.Regex.IsMatch(path,@"^[a-zA-Z]:\\")||path.Substring(2).Contains(":"))return null;
   path=Path.GetFullPath(path).TrimEnd('\\');
   if(path.Length<4||!Directory.Exists(path)||new DriveInfo(path.Substring(0,3)).DriveType!=DriveType.Fixed)return null;
   var name=new System.Text.StringBuilder(1024);uint n=GetLongPathName(path,name,1024);
   if(n==0||n>=1024)return null;
   path=name.ToString();
   for(var a=new DirectoryInfo(path);a!=null;a=a.Parent)if((a.Attributes&FileAttributes.ReparsePoint)!=0)return null;
   return path;
  }catch{return null;}
 }
 static bool Within(string path,string parent){
  return (path.TrimEnd('\\')+"\\").StartsWith(parent.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);
 }
 static bool AllowedFolder(string input){
  var path=LocalFolder(input);if(path==null)return false;
  if(path.Split('\\').Length==3&&Within(path,Path.Combine(Path.GetPathRoot(path),"Users")))return false;
  foreach(var kind in new[]{Environment.SpecialFolder.Windows,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.CommonApplicationData}){
   var p=Environment.GetFolderPath(kind);if(p!=""&&(Within(path,p)||Within(p,path)))return false;
  }
  foreach(var p in new[]{Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),dir,AppDomain.CurrentDomain.BaseDirectory})
   if(Within(p,path))return false;
  return !Within(path,dir);
 }
 static IEnumerable<string> TempRoots(){
  string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  var standard=Path.Combine(local,"Temp");
  foreach(string folder in new[]{standard,Environment.GetEnvironmentVariable("TEMP"),Environment.GetEnvironmentVariable("TMP")}){
   var path=LocalFolder(folder);
   if(path!=null&&AllowedFolder(path)&&new[]{"temp","tmp"}.Contains(Path.GetFileName(path).ToLowerInvariant())&&Within(path,Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)))yield return path;
  }
 }
 static long Sweep(string path,DateTime cutoff,bool remove=false,bool previewOnly=false,Func<bool> cancel=null){
  long bytes=0;
  try{
   using(var parent=OpenClean(path,0,3,IntPtr.Zero,3,0x02200000,IntPtr.Zero)){
    if(parent.IsInvalid||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return 0;
    bool old=Directory.GetLastWriteTimeUtc(path)<cutoff;
    foreach(var entry in Directory.EnumerateFileSystemEntries(path))try{
     if(cancel!=null&&cancel())return bytes;
     var attr=File.GetAttributes(entry);if((attr&FileAttributes.ReparsePoint)!=0)continue;
     if((attr&FileAttributes.Directory)!=0){bytes+=Sweep(entry,cutoff,true,previewOnly,cancel);continue;}
     if((attr&(FileAttributes.ReadOnly|FileAttributes.System))!=0)continue;
     using(var f=OpenClean(entry,0x10080,0,IntPtr.Zero,3,0x00200000,IntPtr.Zero)){
      if(f.IsInvalid)continue;
      var info=new FileInfo(entry);
      if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.LastWriteTimeUtc>=cutoff||info.CreationTimeUtc>=cutoff)continue;
      long length=info.Length;int flag=1;
      if(previewOnly||SetFileInformationByHandle(f,4,ref flag,4))bytes+=length;
     }
    }catch{}
    if(!old)remove=false;
   }
   if(remove&&!previewOnly)Directory.Delete(path,false);
  }catch{}
  return bytes;
 }
 static long CleanFolder(string path,bool temp,bool previewOnly=false,Func<bool> cancel=null){
  if(!AllowedFolder(path))return 0;
  string root=LocalFolder(path);if(root==null)return 0;
  return Sweep(root,temp||TempRoots().Any(t=>Within(root,t)||Within(t,root))?DateTime.UtcNow.AddDays(-1):DateTime.MaxValue,false,previewOnly,cancel);
 }
 bool cleaning;TextBlock cleanText;RotateTransform spin;
 void BindClean(Border b,FrameworkElement ico,TextBlock text){
  cleanText=text;ico.RenderTransformOrigin=new Point(.5,.5);ico.RenderTransform=spin=new RotateTransform();
  if(cleaning)StartSpin();
  b.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Go(8);};
 }
 void StartSpin(){if(spin!=null)spin.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(800)){RepeatBehavior=RepeatBehavior.Forever});}
}
