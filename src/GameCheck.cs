using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Linq;
class GameCheck {
 static bool Fits(CCD.View[] v,bool paired){
  if(v.Length!=(paired?4:2)||CCD.GetSystemMetrics(80)!=2)return false;
  foreach(string key in new[]{"MTT1337-256","MTT1337-257","SAC2750","SAME0B3"}.Take(paired?4:2)){
   var m=v.SingleOrDefault(x=>(x.ID=="MTT1337"?x.ID+"-"+x.Target:x.ID)==key);
   bool main=key=="MTT1337-256"||key=="SAC2750";
   if(m==null||m.Available==0||m.Dpi!=96||m.X!=(main?0:-1920)||m.Y!=0||m.Width!=(main?2560:1920)||m.Height!=(main?1440:1080)||!(Math.Abs(m.Hz-(main?165:60))<0.02))return false;
  }return true;
 }
 static void Main(string[] args){
  bool test=args.Length==1&&args[0]=="check";
  try{
   if(!Fits(CCD.Read().Views(),true))throw new Exception("서브컴을 선택하고 저장된 복제 두 쌍을 확인하세요.");
   if(!test){
    Console.WriteLine("게임이 창 모드로 실행 중이면 Enter를 누르고 게임으로 돌아가세요.");
    Console.WriteLine("10초 뒤부터 90초간 측정합니다. 10초 기다린 뒤 본컴으로 15초 전환하고 돌아오세요.");
    Console.WriteLine("창 이름과 화면 내용은 수집하지 않습니다. 프로세스명과 좌표를 로컬에 기록합니다.");
    Console.ReadLine();Thread.Sleep(10000);
   }
   string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"logs");Directory.CreateDirectory(dir);
   string path=Path.Combine(dir,DateTime.Now.ToString("yyyyMMdd-HHmmss"));
   var fast=new Fast();var timer=Stopwatch.StartNew();long last=0,gap=0;int away=0,fail=0,wrong=0,count=0;long back=-1;
   using(var log=new StreamWriter(path+".txt")){
    string old=null;log.AutoFlush=true;
    fast.Start(path+"-windows.txt");
    try{
     while(timer.ElapsedMilliseconds<(test?1200:90000)){
      try{
       var a=CCD.Read().Views();var now=timer.ElapsedMilliseconds;
       gap=Math.Max(gap,now-last);last=now;count++;
       string s=String.Join(" | ",a.Select(x=>x.ToString()).ToArray());
       if(old!=s){log.WriteLine(now+" "+s);old=s;}
       if(Fits(a,false)){away++;back=-1;}
       else if(Fits(a,true)){if(away>=25&&back<0)back=now;}
       else if(a.Length!=4||!Fits(a.Where(x=>x.ID=="MTT1337").ToArray(),false)){wrong++;}
       if(back>0&&now-back>6000)break;
      }catch(Exception e){fail++;log.WriteLine(timer.ElapsedMilliseconds+" 조회 오류 "+e.Message);}
      Thread.Sleep(90);
     }
    }finally{fast.End();}
    string summary=String.Format("표본 {0} / 가상 두 대만 활성 {1} / 구성 불일치 {2} / 조회 오류 {3} / 최대 간격 {4}ms",count,away,wrong,fail,gap);
    string note=(back>0&&wrong==0&&fail==0&&Fits(CCD.Read().Views(),true))?"측정 표본에서 듀얼 배치 유지. 게임은 창 로그와 실제 화면을 확인하세요.":"전환 미확인 또는 검사 필요. 로그를 확인하세요.";
    log.WriteLine(summary);log.WriteLine(note);Console.WriteLine(summary);Console.WriteLine(note);Console.WriteLine(path);
   }
  }catch(Exception e){Console.WriteLine(e.Message);Environment.ExitCode=1;}
  if(!test){Console.WriteLine("Enter로 종료");Console.ReadLine();}
 }
}
