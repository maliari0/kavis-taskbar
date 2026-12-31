using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
partial class Kavis {
 [StructLayout(LayoutKind.Sequential)]struct FogPoint{public int x,y;}
 [StructLayout(LayoutKind.Sequential,Pack=1)]struct FogBlend{public byte op,flags,alpha,format;}
 [StructLayout(LayoutKind.Sequential)]struct FogInfo{public int size;public IntPtr screen,to,extent,source,from;public int key;public IntPtr blend;public int flags;public IntPtr dirty;}
 [StructLayout(LayoutKind.Sequential)]struct FogBits{public int size,width,height;public short planes,depth;public int compression,image,xppm,yppm,used,important;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="CreateWindowExW")]static extern IntPtr FogCreate(int ex,string kind,string name,int style,int x,int y,int w,int h,IntPtr owner,IntPtr menu,IntPtr module,IntPtr data);
 [DllImport("user32.dll",EntryPoint="DestroyWindow")]static extern bool FogDestroy(IntPtr h);
 [DllImport("user32.dll",EntryPoint="UpdateLayeredWindowIndirect")]static extern bool FogUpdate(IntPtr h,ref FogInfo info);
 [DllImport("gdi32.dll",EntryPoint="CreateCompatibleDC")]static extern IntPtr FogDC(IntPtr dc);
 [DllImport("gdi32.dll",EntryPoint="DeleteDC")]static extern bool FogFreeDC(IntPtr dc);
 [DllImport("gdi32.dll",EntryPoint="SelectObject")]static extern IntPtr FogSelect(IntPtr dc,IntPtr item);
 [DllImport("gdi32.dll",EntryPoint="CreateDIBSection")]static extern IntPtr FogSection(IntPtr dc,ref FogBits info,int use,out IntPtr bits,IntPtr file,int offset);

 // Işığın yumuşak bulutları küçük bir ızgarada hesaplanır, sonra büyütülür.
 // WPF saydam bir pencerede ekran kartı olmadan nokta başına çok iş yapar ve dört kenarda bir çekirdeği dolduruyordu.
 // Bu yüzden canlı ışıkta bulutlar WPF'ye hiç uğramadan, ışık penceresinin hemen altındaki kendi penceresine yazılır.
 sealed class FogField {
  readonly int along,deep;int cx,cy;
  float[] field;int[] small;int cols,rows,side;double wide,tall;
  int left,top,right,bottom;bool shown;
  Rect hole;double holeRound;
  IntPtr host;
  public FogField(int cellAlong,int cellDeep){along=cellAlong;deep=cellDeep;}
  public bool Direct{get{return host!=IntPtr.Zero;}}

  public void Attach(Window owner){
   host=new WindowInteropHelper(owner).Handle;
   owner.IsVisibleChanged+=delegate{if(!owner.IsVisible)Blank();};owner.Closed+=delegate{Release();};
  }
  // Kenar boyunca "length", ekranın içine doğru "depth". Kendi penceresinde kenarın yönü burada çevrilir.
  public void Begin(double length,double depth,int edge=0){
   side=Direct?edge:0;bool turned=side%2==1;wide=turned?depth:length;tall=turned?length:depth;cx=turned?deep:along;cy=turned?along:deep;
   int c=Math.Max(1,(int)Math.Ceiling(wide/cx)),r=Math.Max(1,(int)Math.Ceiling(tall/cy));
   if(field==null||c!=cols||r!=rows){cols=c;rows=r;field=new float[c*r*4];small=new int[c*r];image=null;}
   else Array.Clear(field,0,field.Length);
   left=cols;top=rows;right=bottom=0;hole=Rect.Empty;
  }
  public void Cut(Rect r,double round){
   if(side==1)r=new Rect(wide-r.Bottom,r.Left,r.Height,r.Width);else if(side==2)r=new Rect(wide-r.Right,tall-r.Bottom,r.Width,r.Height);else if(side==3)r=new Rect(r.Top,tall-r.Right,r.Height,r.Width);
   hole=r;holeRound=Math.Min(round,Math.Min(r.Width,r.Height)/2);
  }
  void Reach(int x0,int y0,int x1,int y1){left=Math.Min(left,x0);top=Math.Min(top,y0);right=Math.Max(right,x1+1);bottom=Math.Max(bottom,y1+1);}
  void Put(int k,Color c,float alpha){
   float rest=1-alpha;field[k]=field[k]*rest+c.B*alpha;field[k+1]=field[k+1]*rest+c.G*alpha;field[k+2]=field[k+2]*rest+c.R*alpha;field[k+3]=field[k+3]*rest+255*alpha;
  }
  // Ortada tam, yarıçapın %48'inde "knee", kenarda sıfır olan yuvarlak geçiş.
  public void Puff(Color color,double x,double y,double rx,double ry,double amount,double knee){
   double px=x,py=y;if(side==1){x=wide-py;y=px;}else if(side==2){x=wide-px;y=tall-py;}else if(side==3){x=py;y=tall-px;}
   if(side%2==1){double q=rx;rx=ry;ry=q;}
   if(amount<=0||rx<=0||ry<=0||x+rx<=0||y+ry<=0||x-rx>=wide||y-ry>=tall)return;
   float mid=(float)knee,a=(float)Math.Min(1,amount);
   int x0=Math.Max(0,(int)((x-rx)/cx)),x1=Math.Min(cols-1,(int)((x+rx)/cx)),y0=Math.Max(0,(int)((y-ry)/cy)),y1=Math.Min(rows-1,(int)((y+ry)/cy));
   Reach(x0,y0,x1,y1);
   for(int j=y0;j<=y1;j++){
    double v=((j+.5)*cy-y)/ry;v*=v;if(v>=1)continue;
    int k=(j*cols+x0)*4;
    for(int i=x0;i<=x1;i++,k+=4){
     double u=((i+.5)*cx-x)/rx,q=u*u+v;if(q>=1)continue;
     float f=(float)Math.Sqrt(q);Put(k,color,a*(f<.48f?1-(1-mid)*f/.48f:mid*(1-f)/.52f));
    }
   }
  }
  // Kenardan içeri doğru sönen düz ışık.
  public void Strip(Color color,double band,double amount){
   if(amount<=0||band<=0)return;
   for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
    double x=(i+.5)*cx,y=(j+.5)*cy,v=side==0?y:side==1?wide-x:side==2?tall-y:x;if(v>=band)continue;
    Put((j*cols+i)*4,color,(float)(Math.Min(1,amount)*(1-Math.Max(0,v)/band)));Reach(i,j,i,j);
   }
  }
  // Genel parlaklık bulutlar birleştikten sonra uygulanır, yoksa üst üste binen yerler fazla parlar.
  public void Fade(double level,Func<double,double> across=null,Func<double,double> down=null){
   var m=new float[cols];for(int i=0;i<cols;i++)m[i]=(float)(level*(across==null?1:across((i+.5)*cx)));
   for(int j=top;j<bottom;j++){
    float n=down==null?1:(float)down((j+.5)*cy);
    for(int i=left,k=(j*cols+left)*4;i<right;i++,k+=4){float q=n*m[i];field[k]*=q;field[k+1]*=q;field[k+2]*=q;field[k+3]*=q;}
   }
  }
  void Pack(){for(int i=0,k=0;i<small.Length;i++,k+=4)small[i]=(int)(field[k]+.5f)|(int)(field[k+1]+.5f)<<8|(int)(field[k+2]+.5f)<<16|(int)(field[k+3]+.5f)<<24;}

  // Ayar önizlemesi ve testler için: aynı ızgara WPF içinde çizilir.
  WriteableBitmap image;
  public void Draw(DrawingContext g){
   if(Direct){Present();return;}
   if(right<=left)return;
   if(image==null)image=new WriteableBitmap(cols,rows,96,96,PixelFormats.Pbgra32,null);
   Pack();image.WritePixels(new Int32Rect(0,0,cols,rows),small,cols*4,0);g.DrawImage(image,new Rect(0,0,cols*cx,rows*cy));
  }

  IntPtr sheet,dc,bitmap,old,bits;int width,height;int[] line,upper,lower,spotX,mixX;int mapped;double mapScale;R last;
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  static int Mix(int a,int b,int t){
   if((a|b)==0)return 0;
   unchecked{uint s=(uint)(256-t),n=(uint)t,p=(uint)a,q=(uint)b;
    return (int)((((p&0xFF00FF)*s+(q&0xFF00FF)*n)>>8)&0xFF00FF|((p>>8&0xFF00FF)*s+(q>>8&0xFF00FF)*n)&0xFF00FF00);}
  }
  void Widen(int row,int[] into,int from,int to){
   int start=Math.Max(0,Math.Min(rows-1,row))*cols;
   for(int x=from;x<to;x++){int i=spotX[x];into[x]=Mix(small[start+Math.Max(0,i)],small[start+Math.Min(cols-1,i+1)],mixX[x]);}
  }
  void Surface(int w,int h){
   if(sheet==IntPtr.Zero)sheet=FogCreate(0x80000|0x20|0x80|0x08000000|8,"Static","Kavis • Işık bulutu",unchecked((int)0x80000000),0,0,1,1,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
   if(w==width&&h==height)return;
   FreeSurface();width=w;height=h;dc=FogDC(IntPtr.Zero);
   var info=new FogBits{size=40,width=w,height=-h,planes=1,depth=32};bitmap=FogSection(dc,ref info,0,out bits,IntPtr.Zero,0);old=FogSelect(dc,bitmap);
   line=new int[w];upper=new int[w];lower=new int[w];spotX=new int[w];mixX=new int[w];mapped=0;last=new R();
  }
  void FreeSurface(){
   if(dc!=IntPtr.Zero){FogSelect(dc,old);FogFreeDC(dc);}if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);
   dc=bitmap=bits=IntPtr.Zero;width=height=0;
  }
  void Present(){
   R place;if(right<=left||bottom<=top||!GetWindowRect(host,out place)||place.r<=place.l||place.b<=place.t)return;
   Surface(place.r-place.l,place.b-place.t);if(bits==IntPtr.Zero||sheet==IntPtr.Zero)return;
   double scale=width/wide;
   if(mapped!=cols||mapScale!=scale){
    mapped=cols;mapScale=scale;for(int x=0;x<width;x++){double p=(x+.5)/(cx*scale)-.5;int i=(int)Math.Floor(p);spotX[x]=i;mixX[x]=(int)((p-i)*256);}
   }
   Pack();
   // Yalnızca bulutun şimdi ve bir önceki karede ulaştığı bölge yazılır.
   var now=new R{l=Math.Max(0,(int)((left-1)*cx*scale)),t=Math.Max(0,(int)((top-1)*cy*scale)),r=Math.Min(width,(int)Math.Ceiling((right+1)*cx*scale)),b=Math.Min(height,(int)Math.Ceiling((bottom+1)*cy*scale))};
   var area=last.r>last.l?new R{l=Math.Min(now.l,last.l),t=Math.Min(now.t,last.t),r=Math.Max(now.r,last.r),b=Math.Max(now.b,last.b)}:now;last=now;
   int row=Int32.MinValue;
   for(int y=area.t;y<area.b;y++){
    double p=(y+.5)/(cy*scale)-.5;int j=(int)Math.Floor(p),mix=(int)((p-j)*256);
    if(j!=row){
     if(j==row+1){var swap=upper;upper=lower;lower=swap;}else Widen(j,upper,area.l,area.r);
     Widen(j+1,lower,area.l,area.r);row=j;
    }
    for(int x=area.l;x<area.r;x++)line[x]=Mix(upper[x],lower[x],mix);
    if(!hole.IsEmpty)Bore((y+.5)/scale,scale);
    Marshal.Copy(line,area.l,new IntPtr(bits.ToInt64()+((long)y*width+area.l)*4),area.r-area.l);
   }
   Push(place,area);
   if(!shown){shown=true;SetWindowPos(sheet,host,0,0,0,0,1|2|0x10|0x40);}
  }
  // Dock'un ya da çentiğin durduğu yer boş bırakılır.
  void Bore(double y,double scale){
   if(y<hole.Top||y>hole.Bottom)return;
   double d=Math.Max(0,Math.Max(hole.Top+holeRound-y,y-hole.Bottom+holeRound)),inset=holeRound-Math.Sqrt(Math.Max(0,holeRound*holeRound-d*d));
   double a=(hole.Left+inset)*scale,b=(hole.Right-inset)*scale;
   int from=Math.Max(0,(int)Math.Ceiling(a)),to=Math.Min(width,(int)Math.Floor(b));
   if(to>from)Array.Clear(line,from,to-from);
   if(from>0&&from-1<width)line[from-1]=Mix(0,line[from-1],(int)(256*(1-(from-a))));
   if(to>=0&&to<width)line[to]=Mix(0,line[to],(int)(256*(1-(b-to))));
  }
  void Push(R place,R area){
   var size=new FogPoint{x=width,y=height};var to=new FogPoint{x=place.l,y=place.t};var from=new FogPoint();var blend=new FogBlend{alpha=255,format=1};
   var pins=new[]{GCHandle.Alloc(size,GCHandleType.Pinned),GCHandle.Alloc(to,GCHandleType.Pinned),GCHandle.Alloc(from,GCHandleType.Pinned),GCHandle.Alloc(blend,GCHandleType.Pinned),GCHandle.Alloc(area,GCHandleType.Pinned)};
   try{
    var info=new FogInfo{size=Marshal.SizeOf(typeof(FogInfo)),extent=pins[0].AddrOfPinnedObject(),to=pins[1].AddrOfPinnedObject(),from=pins[2].AddrOfPinnedObject(),blend=pins[3].AddrOfPinnedObject(),dirty=pins[4].AddrOfPinnedObject(),source=dc,flags=2};
    FogUpdate(sheet,ref info);
   }finally{foreach(var p in pins)p.Free();}
  }
  public bool Shown{get{return shown;}}
  public int At(int x,int y){return bits==IntPtr.Zero?0:Marshal.ReadInt32(bits,(int)(y*(height/tall))*width*4+(int)(x*(width/wide))*4);}
  public void Blank(){if(shown){shown=false;SetWindowPos(sheet,IntPtr.Zero,0,0,0,0,1|2|4|0x10|0x80);}}
  void Release(){shown=false;host=IntPtr.Zero;if(sheet!=IntPtr.Zero)FogDestroy(sheet);sheet=IntPtr.Zero;FreeSurface();}
 }
 void FogChecks(){
  var w=new Window();StyleWindow(w);w.ShowActivated=false;w.Left=w.Top=-900;w.Content=new System.Windows.Controls.Border{Width=200,Height=80};w.Show();
  var fog=new FogField(8,4);fog.Attach(w);
  fog.Begin(200,80);fog.Puff(Colors.Red,100,2,90,50,.8,.5);fog.Cut(new Rect(80,0,40,30),6);fog.Draw(null);
  Check(fog.Shown&&fog.At(40,4)!=0,"light cloud drawn in its own window");
  Check(fog.At(100,10)==0&&fog.At(100,40)!=0,"light cloud leaves the dock area empty");
  fog.Begin(200,80);fog.Puff(Colors.Red,20,2,16,10,.8,.5);fog.Draw(null);
  Check(fog.At(20,2)!=0&&fog.At(100,40)==0&&fog.At(150,4)==0,"previous light cloud is cleaned up");
  fog.Begin(80,200,1);fog.Puff(Colors.Red,40,2,30,30,.8,.5);fog.Draw(null);Check(fog.At(198,40)!=0&&fog.At(4,40)==0,"light cloud turns with the screen edge");
  fog.Blank();Check(!fog.Shown,"light cloud hides");w.Close();Check(!fog.Direct,"light cloud closes with its window");
 }
}
