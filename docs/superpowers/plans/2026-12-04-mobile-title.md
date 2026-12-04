# 모바일 타이틀 씬 세로화 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** `TItle` 씬(메뉴, 불러오기, 설정)을 세로 화면·터치용으로 바꾼다.

**Architecture:** 기존 씬을 재배치한다. 안전 영역과 카메라 맞춤은 `Game`에서도 쓸 공용 컴포넌트로 만든다.

**Spec:** [설계](../specs/2026-12-04-mobile-portrait-design.md) · 상위 계획 [1단계](2026-12-04-mobile-portrait-stage1.md) (이 문서가 Task 1과 Task 6 Step 1~2의 타이틀 부분을 앞당긴다)

## Global Constraints

- 브랜치 `feat/mobile-map`. 세로 고정, 기준 1080×1920, Screen Match Mode Expand.
- 게임 규칙·저장 규칙(8칸 수동)은 바꾸지 않는다.
- `ButtonLabelPress`, `UIFonts`, `.meta` 보존. `TitleText`는 자체 글꼴 유지.
- 씬 저장과 커밋은 사용자 동의 후. 설정 에셋 5개와 `generated-images/`는 커밋하지 않는다.
- `ProjectSettings.asset`의 방향 설정은 프로젝트 전체에 적용된다.

## 착수 전 결정

| 항목 | 선택지 | 제안 |
|---|---|---|
| 타이틀 배경 | A. 타이틀의 지금 정면 구도를 세로로 새로 그림 / B. 확정한 대장간 세로 배경 재사용 | A (지금도 타이틀과 게임의 배경이 다르다) |
| 타이틀의 모루 | 유지 / 제거 | 유지 |
| 종료(`닫기`) 버튼 | 유지 / 제거 | 유지 (대상 스토어 미정) |

## 배치안 (1080×1920)

```
┌──────────────────┐
│    BlackSmith    │  로고: 위 가운데, 폭 1000 이내
│                  │
│  (배경: 화로·창) │
│       [모루]     │
│                  │
│    [ 새 게임 ]   │  버튼 4개: 아래 가운데 세로 정렬
│    [ 로드 게임 ] │  600×150, 간격 30, 글자 48
│    [ 설정 ]      │
│    [ 닫기 ]      │
└──────────────────┘
```

크기 값은 시작값이며 렌더와 실기기에서 조정한다.

## Review Focus

- 20:9와 4:3에서 로고·버튼이 잘리거나 겹치지 않는다. (Task 3, 6)
- 노치·홈 표시줄이 로고, 뒤로, 닫기 버튼을 가리지 않는다. (Task 2, 6)
- 불러오기 패널 연출 중 버튼을 연타해도 두 패널이 겹치지 않는다. (Task 4)
- 빈 슬롯을 눌러도 아무 일도 일어나지 않는다. (Task 4)
- 화면 항목을 없앤 뒤 `Game`의 설정 패널에 죽은 버튼이 남지 않는다. (Task 5)

---

### Task 1: 타이틀 배경

- [ ] 결정에 따라 세로 배경 시안을 만들어 보여주고 확정받는다 (A는 1080×2400까지 이어 그림).
- [ ] 확정본을 `Assets/Backgrounds/`에 넣는다. PPU 100.

### Task 2: 세로 설정과 공용 컴포넌트

**Files:** Create `Assets/Scripts/UI/SafeAreaFitter.cs`, `Assets/Scripts/UI/PortraitCameraFitter.cs` · Modify `ProjectSettings.asset`, `TItle.unity`

**Interfaces — Produces:**
- `SafeAreaFitter.ToAnchors(Rect safeArea, Vector2 screenSize, out Vector2 min, out Vector2 max)` (static)
- `PortraitCameraFitter.CalculateSize(float aspect) : float` (static) = `Mathf.Max(9.6f, 5.4f / aspect)`; `aspect <= 0`이면 9.6

- [ ] `execute_code` 테스트: 안전 영역 `Rect(0,100,1080,2200)` / 화면 `1080×2400` → min `(0, 100/2400)`, max `(1, 2300/2400)`. 카메라 `9/16` → 9.6, `9/20` → 12.0, `3/4` → 9.6.
- [ ] 실패 확인 → 구현 → 통과 확인, 컴파일 확인.
- [ ] 방향 Portrait만, `CanvasScaler` 1080×1920 Expand, `SafeArea` 컨테이너 추가, 카메라에 맞춤 컴포넌트.

### Task 3: 메인 메뉴 배치

- [ ] 배경·모루·`ForgeGlow`와 불 효과를 새 배경에 맞춘다.
- [ ] `TitleText`(현재 폭 1400)와 버튼 4개를 배치안대로 옮긴다. `Label` 위치는 `CLAUDE.md` UI Buttons의 글꼴 보정을 따른다.
- [ ] 확인: 9:16, 20:9, 4:3 캡처. 버튼 4개의 `onClick` 동작.

### Task 4: 불러오기 패널

- [ ] 화살표가 화면 밖(±520, 폭 130)이므로 슬롯 아래로 옮긴다.
- [ ] `SlotViewport`(760×660)를 세로 화면에 맞게 키운다. `SaveSlotPager`의 페이지 폭 계산과 `TitleLoadPanelTransition`의 이동 거리를 코드에서 확인하고 맞춘다.
- [ ] 확인: 페이지 넘김, 뒤로, 슬롯 불러오기(플레이 모드, 끝나면 종료).

### Task 5: 설정 패널과 화면 항목 제거

**Files:** Modify `UI/SettingsPanel.cs`, `TItle.unity`, `Game.unity` · Delete `UI/DisplaySettings.cs`(+`.meta`)

- [ ] `fullscreenButton`~`resolutionLabel` 필드와 관련 메서드를 제거하고, **두 씬**의 `DisplayModeRow`·`ResolutionRow` 오브젝트를 지운다.
- [ ] 패널(1020×840) 폭을 1000 이내로, 높이를 줄여 다시 배치한다.
- [ ] 확인: 두 씬 Missing Script·콘솔 0, 음량 슬라이더 동작.

### Task 6: 확인과 마무리

- [ ] 두 씬 확인, 세 비율 캡처. Overlay 캔버스는 카메라 렌더에 안 찍히므로 플레이 모드 화면 캡처를 쓰고, 안 되면 못 했다고 보고한다.
- [ ] 안전 영역·터치는 실기기에서만 확인된다. 패키지 이름을 받기 전에는 미확인으로 남긴다.
- [ ] 사용자 확인 후 커밋.

## 이 계획에 없는 것

`Game` 씬 배치(맵 인수인계 문서), 미니게임, Android 뒤로 가기, 빌드 대상 전환과 폰 빌드.
