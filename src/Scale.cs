using System;
using System.Runtime.InteropServices;
public class Scale {
 [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo([In,Out] byte[] b);
 [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo([In] byte[] b);
 public static string Query(CCD c,int ix,bool set){
  var a=c.Views();var v=a[ix];byte[] b=new byte[32];CCD.W(b,0,-3);CCD.W(b,4,32);Array.Copy(c.P,ix*72,b,8,12);
  int rc=DisplayConfigGetDeviceInfo(b);
  if(rc!=0)throw new Exception("DPI 조회 "+rc);
  int min=CCD.I(b,20),cur=CCD.I(b,24),max=CCD.I(b,28);
  string s=v.ID+" "+v.Target+" min="+min+" current="+cur+" max="+max;
  if(set){
   if(v.ID!="MTT1337"||v.Target!=256||v.Width!=2560||v.Height!=1440||v.Dpi!=120||min!=-1||cur!=0||max<0||a.Length!=2||a[1-ix].ID!="MTT1337"||a[1-ix].Target!=257)throw new Exception("DPI 대상 불일치 "+s);
   CCD.W(b,0,-4);CCD.W(b,4,24);CCD.W(b,20,min);
   int code=DisplayConfigSetDeviceInfo(b);if(code!=0)throw new Exception("DPI 설정 "+code);
  }
  return s;
 }
}
