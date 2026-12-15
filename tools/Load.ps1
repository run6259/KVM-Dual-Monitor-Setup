param([ValidatePattern('^[A-Za-z0-9_-]{1,48}$')][string]$Label='check',[int]$Seconds=12)
[void][IO.Directory]::CreateDirectory("$PSScriptRoot\..\logs")
$ErrorActionPreference='Stop'
$rows=for($t=0;$t -lt $Seconds;$t++){
 $p=Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "Name like 'WUDFHost%' or Name like 'dwm%' or Name like 'AnyDesk%' or Name='_Total'"
 $gpu=(nvidia-smi --query-gpu=utilization.gpu,memory.used,power.draw --format=csv,noheader,nounits) -split ', '
 $w=$p|Where-Object Name -like 'WUDFHost*'
 $os=Get-CimInstance Win32_OperatingSystem; $busy=(Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'").PercentProcessorTime
 [pscustomobject]@{Time=(Get-Date -Format o);CPU=$busy;WUDF_CPU=[math]::Round(($w|Measure-Object PercentProcessorTime -Sum).Sum/[Environment]::ProcessorCount,2);WUDF_MB=[math]::Round(($w|Measure-Object WorkingSetPrivate -Sum).Sum/1MB,1);DWM_CPU=[math]::Round(($p|Where-Object Name -like 'dwm*'|Measure-Object PercentProcessorTime -Sum).Sum/[Environment]::ProcessorCount,2);GPU=[int]$gpu[0];VRAM=[int]$gpu[1];Watt=$gpu[2];RAM_MB=[math]::Round(($os.TotalVisibleMemorySize-$os.FreePhysicalMemory)/1024);AnyDesk=($p|Where-Object Name -like 'AnyDesk*').Count}
 Start-Sleep -Milliseconds 950
}
$rows|Export-Csv "$PSScriptRoot\..\logs\$Label.csv" -NoTypeInformation
foreach($k in 'CPU','WUDF_CPU','WUDF_MB','DWM_CPU','GPU','VRAM','RAM_MB','AnyDesk'){$rows|Measure-Object $k -Average -Maximum|Select-Object Property,Average,Maximum}
