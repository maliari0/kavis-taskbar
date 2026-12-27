using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Windows;
partial class Kavis {
 // Windows SQLite. Only paths and normalized filenames are stored.
 sealed class PathsDb:IDisposable {
  const string db="winsqlite3.dll";
  [DllImport(db,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_open16(string path,out IntPtr handle);
  [DllImport(db)]static extern int sqlite3_busy_timeout(IntPtr h,int ms);
  [DllImport(db,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_prepare16_v2(IntPtr h,string sql,int bytes,out IntPtr stmt,IntPtr tail);
  [DllImport(db,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_bind_text16(IntPtr stmt,int i,string s,int bytes,IntPtr copy);
  [DllImport(db)]static extern int sqlite3_step(IntPtr stmt);
  [DllImport(db)]static extern IntPtr sqlite3_column_text16(IntPtr stmt,int col);
  [DllImport(db)]static extern int sqlite3_reset(IntPtr stmt);
  [DllImport(db)]static extern int sqlite3_finalize(IntPtr stmt);
  [DllImport(db)]static extern int sqlite3_close(IntPtr h);
  IntPtr handle,add;
  static void Ok(int n){if(n!=0)throw new IOException("SQLite "+n);}
  IntPtr Stmt(string sql){IntPtr p;Ok(sqlite3_prepare16_v2(handle,sql,-1,out p,IntPtr.Zero));return p;}
  void Bind(IntPtr s,int index,string str){Ok(sqlite3_bind_text16(s,index,str,-1,new IntPtr(-1)));}
  public PathsDb(string path,bool write){
   try{
    Ok(sqlite3_open16(path,out handle));sqlite3_busy_timeout(handle,1400);
    if(write){Sql("PRAGMA journal_mode=WAL");Sql("PRAGMA synchronous=NORMAL");
     Sql("CREATE TABLE IF NOT EXISTS files(path TEXT PRIMARY KEY COLLATE NOCASE, name TEXT, gen TEXT) WITHOUT ROWID");
     add=Stmt("INSERT OR REPLACE INTO files VALUES(?,?,?)");}
   }catch{Dispose();throw;}
  }
  public List<string> Sql(string sql,params string[] args){
   IntPtr p=Stmt(sql);
   try{
    for(int i=0;i<args.Length;i++)Bind(p,i+1,args[i]);
    var rows=new List<string>();int rc;
    while((rc=sqlite3_step(p))==100)rows.Add(Marshal.PtrToStringUni(sqlite3_column_text16(p,0)));
    if(rc!=101)Ok(rc);return rows;
   }finally{sqlite3_finalize(p);}
  }
  public void Put(string path,string gen){
   try{Bind(add,1,path);Bind(add,2,Simple(Path.GetFileName(path)));Bind(add,3,gen);int rc=sqlite3_step(add);if(rc!=101)Ok(rc);}finally{sqlite3_reset(add);}
  }
  public List<string> Query(string key){
   if(key.Length==0)return new List<string>();
   return Sql("SELECT path FROM files WHERE instr(name,?1)>0 ORDER BY (name=?1) DESC, (instr(name,?1)=1) DESC,length(name),path LIMIT 240",key);
  }
  public int Count(){return int.Parse(Sql("SELECT count(*) FROM files")[0]);}
  public void Dispose(){if(add!=IntPtr.Zero)sqlite3_finalize(add);if(handle!=IntPtr.Zero)sqlite3_close(handle);handle=add=IntPtr.Zero;}
 }
 static string DbPath{get{return Path.Combine(dir,"dosyalar.db");}}
 class FileIndex {
  readonly string[] roots;readonly string path;
  readonly HashSet<string> edits=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  readonly List<FileSystemWatcher> watchers=new List<FileSystemWatcher>();
  readonly AutoResetEvent work=new AutoResetEvent(false);
  public volatile bool stopped,rescan=true,busy;
  public volatile int total,revision;
  public volatile string error="";
  Thread worker;
  public FileIndex(string db,string[] sources){path=db;roots=sources;}
  public void Begin(){worker=new Thread(Run);worker.IsBackground=true;worker.Priority=ThreadPriority.BelowNormal;worker.Start();}
  public void Stop(){stopped=true;work.Set();}
  public bool Joined(){return worker==null||!worker.IsAlive;}
  public void Refresh(){rescan=true;work.Set();}
  void Enqueue(string p){
   if(stopped||Ignore(p))return;
   lock(edits){if(edits.Count<25000)edits.Add(p);else rescan=true;}work.Set();
  }
  void Subscribe(string root){
   try{
    var watcher=new FileSystemWatcher(root){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName,InternalBufferSize=32768};
    watcher.Created+=(o,e)=>Enqueue(e.FullPath);watcher.Deleted+=(o,e)=>Enqueue(e.FullPath);
    watcher.Renamed+=(o,e)=>{Enqueue(e.OldFullPath);Enqueue(e.FullPath);};
    watcher.Error+=delegate{rescan=true;};watchers.Add(watcher);watcher.EnableRaisingEvents=true;
   }catch{error="Bazı klasörler yalnızca düzenli taramada güncelleniyor.";}
  }
  static bool Ignore(string p){
   if(p.StartsWith(dir.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))return true;
   var lower=("\\"+p+"\\").ToLowerInvariant();
   foreach(var s in skip)if(lower.Contains(s))return true;
   return false;
  }
  static readonly string[] skip={@"\windows\",@"\program files\",@"\program files (x86)\",@"\appdata\",@"\programdata\",@"\$recycle.bin\",@"\system volume information\",@"\.git\",@"\node_modules\",@"\.vs\",@"\recovery\"};
  static bool Allowed(string name){
   try{
    var attr=File.GetAttributes(name);
    return (attr&(FileAttributes.Hidden|FileAttributes.System|FileAttributes.ReparsePoint))==0;
   }catch{return false;}
  }
  bool Eligible(string name){
   for(string p=name;!String.IsNullOrEmpty(p);p=Path.GetDirectoryName(p)){
    if(roots.Contains(p,StringComparer.OrdinalIgnoreCase))return true;
    if(!Allowed(p))return false;
   }
   return false;
  }
  void Walk(PathsDb db,IEnumerable<string> starts,string stamp,bool full){
   var todo=new Queue<string>(starts);int count=0;
   db.Sql("BEGIN");
   while(todo.Count>0&&!stopped){
    string folder=todo.Dequeue();
    if(!Directory.Exists(folder)||Ignore(folder))continue;
    try{
     foreach(string file in Directory.EnumerateFileSystemEntries(folder)){
      if(stopped)break;if(Ignore(file)||!Allowed(file))continue;
      if(Directory.Exists(file))todo.Enqueue(file);
      db.Put(file,stamp);count++;
      if(count%1400==0){
       db.Sql("COMMIT");revision++;if(full)total=count;
       if(full){bool changed;lock(edits)changed=edits.Count>0;if(changed)Changes(db,stamp);}
       Thread.Sleep(12);db.Sql("BEGIN");
      }
     }
    }catch(UnauthorizedAccessException){}catch(DirectoryNotFoundException){}catch(PathTooLongException){}catch(IOException){}
   }
   if(full&&!stopped)db.Sql("DELETE FROM files WHERE gen<>?",stamp);
   db.Sql("COMMIT");total=db.Count();revision++;
  }
  void Changes(PathsDb db,string stamp){
   string[] arr;lock(edits){arr=edits.ToArray();edits.Clear();}
   if(arr.Length==0)return;
   var dirs=new List<string>();db.Sql("BEGIN");
   foreach(var changed in arr){
    if(stopped)break;
    try{
     if(Eligible(changed)){
      db.Put(changed,stamp);if(Directory.Exists(changed))dirs.Add(changed);
     }else{
      db.Sql("DELETE FROM files WHERE path=?",changed);
      db.Sql("DELETE FROM files WHERE path>=?1 AND path<?2",changed+"\\",changed+"]");
     }
    }catch(ArgumentException){}catch(PathTooLongException){}catch(IOException){}
   }
   db.Sql("COMMIT");
   if(dirs.Count>0)Walk(db,dirs,stamp,false);
   total=db.Count();revision++;
  }
  void Run(){
   try{
    foreach(var root in roots)Subscribe(root);
    using(var db=new PathsDb(path,true)){
     string stamp="";total=db.Count();DateTime next=DateTime.Now;
     while(!stopped){
      if(rescan||DateTime.Now>=next){
       rescan=false;busy=true;stamp=DateTime.UtcNow.Ticks.ToString();Walk(db,roots,stamp,true);busy=false;next=DateTime.Now.AddMinutes(30);
      }
      if(stopped)break;
      Changes(db,stamp);
      if(work.WaitOne(3000))Thread.Sleep(165);
     }
    }
   }catch(Exception x){error="Dizin durdu. Yenile ile tekrar dene. "+x.GetType().Name;busy=false;}
   finally{foreach(var w in watchers)w.Dispose();}
  }
 }
 FileIndex catalog;
 string indexScope="";
 int requestNo,dbVersion=-1;
 bool restartIndex;
 DateTime nextAppScan;
 List<Hit> diskHits=new List<Hit>();
 string lastQuery="";
 string[] Sources(){
  var list=new List<string>();
  string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
  foreach(var f in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.MyDocuments,Environment.SpecialFolder.MyMusic,Environment.SpecialFolder.MyPictures,Environment.SpecialFolder.MyVideos})list.Add(Environment.GetFolderPath(f));
  list.Add(Path.Combine(home,"Downloads"));
  if(d.allDisks){
   foreach(var drive in DriveInfo.GetDrives())try{if(drive.DriveType==DriveType.Fixed&&drive.IsReady)list.Add(drive.RootDirectory.FullName);}catch{}
  }
  if(!String.IsNullOrWhiteSpace(d.findFolder))list.Add(d.findFolder);
  var roots=new List<string>();
  foreach(string p in list.Where(x=>!String.IsNullOrWhiteSpace(x)&&Directory.Exists(x)).OrderBy(x=>x.Length)){
   if(!roots.Any(r=>(p+"\\").StartsWith(r.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase)))roots.Add(p);
  }
  return roots.ToArray();
 }
 void StopCatalog(){if(catalog!=null)catalog.Stop();requestNo++;}
 void RefreshCatalog(){
  if(testing)return;
  StopCatalog();diskHits.Clear();lastQuery="";restartIndex=true;CheckCatalog();
 }
 void StartCatalog(){
  if(testing||closing)return;
  try{
   Directory.CreateDirectory(dir);
   nextAppScan=DateTime.Now.AddMinutes(5);
   string[] roots=d.findFiles?Sources():new string[0];
   indexScope=String.Join("\n",roots);
   string scopeFile=Path.Combine(dir,"dizin.txt");
   if(!d.findFiles||!File.Exists(scopeFile)||File.ReadAllText(scopeFile)!=indexScope){
    foreach(var suffix in new[]{"","-wal","-shm"})if(File.Exists(DbPath+suffix))File.Delete(DbPath+suffix);
    if(File.Exists(scopeFile))File.Delete(scopeFile);
    if(d.findFiles)File.WriteAllText(scopeFile,indexScope);
   }
   catalog=null;if(!d.findFiles)return;
   catalog=new FileIndex(DbPath,roots);catalog.Begin();
  }catch{catalog=null;indexScope="Dizin başlatılamadı";}
 }
 string IndexLabel(){
  if(!d.findFiles)return "Dosya araması kapalı";
  if(catalog==null)return "Dizin bekleniyor";
  if(catalog.error!="")return catalog.error;
  return catalog.total.ToString("N0",tr)+" dosya ve klasör  ·  "+(catalog.busy?"Taranıyor":"Değişiklikler izleniyor");
 }
 void CheckCatalog(){
  if(restartIndex&&(catalog==null||catalog.Joined())){restartIndex=false;StartCatalog();}
  if(DateTime.Now>=nextAppScan&&!indexing){nextAppScan=DateTime.Now.AddMinutes(5);IndexLocal();}
  if(catalog!=null&&dbVersion!=catalog.revision){
   dbVersion=catalog.revision;
   if(finder!=null&&finder.IsVisible&&query.Text.Length>0){lastQuery="";FetchFiles();}
   if(prefs!=null&&prefs.IsVisible&&section==3)PaintPrefs();
  }
 }
 bool fileSearchPending;
 async void FetchFiles(){
  string raw=query.Text.Trim(),key=Simple(raw);
  if(raw==lastQuery)return;lastQuery=raw;diskHits.Clear();fileSearchPending=false;int id=++requestNo;
  if(!d.findFiles||key==""||catalog==null||!File.Exists(DbPath))return;
  fileSearchPending=true;await Task.Delay(110);if(id!=requestNo||closing)return;
  try{
   var paths=await Task.Run(()=>{using(var db=new PathsDb(DbPath,false))return db.Query(key);});
   if(closing||id!=requestNo||query.Text.Trim()!=raw||!d.findFiles)return;
   diskHits=paths.Select(path=>new Hit(2,Path.GetFileName(path),Path.GetDirectoryName(path),path,()=>Run(path))).ToList();
   fileSearchPending=false;if(finder!=null&&finder.IsVisible){var old=selectedHit>0&&selectedHit<results.Count?results[selectedHit]:null;double scroll=resultScroll.VerticalOffset;FindNow();if(old!=null){int n=results.FindIndex(x=>x.path==old.path&&x.title==old.title);if(n>=0){SelectHit(n,false);resultScroll.ScrollToVerticalOffset(scroll);}}}
  }catch{if(id==requestNo){fileSearchPending=false;if(finder!=null&&finder.IsVisible)FindNow();}}
 }
 Hit Calculate(string input){
  string data=input.Trim().TrimStart('=').Replace(',','.').Replace('×','*').Replace('÷','/');
  if(data.Length<3||data.Length>90||!data.Any(x=>"+-*/%".Contains(x))||data.Any(x=>!"0123456789.+-*/%() ".Contains(x)))return null;
  try{
   var dt=new System.Data.DataTable();dt.Locale=CultureInfo.InvariantCulture;
   string value=Convert.ToString(dt.Compute(data,""),tr);
   return new Hit(4,value,"Sonucu kopyala","",()=>Clipboard.SetText(value),"\uE8EF");
  }catch{return null;}
 }
}
