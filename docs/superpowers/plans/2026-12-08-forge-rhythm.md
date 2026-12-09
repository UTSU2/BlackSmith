# 단조 리듬감·세로 주괴 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 단조 원이 박자 조각에 맞춰 나오고, 타격 연출이 더해지며, 세로 화면용 넓적한 쇳덩이 위에서 진행된다.

**Architecture:** 조각은 `ForgePatternData` 에셋, 이어 붙이기는 순수 로직 `ForgeRhythm`, `ForgeMinigame`은 결과를 받아 원을 만든다. 연출은 새 `ForgeFeedbackView`가 맡고 판정 로직은 그대로다.

**Tech Stack:** Unity 6000.3.27f2, C# 9, uGUI, Unity MCP, gpt-image 스킬

**Spec:** [설계](../specs/2026-12-08-forge-rhythm-design.md)

## Global Constraints

- 브랜치 `feat/forge-rhythm` (`develop-mobile`에서 분기). push는 요청이 있을 때만. `generated-images/`, `.superpowers/`는 커밋하지 않는다.
- 바꾸지 않음: Perfect 0.15 / Good +0.2초, 점수, 원 개수(6→18), 원 크기, 줄어드는 시간 1.2→0.5초, 난이도 곡선, 망치·적중 이펙트, 다른 미니게임.
- 단조 `ExpectedEndTime` ≤ 8초.
- 씬 설정값은 `CraftingController.forgeSettings`에 `SerializedObject`로 넣는다. `.meta` 보존.
- 네임스페이스 블록 스타일(`BlackSmith.Crafting`, `BlackSmith.UI`, `BlackSmith.Audio`). 글자는 `UIFonts`.
- 테스트 어셈블리가 없으므로 테스트는 `execute_code`(C# 6: 지역 함수·`out var`·패턴 매칭 금지) 스크립트로 한다.
- 각 Task 끝: 컴파일 → `TItle`·`Game` Missing Script·끊어진 참조 0 → 콘솔 → 커밋.

## Review Focus

- 조각 에셋의 값이 엉망(원 0개, `maxDifficulty < minDifficulty`, `length` 0, 목록에 null)이어도 예외 없이 건너뛴다. (Task 1)
- 어떤 난이도에 맞는 조각이 하나도 없으면 기존 방식으로 시작한다. (Task 1)
- 원 개수가 조각 중간에서 차면 거기서 끝나고 원 수가 정확하다. (Task 1)
- 타격 연출 중 일시정지·단계 종료·다음 제작에서 글자, 흔들림 위치, 콤보가 남지 않는다. (Task 3)
- 20:9와 9:16 모두에서 쇳덩이와 가장자리 원이 화면 안에 있다. (Task 4)

---

### Task 1: 박자 조각과 이어 붙이기 (로직)

**Files:** Create `Assets/Scripts/Crafting/ForgePatternData.cs`, `Assets/Scripts/Crafting/ForgeRhythm.cs`. Modify `Crafting/ForgeMinigame.cs`, `Crafting/CraftingController.cs:193-200`.

**Interfaces — Produces:**
- `[Serializable] struct ForgeNote { public int slot; public Vector2 position; }` (position 0~1)
- `ForgePatternData : ScriptableObject` — `int MinDifficulty, MaxDifficulty, Length; IReadOnlyList<ForgeNote> Notes` (private 직렬화 필드 `minDifficulty, maxDifficulty, length, notes`), `[CreateAssetMenu(menuName = "BlackSmith/Forge Pattern")]`
- `struct ForgeBeat { public int Slot; public Vector2 Position; }` (게임 단위)
- `static bool ForgeRhythm.Validate(ForgePatternData pattern, ForgeSettings settings, out string reason)`
- `static List<ForgeBeat> ForgeRhythm.Build(IReadOnlyList<ForgePatternData> patterns, ForgeSettings settings, int difficulty, int count, System.Random random)` — 쓸 조각이 없으면 `null`
- `ForgeSettings.slotRatio = 2f / 3f`
- `ForgeMinigame(ForgeSettings settings, int? seed = null, IReadOnlyList<ForgePatternData> patterns = null)`; `int Combo { get; }`

규칙:
- 칸 길이 = `CurveLerp(spawnInterval, spawnIntervalAtMax, d) * slotRatio`. `SpawnTime = startDelay + Slot * 칸 길이`. `SpawnInterval` 속성은 패턴 사용 시 칸 길이를 돌려준다.
- 위치 = `spawnArea.min + position * spawnArea.size`.
- Validate 실패: null, 원 0개, `length < 1`, `maxDifficulty < minDifficulty`, 칸이 범위 밖·중복·오름차순 아님, position이 0~1 밖, `원 수 / length < 2/3 - 0.001`, 함께 보이는 두 원(`칸 차 × maxDifficulty의 칸 길이 < maxDifficulty의 shrinkDuration + GoodWindow`)의 거리 < `targetRadius * 2`.
- Build: 직전 조각은 제외(후보가 하나면 허용). 경계에서 겹치는 후보는 제외하고, 모두 겹치면 아무거나. `count`가 차면 즉시 종료. 실패 조각은 `Debug.LogWarning`(에셋 이름 + reason).
- `Combo`: Begin에서 0, Perfect/Good +1, Miss(놓침 포함) 0. `Judged` 호출 **전에** 갱신. 빈 곳 터치는 무관.
- Controller: `Resources.LoadAll<ForgePatternData>("Forge/Patterns")`를 이름순 정렬해 넘긴다.

- [ ] **Step 1: 검사 스크립트 작성·실패 확인.** `ScriptableObject.CreateInstance` + `SerializedObject`로 조각을 메모리에 만들어 단언:
  - 조각(length 6, 칸 0,1,3,4, 서로 먼 위치) → 난이도 1에서 원 6개, `SpawnTime` 차가 칸 길이 × (1,2,1,2,1)
  - length 6에 원 3개 → `Validate == false`; 같은 위치 연속 두 원 → `false`; null·원 0개·`length 0`·max<min → `false`, 예외 없음
  - 조각 목록이 비었거나 난이도에 안 맞음 → 원 간격이 `spawnInterval`, 같은 시드의 `patterns: null`과 위치 동일
  - 난이도 10(18개, 조각 4원) → 정확히 18개
  - Combo: Perfect, Good 후 2 → 놓침 후 0 → 빈 곳 터치는 변화 없음
  - 기대: 컴파일 오류(타입 없음)
- [ ] **Step 2:** 위 인터페이스 구현.
- [ ] **Step 3:** 컴파일 후 스크립트 재실행. 기대: 모두 통과.
- [ ] **Step 4: Commit** `feat : 단조 박자 조각과 콤보 로직 추가`

### Task 2: 첫 조각 7개

**Files:** Create `Assets/Resources/Forge/Patterns/*.asset` (`execute_code`로 생성).

| 이름 | 난이도 | length | 칸 | 위치 흐름 |
|---|---|---|---|---|
| `pair` | 1~6 | 6 | 0,1,3,4 | 왼쪽 두 번 → 오른쪽 두 번 |
| `step` | 1~6 | 3 | 0,1 | 위에서 아래로 |
| `long_pair` | 1~7 | 9 | 0,1,3,4,6,7 | 지그재그 |
| `triple` | 4~10 | 6 | 0,1,2,4 | 가로로 훑고 반대편 |
| `gallop` | 4~10 | 6 | 0,2,3,4 | 가운데 → 대각선 |
| `run` | 7~10 | 6 | 0,1,2,3 | 네 귀퉁이를 돌기 |
| `twin_triple` | 7~10 | 8 | 0,1,2,4,5,6 | 윗줄 → 아랫줄 |

- [ ] **Step 1:** 에셋 7개 생성.
- [ ] **Step 2: 통계 검사** (씬의 `forgeSettings` 값, 단 `spawnArea = Rect(1.6, 5, 5.8, 6)`; 난이도 1~10 × 시드 200): 7개 모두 `Validate` 통과, 난이도마다 후보 ≥ 2, 원 개수가 `patterns: null`일 때와 같음, `ExpectedEndTime ≤ 8`, 모든 중심이 `spawnArea` 안, 함께 보이는 원의 겹침 0. 난이도별 최대 종료 시각을 기록. 실패하면 에셋 값을 고친다(규칙은 고치지 않는다).
- [ ] **Step 3: Commit** `feat : 단조 박자 조각 7종 추가`

### Task 3: 타격 연출

**Files:** Create `Assets/Scripts/UI/ForgeFeedbackView.cs`. Modify `UI/ForgeMinigameView.cs`, `Audio/SfxPlayer.cs`, `Crafting/CraftingSfx.cs:96-107`, `Game.unity`(`ForgePanel`).

**Interfaces — Consumes:** `ForgeMinigame.Combo`, `CircleJudged`.
**Produces:**
- `void SfxPlayer.PlayPitched(AudioClip clip, float pitch)` — `Play`와 별도의 AudioSource 3개를 돌려 쓴다(울리는 소리의 음높이가 바뀌지 않게). 볼륨 `SfxVolume`.
- `ForgeFeedbackView : MonoBehaviour` — `void Report(ForgeMinigame.Circle circle, int combo, Vector2 anchoredPosition)`, `void Tick(float deltaTime)`, `void Clear()`. 직렬화: `Text judgementTemplate`, `Text comboLabel`, `RectTransform shakeTarget`.

값:
- 음높이 = `Min(1.4f, 1f + 0.04f * Max(0, Combo - 1))`, Perfect·Good만. Miss·빈 곳은 기존 `Play`.
- 판정 글자 `Perfect`/`Good`/`Miss`: 원 위 +130px, 0.35초 뒤 사라짐, 색은 뷰의 판정색. 놓친 Miss도 표시. 글자 크기 48.
- 콤보: 2 이상일 때 `{n} COMBO`, 0~1이면 숨김. 크기 64, `PlayArea` 위쪽(제목 아래).
- 흔들림: Perfect·Good, 8px, 0.08초, 감쇠. `shakeTarget`(주괴 그림)만. 끝나면 원래 `anchoredPosition`.
- `ForgeMinigameView`가 `Report`/`Tick`(일시정지 아니면)/`Clear`(`Show`·`Hide`)를 호출한다. 글자는 모두 `raycastTarget = false`.

- [ ] **Step 1: 검사 스크립트·실패 확인:** 씬의 뷰에 `ForgeMinigame`을 `Show`하고 `Tick`/`HandleClick`으로 판정: 2콤보에서 `comboLabel` 활성·`"2 COMBO"`, 놓침 뒤 비활성, 흔들림 중 `Hide` → `shakeTarget` 위치 원복·판정 글자 0개, `Tick(0)` 상태 유지.
- [ ] **Step 2:** 구현, 씬에 `Text` 2개 만들어 연결(변경 전 사용자에게 알림).
- [ ] **Step 3:** 스크립트 통과 확인.
- [ ] **Step 4: Commit** `feat : 단조 콤보·판정 글자·타격음 음높이·흔들림 추가`

### Task 4: 쇳덩이 그림과 배치

**Files:** Overwrite `Assets/Sprites/Minigame/Forge/forge_ingot.png` (`.meta` 유지, 필요하면 임포트 설정만). Modify `Game.unity`(`ForgePanel`의 주괴, `CraftingController.forgeSettings.spawnArea`).

- [ ] **Step 1:** `gpt-image` 스킬로 생성: 위에서 내려다본 어두운 쇠 모루 면 위에 달군 넓적한 쇳덩이(모서리 둥근 판), 굵은 갈색 외곽선 painterly, 투명 배경, 세로 비율 약 4:5, 글자·망치 없음. 원본은 `generated-images/`. **씬에 넣기 전에 사용자에게 보여 주고 확인받는다.**
- [ ] **Step 2:** 불투명 영역으로 자르고 덮어쓴다. 화면 폭 1080px 안(약 1040px), 세로 중앙.
- [ ] **Step 3:** 쇳덩이 윗면을 재서 `spawnArea` 설정(목표 약 가로 5.5~6 × 세로 6; 중심 x는 `1.0 ≤ x ≤ 8.0`).
- [ ] **Step 4:** Task 2의 통계를 실제 `spawnArea`로 재실행(겹침 0). 9:16·20:9 렌더에서 그림·모서리 원·콤보 글자가 안 잘리는지 확인해 사용자에게 보여 준다.
- [ ] **Step 5: Commit** `feat : 세로 화면용 단조 쇳덩이 그림과 원 영역`

### Task 5: 전체 확인과 문서

**Files:** Modify `docs/GameDesign.md` §4(단조), `CLAUDE.md`(Minigame art & layout, Hit effects, Audio의 단조 부분; 조각 추가 방법).

- [ ] **Step 1:** 플레이 모드에서 제작 시작 → 단조 → 다음 단계. 프레임이 안 돌면 직접 호출하고 확인 못 한 것을 보고. 저장하지 않고 플레이 모드 종료.
- [ ] **Step 2:** 문서 갱신(현재 세로 좌표 9×16과 실제 `spawnArea` 값 반영).
- [ ] **Step 3: Commit** `docs : 단조 리듬 패턴 반영`

## 폰에서 확인할 것

박자 느낌, 난이도 10의 0.2초 연타, 음높이·흔들림 세기, 엄지로 닿는 범위, 입력 지연.
