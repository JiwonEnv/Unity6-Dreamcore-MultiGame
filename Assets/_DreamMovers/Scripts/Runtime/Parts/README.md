# 부품 모음 (Parts)

오브젝트에 **붙이면 그 기능이 생기는** 컴포넌트들이에요. 필요한 것만 골라 붙이고, 숫자는 SO(ScriptableObject) 에셋에서 바꿔요.
골동품은 이 부품들을 모두 붙인 프리팹(`Gameplay/Valuable.prefab`)일 뿐이에요.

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
| `DMStirReaction` | 꿈이 뒤척일 때 굴러간다 | Rigidbody | 뒤척임 전체는 `DMStirSettings` |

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
| `DMStirSettings_Default` | 뒤척이는 안정도(50%·25%), 시간, 기울기, 화면 흔들림, 화면에 뜨는 말 |
| `DMEscapeSettings_MusicBox` | 탈출 지점의 말("오르골로 모이세요"), 모델, 색, 뚜껑 |
| `DMAppraisal_RemainingValue` | 상인이 값을 매기는 규칙 (다른 규칙 에셋으로 교체) |

탈출 지점을 다른 것으로 바꾸려면 `DMEscapeSettings`의 말과 모델만 바꾸면 돼요. 코드에는 "오르골"이 없어요.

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

## 화면 (UI Toolkit)

- 꿈속 화면: `Art/UI/Hud/UI_Hud.uxml`, 가격표 `UI_PriceTag.uxml`
- 상인 창문: `Assets/_Sandbox/AntiqueShop/UI_Merchant.uxml`
- **색과 글자 크기는 `Art/UI/Hud/UI_Palette.uss` 한 곳**에서 바꿔요.
- UI Builder로 열어 배치를 바꿔도 되지만, 코드가 찾는 **요소 이름(name)은 그대로** 두세요.
