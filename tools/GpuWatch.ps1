param([Parameter(Mandatory)][int]$ProcessId,[ValidateRange(2,600)][int]$Seconds=240)
$ErrorActionPreference='Stop'
if(!('CCD' -as [type])){Add-Type -Path "$PSScriptRoot\..\src\CCD.cs","$PSScriptRoot\..\src\Probe.cs","$PSScriptRoot\..\src\Fast.cs"}
Add-Type -TypeDefinition 'using System; using System.Runtime.InteropServices;
public static class ForegroundCheck {
[DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
public static int Pid(){int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);return id;}
}'
$start=(Get-Process -Id $ProcessId).StartTime
$folder=[IO.Directory]::CreateDirectory("$PSScriptRoot\..\logs")
$file=Join-Path $folder.FullName ("gpu-"+(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+".csv")
$sw=[Diagnostics.Stopwatch]::StartNew()
$last=$null;$back=$null;$away=$false
"측정 시작. 파일 $file"
$fast=[Fast]::new()
$fast.Start("$file-windows.txt")
try{
while($sw.Elapsed.TotalSeconds -lt $Seconds){
 $p=Get-Process -Id $ProcessId -ErrorAction SilentlyContinue
 if(!$p -or $p.StartTime -ne $start){'대상 프로세스 종료 또는 변경';break}
 try{
  $v=[CCD]::Read().Views()
  $state=($v.ID -join '+')
  if($state -eq 'MTT1337+MTT1337'){$away=$true;$back=$null}
  if($away -and $v.ID -contains 'SAC2750' -and $v.ID -contains 'SAME0B3' -and !$back){$back=$sw.Elapsed.TotalSeconds}
 }catch{$state='경로 조회 실패'}
 $foreground=([ForegroundCheck]::Pid() -eq $ProcessId)
 $g=@(Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Filter "Name like 'pid_$($ProcessId)_%engtype_3D'"|Where-Object {$_.Name.StartsWith("pid_$($ProcessId)_")})
 $run=$null;$pct=$null;$delta=$null
 if($g.Count){
  $run=($g|Measure-Object RunningTime -Sum).Sum
  $pct=($g|Measure-Object UtilizationPercentage -Sum).Sum
  if($null -ne $last -and $run -ge $last){$delta=$run-$last}
 }
 $last=$run
 [pscustomobject]@{Time=Get-Date -Format o;Paths=$state;Window=$p.MainWindowHandle.ToInt64();Responding=$p.Responding;Foreground=$foreground;CPU=$p.CPU;Engines=$g.Count;GPU3D=$pct;RunningTime=$run;Delta=$delta}|Export-Csv -LiteralPath $file -NoTypeInformation -Append
 if($back -and ($sw.Elapsed.TotalSeconds-$back) -gt 12){break}
 Start-Sleep -Milliseconds 350
}
}finally{$fast.End()}
"기록 종료. GPU 누적 시간의 증가는 프레임 표시 성공을 보장하지 않습니다."
