param([Parameter(Mandatory)][ValidateSet('Virtual','Physical')][string]$First,[switch]$Apply)
$ErrorActionPreference='Stop'
if(!('CCD' -as [type])){Add-Type -Path "$PSScriptRoot\..\src\CCD.cs"}
$before=[CCD]::Read()
$original=$before.Views()
if($original.Count -ne 4 -or [CCD]::GetSystemMetrics(80) -ne 2 -or $before.Check($false,$false)){throw '먼저 두 복제 그룹을 검증하세요.'}
$all=@('SAC2750','MTT1337-256','SAME0B3','MTT1337-257')
function Key($v){if($v.ID -eq 'MTT1337'){return "MTT1337-$($v.Target)"};return $v.ID}
function ListKeys($v){return (($v|ForEach-Object {Key $_}) -join ',')}
$expected=if($First -eq 'Virtual'){$all[1,0,3,2]}else{$all}
$oldOrder=ListKeys $original
if($oldOrder -notin ($all -join ','),($all[1,0,3,2] -join ',')){throw '장치 ID 또는 그룹 순서 불일치'}
function Test-Exact($v){
 if($v.Length -ne 4 -or (ListKeys $v) -ne ($expected -join ',') -or [CCD]::GetSystemMetrics(80) -ne 2){return $false}
 foreach($x in $v){
  $old=$original|Where-Object Target -eq $x.Target
  if(!$old -or $old.Adapter -ne $x.Adapter -or $old.ID -ne $x.ID -or !$x.Available -or $x.Width -ne $old.Width -or $x.Height -ne $old.Height -or $x.X -ne $old.X -or $x.Y -ne $old.Y -or $x.Dpi -ne $old.Dpi -or $x.Hz -ne $old.Hz){return $false}
 }
 return $true
}
for($i=0;$i -lt 4;$i+=2){
 $x=$original[$i];$y=$original[$i+1]
 if(!$x.Available -or !$y.Available -or $x.X -ne $y.X -or $x.Y -ne $y.Y -or $x.Width -ne $y.Width -or $x.Height -ne $y.Height -or $x.Dpi -ne 96 -or $y.Dpi -ne 96 -or [math]::Abs($x.Hz-$y.Hz) -gt 0.02){throw '복제 쌍 불일치'}
}
if($oldOrder -eq ($expected -join ',')){'이미 요청한 순서입니다.';return}
$next=[CCD]::Read()
if((ListKeys $next.Views()) -ne $oldOrder -or [Convert]::ToBase64String($next.M) -ne [Convert]::ToBase64String($before.M)){throw '화면 변경 중'}
foreach($i in 0,1,2,3){[array]::Copy($before.P,72*($i -bxor 1),$next.P,72*$i,72)}
if($next.Check($false,$false)){throw '우선순위 검증 실패'}
$next.Views()|ForEach-Object ToString
if(!$Apply){'검증만 완료. 변경 없음.';return}
$folder=[IO.Directory]::CreateDirectory("$PSScriptRoot\..\backup")
$before.Backup((Join-Path $folder.FullName ("priority-before-"+(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+".bin")))
$ok=$false
try{
 if($next.Check($true,$false)){throw '임시 적용 실패'}
 Start-Sleep -Milliseconds 1400
 $now=[CCD]::Read()
 if(!(Test-Exact $now.Views()) -or $now.Check($false,$false) -or $now.Check($true,$true)){throw '순서 또는 모드 확인 실패'}
 Start-Sleep -Milliseconds 1250
 $now=[CCD]::Read()
 if(!(Test-Exact $now.Views())){throw '저장 확인 실패'}
 $ok=$true
 $now.Views()|ForEach-Object ToString
 '변경 및 재조회 완료'
}finally{
 if(!$ok -and $before.Check($false,$false) -eq 0){"변경 전 복구 결과=$($before.Check($true,$true))"}
}
