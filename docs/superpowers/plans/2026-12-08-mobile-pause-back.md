# 제작 일시정지와 뒤로 가기 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 앱이 끊기면 제작을 일시정지하고, Android 뒤로 가기로 창을 닫고 확인 후 앱을 종료한다.

**Architecture:** `CraftingController`가 일시정지 상태를 갖고 UI(`PausePopup`)가 이를 보여 준다. 종료 확인은 `QuitConfirmPopup` 하나를 두 씬이 함께 쓰고, 씬마다 `BackButtonHandler` 하나가 닫는 순서를 정한다.

**Tech Stack:** Unity 6000.3.27f2, C# 9, uGUI, Input System

**Spec:** `docs/superpowers/specs/2026-12-08-mobile-pause-back-design.md`

## Global Constraints

- 브랜치 `feat/mobile-pause-back`. `generated-images/`는 커밋하지 않는다.
- `Time.timeScale`을 쓰지 않는다. 판정값·시간·난이도를 바꾸지 않는다. 자동 저장을 넣지 않는다.
- 네임스페이스는 폴더를 따른다(`BlackSmith.UI`, `BlackSmith.Crafting`), 블록 스타일.
- 새 버튼은 `ButtonLabelPress` + `Label` 자식, 글꼴은 `UIFonts.ApplyAll(this)`. `Text.font`를 직접 넣지 않는다.
- 새 창은 `popup_parchment.png`(Sliced), 상자는 `SafeAreaFitter` 안, 어두운 막은 화면 전체. 자체 `Canvas`(override sorting, sorting layer `UI`) + `GraphicRaycaster`: 일시정지 **23**, 종료 확인 **24**.
- 화면 문구는 `[임시] `로 시작하고 직렬화 필드에 둔다.
- 창은 각 창의 기존 닫기 메서드로 닫는다. `SetActive`로 우회하지 않는다.
- 테스트 어셈블리가 없다. "테스트"는 `execute_code`(C# 6) assert다. 각 작업 끝에 `CLAUDE.md` Unity MCP의 컴파일·Missing Script·콘솔 확인을 하고, 플레이 모드는 끈다.
- 씬 저장과 커밋은 이 계획의 실행 승인에 포함한다.

## Review Focus

- 가열·연마에서 손을 댄 채 끊김 → 재개 뒤 누름·문지름·반복 효과음이 남지 않는다. (Task 1)
- 알림창과 앱 전환이 겹쳐 `Pause()`가 여러 번 불림 → 일시정지 한 번, `계속하기` 한 번으로 재개. (Task 1)
- 창이 닫히는 연출 중 뒤로 가기 연타 → 상점의 구독이 먼저 풀려 화면과 상태가 어긋나지 않는다. (Task 3)
- Game에서 저장하지 않고 타이틀로 돌아온 뒤 종료 → "진행이 사라집니다"가 아니라 기본 문구. (Task 2)
- 제작이 중단되거나 씬이 바뀜 → 다음 제작이 일시정지 상태로 시작하지 않는다. (Task 1)

---

### Task 1: 제작 일시정지

**Files:**
- Create: `Assets/Scripts/UI/PausePopup.cs`
- Modify: `Assets/Scripts/Crafting/CraftingController.cs`, `Assets/Scripts/UI/{HeatMinigameView,PolishMinigameView,ForgeMinigameView}.cs`, `Assets/Scenes/Game.unity`

**Interfaces — Produces:**
- `CraftingController`: `bool IsPaused { get; }`, `void Pause()`(제작 중이고 정지 상태가 아닐 때만), `void Resume()`, `event Action<bool> PauseChanged`(값이 바뀔 때만)
- `HeatMinigameView.ReleasePointer()`, `PolishMinigameView.ReleasePointer()`: `activePointer`를 비우고 누름을 해제(연마는 숫돌도 숨김)
- `ForgeMinigameView.SetPaused(bool)`: 망치 연출만 멈춤
- `PausePopup`: `bool IsOpen`. 직렬화 필드 `crafting`, `content`, `resumeButton`, `quitButton`. `quitButton` 연결은 Task 2에서 한다.

- [ ] **Step 1: 테스트 작성** — Game 씬 플레이 모드, 가열 단계를 시작한 상태:
  - 누른 상태에서 `Pause()` → `IsPaused`, `heat.IsHolding == false`, `PausePopup.IsOpen`
  - `Pause()`를 한 번 더 → `PauseChanged` 호출 총 1회
  - private `Update`를 리플렉션으로 여러 번 호출 → `heat.Time` 변화 없음
  - `Resume()` 1회 → `IsPaused == false`, 창 닫힘
  - 연마에서도 `Pause()` 뒤 `polish.IsSanding == false`
  - 제작 중이 아닐 때 `Pause()` → `IsPaused == false`
  - 정지 중 `CraftingController`를 껐다 켬 → `IsPaused == false`, 창 닫힘
- [ ] **Step 2: 실패 확인** — `IsPaused`가 없어 컴파일되지 않는다.
- [ ] **Step 3: 구현** — 정지 중에는 `Update`에서 `Tick`을 건너뛴다. `AbortCrafting`과 `FinishCrafting`은 정지를 해제한다. 반복 효과음은 누름 해제로 `CraftingSfx`가 스스로 멈추므로 고치지 않는다.
  - `PausePopup`은 씬에서 활성으로 두고 `content`만 켜고 끈다. `OnApplicationPause(true)`와 `OnApplicationFocus(false)`에서 `crafting.Pause()`.
  - 문구: 제목 `[임시] 일시정지`, 버튼 `[임시] 계속하기`, `[임시] 게임 종료`.
- [ ] **Step 4: 통과 확인** — Step 1 전부 통과, 컴파일·Missing Script·콘솔 이상 없음.
- [ ] **Step 5: 커밋** `feat : 앱 중단 시 제작 일시정지`

### Task 2: 종료 확인 창

**Files:**
- Create: `Assets/Scripts/UI/QuitConfirmPopup.cs`
- Modify: `Assets/Scripts/MainMenu.cs`, `Assets/Scripts/UI/PausePopup.cs`, 두 씬

**Interfaces — Produces:**
- `QuitConfirmPopup`: `bool IsOpen`, `void Show()`, `void Cancel()`. 직렬화 필드 `content`, `messageLabel`, `quitButton`, `cancelButton`, `bool warnAboutProgress`(Game true, Title false), `crafting`, `tutorial`, 문구 3개.
- `string GetMessage()`: 현재 상황의 문구
- `MainMenu`, `PausePopup`에 직렬화 필드 `quitPopup`

문구와 우선순위:

| 순서 | 조건 | 문구 |
|---|---|---|
| 1 | `warnAboutProgress`가 false | `[임시] 게임을 종료할까요?` |
| 2 | 튜토리얼 중 | `[임시] 처음부터 다시 시작합니다` |
| 3 | 제작 중이거나 `HasUnsavedChanges` | `[임시] 저장하지 않은 진행은 사라집니다` |
| 4 | 그 밖 | `[임시] 게임을 종료할까요?` |

- [ ] **Step 1: 테스트 작성** — 위 표 네 경우의 `GetMessage()`. 특히 `HasUnsavedChanges == true`인 채 Title 씬 → 기본 문구. `MainMenu.OnQuit()` → `IsOpen`이고 플레이 모드 유지. `cancelButton.onClick.Invoke()` → 닫힘. 일시정지의 `quitButton` → 확인 창 열림, 취소 뒤 `IsPaused`와 일시정지 창 유지.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현** — 종료는 `Application.Quit()`(에디터는 플레이 모드 종료). `warnAboutProgress`가 false면 `GameSession`을 읽지 않는다. `MainMenu.OnQuit`은 `quitPopup.Show()`를 부르고, 연결이 없을 때만 바로 종료한다. 버튼은 `[임시] 종료`, `[임시] 취소`.
- [ ] **Step 4: 통과 확인** — `quitButton`은 마지막에 한 번만 눌러 플레이 모드가 끝나는 것을 확인한다.
- [ ] **Step 5: 커밋** `feat : 앱 종료 확인 창`

### Task 3: 뒤로 가기

**Files:**
- Create: `Assets/Scripts/UI/BackButtonHandler.cs`
- Modify: `Assets/Scripts/UI/{ShopPanel,SaveLoadPanel,SettingsPanel,CodexPanel}.cs`, 두 씬

**Interfaces:**
- Consumes: `CraftingController.IsCrafting/IsPaused/Pause()`, `QuitConfirmPopup.IsOpen/Show()/Cancel()`
- Produces: `BackButtonHandler.HandleBack()`
  - `ShopPanel`, `CodexPanel`: `bool IsTransitionPlaying` (`ShopPanel`은 `bool IsOpen`도)
  - `SaveLoadPanel`: `bool IsOpen`, `bool IsConfirmOpen`
  - `SettingsPanel`: `bool IsConfirmOpen`, `CloseConfirm()`을 public으로

`HandleBack()`은 처음 해당하는 것 하나만 처리하고 끝낸다. 연결되지 않은 필드는 건너뛴다(Title은 저장/불러오기·설정·종료 확인만 연결).

1. 종료 확인 창 → `Cancel()`
2. 일시정지 중 → 없음
3. 제작 중 → `Pause()`
4. 제작 결과 팝업 또는 승급 팝업 → 없음
5. 패널 연출 재생 중 → 없음
6. 확인 창: 덮어쓰기(`OnCancelOverwrite`), 타이틀로 돌아가기(`CloseConfirm`), 구매/판매 팝업
7. 패널: 설정, 저장/불러오기, 상점, 도감, 재료 투입, 스킵 장비 팝업
8. 펼친 등급 명패 → `Collapse()`
9. `QuitConfirmPopup.Show()`

- [ ] **Step 1: 테스트 작성** — `HandleBack()`을 직접 호출:
  - 상점 + 구매 팝업 → 1회: 팝업만 닫힘 / 2회: 상점 닫힘 / (연출이 끝난 뒤) 3회: 종료 확인 / 4회: 취소
  - 설정의 타이틀 확인 창, 저장의 덮어쓰기 창 → 확인 창만 닫히고 패널 유지
  - 연출 중 호출 → 아무것도 바뀌지 않음
  - 제작 중 → `IsPaused`, 한 번 더 → 그대로
  - 결과 팝업 열림 → 팝업 유지, 종료 확인 안 뜸
  - 튜토리얼 안내만 보임 → 종료 확인 뜨고 안내 유지
  - Title: 로드 패널 → 닫힘, 아무것도 없음 → 종료 확인
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현** — `Update`에서 `Keyboard.current`가 있고 `escapeKey.wasPressedThisFrame`이면 `HandleBack()`.
- [ ] **Step 4: 통과 확인** — 두 씬의 필드 연결을 `execute_code`로 확인한다.
- [ ] **Step 5: 커밋** `feat : Android 뒤로 가기 처리`

### Task 4: 문서와 보고

**Files:** Modify `CLAUDE.md`, `docs/superpowers/plans/2026-12-04-mobile-portrait-stage1.md`

- [ ] **Step 1:** `CLAUDE.md`에 일시정지·종료 확인·뒤로 가기 절을 짧게 추가한다(캔버스 순서 23·24, 새 창은 `BackButtonHandler`에 등록). 1단계 계획의 Task 5·8에 이 계획으로 대체됐다고 적는다.
- [ ] **Step 2:** 사용자에게 `[임시]` 문구 목록과 실기기 확인 목록을 보고한다: 뒤로 가기 버튼·제스처, 전화·앱 전환·알림창, 손을 댄 채 중단, 창 모양.
- [ ] **Step 3: 커밋** `docs : 모바일 일시정지·뒤로 가기 반영`
