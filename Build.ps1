$ErrorActionPreference='Stop'
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'Windows x64용 .NET Framework C# 컴파일러가 필요합니다.'}
Push-Location $PSScriptRoot
try{
 & $compiler /nologo /target:exe /platform:x64 /out:Layout.exe src\CCD.cs src\Layout.cs
 if($LASTEXITCODE){throw 'Layout 빌드 실패'}
 & $compiler /nologo /target:exe /platform:x64 /out:GameCheck.exe src\CCD.cs src\GameCheck.cs src\Fast.cs src\Probe.cs
 if($LASTEXITCODE){throw 'GameCheck 빌드 실패'}
 & $compiler /nologo /target:exe /platform:x64 /out:Inspect.exe src\CCD.cs src\Inspect.cs src\Fast.cs src\Probe.cs
 if($LASTEXITCODE){throw 'Inspect 빌드 실패'}
 & $compiler /nologo /target:winexe /platform:x64 /out:WindowMap.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\CCD.cs src\WindowMap.cs
 if($LASTEXITCODE){throw 'WindowMap 빌드 실패'}
 '빌드 완료. 디스플레이 설정은 변경하지 않았습니다.'
}finally{Pop-Location}
