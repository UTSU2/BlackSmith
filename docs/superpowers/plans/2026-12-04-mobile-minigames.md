# 모바일 미니게임 세로화 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** 미니게임 4종을 모두 세로 화면·터치용으로 바꾼다. 단조는 완료(`a5251d8`), 남은 것은 연마·가열·열처리.

**Architecture:** `Game.unity`의 기존 패널을 재배치한다. 판정 로직은 연마의 좌표 크기(`AreaSize`)만 바꾸고, 입력은 뷰에서 "먼저 댄 손가락 하나"만 받는다.

**Spec:** [설계](../specs/2026-12-04-mobile-portrait-design.md) §5.3 · 상위 계획 [1단계](2026-12-04-mobile-portrait-stage1.md) (이 문서가 Task 3·4와 Task 7의 가이드 팝업 부분을 대신한다)

## Global Constraints

- 브랜치 `feat/mobile-map`. UI 기준 1080×1920, Expand.
- 개수, 속도, 판정 폭, 반지름, 제한 시간, 점수, 난이도 곡선은 바꾸지 않는다. 터치용 판정값은 **미정**.
- 기존 그림(게이지, 칼날)을 유지한다. 주괴 그림은 후에 수정(사용자 결정).
- 씬 설정값은 `CraftingController`에 저장돼 있으므로 `SerializedObject`로 바꾼다. 클래스 기본값만 바꾸면 적용되지 않는다.
- `.meta` 보존. 설정 에셋 5개와 `generated-images/`는 커밋하지 않는다. push는 요청이 있을 때만.
- 각 Task 끝: 컴파일 → `Game` Missing Script·끊어진 참조 0 → 플레이 모드 확인 후 종료 → 콘솔 → 9:16·20:9 렌더 → 커밋.

## 공통 화면 규칙 (연마·가열·열처리)

- 어둡게 하는 층은 하나: 패널 Image `(0.03, 0.02, 0.015, 0.84)`, `PlayArea` Image 알파 0 (단조와 동일, 입력은 계속 받는다).
- 제목은 `PlayArea` 위에서 200 아래. 시간 막대는 아래에서 140 높이(홈 표시줄 위).

## Review Focus

- 문지르거나 누르는 중에 두 번째 손가락이 닿고 떨어져도 첫 손가락의 상태가 유지된다. (Task 1, 2)
- 손가락을 댄 채 단계가 끝나도 다음 단계에 누름 상태가 남지 않는다. (Task 1, 2)
- 20:9의 `PlayArea` 바깥 띠를 눌러도 가열·열처리가 반응한다. (Task 2, 3)
- 난이도 10에서 흠집 6개가 영역 안이고 심하게 겹치지 않는다. (Task 1)
- 열처리를 돌린 뒤에도 완성도 1·0.5·0의 경계가 그대로다. (Task 3)

---

### Task 1: 연마

**Files:** Modify `Crafting/PolishMinigame.cs`, `UI/PolishMinigameView.cs`, `Game.unity`(`PolishPanel`, `CraftingController.polishSettings`)

**Interfaces — Produces:** `PolishMinigame.AreaSize == (9,16)`; 뷰에 `[SerializeField] Vector2 whetstoneOffset`(px).

- [ ] **테스트(실패 확인):** `AreaSize == (9,16)`. 씬 설정으로 난이도 1·5·10 × 시드 100개: 흠집 중심이 `spawnArea` 안, 원 전체가 9×16 안. 난이도 10에서 흠집 간 최소 거리를 기록한다.
- [ ] `AreaSize` 변경, `spawnArea = Rect(3.2, 2.6, 2.6, 10.4)`.
- [ ] `PlayArea` 1080×1920(120px/단위). `Blade` Z +90°(날끝이 위), 크기 1.5배, `anchoredPosition (0, -98)`. 손잡이 쪽이 잘리는 것은 허용.
- [ ] 숫돌 크기 1.5배. `whetstoneOffset = (0, 90)`은 그림 위치에만 더하고 판정 좌표에는 더하지 않는다.
- [ ] 뷰: `PointerDown`의 `pointerId`를 기억해 `Drag`·`PointerUp`은 그 ID만 처리한다. `Show`·`Hide`에서 해제한다.
- [ ] **확인:** 가짜 `PointerEventData` 두 개(ID 0, 1)로 두 번째 손가락이 무시되는지, 흠집 하나를 문질러 지워지는지. 흠집이 칼날 위에 있는지 렌더.
- [ ] 커밋 `feat : 연마 미니게임을 세로 칼날로 전환`

### Task 2: 가열

**Files:** Modify `UI/HeatMinigameView.cs`, `Game.unity`(`HeatPanel`)

게이지는 이미 세로다. 값이 0~1이므로 판정에는 영향이 없다.

- [ ] `PlayArea`를 화면 전체로 늘린다(어디를 눌러도 반응).
- [ ] `BarArea` 256×700 → 410×1120, `Track`은 같은 배율(1.6)로 크기·위치를 맞춘다. `indicatorThickness` 18 → 29. 중심은 화면 가운데.
- [ ] 뷰: 먼저 댄 `pointerId`의 `PointerUp`에서만 `SetHolding(false)`. `Show`·`Hide`에서 해제한다.
- [ ] **확인:** ID 0 누름 → ID 1 누름·뗌 → 누름 유지, ID 0 뗌 → 해제. `Hide` 후 다시 `Show`하면 누르지 않은 상태. 렌더에서 목표 구간과 표시기가 틀 안.
- [ ] 커밋 `feat : 가열 미니게임을 세로 화면에 배치`

### Task 3: 열처리

**Files:** Modify `Game.unity`(`HeatTreatPanel`)

- [ ] **바꾸기 전 기록:** `MarkerHalfSize` 값과, 목표에서의 거리 여러 개에 대한 `Score` 결과.
- [ ] `PlayArea`를 화면 전체로 늘린다. `GaugeArea`는 크기(1200×120)를 두고 Z +90°, `localScale` 1.2(화면상 1440×144). 표시기는 아래에서 위로 먼저 움직인다.
- [ ] `Frame`·`TargetZone`·`Marker`는 자식이라 함께 돈다. `Marker` 크기는 바꾸지 않는다.
- [ ] **확인:** `Show` 후 `MarkerHalfSize`와 `Score` 결과가 기록과 같다. `Position` 0과 1에서 표시기의 화면 좌표가 아래·위. 화면 아무 곳 탭으로 판정. 렌더에서 틀이 화면 안.
- [ ] 커밋 `feat : 열처리 게이지를 세로로 전환`

### Task 4: 전체 흐름과 안내 팝업

**Files:** Modify `Game.unity`(`MinigameGuidePopup`)

- [ ] `MinigameGuidePopup`(튜토리얼 조작 안내)을 안전 영역 안 왼쪽 위로 옮기고 네 미니게임에서 판정 대상을 가리지 않는지 렌더로 확인한다. 문구는 바꾸지 않는다("마우스" 표현은 사용자가 후에 수정).
- [ ] 플레이 모드에서 `제작 시작` → 가열 → 단조 → 열처리 → 연마 → 결과 순서가 이어지는지 확인한다. 에디터에서 프레임이 진행되지 않으면 단계별로 직접 호출하고, 확인하지 못한 부분을 보고한다. 저장하지 않는다.
- [ ] 결과 팝업은 이 계획에서 바꾸지 않는다. 잘리면 보고만 한다.
- [ ] 커밋 `feat : 모바일 미니게임 안내 위치 조정`

## 폰에서 확인할 것 (에디터로는 알 수 없음)

- 손가락 가림: 연마 흠집(지름 216px), 단조 원(192px)
- 한 손 엄지로 닿는지: 연마 흠집은 아래에서 2.6~13.0단위(화면 높이의 16~81%)
- 열처리 게이지를 세로로 읽기 쉬운지
- 두 손가락, 손바닥 접촉, 입력 지연

## 이 계획에 없는 것 (폰에서 새 게임부터 하려면 필요)

- 상점 창(튜토리얼 재료 구매·판매), 결과 팝업, 튜토리얼 팝업 위치: 아직 가로 배치
- 전화·앱 전환 시 일시정지(1단계 계획 Task 5), Android 뒤로 가기(Task 8)
- 패키지 이름(사용자 결정 필요), 빌드 대상 Android 전환
