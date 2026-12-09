---
paths:
  - "Assets/Scripts/UI/**"
  - "Assets/Scripts/{ButtonLabelPress,GameHUD,MainMenu}.cs"
  - "Assets/Scenes/**"
  - "Assets/Prefabs/**"
  - "Assets/Sprites/UI/**"
  - "Assets/Resources/UI/**"
---

## UI Buttons

- **글자(`Label`)가 있는 버튼은 모두 `ButtonLabelPress`(`Assets/Scripts/ButtonLabelPress.cs`)를 붙인다.** 눌림 스프라이트가 보이는 동안 글자를 함께 내려, 버튼 이미지와 글자 위치를 일치시킨다. 새 버튼도 예외 없이 같은 방식으로 만든다. (글자가 없는 닫기·화살표·아이콘 버튼은 해당 없음)
- 구성 (Title 씬 버튼과 동일):
  - `Button` 전환(Transition)은 `SpriteSwap`, `pressedSprite`에 눌림 스프라이트를 지정한다. (예: `TextBTN_Medium` / `TextBTN_Medium_Pressed`)
  - 글자는 이름이 정확히 `Label`인 자식 오브젝트(`Text`)로 두고 부모에 꽉 채운다(앵커 0,0 ~ 1,1).
  - **평소 위치**는 씬에 저장된 `Label`의 `anchoredPosition`이다. 평소에는 버튼 면이 위로 올라와 있으므로 `Label`을 **위로 +20**(`offsetMin`/`offsetMax`의 y = 20, Title 버튼 기준 높이 100~130) 올려 둔다. 버튼이 작으면 높이에 비례해 줄이고(예: 높이 90 → 16) 화면에서 확인한다.
  - **글꼴 보정(2026-11-20, Maplestory 적용 후)**: 글자가 면 가운데보다 위에 보여서 모든 `Label`의 평소 위치(위 +20 등)와 `pressedPosition`을 함께 `round(fontSize × 0.2)`만큼 내렸다(예: 글자 36 → 평소 y 13, 눌림 `(0, -7)`). 새 버튼은 이 보정을 반영해 만든다.
  - **눌림 위치**는 `ButtonLabelPress.pressedPosition`이며 `(0, 0)`으로 둔다. `label` 필드는 비워 두면 `Label` 자식을 자동으로 찾는다.
- 눌림 여부는 포인터 이벤트가 아니라 `Button`의 현재 스프라이트(`image.overrideSprite == pressedSprite`)로 판단한다. 따라서 토글처럼 코드에서 `image.sprite`를 눌림 스프라이트로 바꿔 "선택됨"을 표시하면 글자도 함께 내려간다. (상점 구매/판매 탭이 이 방식)
- 새 버튼 스크립트를 짤 때 글자 위치를 직접 옮기는 코드를 따로 만들지 않는다. 버튼 연출은 `ButtonLabelPress`로만 처리한다.

## UI popups look

- The four flat-cream popups (`TutorialPopup`, `CraftResultPopup`, `RankPromotionPopup`, `SkipGearPopup`) use the 9-sliced parchment board `Assets/Sprites/UI/popup_parchment.png` (a copy of the Fantasy Wooden GUI `UI board Medium  parchment` with `spriteBorder` 50 so it can stretch; the pack itself is untouched) on their `Box` Image (Sliced, white). Content is inset ~75 px from the sides and ~40 px from the bottom because the torn edge is ~35 px wide. Titles/benefit lines are centered. HUD (2026-11-20): the four top-right buttons (`CodexButton`, `BookButton`, `ShopButton`, `SettingsButton`) each keep a transparent `Plate` (click target) plus one `Icon` Image with `Assets/Sprites/UI/hud_codex/hud_save/hud_shop/hud_gear.png` (gpt-image, anvil style); the old procedural rectangle children were removed. `RankHud` has a `Plaque` child (`hud_plaque.png`, Sliced, border 90, `pixelsPerUnitMultiplier` 3) behind the label (cream text, dark outline, size 34). Codex inner panels (2026-11-20) reuse `popup_parchment.png` (Sliced): grid cell `Background` (white when unlocked, dim brown `lockedColor` when locked, `pixelsPerUnitMultiplier` 6), amber `SelectedFrame` halo, `Detail` box (multiplier 3), an `IconFrame` behind the detail icon, and the dark-brown bar tracks (codex header, detail proficiency, result popup `Progress/Bar`; the `Fill` keeps the filled `UISprite`).

## UI fonts architecture

- All UI text uses Maplestory (`Assets/Fonts/Maplestory Bold.ttf` / `Maplestory Light.ttf`), chosen **by font size**: `fontSize >= boldMinFontSize` (48) → Bold, otherwise Light. The rule and the two fonts live in `UIFontSettings` (ScriptableObject, `Resources/UI/UIFontSettings.asset`); `UIFonts` (`BlackSmith.UI`, static) applies it: `UIFonts.Apply(Text)` and `UIFonts.ApplyAll(Component root, Text skip = null)` (inactive children included). With no asset or empty fonts it falls back to the old OS font (Malgun Gothic).
- UI scripts call `UIFonts.ApplyAll(this)` in `Awake`/`OnEnable` (they used to overwrite every `Text` with `Font.CreateDynamicFontFromOSFont`). **Never set `Text.font` directly or recreate the OS-font call** — it would override the rule at runtime. Text created in code must call `UIFonts.Apply`. The title-screen logo `TitleText` (`I AM A PLAYER` font, size 150) is skipped on purpose (`MainMenu` passes it as `skip`).
- The rule uses size only (no `fontStyle` anywhere), so changing a `Text.fontSize` across 48 changes its font. The Game scene has the fonts baked into the scene `Text` objects (for the editor preview); prefab `Text` (shop/crafting rows) get them at runtime.
