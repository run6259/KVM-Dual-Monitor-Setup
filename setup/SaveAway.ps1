$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\..\src\CCD.cs","$PSScriptRoot\..\src\Scale.cs"
$root=(Resolve-Path "$PSScriptRoot\..\backup").Path
$pair=[CCD]::Load("$root\paired.bin")
$wanted=$pair.Views()|Where-Object ID -eq 'MTT1337'
function Test-Away($cfg){
 $a=$cfg.Views()
 if($a.Length -ne 2 -or [CCD]::GetSystemMetrics(80) -ne 2){return $false}
 foreach($x in $a){
  $r=$wanted|Where-Object Target -eq $x.Target
  if(!$r -or $x.ID -ne 'MTT1337' -or !$x.Available -or $x.Dpi -ne 96 -or $x.Width -ne $r.Width -or $x.Height -ne $r.Height -or $x.X -ne $r.X -or $x.Y -ne 0 -or [math]::Abs($x.Hz-$r.Hz) -gt 0.01){return $false}
 }
 return $true
}
$start=[CCD]::Read()
if(($start.Views().ID -join ',') -ne 'SAC2750,MTT1337,SAME0B3,MTT1337' -or $wanted.Count -ne 2 -or $pair.Check($false,$false) -or [CCD]::GetSystemMetrics(80) -ne 2){throw '먼저 이 PC에서 복제 두 쌍을 확인하세요.'}
if(($wanted.Target -join ',') -ne '256,257' -or $wanted[0].Width -ne 2560 -or $wanted[1].X -ne -1920){throw '프로필 불일치'}
$timer=[Diagnostics.Stopwatch]::StartNew()
$n=0
while($timer.Elapsed.TotalSeconds -lt 175){
 Start-Sleep -Milliseconds 100
 try{$c=[CCD]::Read();$v=$c.Views()}catch{$n=0;continue}
 if($v.Length -ne 2 -or ($v.ID -join ',') -ne 'MTT1337,MTT1337' -or ($v|Where-Object {$_.Adapter -ne $wanted[0].Adapter -or !$_.Available -or $_.Flags -ne 9})){ $n=0;continue }
 $n++
 if($n -lt 6){continue}
 $v|ForEach-Object ToString
 $c.Backup("$root\away-before-$((Get-Date).ToString('HHmmss')).bin")
 if(Test-Away $c){'이미 일치';return}
 if($c.Check($false,$false)){throw '기존 구성 확인 실패'}
 $b=[CCD]::Read()
 foreach($x in $b.Views()){
  $r=$wanted|Where-Object Target -eq $x.Target
  if($x.Adapter -ne $wanted[0].Adapter -or $x.ID -ne 'MTT1337' -or !$r -or $r.Source -ne $x.Source -or $b.P.Length -ne 144){throw '경로 변경'}
  foreach($key in 'S','D','T'){[array]::Copy($pair.M,$r.$key*64+16,$b.M,$x.$key*64+16,48)}
  [array]::Copy($pair.P,$r.Index*72+40,$b.P,$x.Index*72+40,20)
 }
 $rc=$b.Check($false,$false)
 "가상 전용 검증=$rc"
 if($rc){throw '검증 실패'}
 $ok=$false
 try{
  if($b.Check($true,$false)){throw '임시 적용 실패'}
  Start-Sleep -Milliseconds 850
  $now=[CCD]::Read()
  $now.Views()|ForEach-Object ToString
  $main=$now.Views()|Where-Object Target -eq 256
  if($main.Dpi -eq 120){
   [Scale]::Query($now,$main.Index,$true)
   Start-Sleep -Milliseconds 900
   $now=[CCD]::Read()
   $now.Views()|ForEach-Object ToString
   [Scale]::Query($now,$main.Index,$false)
  }
  if(!(Test-Away $now) -or $now.Check($false,$false)){throw '가상 전용 모드 불일치'}
  if($now.Check($true,$true)){throw '저장 실패'}
  Start-Sleep -Milliseconds 700
  $after=[CCD]::Read()
  $ok=Test-Away $after
  "가상 전용 저장 확인=$ok"
  if($ok){$after.Backup("$root\away-$((Get-Date).ToString('HHmmss')).bin")}
 }finally{if(!$ok -and ([CCD]::Read().Views().ID -join ',') -eq 'MTT1337,MTT1337'){"원복=$($c.Check($true,$false))"}}
 return
}
'전환 감지 시간 만료'
