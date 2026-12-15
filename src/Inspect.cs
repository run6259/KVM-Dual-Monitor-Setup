using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Linq;
using System.Runtime.InteropServices;

// 설정 변경이나 GPU 브랜드에 의존하지 않는 두 번째 PC용 검사기
public class Inspect {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern bool GetMonitorInfo(IntPtr monitor, [In, Out] byte[] data);
 [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(CCD.PT p,int flags);
 public static string Describe(CCD.View v){
  var b=new byte[104];CCD.W(b,0,104);
  IntPtr h=MonitorFromPoint(new CCD.PT{x=v.X+1,y=v.Y+1},0);
  bool good=GetMonitorInfo(h,b);
  string g=good?System.Text.Encoding.Unicode.GetString(b,40,64).Split('\0')[0]:"?";
  return v+" logical="+g+" primary="+(good&&(CCD.I(b,36)&1)!=0)+" connected="+v.Available;
 }
 static string State(){
  var paths=CCD.Read().Views().Select(Describe).OrderBy(x=>x).ToArray();
  return "논리="+CCD.GetSystemMetrics(80)+" 경로="+paths.Length+" "+String.Join(" | ",paths);
 }
 static int Main(string[] args){
  var prev=CCD.SetThreadDpiAwarenessContext(new IntPtr(-4));
  bool check=args.Length==1&&args[0]=="check";
  try{
   Console.WriteLine("KVM 진단 | 화면 설정을 변경하지 않습니다.");
   Console.WriteLine("창 제목·화면 이미지는 수집하지 않습니다. 장치 모델, 프로세스 이름과 창 좌표는 로컬에 기록됩니다.");
   Console.WriteLine(State());
   if(!check){
    Console.WriteLine("시작하려면 Enter를 누르세요. 5초 후 다른 PC로 전환해 15초 뒤 돌아오세요.");
    Console.ReadLine();
   }
   string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"logs");
   Directory.CreateDirectory(dir);
   string file=Path.Combine(dir,"Inspect-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
   string first=State(),old=first;
   int count=0,errors=0,changes=0;long last=0,gap=0,returned=-1;
   var fast=new Fast();
   using(var w=new StreamWriter(file+".txt",false,System.Text.Encoding.UTF8)){
    w.AutoFlush=true;
    w.WriteLine(DateTime.Now.ToString("o"));
    w.WriteLine("0 "+first);
    Console.WriteLine("측정 시작. 최대 90초입니다.");
    var t=Stopwatch.StartNew();
    fast.Start(file+"-windows.txt");
    try{
     while(t.ElapsedMilliseconds<(check?1500:90000)){
      Thread.Sleep(90);
      try{
       string cur=State();long now=t.ElapsedMilliseconds;count++;
       gap=Math.Max(gap,now-last);last=now;
       if(cur!=old){
        old=cur;changes++;w.WriteLine(now+" "+cur);
        Console.WriteLine("경로 변화 "+now+"ms");
       }
       if(cur!=first) returned=-1;
       else if(changes>0&&returned<0) returned=now;
       if(returned>=0&&now-returned>7000)break;
      }catch(Exception e){errors++;returned=-1;w.WriteLine(t.ElapsedMilliseconds+" 조회 실패 "+e.Message);}
     }
    }finally{fast.End();}
    string end="표본 "+count+" / 전환 경로 변화 "+changes+" / 조회 실패 "+errors+" / 최대 조회 간격 "+gap+"ms";
    string result=changes==0?"경로 변화 미검출. 실제 전환 여부는 별도 확인하세요.":(returned>=0?"시작 경로 재검출. 창과 배율은 로그를 대조하세요.":"시작 경로 복귀 미확인.");
    w.WriteLine(end);w.WriteLine(result);Console.WriteLine(end);Console.WriteLine(result);
   }
   Console.WriteLine("로컬 기록 "+file);
   return 0;
  }catch(Exception e){Console.WriteLine(e.Message);return 1;}
  finally{CCD.SetThreadDpiAwarenessContext(prev);if(!check){Console.WriteLine("종료하려면 Enter를 누르세요.");Console.ReadLine();}}
 }
}
