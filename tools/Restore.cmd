@echo off
chcp 65001 >nul
echo 서브컴에서 실제 모니터 두 대가 보일 때만 실행하세요.
echo 가상 출력을 화면 배치에서 제외합니다. 드라이버는 삭제하지 않습니다.
choice /C YN /N /M "설치 전 물리 두 화면 구성으로 되돌리시겠습니까? (Y/N) "
if not "%errorlevel%"=="1" exit /b
"%~dp0..\Layout.exe" physical
if errorlevel 1 echo 복원 확인 실패. 장치 관리자에서 추가한 Virtual Display Driver만 사용 안 함으로 설정하세요.
pause
