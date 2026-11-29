# ime-indicator

Windows용 한/영 입력 상태(IME) 인디케이터.
화면 구석에 작은 창을 띄워 현재 입력 상태 (한글/영문)를 표시한다.


## 동작 방식

텍스트 입력 포커스가 바뀔 때마다 그 프로세스 안에 hook dll을 주입해 TSF 상태를 구독한다
([ADR-0007](docs/adr/0007-focus-triggered-incontext-injection.md)).
32비트 프로세스(Excel 등) 커버를 위해 64비트용과 32비트용 hook 로더가 함께 떠 있어야 한다.


## 실행

> 아래 `release/` 디렉토리에 이미 빌드 결과물이 있다고 가정한다.
> 처음부터 빌드하려면 아래 "빌드" 절을 참조한다.
> 실행하는 PC에 **.NET 8 Desktop Runtime**이 설치돼 있어야 한다

```
release\ImeIndicator.exe
```

> **개발 중 반복 테스트는 `release/`가 아니라 빌드 폴더에서 한다**:
> `src\ImeIndicator\bin\Release\net8.0-windows\ImeIndicator.exe`. `release/`는 세션을
> 마무리하며 그 시점의 빌드를 "안정 버전"으로 승격할 때만 갱신한다(아래 "빌드" 절 참고) —
> 그래야 세션 도중의 실험적 빌드가 실제 배포판에 섞여 들어가지 않는다.

실행하면 UI 프로세스(`ImeIndicator.exe`)가 hook 로더 두 개(`FocusHook\x64\
ImeFocusHookLoader.exe`, `FocusHook\x86\ImeFocusHookLoader.exe`)를 함께 띄운다 — 작업
관리자에 이 셋이 모두 보이면 정상이다.

> **알려진 제약(확인됨, 2026-08-16)**: 로더를 관리자 권한 없이 실행하면, 관리자 권한으로 뜬
> 다른 프로세스(예: 관리자 권한 mintty/git bash, 관리자 권한 cmd, 일부 개발 도구)에는 Windows
> UIPI 때문에 hook이 안 들어가서 그 앱의 상태가 인디케이터에 반영되지 않는다. 로더를 관리자
> 권한으로 실행하면 해결된다.


## 사용법 (현재까지 구현된 범위)

- 실행하면 모니터마다 인디케이터 창이 하나씩 상단 중앙에 뜬다(정사각형, 한글/영문 상태를
  다른 배경색으로 표시).
- 인디케이터를 좌클릭할 때마다 그 모니터의 인디케이터 크기가 100% → 200% → 300% → 100%
  순서로 바뀐다(모니터마다 따로 적용, 크기에 맞춰 다시 상단 중앙에 배치). 고른 크기는 다음
  실행에도 유지된다.
  - 저장 위치: `HKCU\Software\ingee\ImeIndicator\MonitorScale`(값 이름 = 모니터 식별자,
    값 = 100/200/300). 프로그램을 지운 뒤 설정을 지우려면 `HKCU\Software\ingee\ImeIndicator`
    키를 삭제하면 된다.
  - 같은 모니터라도 다른 포트에 꽂으면 새 모니터로 인식돼 100%로 시작한다.
- 인디케이터를 우클릭하면 "종료" 메뉴가 뜬다. 종료하면 hook 로더 두 개도 함께 정리된다.


## 빌드

필요한 도구: .NET 8 SDK, Visual Studio Build Tools(C++ 워크로드, MSVC v145 툴셋).

> `scripts/build.ps1`이 준비돼 있다 — 아래 산출물을 빌드하기만 하고 `release/`는 건드리지
> 않는다(세션 중 반복 실행용, 위 "실행" 절 참고). `release/`를 갱신하려면
> `scripts/release.ps1`을 실행한다 — `build.ps1`로 다시 빌드한 뒤 `release/`를 새로 만든다.

1. 네이티브 hook(`src/ImeFocusHook/`)을 64비트(x64)와 32비트(Win32) 두 가지로 빌드한다
   (Developer PowerShell 등 MSVC 환경이 잡힌 셸에서):

   ```
   msbuild src/ImeFocusHook/ImeFocusHookDll.vcxproj    /p:Configuration=Release /p:Platform=x64
   msbuild src/ImeFocusHook/ImeFocusHookLoader.vcxproj /p:Configuration=Release /p:Platform=x64
   msbuild src/ImeFocusHook/ImeFocusHookDll.vcxproj    /p:Configuration=Release /p:Platform=Win32
   msbuild src/ImeFocusHook/ImeFocusHookLoader.vcxproj /p:Configuration=Release /p:Platform=Win32
   ```

2. UI(`src/ImeIndicator/`)를 빌드한다 — `ImeIndicator.csproj`에 내장된 빌드 타겟이 위
   네이티브 산출물을 `bin/Release/net8.0-windows/FocusHook/{x64,x86}/`로 자동 복사한다
   (아직 없어도 경고만 내고 UI는 정상 빌드됨):

   ```
   dotnet build src/ImeIndicator/ImeIndicator.csproj -c Release
   ```


## release 디렉토리 만들기

저장소 루트의 `release/`는 실행에 필요한 "안정 버전" 산출물만 모아두는 곳이다. 소스 관리
대상이 아니며(`.gitignore`), 세션을 마무리하며 그 시점의 빌드를 승격할 때만 갱신한다(세션
중 실험적 빌드로 덮어쓰지 않는다):

```powershell
scripts/release.ps1
```


## 테스트

```
dotnet test ImeIndicator.slnx
```


## 개발/검증 환경

- Windows 11 Pro. 입력기는 TSF(Text Services Framework)로만 동작하며, 레거시 IMM API
  (`ImmGetContext`)는 `himc=0`을 반환해 사실상 쓸 수 없다.
- 한국어 키보드의 **"이전 버전의 Microsoft IME 사용" 옵션: 켜짐**(설정 > 시간 및 언어 > 언어
  및 지역 > 한국어 > 키보드 옵션). 이 옵션 상태에 따라 IME 이벤트 동작이 달라질 수 있으므로,
  다른 환경에서 개발/검증할 때는 이 값도 함께 맞추는 것을 권장한다.
