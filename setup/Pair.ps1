param([switch]$Trial,[switch]$Reverse,[switch]$Extend,[int]$Method=0)
$ErrorActionPreference='Stop'
if(!('CCD' -as [type])){Add-Type -Path "$PSScriptRoot\..\src\CCD.cs"}
$orig=[CCD]::Read()
$base=[CCD]::Load("$PSScriptRoot\..\backup\physical.bin")
$vs=$orig.Views()
function Test-Pair($v){
 if($v.Count -ne 4 -or [CCD]::GetSystemMetrics(80) -ne 2){return $false}
 foreach($x in $v){
 $isMain=$x.ID -eq 'SAC2750' -or ($x.ID -eq 'MTT1337' -and $x.Target -eq (256+[int]$Reverse.IsPresent))
 $w,$h,$px,$hz=if($isMain){2560,1440,0,165}else{1920,1080,-1920,60}
 if($x.Width -ne $w -or $x.Height -ne $h -or $x.X -ne $px -or $x.Y -ne 0 -or $x.Dpi -ne 96 -or !$x.Available -or [math]::Abs($x.Hz-$hz) -gt 0.02){return $false}
 }
 return $true
}
if($vs.Count -ne 4 -or ($vs.ID -join ',') -ne 'SAC2750,SAME0B3,MTT1337,MTT1337' -or $vs[2].Target -ne 256 -or $vs[3].Target -ne 257 -or ($vs|Where-Object {$_.Flags -ne 9 -or !$_.Available}) -or $orig.Check($false,$false) -or $base.Check($false,$false)){throw '구성 확인 필요'}
$next=[CCD]::Load("$PSScriptRoot\..\backup\four.bin")
if(($next.Views().Adapter -join ',') -ne ($vs.Adapter -join ',')){throw '부팅 세션 변경'}
for($i=0;$i -lt 2;$i++){
 $v=$next.Views()[2+($i -bxor [int]$Reverse.IsPresent)]
 $r=$vs[$i]
 $k=72*$v.Index
 $s=64*$v.S
 $t=64*$v.T
 $d=64*$v.D
 $hz=[int]$r.Hz
 [array]::Copy($next.M,64*$r.S+16,$next.M,$s+16,20)
 if($Extend){[CCD]::W($next.M,$s+28,2560+$i*2560)}
 [array]::Copy($next.M,64*$r.D+16,$next.M,$d+16,40)
 [CCD]::W($next.P,$k+48,$hz)
 [CCD]::W($next.P,$k+52,1)
 [CCD]::W($next.M,$t+16,$r.Width*$r.Height*$hz)
 [CCD]::W($next.M,$t+24,$r.Height*$hz)
 [CCD]::W($next.M,$t+32,$hz)
 foreach($o in 40,48){[CCD]::W($next.M,$t+$o,$r.Width);[CCD]::W($next.M,$t+$o+4,$r.Height)}
}
if($Method -eq 1){
 $m=[byte[]]::new(8*64)
 [array]::Copy($next.M,$m,384)
 for($j=0;$j -lt 2;$j++){
 $k=72*($j+2)
 [array]::Copy($next.M,(7+3*$j)*64,$m,(6+$j)*64,64)
 [CCD]::W($next.P,$k+12,((6+$j)*65536+65535))
 [CCD]::W($next.P,$k+32,-1)
 [CCD]::W($next.P,$k+44,128)
 [CCD]::W($next.P,$k+56,0)
 }
 $next.M=$m
}
$next.Views()|ForEach-Object ToString
$rc=$next.Check($false,$false)
"사전검증=$rc"
if($rc -ne 0 -or !$Trial){return}
if($Extend){throw '확장 시험 제외'}
$good=$false
try{
 if($next.Check($true,$false)){throw '임시 적용 실패'}
 Start-Sleep -Milliseconds 1800
 $v=[CCD]::Read().Views()
 $v|ForEach-Object ToString
 "논리 화면 수=$([CCD]::GetSystemMetrics(80))"
 if(!(Test-Pair $v)){throw '복제 결과 불일치'}
 Start-Sleep -Seconds 2
 $good=Test-Pair ([CCD]::Read().Views())
} finally{if(!$good){"원복=$($base.Check($true,$false))"}}
