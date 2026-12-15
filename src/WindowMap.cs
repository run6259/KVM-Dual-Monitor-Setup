using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class WindowMap : Form {
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out BoundsInfo rect);
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr Style(IntPtr h,int key);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int key,out int val,int len);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr top,int x,int y,int w,int height,uint flags);
 delegate bool Each(IntPtr h,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(Each cb,IntPtr data);
 [StructLayout(LayoutKind.Sequential)] struct BoundsInfo {public int l,t,r,b;}
 class Entry {
  public int pid;public IntPtr handle;public string name;public Rectangle rect;
 }
 static Rectangle Area(CCD.View v){return new Rectangle(v.X,v.Y,v.Width,v.Height);}
 static bool Physical(CCD.View v){return v.Available==1&&((v.ID=="SAC2750"&&v.Tech==10)||(v.ID=="SAME0B3"&&v.Tech==5));}
 static bool Reachable(Rectangle r,CCD.View[] v){
  var bar=new Rectangle(r.Left+6,r.Top+4,Math.Max(1,r.Width-12),Math.Min(30,r.Height));
  return v.Where(Physical).Any(x=>{var a=Rectangle.Intersect(bar,Area(x));return a.Width>=Math.Min(bar.Width,72)&&a.Height>=12;});
 }
 static bool Read(IntPtr h,out Entry e){
  e=null;int pid,cloak;BoundsInfo b;GetWindowThreadProcessId(h,out pid);
  if(pid<=0||!IsWindowVisible(h)||IsIconic(h)||IsZoomed(h)||!GetWindowRect(h,out b))return false;
  if(DwmGetWindowAttribute(h,14,out cloak,4)!=0||cloak!=0)return false;
  if((Style(h,-16).ToInt64()&0xc00000)!=0xc00000||(Style(h,-20).ToInt64()&0x80)!=0)return false;
  var r=Rectangle.FromLTRB(b.l,b.t,b.r,b.b);
  if(r.Width<100||r.Height<50)return false;
  try{using(var p=Process.GetProcessById(pid)){
   e=new Entry{handle=h,pid=pid,name=p.ProcessName,rect=r};
  }}catch{return false;}return true;
 }
 static List<Entry> Entries(){
  var rows=new List<Entry>();int me=Process.GetCurrentProcess().Id;
  EnumWindows(delegate(IntPtr h,IntPtr unused){Entry e;if(Read(h,out e)&&e.pid!=me)rows.Add(e);return true;},IntPtr.Zero);
  return rows;
 }
 static CCD.View Target(CCD.View[] a){
  return a.Where(Physical).OrderBy(x=>x.ID=="SAC2750"?0:1).FirstOrDefault();
 }
 readonly ListView list=new ListView{View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,Dock=DockStyle.Fill};
 readonly Label status=new Label{Dock=DockStyle.Top,Height=105,AutoEllipsis=true};
 readonly Button move=new Button{Text="선택한 창만 실제 화면으로",Width=235,Height=34,Enabled=false};
 readonly Button refresh=new Button{Text="다시 검사",Width=130,Height=34};
 CCD.View[] displays;
 WindowMap(){
  Text="KVM · 창 위치 확인";Font=new Font("Malgun Gothic",10);ClientSize=new Size(820,505);MinimumSize=new Size(665,370);Padding=new Padding(16);
  StartPosition=FormStartPosition.Manual;
  var panel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,Padding=new Padding(0,6,0,0)};
  panel.Controls.Add(refresh);panel.Controls.Add(move);
  list.Columns.Add("프로그램",204);list.Columns.Add("창 좌표",140);list.Columns.Add("크기",125);list.Columns.Add("제목 표시줄 위치",270);
  Controls.Add(list);Controls.Add(panel);Controls.Add(status);
  refresh.Click+=(s,e)=>Scan();move.Click+=(s,e)=>Bring();
  list.SelectedIndexChanged+=(s,e)=>{move.Enabled=list.SelectedItems.Count==1&&displays!=null&&Target(displays)!=null&&!Reachable(((Entry)list.SelectedItems[0].Tag).rect,displays);};
  Scan();
 }
 void Scan(){
  list.Items.Clear();move.Enabled=false;
  try{
   displays=CCD.Read().Views();
   var dest=Target(displays);
   if(dest!=null)Location=new Point(dest.X+42,dest.Y+48);
   status.Text=(dest==null?"지정한 실제 모니터를 찾지 못했습니다. 이동 기능은 꺼져 있습니다.":"실제 화면 밖으로 표시된 일반 창만 선택해 이동할 수 있습니다. 대상은 "+dest.Name+"입니다.")+
    "\n최소화·최대화·다른 가상 데스크톱·일부 사용자 지정 창은 제외합니다.\n"+
    String.Join("   ",displays.Select(v=>v.Name+" ("+v.X+","+v.Y+")").ToArray());
   foreach(var row in Entries().OrderBy(x=>Reachable(x.rect,displays)).ThenBy(x=>x.name)){
    bool ok=Reachable(row.rect,displays);
    string label=dest==null?"판단 보류":ok?"실제 화면과 겹침":"실제 화면 밖 · 확인 필요";
    var item=new ListViewItem(new[]{row.name,row.rect.X+", "+row.rect.Y,row.rect.Width+" × "+row.rect.Height,label});
    item.Tag=row;if(!ok&&dest!=null)item.ForeColor=Color.DarkRed;
    list.Items.Add(item);
   }
  }catch(Exception e){status.Text=e.Message;displays=null;}
 }
 void Bring(){
  if(list.SelectedItems.Count!=1)return;
  var row=(Entry)list.SelectedItems[0].Tag;
  try{
   var target=Target(displays);if(target==null||Reachable(row.rect,displays))return;
   if(MessageBox.Show(this,row.name+" 창 한 개를 "+target.Name+" 쪽으로 옮길까요?\n태블릿에서 사용 중인 창은 이동하지 마세요.","창 이동 확인",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   Entry now;var active=CCD.Read().Views();var d=Target(active);
   if(d==null||d.ID!=target.ID||Area(d)!=Area(target)||!Read(row.handle,out now)||now.pid!=row.pid||now.name!=row.name||now.rect!=row.rect||Reachable(now.rect,active))throw new Exception("창 또는 화면 상태가 바뀌었습니다. 다시 검사하세요.");
   if(!SetWindowPos(row.handle,IntPtr.Zero,d.X+60,d.Y+80,0,0,0x4015))throw new Exception("이 창은 이동할 수 없습니다.");
   System.Threading.Thread.Sleep(180);
   if(!Read(row.handle,out now)||!Reachable(now.rect,active))MessageBox.Show(this,"이동을 확인할 수 없습니다. 대상 앱의 상태를 확인하세요.");
  }catch(Exception e){MessageBox.Show(this,e.Message);}finally{Scan();}
 }
 [STAThread] static int Main(string[] args){
  var ctx=CCD.SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{
   if(args.Length==1&&args[0]=="check"){
    var test=new[]{new CCD.View{ID="SAC2750",Tech=10,Available=1,Width=2560,Height=1440},new CCD.View{ID="SAME0B3",Tech=5,Available=1,X=-1920,Width=1920,Height=1080}};
    if(!Reachable(new Rectangle(-1900,50,300,200),test)||Reachable(new Rectangle(2800,50,400,200),test)||Reachable(new Rectangle(0,-150,300,200),test)||!Reachable(new Rectangle(200,50,300,200),test))return 2;
    var live=CCD.Read().Views();var rows=Entries();
    Console.WriteLine("일반 창 {0}, 실제 화면 밖 후보 {1}",rows.Count,Target(live)==null?-1:rows.Count(x=>!Reachable(x.rect,live)));return 0;
   }
   Application.EnableVisualStyles();Application.Run(new WindowMap());return 0;
  }finally{CCD.SetThreadDpiAwarenessContext(ctx);}
 }
}
