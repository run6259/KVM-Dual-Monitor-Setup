param([ValidatePattern('^[A-Za-z0-9_-]{1,48}$')][string]$Label='switch1')
[void][IO.Directory]::CreateDirectory("$PSScriptRoot\..\logs")
$lines=Get-Content -LiteralPath "$PSScriptRoot\..\logs\$Label.txt"
$old=$null
foreach($line in $lines){
 if($line -match '^(\d+) WIN (.*)$'){
  $at=$Matches[1];$now=$Matches[2] -split ' \| '
  if($old){$diff=Compare-Object $old $now;foreach($item in $diff){"$at $($item.SideIndicator) $($item.InputObject)"}}
  $old=$now
 }elseif($line -notmatch '진행'){ $line }
}
