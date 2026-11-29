## 마지막 세션 요약 (2026-08-17)

### 오늘 완료한 작업

- **issue 04(삼성증권 HTS) 조사 완료, 대응 불가로 확정**: `ImeIndicator.exe` 실행 후 HTS
  실행 중 `tasklist /m ImeFocusHookDll.dll`로 확인한 결과 `pdMain.exe`에 DLL이 로드되지
  않음. 관리자 권한 PowerShell로 `Get-Process`를 직접 조회해도 `.Modules`가 0개,
  `.Path`가 빈 값으로 반환됐고(예외 없이 조용히 실패 — `PROCESS_VM_READ` 차단의 전형적
  증상), 같은 PID를 `Get-CimInstance Win32_Process`로 조회하면 `ExecutablePath`는 정상
  반환돼 대조 확인함. 이 PC에 `KOS_Service`(Kings Online Security)와
  `SafeTransactionSVC`(AhnLab Safe Transaction) 서비스가 Running 상태로 확인돼, 두
  안티 키로거 모듈이 우리 훅의 인젝션 경로(메모리 접근)를 차단하고 있다고 판단 —
  map.md의 사전 가설이 그대로 들어맞음. **금융 앱 보안 모듈 우회는 시도하지 않기로
  사용자 결정**, "알려진 한계"로 문서화만 하고 종료(상세: issue 04 Resolution 절).
- **`focus-hook-app-coverage` 맵의 4개 이슈 전부 처리 완료**: 01 resolved, 02
  paused(deprioritized), 03 resolved, 04 resolved(대응 불가) — map.md의 "Out of scope"
  게이트(신규 기능 착수 보류) 해제. 다음 후보는 인디케이터 크기/위치 JSON 설정화지만
  아직 spec 없음(map.md "Not yet specified" 참고).
- **`ime-detection-strategy`에 `open`으로 남아있던 옛 TIP 이슈 3건 정리**: 03(선택 필요
  비목표 충돌), 05(clean CLSID 실험), 06(cmd onSetFocus/Excel 재검증) 모두 ADR-0007이
  TIP `Activate()` 기반 설계 전체를 대체하면서 무의미해진 항목이라 실행 없이
  `closed (superseded by ADR-0007)`로 닫음.
- **mintty pin 문제의 진짜 트리거를 재확인**: 기존에 알던 "종료 후 mintty로 복귀하면
  잠긴다"는 설명이 부정확했음이 오늘 실제로 드러남 — 진짜 트리거는 **"훅(인디케이터)이
  살아있는 동안 mintty로 포커스가 가는 모든 순간"**이다. 오늘 인디케이터를 켠 직후,
  사용자가 채팅에 메시지를 입력하려 이 세션을 호스팅하는 mintty(pid 20732)로 포커스를
  돌린 그 순간 이미 주입·고정(pin)됐고, 그 뒤에 있었던 "HTS 포커스 → 인디케이터 종료 →
  mintty 복귀" 시퀀스는 이미 핀이 걸린 뒤라 원인이 아니었음을 프로세스 트리·시작 시각
  추적으로 확인함. 이 때문에 `release.ps1`(내부적으로 `build.ps1` 재호출)이 링크 단계에서
  실패 — `release/` 갱신은 **사용자가 이 세션을 마친 뒤 mintty를 재시작하고 직접
  실행하기로** 함. (두 스크립트 자체에는 이미 pin 관련 경고 주석이 있었음 — 세션 중
  대화로 재확인만 했고 스크립트는 수정하지 않음.)
- **전역 `~/.claude/CLAUDE.md`에 커밋/푸시 승인 규칙 추가**: 사용자가 이미 추가해 둔
  "어떤 상황에서도 commit 전에 승인을 요청한다"를 검토 후, 사용자 확정으로 범위를
  push(force-push 포함)까지 확장 — `어떤 상황에서도 commit·push(force-push 포함) 전에
  승인을 요청한다`. 이제 모든 프로젝트에 적용되는 전역 규칙이라, 기존 프로젝트 메모리
  `feedback_commit-approval-required.md`(같은 내용을 이 프로젝트 한정으로만 담고 있던
  메모)는 중복이라 삭제하고 `MEMORY.md` 인덱스에서도 제거함.
- **커밋 완료**: `34b1018 docs: HTS 인젝션 차단 원인 확인·대응 불가 판정, 옛 TIP 이슈
  3건 정리`(5 files changed) — 오늘 세션의 문서 변경사항 전부 포함.

### 미완료 상태로 남은 작업과 현재 상태

- **`release/` 디렉토리가 최신이 아님** — 여전히 2026-08-16 08:47 빌드 상태. 위에 적은
  mintty pin 때문에 오늘 세션 중 `release.ps1` 재실행이 실패했고, 사용자가 세션 종료
  후 직접 처리하기로 함(아래 "다음 세션 시작할 지점" 1번 참고).
- **인디케이터 크기/위치 JSON 설정화 기능은 게이트만 풀렸을 뿐 착수 전** — spec 없음.
- **issue 02(새 메모장)는 여전히 `paused`** — 근본 원인 미해결이지만 우선순위 낮아
  재개 계획 없음(어제 세션에서 이미 확정).

### 다음 세션 시작할 구체적인 지점

1. **가장 먼저**: 사용자가 세션 종료 후 mintty를 재시작하고 `scripts/release.ps1`을
   직접 실행했는지 확인. 안 됐다면 재시작부터 다시 안내.
2. `.scratch/focus-hook-app-coverage/map.md`의 "Not yet specified" 절 — 인디케이터
   크기/위치 JSON 설정화 기능의 spec을 `.scratch/<slug>/spec.md`로 새로 잡는 데서
   시작(아직 slug 미정, `docs/ui-spec.md`의 "빌드 시점 코드 상수로 관리" 조항을 뒤집는
   변경이라는 점 인지하고 착수).
3. **(선택, 검토 필요)** 오늘 새로 밝혀진 mintty pin 트리거 정확한 조건("포커스를
   mintty로 돌리는 것 자체가 위험, 종료 여부와 무관")을 `CLAUDE.md` section 4의 기존
   워크플로우 규칙에 반영할지 검토 — 지금 문서는 "종료 먼저, 그다음 터미널 복귀"만
   말하고 있어 정확히 언제 위험한지가 불완전하게 서술돼 있음.

### 특이사항 / 참고

- **"이전 버전의 Microsoft IME" 토글은 절대 끄라고 제안하지 말 것**(VIM ESC 스크립트 의존성).
- Procmon 사용 금지, ETW로 대체.
- 커밋 원칙: 이제 프로젝트 한정이 아니라 **전역 `~/.claude/CLAUDE.md`**에 "commit·push
  (force-push 포함) 전에는 어떤 상황에서도 승인을 요청한다"로 못박혀 있음 — 모든
  프로젝트에서 자동 적용되니 이 프로젝트에서 별도로 다시 확인할 필요 없음.
- 개발 워크플로우 규칙(트레이 "종료" 먼저 → 개발 터미널 복귀, 세션 중 빌드는
  `scripts/build.ps1` + bin 폴더 직접 실행)은 여전히 유효하나, 위 "특이사항" 3번대로
  완전하지 않다는 게 오늘 드러남 — 다음 세션에서 CLAUDE.md 갱신 여부 판단 필요.
- HTS는 "가치 있지만 대응 불가"로 완전히 닫힌 케이스 — 다시 열 계획 없음.

### 커밋되지 않은 변경 사항

없음 — 오늘 세션 변경사항은 `34b1018`에 전부 커밋 완료. `CLAUDE_status.md`(이 파일
자신)만 관례대로 미추적 상태로 남음.
