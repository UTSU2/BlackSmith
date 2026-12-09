# 가열 목표 구간 이동 Implementation Plan

**Spec:** `docs/superpowers/specs/2026-12-09-heat-moving-target-design.md`

작은 변경이라 작업 하나이고, 이 세션에서 직접 구현한다. 테스트 어셈블리가 없어 `execute_code`로 검증한다.

## Task 1: 움직이는 목표 구간

- [ ] `HeatSettings`에 `pauseAtMin` 1.8 / `pauseAtMax` 1.0 / `pauseJitter` 0.3 / `moveSpeedAtMin` 0.4 / `moveSpeedAtMax` 0.9 / `jumpDistanceMin` 0.2 / `jumpDistanceMax` 0.4 추가, `requiredRatioAtMax` 0.6.
- [ ] `HeatMinigame.Tick`에서 멈춤 ↔ 이동으로 `Center`를 갱신한 뒤 판정한다. 목표가 `[HalfWidth, 1 - HalfWidth]` 밖이면 반대 방향으로 뛴다.
- [ ] `HeatMinigameView`가 구간 위치를 매 프레임 갱신한다.
- [ ] `Game.unity`의 `heatSettings` 값 반영.
- [ ] `docs/GameDesign.md` §4 가열 갱신.
- [ ] 검증: 컴파일, 콘솔, 난이도 1/5/10 시뮬레이션, `Title`·`Game` Missing Script.
