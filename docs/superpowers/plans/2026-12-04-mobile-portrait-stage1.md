# 모바일(세로) 1단계 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `develop-mobile`에서 BlackSmith를 세로 화면·터치 조작으로 바꾼다. 게임 규칙은 바꾸지 않는다.

**Architecture:** 기존 `TItle`·`Game` 씬을 세로(1080×1920 기준)로 재배치한다. 대장간·연마의 미니게임 좌표 공간을 16×9에서 9×16으로 바꾼다. 안전 영역, 중단 일시정지, 터치 한 손가락 처리만 새 코드로 넣는다.

**Tech Stack:** Unity 6 (6000.3.27f2), URP 2D, uGUI, Input System, C# 9, Unity MCP(`execute_code`는 C# 6).

**Spec:** [2026-12-04-mobile-portrait-design.md](../specs/2026-12-04-mobile-portrait-design.md)

## Global Constraints

- 작업 기준 브랜치는 `develop-mobile`. `develop`·`master`로 병합하지 않는다.
- 광물, 아이템, 레시피, 가격, 난이도 저장값, 숙련도, 승급, 스킵 장비 규칙은 바꾸지 않는다. UI Toolkit으로 바꾸지 않는다.
- 세로 고정, Canvas 기준 해상도 1080×1920.
- 게이지(가열·열처리)와 칼날은 세로, 그림은 기존 것 유지. 주괴는 **기존 그림을 돌리지 않고 임시 배치**(새 그림은 후에).
- 저장 규칙은 바꾸지 않는다(자동 저장 없음).
- **미정**을 임의로 정하지 않는다: 대상 스토어, 수익화, 진동, 터치용 판정값, 2단계 대상, PC 저장 이전.
- `CLAUDE.md` 규칙 유지: 네임스페이스, `[SerializeField]`, `ButtonLabelPress`, `UIFonts`, `.meta` 보존, 컴파일·Missing Script 확인.
- 미니게임 설정은 `Game.unity`의 `CraftingController`에 저장된 값이 실제 값이다. `SerializedObject`로 바꾼다.
- 씬 저장은 사용자 동의 후에 한다.
- 설정 에셋 5개(URP 3, `vFavorites Data`, `UnityConnectSettings`)와 `generated-images/`는 커밋하지 않는다. 커밋 꼬리말: `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- 테스트 어셈블리가 없다. "테스트"는 `execute_code` assert와 실기기 확인이다. 에디터에서 확인 못 한 것은 못 했다고 보고한다.

## Review Focus

- 두 손가락: 가열 중 둘째 손가락을 떼도 첫 손가락 누름이 유지돼야 한다. 연마 드래그가 둘째 손가락으로 튀지 않아야 한다. (Task 4)
- 미니게임 도중 앱 전환·전화: 시간이 흐르지 않고, 누름 상태가 남지 않고, 재개 확인 뒤 이어져야 한다. (Task 5)
- 태블릿(4:3)처럼 짧은 화면: 미니게임 영역과 버튼이 화면 밖으로 나가지 않아야 한다. (Task 1)
- 노치·홈 표시줄: HUD, 닫기·확인 버튼이 가려지지 않아야 한다. (Task 1, 6)
- 화면 가장자리의 원·흠집: 줄어드는 원과 흠집이 잘리지 않아야 한다. (Task 2, 3)

## 확정된 전제 (2026-12-04, 사용자 결정)

- 시험 기기는 **Android**. 출시 대상 스토어는 여전히 **미정**.
- 저장은 **기존 규칙**(8개 슬롯 수동 저장)을 따른다. 자동 저장은 넣지 않는다.
- 튜토리얼 문구는 게임 방식이 모두 확정된 뒤 사용자가 수정한다. 1단계에서는 문구를 바꾸지 않는다.

## File Structure

- Create `Assets/Scripts/UI/SafeAreaFitter.cs`: 안전 영역에 맞춰 RectTransform 앵커 조정.
- Create `Assets/Scripts/Crafting/CraftPauseController.cs`: 중단 감지, 재개 확인.
- Modify `Crafting/ForgeMinigame.cs`, `Crafting/PolishMinigame.cs`: `AreaSize`.
- Modify `Crafting/CraftingController.cs`: 일시정지.
- Modify `UI/HeatMinigameView.cs`, `UI/PolishMinigameView.cs`: 포인터 ID 고정, 숫돌 위치.
- Modify `UI/SettingsPanel.cs`, Delete `UI/DisplaySettings.cs`.
- Modify `Assets/Scenes/Game.unity`, `TItle.unity`, `ProjectSettings/ProjectSettings.asset`.

각 Task의 "컴파일·씬 확인"은 `CLAUDE.md` Unity MCP 절차(컴파일 → 양 씬 Missing Script·참조·콘솔)를 뜻하며, 통과 기준은 새 오류·경고 0이다.

---

### Task 1: 세로 설정과 안전 영역

**Files:** Create `Assets/Scripts/UI/SafeAreaFitter.cs` · Modify `ProjectSettings.asset`, 두 씬

**Interfaces — Produces:** `BlackSmith.UI.SafeAreaFitter : MonoBehaviour`, `public static void ToAnchors(Rect safeArea, Vector2 screenSize, out Vector2 min, out Vector2 max)`

- [ ] **Step 1: 테스트 작성** (`execute_code`)
  - `ToAnchors(new Rect(0,100,1080,2200), new Vector2(1080,2400))` → min `(0, 100/2400)`, max `(1, 2300/2400)`
  - 전체 화면 → `(0,0)`, `(1,1)`; `screenSize`에 0이 있으면 `(0,0)`, `(1,1)`
- [ ] **Step 2: 실패 확인** — 타입이 없어 컴파일 오류.
- [ ] **Step 3: 구현** — `Screen.safeArea`나 화면 크기가 바뀌면 다시 적용한다.
- [ ] **Step 4: 통과 확인**, 컴파일·씬 확인.
- [ ] **Step 5: 설정** — 기본 방향 Portrait만, `CanvasScaler` 기준 1080×1920, Screen Match Mode **Expand**(짧은 화면에서도 1080×1920이 모두 들어온다). 각 Canvas 아래 `SafeArea` 컨테이너를 두고 조작 UI를 옮긴다. 전체를 덮는 배경과 클릭 차단 Image는 밖에 둔다.
  - `Game`의 `Main Camera`(orthographic size 5)는 세로에서 가로 시야가 좁아진다. 배경·소품이 보이도록 크기와 배치를 조정한다.
  - `GameUICanvas`를 다시 부모 지정할 때 형제 순서(패널·차단막·팝업)를 유지한다.
- [ ] **Step 6: 확인** — Game 뷰 1080×1920, 1080×2340, 1536×2048. Android 실기기에 개발 빌드를 설치해 실행(패키지 이름은 사용자에게 확인).
- [ ] **Step 7: 커밋** `feat : 세로 화면 설정과 안전 영역 처리`

### Task 2: 대장간 미니게임 세로화 (터치감 시험)

**Files:** Modify `Crafting/ForgeMinigame.cs:57`, `Game.unity`(`ForgePanel`)

**Interfaces — Produces:** `ForgeMinigame.AreaSize == new Vector2(9f, 16f)`. 뷰는 `rect.width / AreaSize.x`를 쓰므로 `PlayArea`는 정확히 9:16(1080×1920, 가운데)이어야 한다.

- [ ] **Step 1: 테스트** — `AreaSize == (9,16)`. 씬 설정값, 시드 100개, 난이도 1·5·10에서 모든 원 중심이 `spawnArea` 안이고 `x ± targetRadius`가 `[0, 9]` 안.
- [ ] **Step 2: 실패 확인** (현재 16×9).
- [ ] **Step 3: 구현** — `AreaSize` 변경. `spawnArea = Rect(0.9, 7.17, 7.2, 1.68)`(현재 영역을 중앙 기준으로 옮기고 좌우를 줄인 임시값). 판정값은 바꾸지 않는다.
- [ ] **Step 4: 배치** — `PlayArea` 1080×1920(120px/단위). 주괴는 회전 없이 `spawnArea` 아래에 맞춘다. 주괴·망치 크기는 (120 ÷ 이전 단위당 px) 배로 조정한다. 이전 값은 바꾸기 전 `PlayArea.width / 16`.
- [ ] **Step 5: 통과 확인**, 컴파일·씬 확인, 렌더로 겹침 확인.
- [ ] **Step 6: 실기기 확인** — 손가락 가림, 원 크기, `startRadius`(2 → 지름 480px) 잘림. **결과를 사용자에게 보고하고 다음 Task 진행 여부를 확인한다.**
- [ ] **Step 7: 커밋** `feat : 단조 미니게임을 세로 좌표로 전환`

### Task 3: 연마 미니게임 세로화

**Files:** Modify `Crafting/PolishMinigame.cs:42`, `UI/PolishMinigameView.cs`, `Game.unity`(`PolishPanel`)

**Interfaces — Produces:** `PolishMinigame.AreaSize == new Vector2(9f, 16f)`; `[SerializeField] private Vector2 whetstoneOffset`(px, 기본 0).

- [ ] **Step 1: 테스트** — `AreaSize == (9,16)`. 시드 100개, 난이도 1·5·10에서 모든 흠집이 `spawnArea` 안이고 원 전체가 `9×16` 안.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현** — `spawnArea = Rect(3.2, 3.4, 2.6, 10.4)`(현재 영역을 90° 돌린 값). `Blade`를 Z +90° 회전해 날끝이 위로 가게 하고 같은 중심 이동을 적용한다. `whetstoneOffset`은 `MoveWhetstone`의 그림 위치에만 더하고 판정 좌표에는 더하지 않는다.
- [ ] **Step 4: 통과 확인**, 컴파일·씬 확인. 흠집이 칼날 위에 있는지 렌더로 확인. 난이도 10(흠집 6개)의 겹침 확인.
- [ ] **Step 5: 커밋** `feat : 연마 미니게임을 세로 칼날로 전환`

### Task 4: 가열·열처리 배치와 한 손가락 처리

**Files:** Modify `UI/HeatMinigameView.cs`, `UI/PolishMinigameView.cs`, `Game.unity`(`HeatPanel`, `HeatTreatPanel`)

**Interfaces — Produces:** 두 뷰에 `private int? activePointerId`. 처음 누른 `eventData.pointerId`의 입력만 처리하고, 그 손가락을 뗄 때와 `Hide`에서 비운다.

- [ ] **Step 1: 테스트** — `PointerEventData` 두 개(id 0, 1)로: down(0), down(1), up(1) 뒤 `HeatMinigame.IsHolding == true`; up(0) 뒤 `false`. 연마는 id 1의 `OnDrag`가 `ActiveFlaw.Amount`를 바꾸지 않는다.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현.** 터치 이벤트의 `button`이 `Left`로 들어오는 기존 조건은 유지하고 실기기에서 확인한다.
- [ ] **Step 4: 배치** — 가열 바는 **이미 세로**이므로 위치·크기만 맞춘다. 열처리는 `GaugeArea`를 크기 변경 없이 Z +90° 회전(아래가 0). `GaugeArea`·`Marker` 크기는 바꾸지 않는다. 두 패널의 `PlayArea`는 화면 전체를 눌러 조작하게 넓힌다.
- [ ] **Step 5: 통과 확인** — 열처리 `MarkerHalfSize`가 회전 전후 같은지, 표시기가 아래→위로 움직이는지 확인.
- [ ] **Step 6: 커밋** `feat : 가열·열처리 세로 배치와 다중 터치 처리`

### Task 5: 중단 시 일시정지

> 대체됨: [2026-12-08-mobile-pause-back.md](2026-12-08-mobile-pause-back.md)에서 구현했다(2026-12-08).

**Files:** Create `Crafting/CraftPauseController.cs` · Modify `Crafting/CraftingController.cs`, `UI/ForgeMinigameView.cs`, `UI/HeatMinigameView.cs`, `UI/PolishMinigameView.cs`, `Game.unity`

**Interfaces — Produces:**
- `CraftingController.IsPaused`, `public void Pause()`(제작 중일 때만), `public void Resume()`
- 각 뷰 `public void ReleasePointer()`: 누름 해제와 `activePointerId` 비우기
- `CraftPauseController`: `OnApplicationPause(true)`·`OnApplicationFocus(false)`에서 `Pause()`, 확인 창의 버튼에서만 `Resume()`. `Time.timeScale`은 쓰지 않는다.

- [ ] **Step 1: 테스트** — 제작 중 `Pause()` 뒤 `Update`를 불러도 게임 `Time`이 그대로, 입력을 보내도 판정 없음, `Resume()` 뒤 증가. 제작 중이 아니면 `IsPaused == false`.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현** — 일시정지 중에는 `Tick`과 망치 애니메이션을 멈추고, 확인 창이 화면 전체 입력을 막는다. 가열·연마 효과음 반복도 멈춘다(`CraftingSfx`). 확인 창 문구는 `[임시] 계속하기`로 두고 사용자가 확정한다.
- [ ] **Step 4: 통과 확인**, 실기기에서 미니게임 4종 중 앱 전환 확인.
- [ ] **Step 5: 커밋** `feat : 앱 중단 시 제작 일시정지`

### Task 6: 타이틀·대장간·패널·팝업 배치

**Files:** Modify 두 씬, 상점·제작 행 프리팹, `UI/SettingsPanel.cs` · Delete `UI/DisplaySettings.cs`

- [ ] **Step 1:** `SettingsPanel`의 화면 항목(필드 `fullscreenButton`~`resolutionLabel`, 관련 메서드)과 씬 오브젝트, `DisplaySettings.cs`(+`.meta`)를 제거. 컴파일·씬 확인 후 커밋.
- [ ] **Step 2:** 타이틀: 세로 배치. 종료 버튼 처리는 대상 플랫폼이 **미정**이라 그대로 둔다. 커밋.
- [ ] **Step 3:** 대장간: 화로·모루·소품·HUD·랭크 명패 배치. 소품 위치는 사용자 확인을 받는다. 커밋.
- [ ] **Step 4:** 상점·제작·저장 패널을 전체 화면 세로 스크롤로. 커밋.
- [ ] **Step 5:** 도감: 격자 위, 상세 아래. 칸이 작으면 열 수를 줄이고 스크롤. 49칸 모두 선택 가능해야 한다. 커밋.
- [ ] **Step 6:** 팝업(결과·승급·스킵·튜토리얼·조작 안내·확인 창): 폭 1080 안. 결과 팝업은 `docs/V2.md` §2의 겹침 금지 규칙 유지. 조작 안내가 미니게임 대상을 가리지 않게 한다. 커밋.
- [ ] **Step 7:** hover에만 의존하는 표시(`SkipGearProp`)는 눌러야 함이 보이는 상시 표시 방법을 사용자에게 제안하고 확인받는다.
- 각 Step 확인: 세 비율에서 렌더, 겹침·잘림 없음, 버튼 `onClick` 동작, `Label` 위치.

### Task 7: 튜토리얼 배치

**Files:** Modify `Assets/Resources/Tutorial/Step_*.asset`(팝업 위치만), `Game.unity`

- [ ] **Step 1:** 각 단계 팝업의 Top/Bottom을 새 배치에 맞춘다. 문구는 바꾸지 않는다.
- [ ] **Step 2:** 새 게임부터 완료까지 진행: 안내가 대상 버튼을 가리지 않고, 완료 후 소지금 1000.
- [ ] **Step 3:** PC 표현("클릭" 등)이 남은 문구 목록을 후속 작업용으로 보고한다.
- [ ] **Step 4:** 커밋 `feat : 튜토리얼 팝업 위치를 세로 화면에 맞춤`

### Task 8: Android 뒤로 가기

> 대체됨: [2026-12-08-mobile-pause-back.md](2026-12-08-mobile-pause-back.md)에서 구현했다(2026-12-08).

**Files:** Create `Assets/Scripts/UI/BackButtonHandler.cs` · Modify 두 씬

**Interfaces — Consumes:** `CraftingController.IsCrafting`, `Pause()`(Task 5), `SettingsPanel.Open()/Close()`, 각 패널의 기존 닫기 동작.

동작 (제안, 착수 전 사용자 확인): 맨 앞의 팝업·패널 하나를 닫는다 / 제작 중에는 일시정지 / 열린 것이 없으면 설정 패널을 연다 / 결과·승급 팝업과 튜토리얼 안내는 뒤로 가기로 넘기지 않는다.

- [ ] **Step 1: 테스트** — `execute_code`로: 패널 2개를 연 상태에서 한 번에 하나만 닫힘, 제작 중 `IsPaused == true`, 결과 팝업은 유지.
- [ ] **Step 2: 실패 확인.**
- [ ] **Step 3: 구현** — Input System `Keyboard.current.escapeKey`. 기존 닫기 메서드를 호출하고 `SetActive`로 우회하지 않는다.
- [ ] **Step 4: 통과 확인**, 실기기에서 뒤로 가기 제스처·버튼 확인.
- [ ] **Step 5: 커밋** `feat : Android 뒤로 가기 처리`

### Task 9: 직접 플레이와 문서

- [ ] **Step 1:** 실기기에서 새 게임 → 튜토리얼 → 제작 4종 → 저장/불러오기. 목표 프레임, 입력 지연, 발열, 무음에서 판정 식별을 기록한다.
- [ ] **Step 2:** 판정값 조정 후보와 2단계 대상 목록을 사용자에게 보고한다. 값은 사용자 결정 후에만 바꾼다.
- [ ] **Step 3:** `CLAUDE.md`·`README.md`의 해상도·좌표·화면 설정 설명을 모바일 상태로 갱신하고 커밋한다.

## 이 계획에 없는 것

자동 저장, 튜토리얼 문구 수정, iOS, 진동, 스토어 출시 준비(spec §7), 주괴 새 그림, 2단계 재설계.
