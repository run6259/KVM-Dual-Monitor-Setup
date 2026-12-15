param([ValidateRange(2,600)][int]$Seconds=180)
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\..\src\CCD.cs","$PSScriptRoot\..\src\Probe.cs","$PSScriptRoot\..\src\LegacyProbe.cs","$PSScriptRoot\..\src\Inspect.cs","$PSScriptRoot\..\src\Fast.cs"
$dir=[IO.Directory]::CreateDirectory("$PSScriptRoot\..\logs")
$path=Join-Path $dir.FullName ("graphics-"+(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+".csv")
$prev=[CCD]::SetThreadDpiAwarenessContext([IntPtr](-4))
$start=[Diagnostics.Stopwatch]::StartNew()
$back=$null;$lost=$null;$away=$null;$fresh=$false
try{
 $d9=[LegacyProbe]::new()
 $d11=[Probe]::new(2220)
 "측정 시작 $path"
 $next=0
 while($start.Elapsed.TotalSeconds -lt $Seconds){
  $d9.Tick()
  $d11.Tick()
  $ts=$start.Elapsed.TotalSeconds
  if($ts -ge $next){
   $next=$ts+0.2
   try{$v=[CCD]::Read().Views();$ids=$v.ID -join '+';$logical=($v|ForEach-Object {[Inspect]::Describe($_)}) -join ' | '}catch{$ids='조회 실패';$logical='' }
   if($ids -eq 'MTT1337+MTT1337'){if(!$away){$away=$ts};$back=$null}
   if($away -and $ids -match 'SAC2750' -and $ids -match 'SAME0B3' -and !$back){$back=$ts}
   [pscustomobject]@{Time=Get-Date -Format o;Paths=$ids;D9=$d9.state;D9frames=$d9.frames;D9fail=$d9.failures;D9reset=$d9.resets;D9create=$d9.creates;D11frames=$d11.frames;D11error=$d11.err;D11removed=$d11.removed;Changes=$d11.changes;Logical=$logical}|Export-Csv -LiteralPath $path -Append -NoTypeInformation
   if($d9.state -ne '정상'){
    if(!$lost){$lost=$ts}
    if($ts-$lost -gt 3 -and !$fresh){$d9.Recreate();$fresh=$true}
   }else{$lost=$null}
   if($back -and ($ts-$back -gt 10)){break}
  }
  Start-Sleep -Milliseconds 35
 }
}finally{
 if($d9){$d9.Dispose()}
 if($d11){$d11.Dispose()}
 [void][CCD]::SetThreadDpiAwarenessContext($prev)
}
Import-Csv $path|Group-Object Paths,D9 |Format-Table Count,Name
Get-Content $path -Tail 1
