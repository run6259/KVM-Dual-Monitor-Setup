using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Linq;
using System.Collections.Generic;
public class CCD {
 [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags,out uint n,out uint m);
 [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags,ref uint n,[Out] byte[] p,ref uint m,[Out] byte[] a,IntPtr z);
 [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo([In,Out]byte[] b);
 [DllImport("user32.dll")] static extern int SetDisplayConfig(int n,byte[] p,int m,byte[] a,int flags);
 [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
 [DllImport("user32.dll")] public static extern int GetSystemMetrics(int id);
 [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(PT pt,int flags);
 public struct PT {public int x,y;}
 [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr h,int kind,out uint x,out uint y);
 public byte[] P,M;
 public static int I(byte[] b,int at){return BitConverter.ToInt32(b,at);}
 public static void W(byte[] b,int at,int v){Array.Copy(BitConverter.GetBytes(v),0,b,at,4);}
 public static CCD Read(){
  for(int t=0;t<6;t++){
   uint n,m;int rc=GetDisplayConfigBufferSizes(18,out n,out m);
   if(rc!=0||n>128||m>512)throw new Exception("크기 오류 "+rc);
   byte[] p=new byte[72*n],a=new byte[64*m];
   rc=QueryDisplayConfig(18,ref n,p,ref m,a,IntPtr.Zero);
   if(rc==122)continue;
   if(rc!=0)throw new Exception("조회 오류 "+rc);
   Array.Resize(ref p,(int)n*72);Array.Resize(ref a,(int)m*64);
   return new CCD{P=p,M=a};
  }throw new Exception("변경 중");
 }
 public int Check(bool apply,bool save){
  if(P.Length<72||P.Length%72!=0||M.Length<64||M.Length%64!=0)throw new Exception("모드 오류");
  return SetDisplayConfig(P.Length/72,P,M.Length/64,M,0x8020|(apply?128:64)|(save?512:0));
 }
 public void Backup(string file){using(var b=new BinaryWriter(File.Open(file,FileMode.CreateNew))){b.Write(P.Length);b.Write(P);b.Write(M.Length);b.Write(M);}}
 public static CCD Load(string file){using(var b=new BinaryReader(File.OpenRead(file))){return new CCD{P=b.ReadBytes(b.ReadInt32()),M=b.ReadBytes(b.ReadInt32())};}}
 static string Str(byte[] b,int s,int n){return Encoding.Unicode.GetString(b,s,n).Split('\0')[0];}
 byte[] Name(int k,bool target){
  byte[] b=new byte[target?420:84];W(b,0,target?2:1);W(b,4,b.Length);Array.Copy(P,k+(target?20:0),b,8,12);
  int err=DisplayConfigGetDeviceInfo(b);if(err!=0)throw new Exception("이름 오류 "+err);return b;
 }
 public class View {
  public string ID,Name,GDI;public int Adapter,Source,Target,Tech,Flags,Available,X,Y,Width,Height,Dpi,Index,S,T,D;public double Hz;
  public override string ToString(){return String.Format("{0} {1} {2}:{3}/{4} {5}x{6} ({7},{8}) {9:F4}Hz dpi={10} {11}",ID,Name,Adapter,Source,Target,Width,Height,X,Y,Hz,Dpi,GDI);}
 }
 public View[] Views(){
  var prev=SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{
   List<View> list=new List<View>();
   for(int k=0;k<P.Length;k+=72){
    byte[] b=Name(k,true);bool vm=(I(P,k+68)&8)!=0;int s=vm?BitConverter.ToUInt16(P,k+14):I(P,k+12);
    int o=64*s;if(s<0||o+64>M.Length||I(M,o)!=1||I(M,o+4)!=I(P,k+8))throw new Exception("소스 오류");
    int x=I(M,o+28),y=I(M,o+32);uint dpi,dy;
    if(GetDpiForMonitor(MonitorFromPoint(new PT{x=x+1,y=y+1},0),0,out dpi,out dy)!=0)dpi=0;
    string[] id=Str(b,164,256).Split('#');
    list.Add(new View{ID=id.Length>1?id[1]:"?",Name=Str(b,36,128),GDI=Str(Name(k,false),20,64),Adapter=I(P,k),Source=I(P,k+8),Target=I(P,k+28),Tech=I(P,k+36),Flags=I(P,k+68),Available=I(P,k+60),X=x,Y=y,Width=I(M,o+16),Height=I(M,o+20),Dpi=(int)dpi,Hz=(double)I(P,k+48)/I(P,k+52),Index=k/72,S=s,T=vm?BitConverter.ToUInt16(P,k+34):I(P,k+32),D=vm?BitConverter.ToUInt16(P,k+32):-1});
   }return list.ToArray();
  }finally{SetThreadDpiAwarenessContext(prev);}
 }
}
