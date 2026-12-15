using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;
public class Fast {
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Probe.Rect r);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 volatile bool quit;Thread thread;
 public void Start(string path){
  thread=new Thread(()=>Run(path));thread.IsBackground=true;thread.Start();
 }
 public void End(){quit=true;thread.Join(3000);}
 void Run(string path){
  var ctx=CCD.SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{
   using(var w=new StreamWriter(path)){
    w.AutoFlush=true;var time=Stopwatch.StartNew();
    var targets=new Dictionary<IntPtr,string>();var cache=new Dictionary<IntPtr,string>();
    foreach(string line in Probe.Windows().Split(new[]{" | "},StringSplitOptions.None)){
     var f=line.Split(' ');if(f.Length!=6||f[0]=="explorer"||f[0]=="pwsh"||f[0]=="NVIDIA")continue;
     targets[new IntPtr(Int64.Parse(f[2]))]=f[0]+" "+f[2];
    }
    int n=0;long last=0,gap=0;string desktop="";
    w.WriteLine(DateTime.Now.ToString("o"));
    while(!quit){
     var t=time.ElapsedMilliseconds;n++;gap=Math.Max(gap,t-last);last=t;
     var d=CCD.GetSystemMetrics(80)+" "+CCD.GetSystemMetrics(76)+","+CCD.GetSystemMetrics(77)+" "+CCD.GetSystemMetrics(78)+"x"+CCD.GetSystemMetrics(79)+" "+CCD.GetSystemMetrics(0)+"x"+CCD.GetSystemMetrics(1);
     if(d!=desktop){w.WriteLine(t+" desktop "+d);desktop=d;}
     foreach(var item in targets){
      var h=item.Key;Probe.Rect r;
      string s=IsWindow(h)&&GetWindowRect(h,out r)?r.l+","+r.t+" "+(r.r-r.l)+"x"+(r.b-r.t)+" dpi="+GetDpiForWindow(h)+" min="+IsIconic(h):"closed";
      if(!cache.ContainsKey(h)||cache[h]!=s){w.WriteLine(t+" "+item.Value+" "+s);cache[h]=s;}
     }
     Thread.Sleep(10);
    }
    w.WriteLine("samples="+n+" maxgap="+gap+"ms");
   }
  }catch(Exception e){File.AppendAllText(path,e.Message);}
  finally{CCD.SetThreadDpiAwarenessContext(ctx);}
 }
}
