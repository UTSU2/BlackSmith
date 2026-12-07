# 모바일 상점·결과 창·튜토리얼 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** 세로 화면에서 새 게임부터 튜토리얼(구매 → 제작 → 결과 → 판매)을 끝까지 할 수 있게 한다.

**Architecture:** `Game.unity`의 기존 패널과 `ShopItemView` 프리팹을 재배치한다. 코드는 튜토리얼 팝업의 위치 값 하나(`Middle`)만 추가한다.

**Spec:** [설계](../specs/2026-12-04-mobile-portrait-design.md) §5.2 · 상위 계획 [1단계](2026-12-04-mobile-portrait-stage1.md) (Task 6의 상점·결과 창, Task 7의 튜토리얼 위치를 대신한다)

## Global Constraints

- 브랜치 `feat/mobile-shop`(`develop-mobile` `9e254e4`에서 분기).
- 상점 규칙, 가격, 튜토리얼 진행 조건·금액, 문구는 바꾸지 않는다. "마우스"·"클릭" 문구는 사용자가 후에 수정한다.
- 결과 팝업의 배치 규칙(`docs/V2.md` §2: 아이콘 왼쪽 위, 이름·등급 두 줄 가운데, 겹침·넘침 없음)을 유지한다.
- `ButtonLabelPress`, `UIFonts`, `.meta` 보존. enum 값은 뒤에만 추가한다.
- 설정 에셋 5개와 `generated-images/`는 커밋하지 않는다. push는 요청이 있을 때만.
- 각 Task 끝: 컴파일 → Missing Script·끊어진 참조 0 → 플레이 모드 확인 후 종료(저장하지 않음) → 콘솔 → 9:16·20:9 렌더 → 커밋.

## Review Focus

- 긴 아이템 이름·큰 금액(7자리)이 상점 칸과 소지금에서 겹치지 않는다. (Task 1)
- 튜토리얼의 어느 단계에서도 눌러야 하는 버튼이 안내 상자에 가리지 않는다. (Task 3)
- 상점의 구매/판매 팝업이 열린 채 상점을 닫았다 열어도 남지 않는다. (Task 1)
- 레시피 해금 줄이 보이는 결과 창과 '알 수 없는 제작품' 결과 창 둘 다 넘치지 않는다. (Task 2)
- 노치가 위쪽 안내 상자를 가리지 않는다. (Task 3, 실기기)

---

### Task 1: 상점

**Files:** Modify `Game.unity`(`ShopPanel`), `Assets/Prefabs/UI/ShopItemView.prefab`

```
┌──────────────────────┐
│        상점       [X] │
│ [ 구매 ][ 판매 ]  금액 │  탭은 위: 튜토리얼의 아래쪽 안내 상자와 겹치지 않게
│ ──────────────────── │
│ [아이콘] 이름           │  칸 높이 180
│                  가격 │
│        (스크롤)        │
└──────────────────────┘
```

- [ ] `ShopPanel`을 `SafeAreaPanels`로 옮기고 앵커 `(0.02, 0.02)~(0.98, 0.98)`.
- [ ] 제목·닫기 y -165, 탭(각 240×100)과 `MoneyLabel` y -270, `Divider` 폭 900, y -345, `ItemList`는 위 360·아래 80 여백.
- [ ] `ShopItemView`: 높이 180, 아이콘 130, 이름은 위쪽, 가격은 아래 오른쪽.
- [ ] `BuyPopup/Box`는 `localScale` 1.2(984×792).
- [ ] **확인:** 구매 탭·판매 탭·구매 팝업 렌더(긴 이름, 9,999,999 G). 플레이 모드에서 구매 1회·판매 1회, `ShopTransition`으로 열고 닫기.
- [ ] 커밋 `feat : 모바일 상점 세로 배치`

### Task 2: 제작 결과 창

**Files:** Modify `Game.unity`(`CraftResultPopup/Box`)

- [ ] `Box`의 `localScale`을 1.35로 한다(720×480 → 972×648). 안쪽 배치는 그대로라 배치 규칙이 유지된다.
- [ ] **확인:** 일반 결과(해금 줄 있음), 알 수 없는 제작품(가격 줄) 렌더. 플레이 모드에서 확인 버튼으로 닫힘.
- [ ] 커밋 `feat : 모바일 제작 결과 창 확대`

### Task 3: 튜토리얼 안내 상자

**Files:** Modify `Tutorial/TutorialPopupPosition.cs`, `UI/TutorialPopup.cs`, `Assets/Resources/Tutorial/Step_02.asset`, `Game.unity`(`TutorialPopup`)

**Interfaces — Produces:** `TutorialPopupPosition.Middle = 2`. `Place`는 Middle이면 앵커·피벗 y 0.5, 위치 `(0, 0)`.

| 단계 | 하는 일 | 위치 |
|---|---|---|
| 00 | 인사(확인) | Top (그대로) |
| 01 | 상점에서 구매 | Bottom (그대로) |
| 02 | 모루 → 재료 투입 → 제작 시작 | **Top → Middle** (위는 재료 칸, 아래는 버튼을 가림) |
| 03 | 제작 중 | 문구 없음 |
| 03 숙련도, 04 | 결과·도감 안내 | Top (그대로) |
| 05 | 판매 | Bottom (그대로) |
| 완료 | 완료 안내 | Top (그대로) |

- [ ] **테스트(실패 확인):** `TutorialPopupPosition.Middle`이 없어 컴파일 오류.
- [ ] enum과 `Place` 구현, `Step_02` 위치 지정.
- [ ] `TutorialPopup` 아래에 `SafeArea` 컨테이너를 두고 `Box`를 옮긴다(자체 캔버스·정렬 순서는 그대로).
- [ ] 문구가 상자(1020×270)에서 읽히는지 보고, 작으면 글자 32 → 38, 상자 높이를 늘린다.
- [ ] **확인:** 단계별 렌더 7장에서 눌러야 하는 버튼이 가리지 않는지.
- [ ] 커밋 `feat : 모바일 튜토리얼 안내 위치 조정`

### Task 4: 새 게임부터 끝까지

- [ ] 플레이 모드에서 새 게임 상태(`GameSession.StartNew`)로 튜토리얼을 시작해 구매 → 제작 4단계 → 결과 확인 → 판매 → 완료까지 버튼 호출로 진행한다. 완료 후 소지금 1000, `IsTutorialPending == false`. 저장하지 않는다.
- [ ] 에디터에서 못 하는 부분(프레임 진행, 연출, 터치)은 확인하지 않았다고 보고한다.

## 이 계획에 없는 것

- 도감, 저장/불러오기, 승급 팝업, 스킵 장비 팝업: 아직 가로 배치
- 앱 전환 시 일시정지, Android 뒤로 가기, Android 빌드 설정, 패키지 이름
