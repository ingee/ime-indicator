## 마지막 세션 요약 (2026-11-29)

### 오늘 완료한 작업

- **새 기능: 좌클릭으로 모니터별 인디케이터 배율 순환 — PR #5로 `main`에 squash 병합
  (`3ab5dc7`)**. 인디케이터를 좌클릭할 때마다 그 모니터의 인디케이터 배율이 100% → 200% →
  300% → 100%로 바뀌고, 바뀐 크기 기준으로 상단 중앙(위쪽 여백 2px)에 다시 놓이며 글꼴도 같이
  커진다. 배율은 `HKCU\Software\ingee\ImeIndicator\MonitorScale`에 모니터별 REG_DWORD로
  저장돼 다음 실행에도 유지된다.
  - 진행 방식: 스펙 작성 → grilling으로 구현 가능 수준까지 결정 확정 → TDD(Red → Green)로
    커밋 5개(C1 문서, C2 `IndicatorScale`+`ComputeMetrics`, C3 `MonitorScaleStore`+레지스트리,
    C4 `MonitorIdentity`(QueryDisplayConfig), C5 `IndicatorForm`/`Program` 연결).
  - 자동 테스트 16개 → 67개, 전부 통과. 수동 검증 6개 항목(모니터별로 따로 적용, 중앙 정렬·여백,
    빠른 연속 클릭, 우클릭·메뉴 닫는 클릭 무시, 재실행 시 복원, 잘못된 값이면 100%) 전부 통과.
  - 스펙: `.scratch/indicator-click-resize/spec.md`(Status: done). 용어집 `CONTEXT.md` 신규
    생성(인디케이터 / 인디케이터 배율 / DPI 배율).
- **결정 사항(사용자 확정)**:
  - JSON 설정 파일 기능은 **미래 기능으로 보류**(map.md "Not yet specified"에 표시).
  - `docs/ui-spec.md`의 "좌클릭 = 표시 반전" 안전장치 조항 **삭제**(구현된 적 없음). 좌클릭은 배율
    순환, 우클릭은 "종료" 메뉴.
  - 모니터 식별은 `monitorDevicePath`(EDID 코드 + 포트 인스턴스) 기준. 이 PC는 EDID 시리얼이
    엉터리(`OOO0000`/`0`, `CRO2700`/`0000000000001`)라 EDID만으로는 구분 불가. 다른 포트에
    꽂으면 100%로 다시 시작하는 것은 의도된 동작. 식별 실패한 모니터는 저장하지 않음.
  - 시작프로그램 등록, 레지스트리 정리(제거 시)는 범위 밖.
- **문서 정리**: README의 틀린 서술("클릭 = 반전", "종료 메뉴 미구현") 수정 및 저장 위치 추가.
  CLAUDE.md section 4의 pin 단락을 "개발 터미널의 pin 관리"로 재작성(`e665d0a`) — 인디케이터가
  떠 있는 동안 포커스를 받는 모든 프로세스가 pin됨, 종료해도 이미 걸린 pin은 안 풀림,
  존재하지 않는 "트레이 종료"를 인디케이터 우클릭 "종료"로 정정. 이어서 `release.ps1`은
  재부팅·로그아웃 직후 실행하도록 정정(`c69f8e7`).
- **`CLAUDE_status.md`를 소스 관리에 포함**하기로 함(`c69f8e7`부터 추적).
- **로컬 정리**: `main` 최신화, `git fetch --prune`. 로컬 브랜치 `feat/indicator-click-resize`는
  사용자 요청으로 남겨 둠(원격은 PR 병합 시 삭제됨).

### 미완료 상태로 남은 작업과 현재 상태

- **`release/`가 여전히 2026-08-16 빌드** — 새 기능이 없는 옛 버전. 오늘 사용자가 별도
  PowerShell에서 `scripts/release.ps1`을 실행했으나 `build.ps1`(`scripts/build.ps1:44`의
  `throw "ImeIndicator.csproj 빌드 실패"`)에서 실패. 원인: 네이티브 DLL을
  `src/ImeIndicator/bin/Release/net8.0-windows/FocusHook/x64/ImeFocusHookDll.dll`로 복사하는
  단계(MSB3027)에서 그 파일을 **explorer.exe(13300)와 이 세션의 mintty(18780)**가 pin하고 있었음
  (수동 검증 중 bin 폴더 인디케이터가 떠 있을 때 포커스를 받아서). `release/`는 전혀 바뀌지 않음.
- **현재 실행 중인 인디케이터 없음** — 검증을 위해 `release/` 인디케이터를 종료한 뒤 다시 켜지
  않음. 새 기능이 들어 있는 빌드는 `src/ImeIndicator/bin/Release/net8.0-windows/ImeIndicator.exe`.
- 레지스트리에 저장된 배율: CRO(`\\.\DISPLAY1`) 100%, DELL(`\\.\DISPLAY6`) 300%, OOO(`\\.\DISPLAY2`)
  값 없음(100%).

### 다음 세션 시작할 구체적인 지점

1. **가장 먼저: `release/` 갱신 여부 확인.** 재부팅(또는 로그아웃) 직후, **인디케이터를 실행하기
   전에** PowerShell에서 `.\scripts\release.ps1` 실행 → `release/ImeIndicator.exe` 실행 →
   배율(DELL 300%) 복원 확인. 안 됐다면 `tasklist /m ImeFocusHookDll.dll`로 pin 상태부터 확인.
2. 다음 기능 후보(아직 spec 없음, 사용자와 선택 필요):
   - 시작프로그램 등록/해제 토글 — `docs/ui-spec.md` "배포와 비기능 요구사항"에 명시돼 있으나 미구현
     (`HKCU\...\Run`). 트레이 아이콘도 미구현이라, 인디케이터 우클릭 메뉴에 넣을지 결정 필요.
   - JSON 설정 파일 기능(보류 중).
3. (선택) 브랜치 정리 — 병합된 PR인데 원격 브랜치가 남은 `origin/feat/exit-menu`(#3),
   `origin/fix/focus-hook-app-coverage`(#4), 로컬의 `worktree-agent-*` 2개. 사용자 확인 후 정리.

### 특이사항 / 참고

- **pin 관리(CLAUDE.md section 4)**: 인디케이터가 떠 있는 동안 포커스를 받은 프로세스는 모두 pin됨.
  `release/` 인디케이터를 상시 실행하면 세션 내내 터미널이 pin된 상태 → 세션 중에는
  `dotnet build src/ImeIndicator/ImeIndicator.csproj -c Release`(C#만 바뀐 경우)로 bin 폴더 빌드,
  `build.ps1`·`release.ps1`은 실행 중인 인디케이터를 강제 종료하므로 사용 전 사용자에게 알릴 것.
- `MonitorIdentityTests.QueryActiveTargets_OnThisMachine_ResolvesEveryScreen`은 이 PC의 실제
  모니터 구성에 의존하는 스모크 테스트(CI 없음, 이 PC 전용 전제).
- `\\.\DISPLAY6`(Dell S2719DGF 27")의 화면 크기가 298×240으로 잡혀 있음 — 의도된 설정인지 사용자에게
  확인해 볼 만함(기능에는 영향 없음).
- 병합 방식: 지금까지 squash & merge + 원격 브랜치 삭제. PR 커밋은 GitHub `refs/pull/N/head`에
  보존되므로 원격 브랜치를 남길 필요 없음. 로컬 브랜치는 squash 후 `git branch -D`로만 지워짐.
- 네이티브 빌드의 `C4819`(코드 페이지 949) 경고는 예전부터 있던 것으로 무해.
- **"이전 버전의 Microsoft IME" 토글은 절대 끄라고 제안하지 말 것**(VIM ESC 스크립트 의존성).
- Procmon 사용 금지, ETW로 대체.
- 커밋·푸시는 전역 `~/.claude/CLAUDE.md` 규칙대로 항상 승인 후.

### 커밋되지 않은 변경 사항

이 파일(`CLAUDE_status.md`) 갱신분만 남아 있음 — 이번 wrap-up에서 바로 커밋·푸시 예정.
