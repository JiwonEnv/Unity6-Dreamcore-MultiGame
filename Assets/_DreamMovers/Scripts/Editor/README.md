# 에디터 도구 (Scripts/Editor)

Unity 메뉴 **Dream Movers** 아래에 있는 도구예요. 게임 빌드에는 들어가지 않아요.

## 자주 쓰는 것

| 메뉴 | 하는 일 | 파일 |
|---|---|---|
| **프로젝트 점검** | 끊어진 연결, 이상한 숫자, 빠진 씬 설정을 찾아요. 아무것도 고치지 않아요 | `ProjectCheck`, `Check` 폴더 |
| Create Missing Game Data | 없는 데이터 에셋만 만들어요 | `GameDataBuilder` |
| Build Gameplay Prefabs | 없는 네트워크 프리팹과 부품만 만들어요 | `GameplayPrefabBuilder` |
| **글 모으기** | 플레이어가 읽는 글을 모두 찾아 번역 표(`Resources/DMTexts.csv`)에 넣어요. 빌드할 때 저절로 돼요 | `Texts/TextTableBuilder`, `Texts/TextCollector` |
| Update Glyph List | 게임에 나오는 글자 목록을 다시 써요. 빌드할 때 저절로 돼요 | `GlyphListBuilder` |
| **공방 성장 속도 재기** | 지금 값으로 시설을 모두 갖추기까지 꿈을 몇 번 가야 하는지 재요 | `Growth` 폴더 |
| **아틀라스 다시 굽기** | 작은 모델들의 텍스처를 묶음마다 한 장으로 굽고 프리팹에 끼워요. 설명서: `Docs/AtlasBake.md` | `AtlasBake` 폴더 |
| Build Windows Player | `Builds/Windows/DreamMovers.exe`를 만들어요 | `PlayerBuilder` |
| GameObject → Dream Movers → 선택한 오브젝트를 골동품으로 만들기 | 고른 모델에 골동품 부품을 붙여요 | `ValuableParts` |

위의 두 "Build/Create"는 **있는 것은 건드리지 않아요.** 처음 값으로 돌리려면 그 에셋을 지우고 다시 실행해요.

## 씬을 새로 만드는 것 (주의)

| 메뉴 | 만드는 씬 |
|---|---|
| Build All Scenes | 메인 메뉴, 대기실, 꿈을 한 번에 (공방은 따로) |
| Build Main Menu / Waiting Room / Workshop / ProcGen Scene | 하나씩 |
| New Dream Map Scene (새 꿈 맵) | 손으로 만들 꿈의 빈 씬. 있는 씬은 건드리지 않아요 |
| Build Hand-Made Test Dream | 손으로 만든 맵의 본보기 `Scenes/HandMadeTest` |
| Build Workshop Blockout · Storybook Blockout, Metrics Test, … | `_Sandbox`의 시험용 씬 |

**씬을 통째로 다시 만들기 때문에 손으로 고친 것은 사라져요.** 씬에서 손본 뒤에는 실행하지 마세요.

게임의 씬 목록은 `GameScenes` 하나예요. 꿈의 맵(`DMDreamMap`) 에셋을 만들면 그 씬이 빌드, 점검, 번역 표에 저절로 들어가요.

## 점검에 새 규칙 더하기

| 무엇을 볼까 | 파일 |
|---|---|
| 비면 안 되는 칸, 씬마다 있어야 할 것 | `Check/SceneCheck`의 위쪽 표 두 개에 한 줄 |
| 데이터의 앞뒤가 맞는지 | `Check/DataCheck` |
| 숫자의 최소·최대 | 고칠 것 없음. 필드에 `[Min]`이나 `[Range]`를 달면 자동으로 봐요 |
| 전혀 다른 것 | `Check`에 클래스를 만들고 `ProjectCheck.Checks`에 한 줄 |

## 회색 상자로 시험 씬 만들기

`GrayboxKit`에 상자, 구멍 난 벽, 이름표, 재질, 확인 사진이 있어요. `Begin(폴더)`를 먼저 부르고 써요.
공방의 집은 `WorkshopHouse` 하나를 두 버전이 함께 써요. 버전마다 다른 점은 `Style`에 적어요.
