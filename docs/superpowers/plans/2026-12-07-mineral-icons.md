# 광물 아이콘 일러스트 교체 계획

- 작성일: 2026-12-07
- 목적: 광물 48종의 아이콘(기존 32px 픽셀아트 팩)을 gpt-image로 만든 고해상도 일러스트로 교체한다. PC와 모바일 두 버전 모두에 적용한다.
- 범위: 아트 교체만. 광물·아이템·레시피·가격 규칙은 바꾸지 않는다(모바일 1단계의 "하지 않는 것"에 걸리지 않는다).

## 확인한 사실

- 아이콘은 `ItemData.icon` 한 곳에서 온다. 상점·제작 재료·결과 팝업·도감이 런타임에 읽으므로 씬·UI 프리팹은 수정하지 않는다.
- PC와 모바일은 같은 `Assets/Resources/Items/` 에셋을 공유하고 브랜치만 다르다(모바일 `develop-mobile` 계열, PC `develop`/`master`).
- 설계 문서 운영 규칙: 공통 수정은 `develop`에서 먼저 하고 `develop-mobile`로 가져온다. 병합이 아니라 필요한 커밋만 옮긴다.
- 작업 폴더에 이 작업과 무관한 미커밋 변경이 있다(씬, `RankHud.cs`, URP 설정 등). 아이콘 커밋에 섞지 않는다.

## 입력

- 확정본 48장: `generated-images/Minerals/` (`mineral_N_illust.png`, 수정본 `_v2`, 청옥 `_v3`, 샘플 4종 `iron/moonstone/gold/ruby_illust.png`)
- 번호 ↔ 이름 ↔ 기존 아이콘 대응: `generated-images/Minerals/minerals-index.json` (mineral_19는 없음)
- 비교 HTML: `generated-images/Minerals/compare_all.html`

## 단계

0. **최종 승인** (사용자): 비교 HTML을 보고 바꿀 광물이 더 없는지 확인한다. (2026-12-07 승인)
1. **이미지 가공**
   - 파일명을 `mineral_N.png`로 통일한다.
   - 불투명 영역을 잘라내 같은 크기의 정사각 캔버스 가운데에 맞춘다.
   - 256px로 줄인다(결과 팝업·도감 상세에서 흐리면 512px로 올린다).
   - 위치: `Assets/Sprites/ItemIcons/Minerals/mineral_N.png`
2. **Unity 임포트**
   - Sprite 2D, Bilinear, 압축 없음, mip 없음. (장비 아이콘의 PPU 16 Point는 픽셀아트용이라 쓰지 않는다.)
   - 컴파일·콘솔 확인.
3. **에셋 교체**
   - 48개 `mineral_N.asset`의 `icon`을 `SerializedObject`로 새 스프라이트로 바꾼다. 변경 전 참조를 기록해 되돌릴 수 있게 한다.
   - 기존 `48 Free Minerals Pixel Art Icons Pack` 폴더는 지우지 않는다. 참조 0건 확인 후 정리 여부를 따로 정한다.
4. **검증**(모바일 브랜치 먼저)
   - 48개 모두 새 스프라이트이고 null 없음, 아이템 로드·중복 ID 경고 없음.
   - Missing Script·참조 누락·콘솔 에러.
   - 플레이 모드에서 상점 목록, 구매 팝업, 제작 재료 슬롯, 도감 상세를 `manage_camera`로 확인.
   - 확인하지 못하는 것은 보고한다: 실기기 크기감·선명도, PC 해상도별 모습, Title 오버레이 UI.
5. **브랜치 반영**(PC와 모바일 모두)
   - `develop`에서 브랜치를 따서 이미지·에셋 변경만 커밋 → `develop` 반영 → `develop-mobile`로 cherry-pick. 양쪽에서 4번을 다시 확인한다.
   - 무관한 미커밋 변경과 분리한다. 처리 방식은 이 단계를 시작할 때 사용자에게 확인한다.
   - `generated-images/`는 추적하지 않는다.
6. **문서**(사용자가 원할 때): `CLAUDE.md` 아이템 부분에 광물 아이콘 위치와 임포터 설정 차이를 반영한다.

## 결정(변경 가능)

- 크기 256px, 필터 Bilinear.
- 모바일 브랜치에서 먼저 검증한 뒤 `develop`에 반영한다(설계 문서의 "`develop` 먼저" 규칙과 순서가 반대. 규칙대로 하려면 `develop`에서 시작).
