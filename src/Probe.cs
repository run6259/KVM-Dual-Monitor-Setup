using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
public class Probe : IDisposable {
 [StructLayout(LayoutKind.Sequential)] public struct Rect {public int l,t,r,b;}
 [StructLayout(LayoutKind.Sequential)] struct Msg {public IntPtr h;public uint id;public IntPtr w,l;public uint time;public int x,y;public uint extra;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex,string c,string title,uint style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr inst,IntPtr param);
 [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 delegate bool EnumCallback(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumCallback cb,IntPtr data);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool PeekMessage(out Msg m,IntPtr h,uint a,uint b,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr DispatchMessage(ref Msg m);
 delegate IntPtr Proc(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")] static extern IntPtr SetProc(IntPtr h,int idx,IntPtr ptr);
 [DllImport("user32.dll",EntryPoint="CallWindowProcW")] static extern IntPtr Call(IntPtr p,IntPtr h,uint msg,IntPtr w,IntPtr l);
 [StructLayout(LayoutKind.Sequential)] struct Desc {public uint width,height,num,den,fmt,scan,scale,samples,quality,usage,count;public IntPtr window;public uint windowed,effect,flags;}
 [DllImport("d3d11.dll")] static extern int D3D11CreateDeviceAndSwapChain(IntPtr a,uint type,IntPtr sw,uint opt,IntPtr levels,uint n,uint sdk,ref Desc desc,out IntPtr chain,out IntPtr dev,out uint level,out IntPtr ctx);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Present(IntPtr ptr,uint interval,uint flags);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Reason(IntPtr ptr);
 static T Fn<T>(IntPtr obj,int slot) where T:class{return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size),typeof(T)) as T;}
 IntPtr hwnd,old,dev,chain,ctx;Proc wnd;Present present;Reason reason;
 public int changes,devices,frames,err,occluded,removed,other;public string events="";
 IntPtr Handler(IntPtr h,uint m,IntPtr w,IntPtr l){
  if(m==126){changes++;events+=DateTime.Now.ToString("HH:mm:ss.fff")+" WM_DISPLAYCHANGE "+(l.ToInt64()&65535)+"x"+((l.ToInt64()>>16)&65535)+"\n";}
  if(m==537){devices++;events+=DateTime.Now.ToString("HH:mm:ss.fff")+" WM_DEVICECHANGE "+w+"\n";}
  return Call(old,h,m,w,l);
 }
 public Probe(int x){
  hwnd=CreateWindowEx(0x08000088,"STATIC","KVM",0x90c00000,x,80,140,70,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
  if(hwnd==IntPtr.Zero)throw new Exception("창 오류");
  wnd=Handler;old=SetProc(hwnd,-4,Marshal.GetFunctionPointerForDelegate(wnd));
  if(old==IntPtr.Zero)throw new Exception("이벤트 오류");
  Desc d=new Desc{den=1,fmt=28,samples=1,usage=32,count=2,window=hwnd,windowed=1,effect=4};uint level;
  int rc=D3D11CreateDeviceAndSwapChain(IntPtr.Zero,1,IntPtr.Zero,0,IntPtr.Zero,0,7,ref d,out chain,out dev,out level,out ctx);
  if(rc!=0)throw new Exception("D3D11 "+rc);
  present=Fn<Present>(chain,8);reason=Fn<Reason>(dev,39);
 }
 public void Tick(){
  Msg m;while(PeekMessage(out m,IntPtr.Zero,0,0,1))DispatchMessage(ref m);
  int r=present(chain,0,0);if(r==0)frames++;else if(r<0)err=r;else if(r==0x087a0001)occluded++;else other=r;
  removed=reason(dev);
 }
 public string State(){return String.Format("display={0} device={1} frames={2} error={3} removed={4} occluded={5} other={6}",changes,devices,frames,err,removed,occluded,other);}
 public void Dispose(){if(ctx!=IntPtr.Zero)Marshal.Release(ctx);if(chain!=IntPtr.Zero)Marshal.Release(chain);if(dev!=IntPtr.Zero)Marshal.Release(dev);if(hwnd!=IntPtr.Zero){SetProc(hwnd,-4,old);DestroyWindow(hwnd);}}
 public static string Windows(){
  var rows=new List<string>();
  EnumWindows(delegate(IntPtr h,IntPtr arg){
   if(!IsWindowVisible(h))return true;
   int pid;GetWindowThreadProcessId(h,out pid);Rect r;
   if(!GetWindowRect(h,out r)||r.r<=r.l||r.b<=r.t)return true;
   try{using(var p=Process.GetProcessById(pid)){string name=p.ProcessName;
    if(name=="ShellExperienceHost"||name=="TextInputHost"||name=="SearchHost"||name=="StartMenuExperienceHost")return true;
    rows.Add(name+" "+pid+" "+h+" "+r.l+","+r.t+" "+(r.r-r.l)+"x"+(r.b-r.t)+" "+(IsIconic(h)?"min":"open"));}}
   catch{}return true;},IntPtr.Zero);
  rows.Sort();return String.Join(" | ",rows);
 }
}
