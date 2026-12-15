param([Parameter(Mandatory)][ValidateSet('physical','four','paired')][string]$Stage)
$ErrorActionPreference='Stop'
if(!('CCD' -as [type])){Add-Type -Path "$PSScriptRoot\..\src\CCD.cs"}
$c=[CCD]::Read()
$v=$c.Views()
$v|ForEach-Object ToString
$expected=@{physical='SAC2750,SAME0B3';four='SAC2750,SAME0B3,MTT1337,MTT1337';paired='SAC2750,MTT1337,SAME0B3,MTT1337'}
if(($v.ID -join ',') -ne $expected[$Stage] -or $c.Check($false,$false) -ne 0){throw '예제 장치와 경로 순서가 다르거나 검증 실패'}
if([CCD]::GetSystemMetrics(80) -ne $(if($Stage -eq 'four'){4}else{2})){throw '논리 모니터 수 불일치'}
if($c.M.Length -ne ($v.Length*192)){throw '모드 개수 불일치'}
foreach($x in $v){
 if(!$x.Available -or $x.Flags -ne 9 -or $x.S -ne (3*$x.Index+1) -or $x.T -ne (3*$x.Index) -or $x.D -ne (3*$x.Index+2)){throw '경로 구조 불일치'}
 if($x.ID -eq 'MTT1337'){
  if($x.Target -ne (256+$x.Source) -or $x.Source -notin 0,1 -or $x.Adapter -eq $v[0].Adapter){throw '가상 경로 불일치'}
  if($Stage -eq 'four'){
   if($x.Width -ne 1920 -or $x.Height -ne 1080 -or $x.Hz -ne 60){throw '초기 가상 화면은 각각 1080p 60Hz로 설정하세요.'}
   continue
  }
 }
 $main=$x.ID -eq 'SAC2750' -or ($x.ID -eq 'MTT1337' -and $x.Target -eq 256)
 $width,$height,$left,$rate=if($main){2560,1440,0,165}else{1920,1080,-1920,60}
 if($x.Width -ne $width -or $x.Height -ne $height -or $x.X -ne $left -or $x.Y -ne 0 -or $x.Dpi -ne 96 -or !([math]::Abs($x.Hz-$rate) -lt 0.02)){throw '예제 모드와 일치하지 않습니다.'}
}
$folder=Join-Path $PSScriptRoot '..\backup'
[void][IO.Directory]::CreateDirectory($folder)
$path=Join-Path $folder "$Stage.bin"
$c.Backup($path)
if([CCD]::Load($path).Check($false,$false)){throw '백업 재검증 실패'}
"백업 및 재검증 완료 $path"
