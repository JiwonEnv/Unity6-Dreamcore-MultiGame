# 데이터 (Data)

**코드를 몰라도 바꿀 수 있는 숫자와 목록**이에요. 에셋을 누르고 인스펙터에서 바꾸면 다음 실행부터 적용돼요. 칸에 마우스를 올리면 설명이 나와요.

| 폴더 | 바꿀 수 있는 것 |
|---|---|
| `Doll` | `DMDoll_Default`: 걷기·달리기·점프, 발소리가 들리는 거리 / `DMGrab_Default`: 잡는 거리, 혼자 드는 무게, 줄이 끊어지는 거리, 무거울 때의 걸음 / `DMThrow_Default`: 던지는 세기 / `DMPoint_Default`: 가리키기 |
| `Emotes` | 몸짓 하나하나(`DMEmote_1`~`8`: 이름, 그림, 길이, 움직임)와 바퀴의 순서(`DMEmoteSet_Default`) |
| `Monsters` | 몬스터의 속도, 눈, 귀, 기억, 수색, 인형이 들키기 쉬운 정도. `DMHealth_…`: 체력, 비틀거림, 다시 나오는지 |
| `MonsterBook` | 몬스터 수첩의 글(`DMMonsterPage_…`: 어떻게 알아채는지, 무엇을 하는지, 어떻게 하면 되는지). 순서는 `Resources/DMMonsterPages` |
| `Titles` | 결과 화면에서 사람마다 받는 이름(`DMTitle_…`: 말, 무엇을 가장 많이 했을 때, 적어도 얼마나). 나누는 순서는 `DMTitleSet_Default` |
| `Maps` | 의뢰가 데려가는 곳(`DMDreamMap_…`: 어느 씬인지). 의뢰의 `map`에 넣어요 |
| `Purify` | 겁먹은 물건이 되돌아가는 빠르기와 깨졌을 때 생기는 일, 달래는 도구의 시간 · 닿는 거리 · 소리 거리 · 모양 |
| `Weapons` | 무기의 세기, 밀어내는 힘, 휘두르는 시간과 닿는 거리, 당기는 시간과 단추의 속도·무게·튕김, 소리 거리, 모양 |
| `Quirks` | 골동품의 버릇 하나하나(`DMQuirk_…`)와 붙을 확률(`DMQuirkSet_Default`) |
| `Favors` | 의뢰에 붙는 특별 부탁 하나하나(`DMFavor_…`: 말, 무엇을 지키는지, 보수)와 나올 확률(`DMFavorSet_Default`) |
| `Weather` | 꿈의 날씨 하나하나(`DMWeather_…`: 말, 빛, 안개, 규칙 숫자, 보수)와 나올 확률(`DMWeatherSet_Default`) |
| `ToolHud` | 도구를 들고 있을 때 화면에 보이는 것: 그림, 세는 말, 고리의 색 |
| `Valuables` | 골동품 하나하나와, 꿈에 나오는 목록 |
| `Parts` | 깨짐, 부딪히는 소리, 파편, 돌리기 |
| `Rules` | `DMRoundSettings_Default`: 결과 화면 시간, 한 꿈의 새총 단추 개수, 혼자일 때 다시 일어나는 횟수와 초 / `DMRescue_Default`: 잡힌 친구와 오르골의 표시 / 탈출 지점, 값 매기기, 음성, 접속 |
| `Patchwork` | 성공한 꿈마다 공방 벽에 붙는 자수 조각 |
| `Workshop` | 재화, 시설, 의뢰, 조건, 장비 |
| `Cosmetics` | 장식품의 이름 · 모양 · 자리와 얻는 방법(꿈속 꾸러미, 상인, 도전). 목록은 `Resources/DMCosmetics` |
| `Cleaning` | 얼룩 종류와 청소 |
| `Sounds` | 소리 하나하나 |

소리 목록(`DMSoundList`), 옷(`DMWardrobe`), 화면 크기 설정의 범위(`DMScreen`)는 `Resources` 폴더에 있어요. 폴더마다 자세한 표는 [부품 설명서](../Scripts/Runtime/Parts/README.md)에 있어요.

## 조심할 것

- **의뢰와 장비, 시설, 장식품, 몬스터 수첩 에셋의 파일 이름은 바꾸지 마세요.** 저장 파일이 그 이름으로 찾아요. 화면에 나오는 이름은 `displayName`이라 마음껏 바꿔도 돼요.
- 하나를 여러 곳에서 함께 쓰는 에셋이 있어요. 한 곳만 다르게 하려면 복제(Ctrl+D)해서 바꿔 끼워요.
- 바꾼 뒤에는 메뉴 **Dream Movers → 프로젝트 점검**을 한 번 눌러요.
