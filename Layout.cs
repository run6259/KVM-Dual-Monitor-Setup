using System;
using System.IO;
using System.Linq;
using System.Threading;
class Layout {
 static string Key(CCD.View x){return x.ID=="MTT1337"?x.ID+"-"+x.Target:x.ID;}
 static bool Good(CCD c,bool dual){
  var a=c.Views();
  if(a.Length!=(dual?4:2)||CCD.GetSystemMetrics(80)!=2)return false;
  foreach(var id in new[]{"SAC2750","SAME0B3","MTT1337-256","MTT1337-257"}.Take(dual?4:2)){
   var x=a.SingleOrDefault(t=>Key(t)==id);
   bool main=id=="SAC2750"||id=="MTT1337-256";
   if(x==null||x.Available==0||x.Width!=(main?2560:1920)||x.Height!=(main?1440:1080)||x.X!=(main?0:-1920)||x.Y!=0||x.Dpi!=96||!(Math.Abs(x.Hz-(main?165:60))<0.02))return false;
  }return true;
 }
 static int Run(string cmd){
  var before=CCD.Read();var v=before.Views();
  foreach(var x in v)Console.WriteLine(x);
  if(cmd=="status"){Console.WriteLine("논리 화면 수 {0}",CCD.GetSystemMetrics(80));return 0;}
  if(!new[]{"test","pair","physical","check-pair","check-physical","save-pair"}.Contains(cmd))throw new Exception("명령 확인");
  bool dual=!cmd.EndsWith("physical");
  if(v.Any(x=>x.ID!="SAC2750"&&x.ID!="SAME0B3"&&x.ID!="MTT1337")||v.Count(x=>x.ID=="SAC2750"&&x.Tech==10)!=1||v.Count(x=>x.ID=="SAME0B3"&&x.Tech==5)!=1||v.Any(x=>x.Available==0)||before.Check(false,false)!=0)throw new Exception("서브컴에서 두 실물 모니터를 확인하세요.");
  var c=CCD.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"backup",dual?"paired.bin":"physical.bin"));
  if(c.P.Length!=(dual?288:144)||c.M.Length!=(dual?768:384))throw new Exception("백업 크기 불일치");
  var ids=dual?new[]{"SAC2750","MTT1337-256","SAME0B3","MTT1337-257"}:new[]{"SAC2750","SAME0B3"};
  for(int i=0;i<ids.Length;i++){
   int k=i*72;var x=v.SingleOrDefault(t=>Key(t)==ids[i]);
   if(x==null)throw new Exception("활성 경로 없음 "+ids[i]);
   if(x.Target!=CCD.I(c.P,k+28)||x.Tech!=CCD.I(c.P,k+36)||x.Flags!=9)throw new Exception("대상 단자 변경");
   int src=x.Index*72;
   Array.Copy(before.P,src,c.P,k,12);Array.Copy(before.P,src+20,c.P,k+20,12);
   foreach(int m in new[]{(int)BitConverter.ToUInt16(c.P,k+14),(int)BitConverter.ToUInt16(c.P,k+34),(int)BitConverter.ToUInt16(c.P,k+32)}){
    int o=m*64;bool source=CCD.I(c.M,o)==1;
    Array.Copy(before.P,src+(source?0:20),c.M,o+8,8);CCD.W(c.M,o+4,source?x.Source:x.Target);
   }
  }
  int rc=c.Check(false,false);Console.WriteLine("검증 {0}",rc);
  if(rc!=0||cmd.StartsWith("check-"))return rc;
  if(cmd=="save-pair"&&!Good(before,true))throw new Exception("현재 복제 상태 확인 필요");
  bool ok=false,commit=false;
  try{
   if(!Good(before,dual)){
    rc=c.Check(true,false);if(rc!=0)throw new Exception("임시 적용 실패 "+rc);
    Thread.Sleep(1800);
   }
   var now=CCD.Read();if(!Good(now,dual))throw new Exception("모드 불일치");
   if(cmd!="test"){
    if(now.Check(false,false)!=0)throw new Exception("재검증 실패");
    commit=true;rc=now.Check(true,true);if(rc!=0)throw new Exception("저장 실패 "+rc);
    Thread.Sleep(1500);
   }
   ok=Good(CCD.Read(),dual);if(!ok)throw new Exception("변경 확인 실패");
   Console.WriteLine(cmd=="test"?"임시 적용 확인":"저장 및 재조회 완료");return 0;
  }finally{if(!ok)Console.WriteLine("이전 상태 복귀 코드 {0}",before.Check(true,commit));}
 }
 static int Main(string[] args){try{return Run(args.Length==1?args[0]:"status");}catch(Exception e){Console.WriteLine(e.Message);return 1;}}
}
