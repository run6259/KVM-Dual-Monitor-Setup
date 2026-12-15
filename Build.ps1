$ErrorActionPreference='Stop'
$compiler=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path $compiler)){throw 'Windows x64용 .NET Framework C# 컴파일러가 필요합니다.'}
Push-Location $PSScriptRoot
try{
 & $compiler /nologo /target:exe /platform:x64 /out:Layout.exe CCD.cs Layout.cs
 if($LASTEXITCODE){throw 'Layout 빌드 실패'}
 & $compiler /nologo /target:exe /platform:x64 /out:GameCheck.exe CCD.cs GameCheck.cs Fast.cs Probe.cs
 if($LASTEXITCODE){throw 'GameCheck 빌드 실패'}
 & $compiler /nologo /target:exe /platform:x64 /out:Inspect.exe CCD.cs Inspect.cs Fast.cs Probe.cs
 if($LASTEXITCODE){throw 'Inspect 빌드 실패'}
 '빌드 완료. 디스플레이 설정은 변경하지 않았습니다.'
}finally{Pop-Location}
