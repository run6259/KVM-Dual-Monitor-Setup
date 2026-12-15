param([ValidatePattern('^[A-Za-z0-9_-]{1,48}$')][string]$Label="test",[int]$Limit=150)
[void][IO.Directory]::CreateDirectory("$PSScriptRoot\..\logs")
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\..\src\CCD.cs","$PSScriptRoot\..\src\Probe.cs","$PSScriptRoot\..\src\Fast.cs"
$prev=[CCD]::SetThreadDpiAwarenessContext([IntPtr](-4))
$file="$PSScriptRoot\..\logs\$Label.txt"
$l=[IO.StreamWriter]::new($file,$false,[Text.Encoding]::UTF8)
$l.AutoFlush=$true
try{
 $one=[Probe]::new(2280)
 $two=[Probe]::new(-1780)
 $fast=[Fast]::new();$fast.Start("$PSScriptRoot\..\logs\$Label-fast.txt");$timer=[Diagnostics.Stopwatch]::StartNew()
 $last=-1000;$gap=0;$away=0;$bad=0;$samples=0;$fail=0;$ret=0;$lastw=-1000;$next=0
 $l.WriteLine("시작 $(Get-Date -Format o)")
 while($timer.Elapsed.TotalSeconds -lt $Limit){
  $one.Tick();$two.Tick()
  $ms=$timer.ElapsedMilliseconds
  if($ms -ge $next){
   $next=$ms+90
   if($last -ge 0){$gap=[Math]::Max([long]$gap,[long]($ms-$last))}
   $last=$ms
   try{
    $v=[CCD]::Read().Views()
    $d=[CCD]::GetSystemMetrics(80)
    $summary="$d "+(($v|ForEach-Object ToString) -join ' | ')
    $samples++
    if($summary -ne $old){$l.WriteLine("$ms CCD $summary");$old=$summary}
    $virt=@($v|Where-Object ID -eq 'MTT1337')
    if($d -ne 2 -or $virt.Count -ne 2 -or ($virt|Where-Object {$_.Dpi -ne 96 -or $_.Y -ne 0 -or !$_.Available -or ($_.Target -eq 256 -and ($_.X -ne 0 -or $_.Width -ne 2560 -or $_.Height -ne 1440 -or [math]::Abs($_.Hz-165) -gt 0.01)) -or ($_.Target -eq 257 -and ($_.X -ne -1920 -or $_.Width -ne 1920 -or $_.Height -ne 1080 -or [math]::Abs($_.Hz-60) -gt 0.01))})){ $bad++ }
    $phys=@($v|Where-Object ID -in 'SAC2750','SAME0B3')
    if($phys.Count -eq 0){$away++;$ret=0}
    if($away -ge 10 -and $phys.Count -eq 2 -and !$ret){$ret=$ms}
   }catch{$fail++;$l.WriteLine("$ms 오류 $_")}
   if($ms-$lastw -gt 160){
    $w=[Probe]::Windows()
    if($w -ne $oldw){$l.WriteLine("$ms WIN $w");$oldw=$w}
    $lastw=$ms
   }
   if(($samples%30) -eq 0){$l.WriteLine("$ms 진행 $samples away=$away bad=$bad $($one.State()) $($two.State())")}
   if($ret -and $ms-$ret -gt 6500){break}
  }
  Start-Sleep -Milliseconds 24
 }
 $l.WriteLine("종료 $(Get-Date -Format o) samples=$samples away=$away bad=$bad fail=$fail gap=$gap")
}finally{
 if($fast){$fast.End()};foreach($obj in $one,$two){if($obj){$l.WriteLine($obj.State());$l.WriteLine($obj.events);$obj.Dispose()}}
 $l.Dispose()
 [void][CCD]::SetThreadDpiAwarenessContext($prev)
}
Get-Content -LiteralPath $file|Where-Object {$_ -notmatch ' WIN |진행'}|Select-Object -Last 30
