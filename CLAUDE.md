# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

- Engine: Unity 6 (`6000.3.27f2`, URP 2D, Input System, uGUI)
- Language: C#
- Genre: 2D Blacksmith Simulation
- Game title: **Little Forge**. The project name stays **BlackSmith** on purpose (`productName`, namespaces `BlackSmith.*`, `Tools > BlackSmith` menus, folder names) — do not rename these. Logo details: `.claude/rules/game-design.md`.
- Developer: Solo Developer

Little Forge core loop: buy minerals → craft (heat → forge → heat-treat → polish) → quality determined by minigame score (grade is fixed by the recipe) → sell → use profit to buy better materials and craft higher-grade gear. Recipe acquisition (v2, implemented: exact-match crafting, unknown craft, recipe codex) — whether it counts as part of the main loop is **미정**. See `README.md` (Korean) for current status. Implemented: title menu (new game / load / settings / quit), shop, crafting (4 minigames, recipe matching, quality, finished-item grant), save/load (8 slots), sound (9 minigame SFX, 2 BGM tracks; the current files are official until replaced) and a settings screen with BGM/SFX volume. Content: 48 minerals, 50 crafted items (49 named gear, one per recipe, + the unknown craft `999`), 49 recipes.

- Crafting is four fast, rhythm-game-style mouse minigames: heat (press/release to hold a bar at a target position), forge (click shrinking circles at the right timing), heat-treat (swipe down to quench at the right blade color, swipe up when the steam dies down), polish (click a flaw and drag to sand it off).
- Grades (materials and crafted gear share them): Common, Uncommon, Rare, Unique, Legendary. Every item (minerals and crafted gear) has exactly one grade, fixed in its item data; there is no other-grade version of the same item. Grade only affects price multipliers and display — it does not affect recipe matching, difficulty or quality. Implemented in `ItemGrade` (the old `Epic` was renamed `Unique`, same int value).
- Quality is separate from grade: each of the 4 minigames scores 0–10 in proportion to completion (100% = 10), total 0–40, floored: 0–9 최하품 / 10–19 하품 / 20–29 중품 / 30–39 상품 / 40 최상품. Price multipliers 0.7 / 1 / 1.2 / 1.5 / 2.
- Design docs live in `docs/` (`GameDesign.md`, `CoreLoop.md`, `MVP.md`, `Roadmap.md`). Items marked **미정** there (e.g. Common prices are decided per item when it is created, and items/crafted items/recipes will be authored all at once later) (including Roadmap schedules) must **not** be decided on your own — ask the user or leave them as placeholders.

## Architecture Rules

- 게임 데이터는 ScriptableObject 활용
- 런타임 상태와 정적 데이터 분리 (예: `ItemData`는 정적 데이터. 제작된 장비의 등급·품질 같은 개별 상태는 별도 런타임 데이터로 둔다)
- UI와 게임 로직 분리
- 기능별로 클래스 책임 분리

## Coding Rules

- 클래스와 메서드는 PascalCase
- private 필드는 camelCase
- 직렬화 필드는 [SerializeField] 사용
- 불필요한 Singleton 사용 금지 (기존 `static class`인 `ItemDatabase`, `GameSession`, `SaveSlotManager`는 그대로 두되, 새 코드에서 불필요한 Singleton/전역 상태를 늘리지 않는다)
- 네임스페이스 규칙은 아래 [Namespaces](#namespaces) 참고

## Workflow

- 기존 코드를 먼저 분석할 것
- 구현 전에 변경 계획을 설명할 것
- 요청하지 않은 시스템 수정 금지
- 새로운 기능은 작은 단위로 구현
- 변경한 파일과 테스트 방법 설명 (검증은 아래 [Unity MCP](#unity-mcp)의 절차를 따르고, 무엇을 확인했고 무엇을 확인하지 않았는지 함께 보고)
- 기획 문서에 **미정**으로 표시된 사항은 임의로 결정하지 않는다

## Issues

- 이슈 제목 맨 앞에 `[분류]` 말머리를 붙여, 제목만 보고 성격을 바로 알 수 있게 한다. 예: `[BUG] 저장 슬롯 로드 시 NullReference`
- 기본 말머리: `[BUG]` (버그), `[제안]` (기능/개선 제안), `[검증]` (확인·테스트가 필요한 항목). 이 외에도 내용에 맞는 짧은 말머리를 쓸 수 있다.
- 말머리는 하나만 쓰고, 본문에서 다시 설명하지 않아도 될 만큼 명확한 단어를 고른다.
- 기획 문서에 **미정**으로 표시된 사항은 이슈에서도 임의로 확정하지 않는다. 결정이 필요하면 그 사실을 이슈에 명시한다.
- `gh`가 PATH에 없을 수 있다. 이 경우 `C:\Program Files\GitHub CLI\gh.exe`를 전체 경로로 호출한다.

## Working in this repo

- No CLI build/lint/test setup. Development happens in the Unity Editor (open with Unity 6000.3.27f2; scenes `Assets/Scenes/TItle.unity` (build index 0) and `Game.unity` (index 1)). There are no test assemblies yet.
- The Unity editor is driven through the MCP for Unity package (`UnityMCP` tools). See [Unity MCP](#unity-mcp) for the compile/verify workflow.
- Folder `Assets/Fantasy Wooden GUI  Free` has two spaces before "Free" — keep it exact in paths. Scene file is spelled `TItle.unity`.

## Unity MCP

- **Always verify after any change**: whenever scripts, scenes, prefabs, or assets change, check the *affected* scenes/prefabs for errors before reporting done — Missing Script (null components), missing references, and console errors/warnings. Don't skip this because the change "looks harmless"; renames, moves, and namespace changes silently break references.
  - Loaded scene (live): `execute_code` over `GetRootGameObjects()` → `GetComponentsInChildren<Component>(true)`, count entries that are `null` (= Missing Script).
  - Scene/prefab not loaded: compare the `m_Script: {guid: ...}` values in the `.unity`/`.prefab` YAML against the `.meta` GUIDs of `Assets/` scripts and package scripts (`Library/PackageCache`), without opening the scene (opening changes the active scene). `fileID: 0` = already-missing script.
  - After namespace/class renames also check UnityEvent persistent calls: the `m_TargetAssemblyTypeName` stored in scenes (e.g. `GameHUD, Assembly-CSharp`) goes stale — refresh it via `SerializedObject` (`AssemblyQualifiedName` of the target).
  - Then read the console (`types=[error,warning]`). Report what was checked and what was *not* (e.g. "scene verified by file only").
- **Compile check** after editing scripts: `read_console action=clear` → `refresh_unity compile=request mode=force` → `refresh_unity wait_for_ready=true` (wait for the domain reload) → `read_console types=[error,warning]`. Don't use new types until this is clean.
- `[WebSocket] Unexpected receive error: WebSocket is not initialised` is a domain-reload side effect, not a compile error. Judge success by: no other errors, and `refresh_unity` back to `idle`. If still unsure, read `mcpforunity://editor/state` (`data.compilation.is_compiling`, `data.advice.ready_for_tools`).
- `execute_code` with `compiler=auto` uses CodeDom (C# 6; Roslyn is not installed): no local functions, `out var` or pattern matching. Use `Action`/`Func` lambdas, and fully qualify `UnityEngine.UI.*` and `UnityEngine.Object` (`Object` is ambiguous with `object`).
- Limits of verifying through MCP: `manage_camera screenshot` does not capture Screen Space - Overlay UI (Title's canvas; Game's `GameUICanvas` is Screen Space - Camera and is captured), and while the editor window is unfocused play mode barely advances frames (frame count stays ~2), so audio playback, `LoadScene` and other Update-driven behavior may not run. Test UI logic with `onClick.Invoke()` and report what could not be checked (looks, audible sound) instead of claiming it works.
- Never delete or recreate `.cs.meta` files (asset/scene references are by script GUID). Moving scripts: edit contents only, or move with the `.meta` (`manage_asset`).
- **Verify by change type**:
  - Scripts: compile check, then the Always-verify checks on `Title` and `Game`.
  - Item assets / `ItemDatabase`: no duplicate-ID or load warnings in the console.
  - UI / save: play mode through Title → load panel → slot → Game; **always exit play mode afterwards**.
- **State changes**: save scenes only when asked (check with `manage_scene`). To edit a second scene while the active one is unsaved, open it additively (the `More than one global light` warning is expected while both are loaded), then save and close it after the user agrees. Use `execute_code` for read-only inspection first; tell the user what any asset/scene-mutating code will change before running it.
- Before tool calls, check `mcpforunity://custom-tools` and `mcpforunity://instances` (call `set_active_instance` if more than one editor is connected). MCP paths are relative to `Assets/` with `/` separators.

## Namespaces

- Root is `BlackSmith`; `Assets/Scripts/<Folder>` → `BlackSmith.<Folder>`. Keep folder and namespace in sync, including for new folders (max 2 levels below root).

- Root files in `Assets/Scripts/` use `BlackSmith`; `Assets/Editor/` uses `BlackSmith.EditorTools`.
- One namespace per file, **block style** (`namespace X { ... }`). Unity 6 compiles C# 9, so file-scoped `namespace X;` (C# 10) does not compile.
- Editor code uses `BlackSmith.EditorTools`, not `BlackSmith.Editor` — the latter would make `Editor` resolve to the namespace instead of `UnityEditor.Editor` inside `BlackSmith.*`.
- Inside `BlackSmith.UI`, import `UnityEngine.UI` explicitly (`using UnityEngine.UI;`); use `global::UnityEngine.UI` if ambiguous.
- Third-party code (`Assets/vFavorites`, imported assets) is left untouched.
- When moving/renaming scripts, edit file contents only and never delete or recreate `.meta` files — asset/scene references are by script GUID. Saves (`JsonUtility`) store no type names, so namespaces don't affect save compatibility.

## Detail files (`.claude/rules/`)

They load automatically when matching files are read. **Before changing or designing anything in one of these areas, read its file**, also when working only through Unity MCP.

- `.claude/rules/game-design.md`: Game design details (price, difficulty, recipe matching, MVP/v2, tutorial, title logo)
- `.claude/rules/items-recipes.md`: Item, recipe, codex and proficiency architecture
- `.claude/rules/rank.md`: Rank and skip gear architecture
- `.claude/rules/ui.md`: UI buttons, popups and fonts
- `.claude/rules/minigames-audio.md`: Minigames: hit effects, art and layout, pause/back button, audio

## Rules that always apply

- Balance values, quest content and costs entered by the user are never changed on your own (`-1`/empty = 미정).
- Every button with a `Label` gets `ButtonLabelPress` (setup: `.claude/rules/ui.md`).
- Never set `Text.font` directly; use `UIFonts.Apply`/`ApplyAll`.
- A new panel or popup must be registered in `UI/BackButtonHandler`.
- Minigame settings are serialized on `CraftingController` in `Game.unity`; changing class defaults alone does not change the game.
- Values stored as ints (`ItemGrade`, `CraftStage`, `BlacksmithRank`) are never reordered.
- Replace a sprite by overwriting the PNG in place (keep its `.meta`/GUID).
