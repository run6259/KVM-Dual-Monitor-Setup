@echo off
setlocal
chcp 65001 >nul
pushd "%~dp0" || exit /b 1
echo 본컴 창 위치 검사기를 빌드합니다. 모니터 설정은 변경하지 않습니다.
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /out:WindowMap.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll src\CCD.cs src\WindowMap.cs
if errorlevel 1 (
 echo 빌드에 실패했습니다. 소스 전체를 압축 해제했는지 확인하세요.
 pause
 popd
 exit /b 1
)
start "" "%~dp0WindowMap.exe"
popd
endlocal
