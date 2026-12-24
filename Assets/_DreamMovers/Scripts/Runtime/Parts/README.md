# 부품 모음 (Parts)

오브젝트에 **붙이면 그 기능이 생기는** 컴포넌트들이에요. 필요한 것만 골라 붙이고, 숫자는 SO(ScriptableObject) 에셋에서 바꿔요.
골동품은 이 부품들을 모두 붙인 프리팹(`Gameplay/Valuable.prefab`)일 뿐이에요.

골동품·의뢰·장비·몬스터를 **처음부터 만드는 순서**는 [새로 만들기](../../../../../Docs/AddingContent.md)에, 코드 전체의 지도는 [게임 코드](../README.md)에 있어요. 여기는 부품과 숫자의 자세한 표예요.

## 부품 표

| 부품 | 하는 일 | 필요한 것 | 숫자를 바꾸는 SO |
|---|---|---|---|
| `DMValuable` | 거미줄로 잡아서 옮길 수 있다. 이름·무게·가치·모양 | Rigidbody, NetworkObject, NetworkTransform, NetworkRigidbody | `DMValuableData` (골동품 하나) |
| `DMImpactSensor` | 부딪힌 세기를 재서 옆 부품에 알려 준다 | Rigidbody, NetworkObject | 없음 |
| `DMBreakable` | 세게 부딪히면 금이 가고, 마지막 금에 깨져 사라진다 | `DMImpactSensor` | `DMBreakPreset` |
| `DMBumpNoise` | 부딪히면 몬스터가 듣는 소리가 난다 | `DMImpactSensor` | `DMNoisePreset` |
| `DMShardBurst` | 깨질 때 파편이 튄다 | `DMBreakable`, 씬의 GameState | `DMShardPreset` |
| `DMRotatable` | 잡은 채 R을 누르고 마우스로 돌릴 수 있다 | `DMValuable` | `DMRotatePreset` |
| `DMPriceTag` | 위에 가격이 뜬다 (없으면 이름만) | `DMValuable` | 모양은 `Art/UI/Hud` |
| `DMDeliverable` | 탈출 지점에 놓으면 납품된다 | `DMValuable` | 없음 |
| `DMStirReaction` | 꿈이 뒤척일 때 굴러간다 (지금은 꺼 둠) | Rigidbody | 뒤척임 전체는 `DMStirSettings` |

- 부품을 **빼거나 체크를 끄면** 그 기능만 사라져요. 예: `DMDeliverable`을 빼면 납품할 수 없는 물건이 돼요.
- `DMBreakable`, `DMBumpNoise`, `DMShardBurst`는 `DMValuable` 없이도 써요. 예: 부딪히면 깨지는 창문.
- 솜뭉치는 `DMDeliverable` + `DMStirReaction`만, 대걸레는 부품이 없어요.

## 새 골동품 넣기

1. `Data/Valuables`에서 우클릭 → Create → Dream Movers → **Valuable (골동품)**. 이름·가치·무게·모양을 적어요.
2. `DMValuableSet_ChapterOne`의 목록에 끌어다 넣어요. 다음 꿈부터 나와요. 두 번 넣으면 두 개가 나와요.

지금 있는 골동품의 숫자도 `Data/Valuables`의 에셋에서 바로 바꾸면 돼요.

## 내 모델을 골동품으로 만들기

씬에서 모델을 고르고 **GameObject → Dream Movers → 선택한 오브젝트를 골동품으로 만들기**. 모델 모양은 그대로 두고 부품과 콜라이더를 붙여요. 이름·가치·무게는 인스펙터의 `DM Valuable`에서 바꿔요.
프리팹으로 저장해 게임 중에 코드로 소환하려면 `Gameplay/NetworkPrefabs` 목록에도 넣어야 해요.

## 규칙 숫자 (Data/Rules)

| 에셋 | 바꿀 수 있는 것 |
|---|---|
| `DMRoundSettings_Default` | 꿈이 깨기까지의 시간(의뢰로 들어온 꿈은 의뢰 에셋의 시간), 납품할 때 줄어드는 시간, 시간이 붉어지는 때, 한 꿈에서 함께 쓰는 새총 단추 개수(의뢰에 따로 적을 수 있다), 결과 화면 시간 |
| `DMStirSettings_Default` | 뒤척일지(`stirs`)와 색이 바랠지(`fadesColor`): 지금은 둘 다 끔. 켰을 때 뒤척이는 안정도(50%·25%), 시간, 기울기, 화면 흔들림, 화면에 뜨는 말 |
| `DMEscapeSettings_MusicBox` | 탈출 지점의 말("오르골로 모이세요"), 모델, 색, 뚜껑 |
| `DMAppraisal_RemainingValue` | 상인이 값을 매기는 규칙 (다른 규칙 에셋으로 교체) |

탈출 지점을 다른 것으로 바꾸려면 `DMEscapeSettings`의 말과 모델만 바꾸면 돼요. 코드에는 "오르골"이 없어요.

## 인형 (`Data/Doll`)

| 에셋 | 바꿀 수 있는 것 |
|---|---|
| `DMDoll_Default` | 걷기·달리기·웅크리기 속도, 점프, 공중 조작, 발소리가 들리는 거리 |
| `DMGrab_Default` | 잡는 거리, 혼자 드는 무게, 줄의 힘과 끊어지는 거리 |

숫자를 나눠 시험하려면 에셋을 복제하고 `Gameplay/DollPlayer.prefab`에 바꿔 끼워요.

## 몬스터 (`Data/Monsters`)

몬스터 = 눈·귀 부품 + 기억 + 자기만의 행동(`DMButler`, `DMBellHorse`). 숫자는 모두 에셋에 있다.

| 에셋 | 정하는 것 |
|---|---|
| `DMMonster_*` (프로필) | 몬스터 하나의 속도·잡는 거리·고유 행동 숫자, 아래 에셋 연결. 귀를 비우면 못 듣는다 |
| `DMSight_*` | 시야 모양(거리마다 좌우 각도), 거리·가장자리·가려진 몸에 따라 알아채는 빠르기. 모두 그래프로 고친다 |
| `DMHearing_*` | 듣는 거리, 벽 너머 소리, 소리 종류마다 다른 규칙 |
| `DMAwareness_*` | **들키는 시간(`spotSeconds`, 전체 난이도는 이 숫자 하나로)**, 의심·경계가 시작되는 게이지, 의심했던 자리의 기억, 잊는 빠르기, 놓치는 시간, 둘러보는 간격 |
| `DMSearch_*` | 놓친 뒤 찾아볼 자리들과 시간, 벽 때문에 자리가 모자랄 때 더 찾는 수 |
| `DMExposure_Doll` | 빠르기·웅크리기·큰 물건·밝기가 들키기 쉬움에 주는 배율. 움직임·자세·빛을 따로 끄고 켤 수 있다 |

- **변형 만들기**: 프리팹과 프로필 에셋을 복제해서 숫자만 바꾼다. 코드는 필요 없다.
- **몬스터가 아닌 것에 눈·귀 달기**: `DMSightSense`나 `DMHearingSense`를 붙이고 설정 에셋을 넣는다.
- **들키기 쉬움에 새 이유 더하기**: `IDMExposure`를 구현한 부품을 인형 프리팹에 붙인다. 몬스터 코드는 안 고친다.
- **소리 종류 더하기**: `DMNoiseKind` 맨 끝에 추가한다. 규칙에 없는 종류는 보통으로 듣는다.
- **머리 모델 넣기**: `DMSightSense`의 `Eye`에 머리 뼈나 빈 오브젝트를 넣으면 눈이 머리를 따라간다. 집사는 지금 코드가 만든 `Head/Eyes`를 쓴다.
- **끄고 켜기**: 의심하고 확인하러 가기 `DMAwareness.investigates`, 가려진 몸 `DMSight.partialBody`, 움직임·자세·빛 `DMExposure.useMotion/usePosture/useLight`.
- 씬에서 몬스터를 고르면 시야 모양이 보인다. `-dmshowsenses`로 실행하면 시야 모양, 몸 8곳까지의 선(초록 = 보임, 회색 = 막힘), 머리 위 게이지 막대를 그린다(에디터 씬 보기, 방장만).
- 숫자를 바꾼 뒤에는 `DMSightTableTests`를 돌린다. 거리·각도·빛·엄폐·자세마다 들키는 시간이 바라는 범위인지 표로 보여 준다.

## 친구와 하기 (`Gameplay/GameState.prefab`에 붙어 있음)

| 부품 | 하는 일 | 숫자를 바꾸는 SO |
|---|---|---|
| `DMVoiceChat` | 목소리. 가까우면 크고 멀면 작다. 벽 뒤는 먹먹하다 | `DMVoiceSettings_Default` |
| `DMConnectionWatch` | 핑, 연결 안내, 모두의 맵이 만들어질 때까지 기다리기 | `DMConnectionSettings_Default` |
| `DMFriendsHud` | 말하는 사람 이름, 인원 n/4, 연결 안내 | 모양은 `Art/UI/Hud/UI_Friends.uxml` |

- 참가자 목록(음량·음소거·내보내기·초대)은 Esc 화면 오른쪽에 있어요. 한 줄의 모양은 `Art/UI/OutGame/UI_Participant.uxml`이에요. 바로 여는 키는 처음엔 비어 있고, 설정 > 조작에서 정할 수 있어요.
- 셋 중 하나를 **빼면** 그 기능만 사라져요.
- 목소리는 무료인 Steam Voice를 써요. 다른 것으로 바꾸려면 `IDMVoiceBackend`를 새로 만들어 `DMVoiceChat`에서 갈아 끼우면 돼요.
- 개발용 IP 방에서는 목소리가 꺼져 있어요. IP 방의 강퇴와 재접속은 닉네임으로 구분하고, Steam 방은 계정으로 구분해요.
- 혼자 점검하기: 한 PC에서 `-dmnettest -dmfakevoice`에 `-dmhost`와 `-dmclient=127.0.0.1`을 붙여 두 번 실행해요. `-dmkick`을 더하면 강퇴를 봐요.

## 공방 (`Scenes/Workshop.unity`, 숫자는 `Data/Workshop`)

**아래 숫자는 모두 시험용 첫 값이에요.** 해 보면서 SO에서 바꾸면 돼요.

| 에셋 | 바꿀 수 있는 것 | 지금 값 |
|---|---|---|
| `DMWorkshopRules_Default` | 재화 이름 | "재화" (이 칸 하나만 바꾸면 모든 화면이 바뀜) |
| | 시작 재화 | 0 |
| | 처음에 받는 낡은 도구(`startEquipment`) | 뜨개바늘 2 · 새총 1 · 대걸레 1 |
| | 실패했을 때: 납품한 것을 남길지 / 장비를 잃을지 | 남긴다 / 잃지 않는다 |
| | 수선비, 납부(`paymentsOn`) | 둘 다 꺼 둠 |
| | 골동품상이 오는 간격 / 공방에 돌아온 뒤 도착·떠나는 시각 | 2판마다 / 0초·180초 (떠나는 시각이 0이면 다음 꿈까지) |
| | (납부를 켰을 때) 간격 / 첫 금액 / 오르는 폭 | 3판마다 / 3,000 / +1,500 |
| `DMFacility_Workbench`, `DMFacility_Dispatch` | 수리 단계마다 값과 설명 | 작업장 1,500 · 4,000 / 출동 장치 2,000 · 5,000 |
| `DMQuestBoard_Default` | 나올 수 있는 의뢰, 한 번에 거는 개수 | 6종, 2~3개 |
| `DMQuest_…` | 의뢰 하나: 시간, 할 일 종류의 비중과 양, 몬스터, 보수, 평판, 조건 | 의뢰마다 다름 |
| `DMCondition_…` | 조건 하나: 시설 단계, 평판, 인원 수 | 의뢰의 조건 목록에 끌어다 넣기 |

| 부품 | 하는 일 |
|---|---|
| `DMInteractable` | 아무 오브젝트에나 붙이면 앞에 서서 E로 쓸 수 있다 (거리·각도·안내 말). `Used`에 할 일을 연결 |
| `DMWorkshopStation` | `DMInteractable` 옆에 붙이면 공방 화면이 열린다 (거래 창문, 게시판, 시설 수리, 장부 중 고르기) |
| `DMStorageDisplay` | 바닥에 놓으면 가져온 회수품이 제 모양대로 쌓인다 |
| `DMShowWithMerchant` | 골동품상이 와 있을 때만 보이는 것 |
| `DMWorkshop` | `GameState.prefab`에 붙어 있음. 돈·평판·재고·수리·의뢰를 모두에게 맞춘다. 빼면 꿈이 끝나고 대기실로 돌아간다 |

- 새 의뢰: Create → Dream Movers → Workshop → **Quest**, 숫자를 적고 `DMQuestBoard_Default` 목록에 넣어요. **조건 없는 의뢰가 하나는 있어야** 막히지 않아요.
- 새 조건 종류: `DMQuestCondition`을 물려받은 클래스 하나. 새 화면: `IDMStationPage` 하나.
- 의뢰·시설 에셋의 **파일 이름**은 저장 파일이 쓰는 이름이에요. 나온 뒤에는 바꾸지 마세요.
- 저장은 방장 PC의 설정 파일 옆 `…_workshop.json` 하나예요. 꿈 도중에 끄면 떠나기 전 공방부터 이어져요.

## 소리 (`Data/Sounds`)

소리 하나 = 에셋 하나(`DMSound_…`)예요. **지금 소리는 모두 임시**라서, 에셋의 `clips` 칸에 새 파일을 끌어다 넣으면 게임 전체에서 바뀌어요.

| 바꾸고 싶은 것 | 어디서 |
|---|---|
| 소리 파일, 크기, 높낮이, 들리는 거리, 동시에 나는 수 | `DMSound_…` 에셋 |
| 어떤 순간에 어떤 소리가 나는지 | `Resources/DMSoundList` (순간과 소리를 짝지은 표) |
| 물건마다 다른 금 가는·깨지는·부딪히는 소리 | `DMBreak_…`의 `crackSound`, `breakSound` / `DMNoise_…`의 `bumpSound` (비우면 기본 소리) |

| 부품 | 하는 일 |
|---|---|
| `DMSoundSource` | 아무 오브젝트에나 붙이면 그 자리에서 소리가 난다 (등불, 시계처럼 계속 나거나 한 번) |
| `DMDollSounds` | 인형의 발소리, 착지, 잡는 소리 |
| `DMMonsterSounds` | 몬스터의 발소리와 들켰을 때 소리 |
| `DMRoundSounds` | 꿈이 흔들림, 탈출구 열림, 성공, 실패, 정산 |

- 떼어 내면 그 소리만 없어지고 게임은 그대로 돌아가요.
- 들리는 소리와 몬스터가 듣는 소리(소음)는 따로예요. 몬스터가 듣는 거리는 `DMNoise_…`에서 바꿔요.

## 옷장 (`Resources/DMWardrobe`)

| 바꾸고 싶은 것 | 어디서 |
|---|---|
| 동물 옷, 색, 모자 (이름, 모양, 색) | `DMWardrobe`의 세 목록. **새 것은 맨 아래에** 더하기 (저장된 옷은 순서로 기억돼요) |
| 이름이 보이는 거리, 벽 뒤에서도 보일지 | `GameState.prefab` → `FriendsUI`의 `DMNameTags` |

| 부품 | 하는 일 |
|---|---|
| `DMOutfitWardrobe` | 아무 가구에나 붙이면 그 앞에서 E로 옷장 화면이 열린다 (씬에 `DMDressingRoom`이 있어야 모습이 보임) |
| `DMNameTags` | 친구 머리 위 이름. 빼면 이름만 안 보인다 |

- 모양 하나는 도형 + 위치 + 크기 + 색이에요. 색은 고른 옷 색, 짝 색, 정해진 색 중에 골라요.

## 화면 (UI Toolkit)

- 꿈속 화면: `Art/UI/Hud/UI_Hud.uxml`, 가격표 `UI_PriceTag.uxml`
- 상인 창문: `Art/UI/Workshop/UI_Merchant.uxml`
- 공방 화면: `Art/UI/Workshop`의 `UI_Station`(게시판·수리·장부 공통), `UI_StationCard`(카드 한 장), `UI_WorkshopHud`(왼쪽 위 숫자), `UI_Result`(정산)
- **색과 글자 크기는 `Art/UI/Hud/UI_Palette.uss` 한 곳**에서 바꿔요.
- UI Builder로 열어 배치를 바꿔도 되지만, 코드가 찾는 **요소 이름(name)은 그대로** 두세요.
