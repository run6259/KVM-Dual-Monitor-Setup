# 실기 검증 기록

Windows 11 Pro 26H2, NVIDIA GeForce RTX 3060 Ti, OU109, VDD 26.12.3 기준입니다. 한쪽 PC에서만 검증했습니다. 본체 이름, 연결 경로, 원본 로그, 창 목록은 공개하지 않습니다.

| 시험 | 관찰 |
|---|---|
| 설치 전 | 다른 PC를 고르면 DP와 HDMI가 동시에 감지되지 않음 |
| 임시 복제 | 가상 두 대가 1080p로 바뀌고 보조 화면이 오른쪽으로 이동. 복귀 시 네 개의 독립 화면으로 재구성 |
| 복제 구성 저장 | 복귀 성공. 가상 단독 모드에서 1440p 선택 시 자동 배율 125% |
| 가상 전용 구성 저장 | 100% 적용 후 위치와 모드 저장. 다음 전환 499개 표본에서 모드 오류 없음. 일부 창이 이전 조합의 위치로 이동 |
| 모니터 연결별 창 위치 기억 해제 | 일반 앱 시험에서 화면 구성 불일치 0/272. 별도 창 감시 2,863회. 전환 구간에서 주요 일반 앱의 크기와 좌표 유지 |
| 창 모드 게임 | 화면 구성 불일치 0/416. 별도 창 감시 4,169회. 게임 창 위치·크기·최소화 상태 유지. 외부 응답 47/47. 다른 앱 하나가 가로 2픽셀 이동 |

각 표본은 순간의 관찰입니다. 게임 시험에서 경로 조회의 최대 간격은 1.575초, 독립 창 표본의 최대 간격은 0.668초였습니다. 게임의 3D 사용률은 전환 전부터 0%로 표시된 구간이 있었고 복귀 후 다시 양수가 됐습니다. 게임이 내부 리소스를 재생성했는지나 실제 프레임 연속성은 알 수 없습니다. 별도 D3D11 시험 창에서는 게임 왕복 중 각 1,203회 Present가 성공했고 장치 손실은 없었습니다.

Windows는 두 번의 WM_DISPLAYCHANGE를 각 검사 창에 보냈고 GPU 오버레이가 재생성되는 사례도 관찰했습니다. 물리 경로를 숨기거나 연결 자체를 유지하는 방식이 아닙니다. [Windows 강제 연결 제한](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/forced-versus-connected-targets)과 [NVIDIA SetEDID 제한](https://docs.nvidia.com/nvapi/group__gpu.html)을 참고하세요.

## 성능과 알려진 문제

설치 전과 복제 직후 각각 12개 짧은 표본에서 전체 CPU 평균은 14.58%와 19.00%, GPU 평균은 29.83%와 31.50%였습니다. 모든 WUDFHost의 전용 작업 집합 합계는 약 2.5에서 67.3MiB로 늘었습니다. 다른 백그라운드 작업이 달라 인과관계나 장기 부하로 해석할 수 없습니다.

- [VDD #140](https://github.com/VirtualDrivers/Virtual-Display-Driver/issues/140), [#472](https://github.com/VirtualDrivers/Virtual-Display-Driver/issues/472)에서 다중 가상 모니터 지연 사례를 확인할 수 있습니다.
- [#266](https://github.com/VirtualDrivers/Virtual-Display-Driver/issues/266), [#53](https://github.com/VirtualDrivers/Virtual-Display-Driver/issues/53)에서는 복제 시 모드 변경 또는 복제 제한을 다룹니다.
- 이 예제에서는 대상 타이밍을 생략한 실험이 Windows 검증 코드 87로 거절됐습니다. 정확한 해상도와 정수 주사율로 가상 타이밍을 구성했을 때 코드 0으로 검증됐습니다.

## 빌드 확인

PowerShell 7에서 Build.ps1을 실행하고 Layout.exe status로 조회합니다. 동일 장비에서는 Snapshot.ps1 paired로 현재 두 복제 그룹의 이진 백업을 검증하고 Layout.exe check-pair로 재검증할 수 있습니다. GameCheck.exe check는 약 1.2초간의 짧은 기록 시험입니다. 리모컨을 조작하지 않으면 전환 미확인이 정상입니다. 공개 배포용으로 정리한 스크립트 전체를 새 PC에 처음부터 적용하는 시험은 별도로 남아 있습니다.
