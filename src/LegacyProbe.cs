using System;
using System.Runtime.InteropServices;

// 검사기 자신이 만든 Direct3D 9 장치만 사용합니다.
public sealed class LegacyProbe : IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Params {
  public uint w,h,format,count,multi,quality,swap;public IntPtr window;
  public int windowed,depth;public uint depthFormat,flags,hz,interval;
 }
 [StructLayout(LayoutKind.Sequential)] struct Message {
  public IntPtr h;public uint id; public IntPtr w,l;public uint time;public int x,y;public uint extra;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex,string cls,string title,uint style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr inst,IntPtr param);
 [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool PeekMessage(out Message m,IntPtr h,uint a,uint b,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr DispatchMessage(ref Message m);
 [DllImport("d3d9.dll")] static extern IntPtr Direct3DCreate9(uint sdk);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Create(IntPtr obj,uint adapter,uint type,IntPtr window,uint flags,ref Params pp,out IntPtr device);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Check(IntPtr obj);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Present(IntPtr obj,IntPtr a,IntPtr b,IntPtr c,IntPtr d);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Clear(IntPtr obj,uint count,IntPtr rect,uint flags,uint color,float z,uint stencil);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Reset(IntPtr obj,ref Params pp);
 static T Fn<T>(IntPtr obj,int slot) where T:class{
  return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size),typeof(T)) as T;
 }
 IntPtr window,d3d,dev;
 public int frames,failures,resets,creates;
 public string state="시작";
 Params Mode(){return new Params{count=1,swap=1,window=window,windowed=1,interval=0x80000000};}
 public LegacyProbe(){
  window=CreateWindowEx(0x08000088,"STATIC","KVM 9",0x90c00000,2220,170,145,72,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
  if(window==IntPtr.Zero)throw new Exception("검사 창 생성 실패");
  Recreate();
 }
 void Release(){
  if(dev!=IntPtr.Zero){Marshal.Release(dev);dev=IntPtr.Zero;}
  if(d3d!=IntPtr.Zero){Marshal.Release(d3d);d3d=IntPtr.Zero;}
 }
 public void Recreate(){
  Release();creates++;d3d=Direct3DCreate9(32);
  if(d3d==IntPtr.Zero){state="D3D9 초기화 실패";return;}
  Params p=Mode();
  int rc=Fn<Create>(d3d,16)(d3d,0,1,window,0x40,ref p,out dev);
  state="생성 "+rc.ToString("X8");
 }
 public void Tick(){
  Message m;while(PeekMessage(out m,IntPtr.Zero,0,0,1))DispatchMessage(ref m);
  if(dev==IntPtr.Zero){failures++;return;}
  int rc=Fn<Check>(dev,3)(dev);
  if((uint)rc==0x88760869u){
   Params p=Mode();resets++;
   rc=Fn<Reset>(dev,16)(dev,ref p);
   state="재설정 "+rc.ToString("X8");if(rc!=0)failures++;return;
  }
  if(rc!=0){failures++;state="상태 "+rc.ToString("X8");return;}
  rc=Fn<Clear>(dev,43)(dev,0,IntPtr.Zero,1,0xff174059u+(uint)((frames/8)%64),1,0);
  if(rc==0)rc=Fn<Present>(dev,17)(dev,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
  if(rc==0){frames++;state="정상";}else{failures++;state="출력 "+rc.ToString("X8");}
 }
 public void Dispose(){Release();if(window!=IntPtr.Zero){DestroyWindow(window);window=IntPtr.Zero;}}
}
