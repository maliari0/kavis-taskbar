using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;
// Alt + Tab. Açık pencereler ekranının kartlarını kullanır: bütün pencereler, en son kullanılan önde, farenin olduğu ekranda.
partial class Kavis {
 [DllImport("user32.dll")]static extern void SwitchToThisWindow(IntPtr h,bool alt);
 // Tuş dinleyicisinin kararı. Yutulan tuşun bırakılması da yutulur, geri kalan her tuş Windows'a geçer.
 readonly HashSet<int> eaten=new HashSet<int>();
 volatile bool altOn;
 bool KeysWanted{get{return d.dock&&d.winMenu||d.altTab||d.clipMenu;}}
 bool TakeKey(int vk,bool down,bool alt,bool ctrl,bool shift,bool win,Func<bool> full,out Action act,out bool mask){
  act=null;mask=false;bool isAlt=vk==18||vk==164||vk==165;
  if(!down){
   if(eaten.Remove(vk))return true;
   if(altOn&&isAlt){altOn=false;act=AltDone;}
   return false;
  }
  if(eaten.Contains(vk)&&(vk==27||vk==13||vk==46||vk==0x56))return true;
  if(altOn&&!alt&&!isAlt)altOn=false;
  if(vk==9&&alt&&!ctrl&&!win&&d.altTab&&(altOn||!full())){mask=!altOn;altOn=true;eaten.Add(vk);int step=shift?-1:1;act=()=>AltStep(step);return true;}
  if(altOn&&alt){
   if(vk>=37&&vk<=40){var key=vk==37?Key.Left:vk==38?Key.Up:vk==39?Key.Right:Key.Down;eaten.Add(vk);act=()=>AltMove(key);return true;}
   if(vk==46){eaten.Add(vk);act=()=>AltMove(Key.Delete);return true;}
   if(vk==27||vk==13){altOn=false;eaten.Add(vk);act=vk==27?(Action)AltCancel:AltDone;return true;}
  }
  if(vk==0x56&&win&&!alt&&!ctrl&&!shift&&d.clipMenu&&!full()){mask=true;eaten.Add(vk);act=ClipPanel;return true;}
  return false;
 }
 // Windows, tek başına bırakılan Alt'ı menü, Windows tuşunu Başlat sayar. Boş bir tuş bunu önler.
 static void MaskModifier(){SendInput(2,new[]{new Input{type=1,vk=0xE8},new Input{type=1,vk=0xE8,flags=2}},40);}

 // Windows, öne geçme hakkını son girdiyi veren programa tanır. Hareketsiz bir fare girdisi bu hakkı alır.
 static bool BringFront(IntPtr h){
  if(h==IntPtr.Zero||!IsWindow(h))return false;if(GetForegroundWindow()==h)return true;
  SendInput(1,new[]{new Input()},40);SetForegroundWindow(h);if(GetForegroundWindow()==h)return true;
  SwitchToThisWindow(h,true);return GetForegroundWindow()==h;
 }

 List<Win> altList;int altPick;DispatcherTimer altShow;bool stageAlt;System.Drawing.Point altMouse;
 static List<Win> Recent(List<Win> all,IntPtr front){return all.OrderBy(w=>w.h==front?0:1).ToList();}
 void AltStep(int step){
  if(altList==null){
   CloseStages(false);if(editing)return;
   var front=GetForegroundWindow();altList=Recent(testing?wins:Scan(),front);
   if(altList.Count==0){altList=null;return;}
   bool here=altList[0].h==front||testing;altPick=step<0?altList.Count-1:here&&altList.Count>1?1:0;
   // Hızlıca basıp bırakınca ekran hiç açılmaz, doğrudan önceki pencereye geçilir.
   if(altShow==null){altShow=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(80)};altShow.Tick+=delegate{altShow.Stop();Safe(ShowAlt);};}
   altShow.Start();return;
  }
  if(stageAlt){var s=stages[0];int n=s.cards.Count;if(n>0)PickCard(s,((s.pick<0?0:s.pick+step)%n+n)%n);}
  else altPick=((altPick+step)%altList.Count+altList.Count)%altList.Count;
 }
 void ShowAlt(){
  if(altList==null||StageOpen)return;
  if(finder!=null&&finder.IsVisible)finder.Hide();if(board!=null&&board.IsVisible)board.Hide();if(player!=null&&player.IsVisible)player.Hide();
  if(activeDockMenu!=null)activeDockMenu.IsOpen=false;if(open)Fold();ClosePreview();
  AimAtCursor();stageAlt=true;stageBefore=GetForegroundWindow();altMouse=F.Cursor.Position;
  var s=TakeStage(view);s.find.Visibility=Visibility.Hidden;stages=new List<Stage>{s};
  FillStage(s,altList,false);PickCard(s,altPick);ShowStage(s);Attach(s);PlaceThumbs(1);Reveal();
  stageTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};stageTimer.Tick+=delegate{
   // Kilit ekranı gibi bir durumda Alt'ın bırakıldığı kaçabilir.
   if(stageAlt&&!testing&&GetAsyncKeyState(18)>=0){altOn=false;AltDone();return;}SyncStages();
  };stageTimer.Start();
  if(!testing)PaintBackdrops(stages);
 }
 void AltMove(Key key){
  if(altList==null)return;if(!stageAlt){altShow.Stop();ShowAlt();}
  if(stageAlt)StageKey(stages[0],key);
 }
 void AltCancel(){if(altShow!=null)altShow.Stop();altList=null;if(stageAlt)CloseStages(false);}
 void AltDone(){
  if(altList==null)return;
  var h=IntPtr.Zero;
  if(stageAlt){var s=stages[0];if(s.pick>=0&&s.pick<s.cards.Count)h=s.cards[s.pick].win.h;}else h=altList[altPick].h;
  AltCancel();if(h==IntPtr.Zero||testing)return;
  if(IsIconic(h))ShowWindowAsync(h,9);BringFront(h);
 }
 void SwitcherChecks(){
  bool tab=d.altTab,clip=d.clipMenu;Action act;bool mask;Func<bool> no=()=>false,yes=()=>true;var keep=wins;eaten.Clear();altOn=false;
  Check(!new Data().altTab&&!new Data().clipMenu,"Alt Tab and Win V are left to Windows by default");
  d.altTab=d.clipMenu=false;
  Check(!TakeKey(9,true,true,false,false,false,no,out act,out mask)&&!TakeKey(0x56,true,false,false,false,true,no,out act,out mask)&&act==null,"turned off keys pass through");
  d.altTab=d.clipMenu=true;
  Check(!TakeKey(9,true,false,false,false,false,no,out act,out mask)&&!TakeKey(9,true,true,true,false,false,no,out act,out mask)&&!TakeKey(0x56,true,false,true,false,false,no,out act,out mask),"Tab, AltGr Tab and Ctrl V pass through");
  Check(!TakeKey(9,true,true,false,false,false,yes,out act,out mask)&&!altOn,"full screen games keep Alt Tab");
  Check(TakeKey(9,true,true,false,false,false,no,out act,out mask)&&mask&&altOn&&TakeKey(9,false,true,false,false,false,no,out act,out mask),"Alt Tab is taken with its release");
  Check(TakeKey(9,true,true,false,true,false,no,out act,out mask)&&!mask&&act!=null&&TakeKey(9,false,true,false,true,false,no,out act,out mask),"Shift goes back");
  Check(!TakeKey(65,true,true,false,false,false,no,out act,out mask)&&altOn,"other keys pass through while switching");
  Check(!TakeKey(164,false,false,false,false,false,no,out act,out mask)&&act!=null&&!altOn,"releasing Alt chooses and still reaches Windows");
  Check(!TakeKey(27,true,true,false,false,false,no,out act,out mask),"Alt Esc is untouched otherwise");
  Check(TakeKey(0x56,true,false,false,false,true,no,out act,out mask)&&mask&&act!=null&&TakeKey(0x56,true,false,false,false,true,no,out act,out mask)&&act==null&&TakeKey(0x56,false,false,false,false,true,no,out act,out mask)&&eaten.Count==0,"Win V opens once while held");
  Check(!TakeKey(0x56,true,false,false,false,false,no,out act,out mask),"plain V is typed");
  var a=new IntPtr(1);var b=new IntPtr(2);var c=new IntPtr(3);
  Check(String.Join(",",Recent(new List<Win>{new Win{h=a},new Win{h=b},new Win{h=c}},b).Select(w=>w.h.ToInt32()))=="2,1,3","current window comes first");
  wins=new List<Win>{new Win{h=mainHandle,title="Bir",path="",key="bir"},new Win{h=mainHandle,title="İki",path="",key="iki"},new Win{h=mainHandle,title="Üç",path="",key="uc"}};
  AltStep(1);Check(altPick==1&&!StageOpen,"quick press shows nothing");AltStep(1);Check(altPick==2,"second Tab before the screen opens");AltDone();Check(altList==null&&!StageOpen,"quick release switches");
  AltStep(1);altShow.Stop();ShowAlt();Check(stageAlt&&stages.Count==1&&stages[0].pick==1&&stages[0].cards.Count==3,"held Alt Tab shows every window on one screen");
  AltStep(1);Check(stages[0].pick==2,"Tab moves to the next card");AltStep(1);Check(stages[0].pick==0,"selection wraps around");AltStep(-1);Check(stages[0].pick==2,"Shift Tab moves back");
  AltDone();Check(!StageOpen&&!stageAlt&&altList==null,"releasing Alt closes the screen");
  AltStep(-1);Check(altPick==2,"Shift Tab starts at the end");AltMove(Key.Left);Check(stageAlt,"arrow opens the screen at once");AltCancel();Check(!StageOpen,"Escape cancels switching");
  AltStep(1);ShowAlt();altShow.Stop();Overview();Check(!StageOpen&&!stageAlt,"Windows key closes the switcher");AltDone();
  wins=keep;d.altTab=tab;d.clipMenu=clip;eaten.Clear();altOn=false;
 }
}
