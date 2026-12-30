# 새로 만들기: 골동품 · 의뢰 · 장비 · 장식품 · 몬스터

위에서부터 쉬운 순서예요. **끝나면 항상 메뉴 Dream Movers → 프로젝트 점검**을 누르고, 적힌 테스트를 돌려요.
무엇을 만들지는 [GDD.md](GDD.md)에 있는 확정된 것(🙋)만 만들어요.

숫자 하나하나의 뜻은 [부품 설명서](../Assets/_DreamMovers/Scripts/Runtime/Parts/README.md)에 있어요.

## 골동품 (코드 없음)

1. `Data/Valuables`에서 우클릭 → Create → Dream Movers → **Valuable (골동품)**. 파일 이름은 `DMValuable_영어이름`.
2. 이름(20자 안쪽), 가치, 무게, 크기를 적어요. 20kg이 넘으면 둘이 들어야 해요.
3. `DMValuableSet_ChapterOne`의 목록에 끌어다 넣어요. 골동품 도감에는 저절로 자리가 생겨요. 이름은 서로 달라야 하고, 파일 이름은 도감이 기억하니까 나중에 바꾸지 마세요.

확인: `DMGameplayTests` (모든 골동품이 놓일 자리가 있는지 봐요).

## 의뢰 (코드 없음)

1. `Data/Workshop`의 의뢰 하나를 복제(Ctrl+D)하고 이름을 `DMQuest_영어이름`으로 바꿔요. 이 이름은 저장 파일이 쓰니까 나중에 바꾸지 마세요.
2. 화면에 나오는 이름과 설명, 할 일, 몬스터, 보수, 조건을 적어요.
   - 할 일(`objectives`)은 종류마다 **비중**(`weight`)을 적어요. 0이면 안 나와요. `always`를 켜면 꼭 나와요. 몇 종류를 뽑을지는 `kindCount`(2~4)예요.
   - 운반은 가짓수 · 개수 · 무게 범위를, 청소는 지울 비율(%)을 적어요. 혼자 갈 수 있는 의뢰라면 무게를 20kg까지로 둬요.
   - 퇴치는 물리칠 몬스터 수를 적어요. 이 의뢰에 나오는 몬스터(`butler`, `bellHorse`)보다 많으면 점검이 알려 줘요.
   - 정화는 겁먹은 물건의 수(`things`)를 적어요. 혼자 드는 물건(20kg까지) 가운데서 저절로 골라요.
   - `map`은 이 의뢰가 데려가는 곳이에요. 비우면 맵 생성기로 만드는 저택이에요. 다른 곳은 아래 "새 꿈 맵 추가하기"로 만들어요.
   - `valuables`는 꼭 채워요. 할 일로 나를 물건도 여기서 뽑아요. 다른 골동품을 쓰려면 새 목록(Valuable Set)을 만들어 넣어요.
3. `DMQuestBoard_Default`의 목록에 넣어요.

확인: `DMTaskDrawTests`(씨앗 300개로 뽑아 봐요. 의뢰 수를 세는 줄은 늘린 만큼 고쳐요), `DMWorkshopTests`.

## 골동품의 값 보이기와 등급 (코드 없음)

꿈에서는 값이 보이지 않고, 골동품상이 왔을 때 매겨 줘요. 값을 세는 방법은 그대로이고 보이는 것만 정하는 에셋이 `Data/Worth/DMWorth_Default` 하나예요.

| 무엇 | 어디 |
|---|---|
| 꿈과 결과 화면에서 값을 숨길지, 등급의 느낌만 보일지, 숫자 그대로 보일지 | `inDream` |
| 등급의 이름, 느낌, 시작하는 값, 색 | `grades` (온전할 때 값으로 나눠요) |
| 골동품상이 하나씩 매기는 빠르기 | 공방 씬 `MerchantUI`의 `appraiseEvery`, `appraiseAtMost` |

새 화면에서 값을 보여 주고 싶으면 숫자를 바로 쓰지 말고 `DMWorth.Of(물건)`을 불러요. 비어 있으면 보이지 않는 설정이에요.

## 골동품의 버릇 (코드 없음)

1. `Data/Quirks`의 버릇 하나를 복제(Ctrl+D)하고 이름을 `DMQuirk_영어이름`으로 바꿔요.
2. 이름 앞에 붙는 말, 카드에 나오는 한 줄, 값에 곱하는 수, 조각의 색을 적어요. 빛(`glow`), 하는 간격(`every`), 소리(`noise`), 튀는 빠르기(`kick`)는 0이면 하지 않아요. 섞어도 돼요.
   - 카드의 한 줄은 스물다섯 글자 안쪽으로, 어떻게 다루면 되는지까지 적어요.
3. `DMQuirkSet_Default`의 목록 **맨 뒤에** 넣어요.

- 모두 끄려면 `DMQuirkSet_Default`의 `chance`를 0으로 둬요. 의뢰 하나만 끄려면 그 의뢰의 `quirks`를 꺼요(첫 의뢰는 꺼져 있어요).
- 하나만 보고 싶으면 빌드를 `-dmquirk=DMQuirk_Crying`으로 켜요. 모든 골동품에 붙어요. 자동 점검은 따로 적지 않으면 버릇 없이 돌아요.

확인: `DMQuirkTests`.

## 특별 부탁 (코드 없음)

1. `Data/Favors`의 부탁 하나를 복제(Ctrl+D)하고 이름을 `DMFavor_영어이름`으로 바꿔요.
2. 말, 무엇을 지키는지(`rule`), 개수, 얹어 주는 보수(%)를 적어요. 개수를 세는 부탁은 말에 `{0}`을 꼭 넣어요. 말은 열여섯 글자 안쪽이 좋아요.
3. `DMFavorSet_Default`의 목록 **맨 뒤에** 넣어요.

- 모두 끄려면 `DMFavorSet_Default`의 `chance`를 0으로 둬요. 의뢰 하나만 끄려면 그 의뢰의 `favors`를 꺼요(첫 의뢰는 꺼져 있어요).
- 하나만 보고 싶으면 빌드를 `-dmfavor=DMFavor_NothingBroken`으로 켜요. 자동 점검은 따로 적지 않으면 부탁 없이 돌아요.
- 새로운 것을 지키게 하려면 `DMFavorRule` 맨 뒤에 하나를 더하고 `DMFavors.IsSpoiled`에 한 줄을 적어요.

확인: `DMFavorTests`.

## 꿈의 날씨 (코드 없음)

1. `Data/Weather`의 날씨 하나를 복제(Ctrl+D)하고 이름을 `DMWeather_영어이름`으로 바꿔요.
2. 이름, 달라지는 점 한 줄, 얹어 주는 보수(%), 빛 · 하늘 · 안개, 규칙 숫자를 적어요. 1은 "평소 그대로"예요.
   - 달라지는 점은 스무 글자쯤으로 짧게 적어요. 작은 화면에서 한 줄에 들어가야 해요.
   - 떨어지는 빠르기(`gravity`)는 빠르기만 바꿔요. 꿈을 기울이지는 않아요.
3. `DMWeatherSet_Default`의 목록에 넣어요. **새것은 목록 맨 뒤에** 넣어요.

- 날씨를 모두 끄려면 `DMWeatherSet_Default`의 `chance`를 0으로 둬요. 의뢰 하나만 끄려면 그 의뢰의 `weather`를 꺼요(첫 의뢰 조용한 저택은 꺼져 있어요).
- 하나만 보고 싶으면 빌드를 `-dmweather=DMWeather_Fog`로 켜요. `none`은 날씨 없음이에요. 자동 점검은 따로 적지 않으면 날씨 없이 돌아요.
- 새로운 규칙을 더하려면 `DMDreamWeather`에 숫자를 하나 만들고, 그 숫자를 쓰는 곳에서 `DMWeather`로 물어봐요.

확인: `DMWeatherTests`(목록의 날씨를 한 꿈에서 모두 켜 보고, 끝난 뒤 원래대로 돌아오는지 봐요).

## 꿈의 세기 (코드 없음)

1. `Data/Strength`의 세기 하나를 복제(Ctrl+D)하고 이름을 `DMStrength_영어이름`으로 바꿔요.
2. 이름, 한 줄 설명, 보수(%), 몬스터의 빠르기와 알아채는 빠르기를 적어요. 1은 "평소 그대로"예요.
3. `DMStrengthSet_Default`의 목록에 약한 것부터 차례로 넣어요. `usual`은 고르지 않았을 때의 세기예요.

- 고르는 단추를 없애려면 `DMWorkshopRules_Default`의 `strengths`를 비워요. 늘 보통 세기가 돼요.
- 빠르기를 1.2보다 크게 하면 집사가 걷는 인형보다 빨라져요.
- 다른 숫자도 바꾸고 싶으면 `DMDreamStrength`에 숫자를 하나 만들고, 그 숫자를 쓰는 곳에서 `DMStrength`로 물어봐요.

확인: `DMStrengthTests`.

## 장비

**있는 효과를 쓰는 장비 (코드 없음)**

1. 효과 에셋을 골라요 (`DMEffect_…`). 숫자를 다르게 하려면 복제해요.
2. Create → Dream Movers → Workshop → **Equipment (장비)**. 이름, 값, 효과, 쓴 뒤에 어떻게 되는지(`afterUse`)를 적어요. 몸에 지니는 것은 `Stays`, 쓰면 없어지는 것은 `UsedUp`, 꿈에 진짜 물건으로 꺼내 놓는 것은 `TakenHome`이에요(아래 "가지고 돌아오기"). 파일 이름은 저장 파일이 쓰니까 나중에 바꾸지 마세요.
3. `DMEquipmentCatalog_Default`의 목록에 넣어요. 선반에 이 순서로 나와요. 팔지 않는 것(`forSale` 끔)은 가지고 있을 때만 맨 앞에 나와요.
4. 처음 몇 번의 꿈에 공짜로 주고 싶으면 `DMWorkshopRules_Default`의 `startEquipment`에 개수와 함께 넣어요. 몇 번의 꿈까지인지는 `freeDreams`예요. 첫 꿈에 가기 전에 선반의 자리를 알려 주는 표시는 같은 에셋의 `pointsToOldTools`로 끄고, 하는 일은 `Workshop/DMOldToolsGuide` 하나예요.

**가지고 돌아오기 (코드 없음)**

규칙은 하나예요. **성공했을 때 나가는 자리에 있는 것만 공방으로 와요.** 실패하거나 다른 곳에 두면 잃어요. 장비마다 예외는 없어요.

- 꺼내지 않은 것과 몸에 지닌 것(양말, 손전등): 가진 사람이 나가는 자리에 서 있으면 돼요.
- 꺼낸 것(도구, 손수레): 손이나 주머니, 그 자리 바닥에 있으면 돼요. 프리팹에 붙은 `DMTakeHome` 부품이 정해요. 빼면 꿈에 남아요.
- 다른 물건에 묶는 것(담요 끈): 묶은 물건을 따라가요. 그 물건을 납품했거나 나가는 자리에 두면 돼요. 새 효과에서는 `DMTakeHome.Tie(물건, by.Using)` 한 줄이에요.

꺼내는 새 도구를 만들 때:

1. 도구 프리팹(`Gameplay` 폴더)에 `DMTakeHome`을 붙이고, 공방에서 무엇이 되는지(`item`) 장비 에셋을 넣어요.
2. 그 장비 에셋의 `afterUse`를 `TakenHome`으로 하고 `DMEquipmentCatalog_Default`에 넣어요. 목록은 32가지까지예요.
3. 효과(`DMWeaponEffect`, `DMMopEffect`)가 꺼낸 도구에는 선반에서 온 장비가 자동으로 적혀요. 새 효과에서 도구를 꺼내면 `Spawn` 앞에 `DMTakeHome.Mark(도구, by.Using)` 한 줄을 넣어요.

| 무엇 | 어디 |
|---|---|
| 처음 몇 번의 꿈까지 공짜인지 | `DMWorkshopRules_Default`의 `freeDreams` |
| 무엇을 몇 개 공짜로 주는지 (팀 전체) | 같은 에셋의 `startEquipment` |
| 실패하면 가져간 것을 잃는지 | 같은 에셋의 `losesEquipmentOnFailure` |
| 할 일마다 시작 지점 옆에 놓이는 도구와 자리 | `DMRoundSettings_Default`의 `taskTools` |
| 꿈마다 아무 데나 놓이는 도구와 개수 | `DMRoundSettings_Default`의 `foundTools` |
| 꺼낸 물건이 돌아오지 않게 하기 | GameState 프리팹에서 `DMToolsHome`을 빼요 |

확인: `DMToolsHomeTests`, 프로젝트 점검.

**새 효과 (코드 한 파일)**

1. `Scripts/Runtime/Workshop/Equipment/Effects`에 `DMEquipmentEffect`를 물려받은 클래스를 만들어요.
   - 들고만 있어도 되는 것: `DMSocksEffect`를 따라 해요. `IsWorn`과 배율(`FootstepScale`, `SpotScale`)만 바꿔요.
   - 키를 눌러 쓰는 것: `DMDecoyEffect`를 따라 해요. `Use`에서 일을 하고, 못 쓸 때는 이유를 한국어로 돌려줘요. 방장 컴퓨터에서만 실행돼요.
2. 소환하는 프리팹이 있으면 `Gameplay/NetworkPrefabs`에 넣어요.
3. 에셋을 만들고 위의 순서대로 장비에 넣어요.

확인: `DMEquipmentTests`. 새 효과라면 확인하는 줄도 더해요.

## 손에 드는 도구의 구조

도구 프리팹에는 두 가지가 붙어요.

- `DMHandTool`: 물건 자체예요. 집기, 손에 들고 있기, 내려놓기, 주머니를 맡고, 모양과 이름은 `data` 에셋에 있어요.
- `DMToolWork` 하나: 버튼을 누르면 하는 일이에요. 지금은 휘두르기(`DMMeleeWeapon`), 쏘기(`DMRangedWeapon`), 달래기(`DMPurifier`)가 있어요.

**하는 일 바꾸기 (코드 없음)**: 프리팹에서 하는 일 부품을 다른 것으로 바꾸고, `DMHandTool`의 `data`에 그 일의 숫자 에셋을 넣어요. 둘이 맞지 않으면 프로젝트 점검이 알려 줘요. 부품이 없으면 들고 다니기만 하는 도구예요.

**새로운 일 만들기 (코드)**: `DMToolWork`를 물려받아 누를 때(`OwnerPress`), 서버가 할 일(`ServerUse`나 `ServerHold`), 손에 든 모습(`PoseInHand`), 화면 숫자(`HudState`)를 채워요. 숫자는 `DMHandToolData`를 물려받은 에셋에 둬요.

## 무기

**숫자나 모양만 다른 무기 (코드 없음)**

1. `Data/Weapons`에서 비슷한 무기를 복제해요. 휘두르는 것은 `DMWeapon_KnittingNeedle`, 쏘는 것은 `DMWeapon_ButtonSlingshot`이에요. 이름, 세기, 미는 힘, 시간, 속도, 소리, 모양을 바꿔요. 바닥에서 굴러가게 하려면 `isRound`를 켜요.
2. `Gameplay`의 `KnittingNeedle`이나 `Slingshot` 프리팹을 복제하고 `data`에 새 에셋을 넣어요. `Gameplay/NetworkPrefabs`에도 넣어요.
3. 꿈에 놓으려면 꿈 씬 `GameMode`의 `weapons` 목록에 넣어요. 선반에서 팔려면 `DMEffect_Slingshot`을 복제해 프리팹을 끼우고 장비를 만들어요.

맞는 느낌은 무기 에셋에서 바꿔요: 걸리는 시간(`catchSeconds`), 휘두른 자국(`trailSeconds`, `trailWidth`). 모습만 바뀌고 맞는 판정은 그대로예요.

**다른 방법으로 물리치기 (코드)**: 덫이나 떨어지는 물건도 몬스터의 `DMMonsterHealth.ServerHit`에 `DMDefeatHit`(세기, 비틀거리는 시간, 온 곳)을 주면 돼요. 할 일은 저절로 세어요. 밀어내려면 마지막 값에 방향과 거리(m)를 넣어요. 쓰는 방법이 새로운 무기는 `DMWeaponData`(숫자)와 `DMWeapon`(`OwnerPress`, `ServerStart`, `PoseInHand`)을 물려받아서 도구 프리팹에 붙여요. `DMMeleeWeapon`이 가장 짧아요. 맞혔을 때는 `Data.ServerStrike`를 불러요.

확인: `DMDefeatTests`

## 정화 도구

1. `Data/Purify`의 `DMPurifier_LullabyBox`를 복제해요. 걸리는 시간(`seconds`), 닿는 거리(`reach`), 들리는 거리(`noiseRadius`), 소리, 모양을 바꿔요. 돌아가는 조각이 있으면 그 이름을 `turningPiece`에 적어요.
2. `Gameplay/LullabyBox` 프리팹을 복제하고 `data`에 새 에셋을 넣어요. `Gameplay/NetworkPrefabs`에도 넣어요.
3. `DMRoundSettings_Default`의 `taskTools`에서 `Purify` 줄에 넣어요.

쓰는 동안 물건으로 날아가는 빛은 같은 에셋의 `notes`(개수)와 `noteColor`예요.

겁이 되돌아가는 빠르기, 깨졌을 때 번지는 얼룩, 몬스터가 오는 거리, 다시 나타나는 시간은 `DMFear_Default`에 있어요. 다른 방법으로 달래려면(코드) 서버에서 `DMFear.ServerSoothe`에 그만큼(0~1)을 주면 돼요.

확인: `DMPurifyTests`

## 지도 기계와 지도

지도는 네 가지 부품으로 나뉘어 있고 따로 갈아 끼워요.

| 부품 | 하는 일 | 바꾸는 곳 |
|---|---|---|
| 바탕 `DMMapGround` | 어디를 덮는 지도인지, 바탕 그림, 층, 방(칸) | 씬에 하나. 아래 "새 맵에 지도 붙이기" |
| 표시 `DMMapSign` | 나, 친구, 골동품 등급, 오르골, 가리킨 곳의 모양 · 크기 · 색 · 켜고 끄기 | `Data/Map/DMMap_Default` |
| 밝혀지는 규칙 `DMMapReveal` | 무엇이 지도에 나오는지 | 같은 에셋의 `reveal`에 `DMMapReveal_Visited`(가 본 곳만)나 `DMMapReveal_Near`(가까이 있는 것만)를 끌어다 넣어요. 비우면 모두 보여요 |
| 보는 방식 | 내 쪽으로 돌리기(`turnsWithMe`), 보이는 폭(`viewMeters`, 0이면 전체), 새로 옮기는 횟수 | 같은 에셋 |

- 등급의 색과 경계는 지도가 아니라 `Data/Worth/DMWorth_Default`의 `grades`에 있어요. 등급을 늘리면 `items`에 모양도 하나 늘려요.
- 기계(화면 크기, 펼친 자리, 모양)는 `Data/Map/DMMapDevice_Default`, 값과 이름은 `Data/Workshop/DMEquipment_MapDevice`.
- 벽에 거는 지도처럼 다른 곳에 보이고 싶으면 `DMMapView.Create(부모, 설정)`를 만들고 보일 때만 `Refresh`를 불러요.
- 새 밝혀지는 규칙은 `DMMapReveal`을 이어받아 `Tells`(이 자리의 물건을 알려도 되는지) 하나만 쓰면 돼요.

### 새 맵에 지도 붙이기

- **맵 생성기로 만드는 집**: 할 일이 없어요. 집이 만들어질 때 `DMMapFromLayout`이 저절로 붙어서 평면도를 그려요.
- **손으로 만든 씬이나 야외 지형**:
  1. 빈 오브젝트를 맵 가운데에 놓고 `DMMapFromPicture`를 붙여요.
  2. `size`에 덮을 크기(m)를 적어요. 씬에 노란 네모로 보여요.
  3. 층이 여럿이면 `floors`에 층마다 바닥 높이를 낮은 것부터 적어요. 내가 있는 층이 지도에 나와요.
  4. 인스펙터의 **지도 굽기** 단추를 눌러요. 에디터가 위에서 한 번 찍은 그림을 씬 옆에 저장하고 넣어 줘요. 천장은 잘라 내고 벽은 진하게 칠해 줘요. 야외면 "맨 위층은 지붕까지"를 켜요. 직접 그린 그림이 있으면 굽지 말고 `picture`에 넣어요 (위쪽이 +Z).
  5. 맵을 고쳤으면 다시 구워요.
  6. 넓은 맵은 `DMMap_Default`의 `viewMeters`를 60쯤으로 해서 내 둘레만 보이게 해요.

확인: `DMMapTests` (자리 맞추기, 층과 칸, 방과 문이 평면도에 맞는지, 기계를 펼치고 접기).

## 도구에 손잡이 붙이는 법

대걸레처럼 긴 도구는 어디를 집어도 **손잡이로 쥐고**, 일하는 끝(걸레 머리)이 보고 있는 바닥을 따라가요. 골동품처럼 집은 자리에 매달리지 않아요.

**쥐는 자세와 손맛 바꾸기 (코드 없음)**: 대걸레는 `Data/Doll/DMToolGrip_Mop` 하나예요.

- 손잡이 자리(`handle`)와 일하는 끝(`tip`): 도구 기준의 자리. 모델을 바꾸면 이 둘만 새 모델에 맞춰요.
- 손의 자리(`hand`): 자루가 화면의 어느 쪽으로 기우는지. 눈앞을 가리면 y를 낮춰요.
- 닿는 거리(`nearest`, `farthest`): 더 먼 곳을 보면 그쪽으로 가장 먼 거리까지만 뻗어요. 벽을 보면 벽 아래 바닥에 닿아요.
- 들고 다니는 각도(`liftAbove`)와 높이(`liftMetres`): 앞을 보면 바닥에서 떨어지고, 소리도 나지 않아요.
- 따라오는 빠르기(`frequency`), 미는 힘(`maxPull`), 닿은 것으로 치는 너그러움(`touchMetres`).
- 쥔 사람의 몸에는 걸리지 않아요. 홱 돌아도 자루가 몸을 지나가요. 가구와 다른 사람에게는 걸려요.

**새 도구에 붙이기 (코드 없음)**

1. `Create > Dream Movers > Parts > Tool Grip`으로 에셋을 만들고 `handle`과 `tip`을 적어요. 긴 쪽이 y예요.
2. `DMValuable`이 있는 프리팹에 `DMToolGrip`을 붙이고 에셋을 넣어요. 잡기(`DMGrab`)가 알아서 이 부품으로 쥐고, 한 번에 한 사람만 들 수 있어요.
3. 바닥에 닿았을 때만 일하는 도구면 `Grip.IsTouching`을 봐요(방장 쪽). 예: `DMMop`.

손에 딱 붙어 보이는 도구(무기, 정화 도구)는 이것이 아니라 `DMHandTool`이에요. 확인: `DMToolGripTests`, `DMCleaningTests`.

## 도구에 더러워짐 붙이기

대걸레는 얼룩을 몇 개 닦으면 더러워지고, 그대로 쓰면 번져요. 더러워짐은 `DMSoils`라는 부품 하나예요. 빼면 더러워지지 않는 도구가 돼요.

**횟수 바꾸기 (코드 없음)**

| 무엇 | 어디 |
|---|---|
| 꿈에 놓인 대걸레가 헹구기 전까지 닦는 얼룩 수 | `Data/Cleaning/DMSoil_Mop`의 `stainsPerRinse` (0이면 더러워지지 않음) |
| 처음에 주는 낡은 대걸레가 닦는 얼룩 수 | `Data/Cleaning/DMSoil_OldMop`의 `stainsPerRinse` |
| 헹구는 데 걸리는 시간 | `Data/Cleaning/DMCleanMethod_Water`의 `seconds` |

**다른 도구에 붙이기**

1. `Create > Dream Movers > Cleaning`에서 더러워짐 숫자 에셋(`DMSoilSettings`)을 만들고, 얼룩 수와 깨끗해지는 방법(`cleanedBy`, 여러 개 가능)을 넣어요.
2. 도구 프리팹에 `DMSoils`를 붙이고 그 에셋을 넣어요. 남은 수와 "더러워졌다"는 안내는 물건 이름표에 저절로 나와요.
3. (코드) 도구가 일을 한 만큼 방장 쪽에서 `ServerSoil(얼룩 수)`를 불러요. 더러운지는 `IsDirty`로 봐요. 예: `DMMop`.

**새 세척 방법 만들기 (코드 없음)**

1. `DMCleanMethod_Water`를 복제해요. 이름(물, 햇볕…), 하는 법 한 줄, 걸리는 시간, 소리를 적어요.
2. 그 방법으로 씻는 곳에 `DMCleanStation`과 통과하는 콜라이더(Is Trigger)를 붙이고 `gives`에 새 에셋을 넣어요. 예: `Gameplay/Bucket`.
3. 그 방법으로 깨끗해질 도구의 `cleanedBy`에 더해요. 맞지 않는 곳에 대면 무엇이 필요한지 알려 줘요.

확인: `DMSoilsTests`, `DMCleaningTests`.

## 도구에 쓰는 횟수 붙이기

어느 도구든 "몇 번 쓰면 끝"을 붙일 수 있어요. `DMUses`라는 부품 하나예요. 빼면 끝없이 써요. **지금은 어느 도구에도 붙어 있지 않아요.** 새총 단추(꿈마다 모두 함께 쓰는 12개)와는 따로예요.

1. Create → Dream Movers → **Tool Uses (도구 쓰는 횟수)**로 숫자 에셋을 만들어요.

   | 칸 | 뜻 |
   |---|---|
   | `uses` | 한 꿈에서 쓸 수 있는 횟수 (0이면 끝없이) |
   | `whenUsedUp` | 다 쓰면: `Stays` 남지만 못 씀 / `Gone` 사라짐 |
   | `goneAfter` | 사라질 때, 마지막으로 쓰고 몇 초 뒤인지 |

2. 도구 프리팹(`Gameplay` 폴더)에 `DMUses`를 붙이고 그 에셋을 넣어요. 남은 횟수는 주머니 칸과 물건 이름표에 저절로 나와요.
3. 한 번이 무엇인지: 무기는 한 번 쓰기, 정화 도구는 물건 하나 달래기, 대걸레는 얼룩 하나 닦기예요.
4. (코드) 새 도구라면 쓰기 전에 `HasLeft`를 보고, 쓴 뒤 방장 쪽에서 `ServerTake()`를 불러요. `DMHandTool`을 물려받으면 `HasUsesLeft`와 `Uses`가 이미 있어요.

공방으로 가지고 돌아온 도구는 다음 꿈에서 다시 처음 횟수로 시작해요. 꿈이 할 일을 위해 놓아 주는 도구에 붙이면 할 일을 끝내지 못할 수 있으니 넉넉하게 주세요.

확인: `DMUsesTests`.

## 도구에 화면 붙이기

당긴 정도와 다시 쓰기까지의 시간은 조준점 둘레의 고리(`DMToolHud`)가, 그림과 남은 개수는 화면 가운데 아래의 주머니 칸(`DMHotbar`)이 그려요. 어느 도구든 같은 화면을 써요. 도구는 숫자만 알려 주면 돼요.

**보이는 것만 바꾸기 (코드 없음)**: `Data/ToolHud`의 에셋에서 그림, 세는 말, 몇 개부터 붉어질지, 적거나 없다는 말이 떠 있는 시간(`countNoteSeconds`), 고리의 색을 바꿔요. 자리와 글자 크기는 `Art/UI/Hud/UI_Tool`(고리)과 `UI_Hotbar`(칸)에 있어요.

**새 도구에 붙이기**

1. `Data/ToolHud`에서 비슷한 에셋을 복제하거나 Create → Dream Movers → **Tool HUD (도구 화면)**. 쓸 칸만 켜요.
   - 개수가 있으면 `showCount`와 세는 말, 다 썼을 때의 말 (손전등이라면 "건전지")
   - 누르고 있는 동안 차오르면 `showCharge` (정화 도구라면 정화한 정도)
   - 쓰고 나서 기다려야 하면 `showCooldown`
2. 도구의 스크립트에 `IDMToolHudSource`를 붙이고 `HudData`에는 그 에셋을, `HudState`에는 지금 숫자를 돌려줘요. 없는 것은 비워 둬요. `Readiness`는 언제나 쓸 수 있으면 1, `Blocked`는 쓸 수 없는 이유예요.
3. 손에 남는 도구(`IDMHandTool`)면 저절로 주머니에 들어가고, 고를 때 쓰는 키도 나와요. 무기는 에셋의 `hud` 칸에 끼우면 끝이에요.

확인: `DMDefeatTests`의 `WeaponsAreRealThings`, `DMPocketTests`

**작은 골동품을 주머니에 들어가게 하기**: 따로 할 일이 없어요. 무게와 크기가 `Data/Doll/DMPocket_Default`의 숫자 안이면 들어가요. 칸에는 모양과 색으로 그린 그림이 나와요.

## 장식품

**새 장식품 (코드 없음)**

1. `Data/Cosmetics`의 비슷한 에셋을 복제하거나 Create → Dream Movers에서 장식품을 만들어요. 이름, 자리(`slot`), 모양(`shapes`)을 적어요.
2. 얻는 방법을 하나 이상 켜요. 섞어도 돼요.
   - `dream`: 어느 의뢰의 꿈에서(`quests`, 비우면 모든 꿈) 어떤 확률로
   - `trader`: 값과 상인이 싣고 올 확률
   - `challenge`: 도전 에셋. 무엇(`tally`)을 몇 번
3. `Resources/DMCosmetics`의 `cosmetics` **맨 끝**에 넣어요. 순서가 번호라서 중간에 끼우거나 빼면 친구와 서로 다른 것이 보여요. 파일 이름은 저장에 쓰이니 나중에 바꾸지 않아요.

한 꿈과 한 번 온 상인에게 최대 몇 개인지는 같은 에셋의 `mostInDream`, `mostAtTrader`예요.

**새 자리**: 자리 에셋을 만들어 `slots` 맨 끝에 넣어요(8개까지). 도감의 탭은 저절로 생겨요.

**새 도전 (코드)**: 세는 것만 다르면 `DMTally`에 새 번호로 더하고 `DMDreamTally`에서 세요. 세는 방식이 아주 다르면 `DMChallenge`를 물려받아요.

확인: `DMCollectionTests`, 프로젝트 점검(얻을 방법이 없거나 모양이 빈 장식품을 찾아요)

## 아틀라스 굽기: 작은 모델을 텍스처 한 장으로 (코드 없음)

Tripo로 만든 모델(장식, 소품, 골동품...)은 모델마다 1024 텍스처 3장을 써서, 수가 늘면 그래픽 메모리가 빠르게 늘어요. 그래서 같은 예산의 모델을 **아틀라스 묶음**(`DMAtlasGroup`) 하나에 모아 아틀라스 텍스처와 머티리얼 하나로 구워요. 원본은 건드리지 않아요. 캐릭터 테스트 장식 57종은 텍스처 171장(약 190MB)이 5장(약 33MB)이 됐어요(12/30, 압축 크기 계산값). 왜 만들었는지, 모든 설정과 점검 메시지는 [아틀라스 굽기 설명서](AtlasBake.md)에 있어요.

**새 모델 넣기**

1. 모델(FBX)과 텍스처(PNG·JPG)를 프로젝트에 넣어요.
2. 맞는 묶음 에셋의 `entries` **맨 끝**에 한 줄을 더해요. 이름, 모델, 색, 금속·매끈함, 노멀을 끼워요. 순서가 칸 번호라서 중간에 끼우지 않아요.
   - 캐릭터 테스트 장식(`_Sandbox/CharacterTest/Charms`)은 **Dream Movers → Sandbox → 아틀라스 묶음 채우기 (캐릭터 테스트 장식)**가 새 것만 맨 끝에 넣어 줘요.
3. **Dream Movers → 아틀라스 다시 굽기**를 눌러요(또는 묶음 에셋의 "굽기" 버튼). 텍스처, 메시, 머티리얼, 아이콘 사진을 다시 만들고 `prefabFolders`의 프리팹에 끼워요.

**빼기**: 그 줄의 `model`만 비우고 줄은 남겨요. 다른 모델의 칸이 그대로예요.

**새 묶음**: Create → Dream Movers → Art → Atlas Group (아틀라스 묶음). 칸 크기, 최대 크기, 삼각형 예산, 노멀 여부, 금속 텍스처 여부를 적어요. 칸이 다 차면 묶음을 하나 더 만들어요.

| 값 | 뜻 |
|---|---|
| `tileSize` | 모델 하나가 받는 칸 (256, 512 ...) |
| `largestAtlas` | 아틀라스 한 변의 최대. 모델이 적으면 더 작게, 절반만 차면 반 높이로 만들어요 |
| `mostTriangles` | 모델 하나의 삼각형 예산. 넘으면 점검이 알려 줘요 (캐릭터 테스트 장식: 앞·등 5,500, 부품 2,200) |
| `normals` | 노멀 아틀라스를 만들지. 작은 모델은 꺼도 돼요 |
| `metalMap` | 금속이 섞인 모델이면 켜요. 끄면 매끈함은 색 텍스처 알파에, 금속은 `metallic` 값 하나 |
| `iconPixels` | 상점·치장·도감 화면용 아이콘 사진 크기. 0이면 안 찍어요 |

빌더로 만드는 프리팹(캐릭터 테스트)은 빌더가 구운 메시를 저절로 써요. 다시 빌드해도 구운 모습이 남아요.

확인: 묶음 에셋 인스펙터의 칸 수·메모리 어림값, "점검" 버튼, 프로젝트 점검의 "아틀라스 묶음", EditMode 테스트 `AtlasBakeTests`. 배치: `-executeMethod DreamMovers.Editor.AtlasBaker.BakeAllBatch`

## 새 화면 (UI)

배치와 모양 기준은 [UI_Layout.md](UI_Layout.md)에 있어요. 크기와 여백 설정을 저절로 따라가게 하려면 이 규칙만 지켜요.

1. 글자 크기는 숫자로 적지 않고 `var(--dm-size-body)`처럼 써요. 글자와 함께 커져야 하는 너비 · 높이도 같아요. 표는 `Art/UI/Theme/UI_Sizes.uss`에 있어요. 표를 바꾸면 메뉴 **Dream Movers → 글자 크기 단계 다시 만들기**를 눌러요.
2. 글자가 들어가는 상자는 `height` 대신 `min-height`, 긴 글은 `white-space: normal`로 둬요.
3. 화면 가장자리에 붙는 것은 `dm-safe` 안에 넣어요. 화면 전체를 덮는 창은 바깥 요소에 `dm-safe-inside`를 붙여요.
4. 길어질 수 있는 내용은 `ScrollView`에 `dm-scroll`을 붙여 넣고, 닫기 단추는 그 밖에 둬요.
5. 크게 볼 때 자리가 모자라면 `.dm-compact`로 시작하는 규칙을 더해요 (화면과 글자를 곱해 120%부터 붙어요). 160%에서 화면은 1200 × 675 크기로 봐요.
6. 스크립트에서는 `DMScreenScale.Attach(document)` 한 줄이면 글꼴과 크기 설정이 다 붙어요. `Panel Settings`는 `UI_PanelSettings` 하나만 써요.
7. 색은 `UI_Palette.uss`의 이름으로 써요. 그래야 고대비가 먹어요.
8. 할 일의 종류를 보여 줄 때는 `new DMTaskIcon(종류)`를 써요. 새 종류를 만들면 `UI_Common.uss`의 `dm-task-icon--` 줄에 그림 하나만 더해요. 게시판 · 불러오기 · 꿈속 목록에 같이 나와요.
9. 물건 카드에 그림이나 줄을 더할 때는 `UI_Hud.uxml`의 `card` 안에 넣고 `DMItemCard`에서 채워요. 작은 수는 글 대신 `DMPips`(그림을 개수만큼)로 보여 줘요.

확인: `DMScreenScaleTests`, 프로젝트 점검(숫자로 적은 글자 크기와 22px보다 작은 글자를 찾아요). 빌드를 `-dmuishot=폴더 -dmuisize=160`(또는 `-dmtextsize=200`)으로 켜면 모든 화면을 찍고, 잘리거나 겹친 글자를 `[DMLayout] PROBLEM`으로 알려 줘요. 새 화면은 `DMUIShots`에도 한 줄 더해요.

## 몬스터

**있는 몬스터의 다른 버전 (코드 없음)**: 더 빠른 집사처럼 숫자만 다른 것

1. `Data/Monsters`에서 프로필(`DMMonster_…`)을 복제하고 숫자를 바꿔요. 눈·귀·기억도 다르게 하려면 그 에셋도 복제해서 바꿔 끼워요.
2. `Gameplay`에서 프리팹을 복제하고 `profile`에 새 프로필을 넣어요.
3. `Gameplay/NetworkPrefabs`에 새 프리팹을 넣어요.
4. 꿈 씬 `GameMode`의 `butlerPrefab`이나 `bellHorsePrefab`에 끼우면 그 몬스터 대신 나와요.

**몬스터 수첩의 글 바꾸기 (코드 없음)**: `Data/MonsterBook`의 `DMMonsterPage_…`에 있어요. 몬스터가 하는 일이 바뀌면 이 글도 함께 고쳐요. 얼마나 오래, 얼마나 가까이에서 보아야 "만난 것"인지는 `GameState` 프리팹의 `DMMonsterSighting`이에요. 공방의 수첩은 물건 하나(`MonsterBook`)라 씬에서 지우면 그것만 빠져요.

**배우는 몬스터 (코드 없음)**: `Data/Monsters/DMLearning_Default`에 수법마다 한 칸이 있어요. 몇 번 통하면 배우는지(`times`), 얼마나 달라지는지(`amount`), 그때 화면에 나오는 말(`words`)을 단계마다 적어요. `enabled`를 끄면 모두 꺼지고, 수법 하나만 끌 수도 있어요. `keepsToNextDream`을 켜면 다음 꿈에서도 기억해요. 배운 수법이 `forgetSeconds`초 동안 다시 안 통하면 한 단계 잊어요(0이면 안 잊어요). 배운 뒤에 몬스터가 걸치는 것은 `DMShowWhenLearned`를 붙인 물건이에요. 진짜 모델에도 그대로 붙이면 돼요. 새 수법(코드)은 `DMTrick` 맨 끝에 더하고, 통한 순간에 `DMLearning.Saw`를, 달라질 곳에서 `DMLearning.Amount`를 불러요.

**손맛 (코드 없음)**: 실이 뻗고 튕겨 돌아가는 시간과 출렁임은 `DMGrab_Default`의 `castSeconds`, `recoilSeconds`, `recoilWave`예요. 던지기 전에 물건을 당기는 거리는 `DMThrow_Default`의 `drawBack`, 새총 고무줄의 떨림과 당기는 소리는 `DMWeapon_ButtonSlingshot`의 `band…`과 `draw…`이에요. 집사가 눈치챌수록 촛불이 붉어지고 떨리는 정도는 집사 프로필의 `candleBlush`, `candleFlicker`예요. 보기만 떨리고 알아채는 규칙은 그대로예요. 규칙이 읽으면 안 되는 떨리는 빛을 새로 만들면 `DMSteadyLight`를 붙여요.

**목소리 흉내 (코드 없음)**: 흉내 내는 몬스터는 프리팹에 `DMMimicAbility`가 붙은 몬스터예요. 지금은 촛대 집사만 있어요. 얼마나 자주, 얼마나 떨어져서 말하는지는 `Data/Monsters/Abilities/DMAbility_ButlerMimic`, 얼마나 모으는지와 전체 스위치는 `Data/Rules/DMVoiceMemory_Default`, 솜에 눌린 듯한 정도와 언제부터 그런지는 `DMVoiceSettings_Default`의 `cotton…`이에요. 대답할 확률, 말한 뒤 서 있는 시간도 같은 파일(`DMAbility_ButlerMimic`)에 있어요. 말을 고르는 상황을 더하려면 `DMVoiceMoment`에 이름, `DMVoiceMoments`에 한 줄을 넣고 `Kinds`를 하나 올려요. 숨소리나 키보드를 말과 가려내는 것은 `DMVoiceMemory_Default`의 "말소리 골라내기"예요. `listensForWords`를 끄면 소리의 크기와 길이로만 골라요. 다른 방법으로 가려내려면 `IDMSpeechDetector`를 만들고 `DMVoiceKeeper`에서 바꿔 끼워요. 다른 몬스터에게 주려면 부품을 붙이고 그 두뇌의 평온한 순간에 `TrySpeak`를 불러요. 음성 대화를 쓰는 모두의 말을 모으고, 꿈이 끝나면 지워요. 파일로 저장하는 코드는 넣지 않아요.

**놓친 뒤 찾는 방법 바꾸기**: 집사는 정해진 자리를 도는 대신 "그사이 어디까지 갔을까"를 바닥 칸마다 짐작해서 찾아요(진짜 위치는 몰라요). 숫자는 `Data/Monsters/DMSearch_Butler`에 있어요.

- `lookAgainSeconds`: 찾다가 무언가 언뜻 보이면 멈춰서 바라보는 시간. 0이면 본체만체 지나가요. 집사가 눈치 없어 보이면 여기부터 보세요
- `guessSure`: 본 곳을 비었다고 믿는 빠르기. 크면 눈앞에 두고도 지나치고, 작으면 같은 곳을 오래 살펴요
- `maxSeconds`, `guessLooks`: 얼마나 오래, 몇 군데를 찾는지. 멀리 숨은 사람이 너무 잘 들키면 줄이세요
- `guessRadius`, `guessBehind`, `guessSpread`: 어디까지, 가던 쪽을 얼마나 더, 시간이 지나며 얼마나 넓게 의심하는지
- `guesses`를 끄면 예전처럼 `nextSpots`의 정해진 자리를 돌아요
- 짐작하는 곳은 `Monsters/DMWhereabouts`, 가고 멈추는 곳은 `Monsters/DMButlerSpots`. 게임을 `-dmshowsenses`로 켜면 씬 화면에 짐작이 기둥으로 보여요. 확인: `DMSearchTests`

**"?"가 떴을 때 숨을 틈 늘리고 줄이기**: 집사는 언뜻 본 것을 멈춰서 바라보는데, 그동안은 천천히 알아채요. 바라보는 시간은 `DMMonster_CandleButler`의 `stareSeconds`, 그동안 알아채는 빠르기는 `DMAwareness_Butler`의 `stareNotice`(1이면 봐주지 않음), 코앞이라 봐주지 않는 거리는 `stareNearMetres`예요. 확인: `DMSearchTests`

**집사가 여러 명 중 누구를 쫓는지 바꾸기**: `Data/Monsters/DMAwareness_Butler`의 "여러 명 중 누구를"이에요. 쫓던 인형보다 훨씬 가까운 인형이 뚜렷이 보이면 그쪽으로 바꿔요. `switchNearerShare`를 0으로 하면 한 번 정한 인형만 쫓고, `switchAfterSeconds`를 늘리면 덜 바꿔요. 코드는 `DMButler.SomeoneMuchNearer`.

**말이 집을 돌아다니는 방법 바꾸기 (코드 없음)**: 숫자는 `Data/Monsters/DMRoam_BellHorse`에 있어요. 말은 집 전체에 고르게 뿌린 곳들 가운데, 다녀온 지 오래되고 가깝고 앞쪽에 있는 곳을 골라 걸어가요. 인형이 어디 있는지는 쓰지 않아요.

- `speed`: 걷는 빠르기. `spacing`: 들를 곳의 간격. 작을수록 구석구석 다녀요
- `forgetSeconds`: 다녀온 곳에 다시 가고 싶어지기까지의 시간. `nearMetres`를 키우면 먼 방도 자주 골라요. `choices`가 1이면 길이 뻔해져요
- `stopChance`, `stopSeconds`: 멈춰서 귀 기울이는 확률과 시간
- `checksFaintSounds`: 작은 소리를 들은 뒤 걸어가서 살펴볼지
- `DMMonster_BellHorse`의 `roam`을 비우면 예전처럼 한자리를 지켜요. `bumpMetres`는 이만큼 안으로 부딪히면 놀라는 거리예요. 0이면 부딪혀도 몰라요
- 다른 몬스터도 `DMRoaming`을 쓰면 똑같이 돌아다닐 수 있어요. 코드는 `Monsters/DMRoaming`, 확인: `DMRoamingTests`

**말이 작은 소리에 달려오는 빠르기 바꾸기**: 작은 소리는 난 자리마다 의심으로 쌓이고(가까울수록 많이), 시간이 지나면 식어요. 가득 차면 큰 소리처럼 달려와요. 숫자는 `Data/Monsters/DMHearing_BellHorse`에 있어요.

- `faintNear`, `faintFar`: 바로 옆에서, 겨우 들리는 곳에서 한 번 났을 때 쌓이는 의심
- `rules`의 `strength`: 소리 종류마다의 배율. 발소리는 자주 나서 0.6이에요. 크게 하면 걷는 사람에게 더 빨리 달려와요
- `forgetSeconds`: 다 식기까지 걸리는 시간. `samePlaceMetres`: 이보다 멀리서 난 소리는 따로 세요
- 쌓는 계산은 `Monsters/DMSoundMemory`. 확인: `DMSenseNumbersTests`, `DMSearchTests`

**눈과 귀의 숫자 바꾸면서 보기 (코드 없음)**: 유니티 메뉴 **Dream Movers > 감지 지도**를 열어 두고 `DMSight_…`, `DMHearing_…`, `DMAwareness_…`, `DMExposure_Doll`의 숫자를 바꾸면, 몇 초 만에 들키고 어디까지 들리는지가 바로 색으로 바뀌어요. 게임과 같은 계산을 쓰니 그림과 게임이 어긋나지 않아요. 벽과 가림은 없는 것으로 치고, 위아래 각도도 빼고 그려요.

**판 기록 보고 숫자 조절하기 (코드 없음)**: 방장이 한 판을 끝내면 그 컴퓨터의 `RunLogs` 폴더에 두 가지가 적혀요. `runs.csv`에는 판마다 한 줄, `run_날짜.csv`에는 그 판에서 있었던 일이 시간과 자리까지 적혀요. 유니티 메뉴 **Dream Movers > 판 기록 보기**에서 목표와 비교하고, 판 앞의 "맵"을 누르면 어디서 들키고 잡혔는지 보여요. 이름은 적지 않고 어디로도 보내지 않아요. 켜고 끄기는 `Data/Rules/DMRoundSettings_Default`의 "판 기록"이고, 지금은 개발용 빌드와 에디터에서만 적어요. 목표 숫자는 `RunLogGoal`, 적는 곳은 `DMRunRecorder` 하나예요. 새로 적을 일은 `DMRunEvent`에 더하고 `DMRunRecorder`에서만 적어요(다른 코드는 기록이 있는 줄 몰라요). 자동 점검은 `-dmrunlog=폴더`를 줄 때만 적어요.

**능력 바꾸기 (코드 없음)**: `Data/Monsters/Abilities`의 `DMAbility_…` 하나에 예고 · 실행 · 빈틈 · 쉬는 시간, 소리, 몸짓이 다 있어요. 복제해서 다른 몬스터 프리팹의 능력 부품에 끼워도 돼요.

**걸음새 바꾸기 (코드 없음)**: `Data/Monsters`의 `DMGait_…`에 한 걸음의 길이, 다리 벌림, 들썩임, 숙임, 숨이 있어요. 발소리도 한 걸음의 길이에 맞춰 나요. 말의 목이 돌아가는 각도와 빠르기는 `DMMonster_BellHorse`의 "목"이에요. 모두 보이는 모습이고, 몬스터의 빠르기와 감지는 바뀌지 않아요.

**몬스터 소리 바꾸기 (코드 없음)**: 상태가 바뀔 때 나는 소리(알아챔, 의심, 포기)는 몬스터 프리팹의 `DMMonsterSounds`에, 능력의 소리는 `DMAbility_…`에 있어요. 쫓길 때 커지는 음악의 거리와 빠르기는 `Resources/DMSoundList`의 `tension` 칸이고, 음악 자체는 `DMSound_MusicChase`예요.

**잡힌 까닭 알려 주기**: 잡힌 사람과 친구에게 보이는 말과 도움말은 `DMCaughtWords` 한 곳에 있어요. 새 까닭은 `DMCaughtWhy` 맨 끝에 더하고 `DMCaughtWords`의 두 표에 한 줄씩 적어요. 새 몬스터는 `WhyCaught`에서 어느 까닭인지 돌려주면 돼요(안 적으면 "너무 가까이 갔다").

**새 능력 (코드)**: `DMAbilitySettings`(이 능력만의 숫자)와 `DMMonsterAbility`(`Execute` 하나면 돼요. 예고 중에 할 일은 `WindUp`, 끝나는 때는 `IsDone`)를 물려받아요. 예고 → 실행 → 빈틈 → 쉬는 시간, 친구 화면에 보내기, 소리, 맞으면 끊기는 것은 저절로 돼요. `DMBellAbility`가 가장 짧아요. 움직임은 개발 빌드를 `-dmmonstershot=폴더`로 켜서 프레임마다 볼 수 있어요. `GameDataBuilder`에 숫자, `GameplayPrefabBuilder`의 `WithAbility`에 한 줄을 더해요.

**완전히 새로운 몬스터 (코드)**

1. `DMMonsterProfile`을 물려받아 이 몬스터만의 숫자를 담는 클래스를 만들어요 (`DMBellHorseProfile`이 가장 짧아요).
2. `DMMonster`를 물려받아 행동을 만들어요 (`DMBellHorse`를 따라 해요).
   - `BuildBody`: 임시 모양. 다리로 쓸 조각은 `AddLeg`로 넘기면 저절로 걸어요(프리팹에 `DMMonsterGait`, 프로필에 걸음새 에셋). `DisplayName`, `Radius`, `Height`: 이름과 크기.
   - `ServerThink`: 매번 무엇을 할지. 방장에서만 실행돼요.
   - `OnHeard`: 들었을 때. 눈과 귀는 프로필에 에셋을 넣으면 저절로 달려요.
   - 능력: 잡기(`DMCatchAbility`) · 손종(`DMBellAbility`) · 돌진(`DMChargeAbility`)을 프리팹에 붙이고 숫자 에셋을 끼워요. 행동 코드는 언제 쓸지만 불러요.
   - `OnHurt`: 맞았을 때 어떻게 할지. 프리팹에 `DMMonsterHealth`와 `DMMonsterHurtLook`을 붙이고 체력 에셋(`DMHealth_…`)을 넣어야 물리칠 수 있어요.
3. 나오게 하기: `DMLevelFiller`의 `Prefabs`와 `DMMonsterFiller`의 `Spawn`, `DMGameMode`의 프리팹 칸, `DMQuestData`의 켜고 끄는 칸(`butler`, `bellHorse` 옆)에 하나씩 더해요.
4. 도구: `GameDataBuilder`에 프로필, `GameplayPrefabBuilder.Build`에 프리팹 한 줄. 그다음 메뉴 **Build Gameplay Prefabs**를 누르면 프리팹이 생기고 목록에도 들어가요.
5. 소리: 새 순간이면 `DMSoundCue`에 새 번호로 더하고(있는 번호는 바꾸지 않아요) `DMSoundList`에 짝을 지어요.
6. 수첩: `Data/MonsterBook`의 한 쪽(`DMMonsterPage`)을 복제해 프리팹과 글을 넣고 `Resources/DMMonsterPages` 맨 끝에 더해요. 이름과 사진은 프리팹에서 저절로 나와요. 빠뜨리면 프로젝트 점검이 알려 줘요.
7. 점검: 새로 만든 비면 안 되는 칸을 `Scripts/Editor/Check/SceneCheck`의 표에 한 줄 더해요.

확인: `DMMonsterTests`, `DMSenseTests`, `DMGameplayTests`. 새 몬스터가 하는 일마다 테스트를 하나씩 더하고, 둘이 할 때는 두 프로세스 점검(`-dmnettest`)으로 봐요.

## 들기 손맛

규칙(드는 힘, 끊어지는 거리)과 느낌(실 모양, 소리, 시야)은 따로 있어요. 느낌만 바꿀 때는 아래 숫자만 만져요.

- 실 모양: `Data/Doll/DMGrab_Default`의 "모양". 색, 굵기, 처지는 정도, 떨리는 폭. 그리는 것은 `DMThread` 하나예요.
- 부딪혔을 때: 같은 에셋의 "부딪혔을 때". 든 물건이 어디에 박으면 실이 출렁이고, 금이 가면 번쩍인다. 세기는 "금이 가는 세기"에 견준 값이라, 크게 출렁이면 깨질 뻔한 것이다. `joltSeconds`를 0으로 두면 없어진다. 알리는 곳은 `Parts/DMImpactSensor`, 그리는 곳은 `DMThread`. 화면 흔들림이나 진동은 넣지 않는다(🙋 진동은 잡혔을 때와 깨졌을 때만).
- 들고 걷는 빠르기: `Data/Doll/DMGrab_Default`의 `walkByLoad` 곡선. 가로가 한 사람이 지는 무게, 세로가 빠르기. 늘 1로 두면 꺼진다. 화면의 "걸음 %"와 발소리도 이 값을 따라간다.
- 소리 자막: 소리 에셋(`Data/Sounds/DMSound_…`)의 `caption`에 말을 적으면 나온다. 비우면 안 나온다. `captionDanger`는 붉은 글자. 남아 있는 시간과 줄 수는 `GameState` 프리팹의 `DMSoundCaptions`. 플레이어가 설정 > 접근성에서 켠다(처음엔 꺼짐).
- 벽 너머의 소리: `Resources/DMSoundList`의 `behindWalls`. 먹먹한 정도(`cutoff`)와 크기(`volume`), `enabled`를 끄면 벽이 없는 것처럼 들린다. 목소리는 `DMVoiceSettings_Default`의 "벽"에 따로 있다. 벽인지 보는 곳은 `Sound/DMEars` 하나. 몬스터가 듣는 것(`DMHearingSettings`)과는 상관없다.
- 누르고 있지 않기: 달리기와 웅크리기는 `Doll/DMLatchedMoves`(게임패드도 같은 것), 잡기는 `Doll/DMLatchedGrab`. 시야각의 끝 값은 `Resources/DMScreen`.
- 가리키기: `Data/Doll/DMPoint_Default`. 거리, 떠 있는 시간, 다시 할 수 있을 때까지, 소리. `enabled`를 끄면 없어진다. 표시에 나오는 이름은 `Pointing/DMPointed.NameOf`, 모양은 `UI_Friends.uss`의 `.point`.
- 친구 구하기: `Data/Rules/DMRescue_Default`. 잡힌 친구의 솜뭉치 표시, 솜뭉치를 들었을 때의 오르골 표시를 따로 끌 수 있다. 오르골은 첫 납품을 할 때까지(`showUntilFirstDelivery`)와 탈출이 열린 직후(`wayOutSeconds`)에도 보인다. 언제 보일지는 `Rescue/DMMusicBoxGuide` 하나가 정한다. 가까우면 숨기는 거리와 "혼자 남았다!"가 떠 있는 시간(0이면 끔)도 여기서 바꾼다.
- 방 이름: `Data/Rules/DMRoomNames_Default`. `room`에는 맵 생성기에 적힌 테마 이름(테마가 없는 방은 방 이름)을, `displayName`에는 화면에 보일 이름을 적는다. 목록에 없는 곳은 이름이 없다. `seconds`가 0이면 화면에 뜨지 않는다. 확인: `DMPlacesTests`.
- 던지기: `Data/Doll/DMThrow_Default`. 가장 빠른 속도, 온 힘(무게로 나눔), 가장 세질 때까지의 시간, 점선, 소리. `enabled`를 끄면 던지기가 없어진다. 못 던지는 물건은 `DMValuable.CanThrow`를 false로 한다(손수레, 도구). 하는 일은 `Throwing/DMThrow` 하나.
- 소리가 나는 때: 인형 프리팹의 `DMDollSounds`. 무겁다고 치는 무게, 삐걱거리기 시작하는 때와 간격.
- 숨기: 서랍장에 들어가고 나올 때 시야가 따라가며 돌아서는 시간은 카메라의 `DMViewCamera`에 있는 `hideSeconds`. 0이면 바로 옮긴다. 규칙(숨은 순간, 소리가 퍼지는 거리)은 그대로다. 하는 일은 `Hiding/DMHidingView` 하나.
- 시야가 내려앉는 깊이: 카메라의 `DMViewCamera`. "화면 움직임 줄이기"를 켜면 언제나 0이에요.

- 점프 여유(`Data/Doll/DMDoll_Default`의 `jumpEarlySeconds`, `jumpLateSeconds`): 착지 직전에 누르거나 발판 끝을 막 벗어나 눌러도 점프가 돼요. 0이면 꺼져요. 확인: `DMDollMoverTests`.
- 부딪힘: 소리의 크기와 무거운 소리가 나는 무게는 `Data/Parts/DMNoise_Antique`, 금이 갈 때 떨어지는 조각은 `Data/Parts/DMShard_Antique`의 "금이 갈 때". 플레이어가 듣는 소리만 바뀌고, 몬스터가 듣는 거리(`radius`)는 규칙이라 따로 있어요.

- 얼룩이 흐려지는 정도: `DMCleaningSettings`의 `faintest`. 거의 다 지운 얼룩도 이만큼은 보여요.
- 납품 · 잡힘 · 되살아남 · 다 지운 얼룩 · 헹군 대걸레에 날리는 조각: `Data/Rules/DMMomentLooks_Default`. 모양은 깨진 조각(Shard), 솜(Puff), 빛나는 조각(Spark) 가운데 골라요. 새 순간은 `DMMoment`에 한 줄, 에셋에 한 칸, 그 일이 일어나는 곳에서 `DMRoundEffects.Moment` 한 줄이에요.
- 납품한 물건이 오르골로 들어가는 모양과, 놓으면 납품될 때 바닥의 빛: 같은 에셋의 "납품"(시간, 떠오르는 높이, 도는 바퀴 수, 바닥 색). 시간을 0으로 두면 전처럼 바로 사라져요.

확인: `DMGrabFeelTests`, `DMDollMoverTests`, `DMRulesTests`.

## 마이크와 목소리 보내기

숫자는 모두 `Resources/DMMic`에 있어요.

- 잡음: `quietBelow`보다 작은 소리는 보내지 않아요. 팬 소리가 들리면 올리고, 작은 말이 끊기면 내려요. 웅웅거림은 `lowCut`.
- 말하기 키: 떼고 나서 더 보내는 시간은 `tailSeconds`, 마이크를 켜 두는 시간은 `keepOpenSeconds`.
- 또렷함과 인터넷: `sharpness`와 `bitrate`. 처음 값이면 말하는 한 사람이 1초에 24킬로비트쯤 써요. 말하지 않으면 보내지 않아요.
- 설정의 막대: `barFull`, `barFall`. 내 목소리를 들려줄 때의 소리는 `heardWith`(친구가 듣는 것과 같은 에셋).
- Steam의 음성으로 돌아가려면 `useSteam`을 켜요. 그러면 마이크는 Steam 설정에서만 고를 수 있어요. `sharpness`와 `useSteam`은 같은 방의 모두가 같아야 해서 플레이어 설정이 아니에요.

갈아 끼우는 곳은 `Voice/DMVoiceBackends` 하나예요.

| 바꾸고 싶은 것 | 새로 만들 부품 | 지금 쓰는 것 |
|---|---|---|
| 압축 | `IDMVoiceCodec` | `DMOpusCodec` (Concentus. `Assets/ThirdParty/Concentus`, 저작권 문구는 크레딧에 있음) |
| 소리가 들어오는 곳 | `IDMMicSource` | `DMUnityMic`(진짜 마이크), `DMToneMic`(점검용) |
| 전부 | `IDMVoiceBackend` | `DMMicVoiceBackend`, `DMSteamVoiceBackend` |

테스트와 자동 점검은 진짜 마이크를 켜지 않아요(`DMMicrophones.MayRecord`). 확인: `DMMicrophoneTests`, 두 명 점검은 `-dmnettest -dmfakevoice`.

## 몸짓

몸짓 하나는 `Data/Emotes`의 에셋 하나(`DMEmote`)이고, 바퀴에 놓이는 순서는 `DMEmoteSet_Default`에 있어요. 코드는 고치지 않아요.

몸짓하는 동안 카메라가 뒤로 물러나 내 모습이 보여요. 거리, 시간, 벽에서 떨어지는 거리는 `DMEmoteSet_Default`의 "내 몸짓 보기"에 있고, 거리를 0으로 하면 1인칭 그대로예요.

- 바꾸기: `DMEmote_1`부터 `DMEmote_8`까지 중 하나를 열어 이름, 그림, 길이, 되풀이, 움직임을 고쳐요. 움직임은 몸의 어느 곳을 어느 쪽으로 얼마나 움직일지 적은 줄과 곡선이에요.
- 순서 바꾸기 · 빼기: `DMEmoteSet_Default`의 목록에서 옮기거나 빼요. 8칸보다 적어도 돼요.
- 키 바꾸기: 처음 키는 T이고 `DMControls`의 `Emote`에 있어요. 플레이어는 설정에서 바꿔요.

확인: `DMAbilityTests.EmotesArePickedOnTheWheel`, 빌드를 `-dmuishot=폴더`로 켜면 나오는 `10o_emotes`

## 빠른 말 (코드 없음)

`Data/Talk/DMPhraseSet_Default`의 `phrases`에 적어요. 맨 위부터 시계 방향이고, 비워 둔 칸은 고를 수 없어요. 떠 있는 시간, 다시 말할 수 있을 때까지의 시간, 소리도 여기서 바꿔요. 모두 비우면 빠른 말이 없어져요. 말을 바꾼 뒤에는 메뉴 Dream Movers > 글 모으기를 눌러요.

바퀴에 새로운 종류를 더하려면 `IDMWheelPage`를 만들어 `DMWheel.pages`에 넣어요.

확인: `DMQuickTalkTests`, 빌드를 `-dmuishot=폴더`로 켜면 나오는 `10v_talk_wheel`, `10w_said`

## 사진 찍기 (코드 없음)

`Resources/DMPhoto`에서 바꿔요: 멀어질 수 있는 거리, 빠르기, 당길 수 있는 정도, 저장하는 크기(2면 화면의 두 배). `on`을 끄면 일시정지 화면에서 사라져요. 사진은 저장 파일 옆의 `Photos` 폴더에 들어가요.

확인: `DMPhotoTests`, 빌드를 `-dmuishot=폴더`로 켜면 나오는 `11a_photo`와 `photos` 폴더

## 혼자 하기의 시작 장소 (코드 없음)

혼자 하기는 대기실을 건너뛰고 바로 공방에서 시작한다(🤖 임시, 기획서의 순서는 대기실 → 공방). `Resources/DMRoomFlow`의 `soloSkipsWaitingRoom`을 끄면 대기실에서 시작한다. 친구와 하는 방은 이 스위치와 상관없이 언제나 대기실에서 시작한다.

확인: `DMWorkshopSlotsTests`(켜든 끄든 통과), 빌드를 `-dmplaythrough=폴더`로 켜면 나오는 첫 화면

## 조작과 게임패드

동작 하나에 키보드 키와 게임패드 버튼이 하나씩 있고, 둘 다 `DMControls.Build` 한 곳에 적혀 있어요. 거기에 넣으면 설정의 키 바꾸기 목록과 화면의 키 안내에 저절로 나와요.

- 새 동작: `Build`에서 만들고 `Rebindables`에 이름을 넣어요. 패드 버튼 하나에 동작 둘을 넣지 않아요(`DMPadTests`가 봐요).
- 화면에 키 적기: UXML의 글에 `{back}`, `{before}`, `{next}`나 `{Interact}` 같은 동작 이름을 적어요. 코드에서는 `DMControls.KeyName(동작)`이에요.
- 막대의 빠르기 · 휘는 정도, 조준 도움의 세기: `Resources/DMPad` 에셋이에요.
- 진동의 세기 · 길이 · 닿는 거리: 역시 `Resources/DMPad`예요. 잡혔을 때와 가까이에서 깨졌을 때만 떨어요(🙋 12/26). 떨 일을 더하려면 `DMPadRumble`에 함수 하나를 더하고 그 일이 화면에 보이는 곳에서 불러요.
- 버튼 그림: `Art/UI/UI_PadGlyphs.png`를 고치고(흰 곳이 칠해지고 검은 곳은 뚫려요) 메뉴 **Dream Movers > 게임패드 버튼 그림 다시 만들기**를 눌러요. 차례를 바꾸면 `DMPadGlyphs.Names`도 맞춰요. 글 안에 `<sprite>`는 쓰지 않아요: Unity 6000.3에서는 그 뒤로 다른 글자들이 색 바뀜을 따라가지 못해요. 지금 그림은 `ArtSource/UI/draw_pad_glyphs.py`가 그렸어요.

확인: `DMPadTests`, 빌드를 `-dmuishot=폴더`로 켜면 가짜 게임패드로 메뉴 · 공방 · 꿈을 한 번씩 해 봐요(`DMPadCheck`).

## 결과 화면의 이름

꿈이 끝나면 한 사람이 이름을 하나씩 받아요. 이름 하나는 `Data/Titles`의 에셋 하나(`DMTitle`)예요. **지금 든 말은 임시**라서 마음껏 바꿔도 돼요.

**말 바꾸기 (코드 없음)**: 에셋의 `displayName`이 이름(15자까지), `note`가 아래의 작은 글이에요. `note`의 `{0}` 자리에 숫자가 들어가요.

**새 이름 (코드 없음)**: 에셋을 복제해서 `deed`(무엇을 가장 많이 했을 때)와 `least`(적어도 얼마나)를 고르고 `DMTitleSet_Default`에 넣어요. 위에 있는 이름부터 나눠 줘요. 어느 것도 가장 많이 하지 않은 사람은 `deed`가 "없음"인 이름을 받아요. "없음" 이름은 네 개 이상 두어야 서로 겹치지 않아요.

**새로 세는 것 (코드)**: `DMDeed` 맨 끝에 더하고, 그 일이 일어나는 곳(방장 쪽)에서 `DMDeeds.Add(누구, 무엇)` 한 줄을 불러요. 걷기처럼 계속 일어나는 일은 `DMDeedWatch`에서 세요.

확인: `DMDreamNotesTests`

## 그래픽 품질

설정의 낮음 · 보통 · 높음은 프로젝트 설정의 Quality 단계(`Low`, `Medium`, `High`)이고, 그리는 숫자는 단계마다 `Settings`의 `PC_Low_RPAsset`, `PC_Medium_RPAsset`, `PC_RPAsset`에 있어요.

- 숫자 바꾸기: 그 에셋의 그림자 거리, MSAA(가장자리 다듬기), Render Scale(그리는 크기)을 고쳐요.
- 단계 더하기: Quality에 단계를 만들고 `DMGraphicsQuality`에 이름과 한글을 한 줄 더해요. 저장은 이름으로 해서 가운데에 끼워 넣어도 돼요.
- 렌더러는 보통과 높음이 `PC_Renderer`, 낮음이 `PC_Low_Renderer`를 써요. 둘의 차이는 구석 그늘(SSAO)을 끈 것 하나예요. **새 효과는 두 곳에 다 더해요.** 낮음에서 무거우면 더한 뒤 꺼 둬요.
- 밝기와 뒤에 있을 때의 프레임: 끝 값은 `Resources/DMScreen`의 `darkest`, `brightest`, `framesInBackground`예요. 하는 일은 `Display/DMPictureBrightness`와 `Display/DMFramePace`에 하나씩 있어요. 밝기가 100%면 화면에 아무것도 더하지 않아요.

## 글과 언어

플레이어가 읽는 글은 모두 표 하나(`Resources/DMTexts.csv`)를 거쳐요. 지금은 한국어만 있고, 번역은 나중에 표의 칸을 채우면 돼요. **한국어 글이 그대로 찾는 말(키)이라서** 코드와 데이터에는 평소처럼 한국어를 적어요.

**글을 새로 쓸 때**

| 어디에 | 어떻게 |
|---|---|
| 코드, 화면에 보일 때 | `DMText.Of("닫기")`, 숫자나 이름이 들어가면 `DMText.With($"금 {cracks}/{most}")` |
| 코드, 다른 사람에게 보내거나 저장할 때 | `DMText.Key("…")`, 값이 있으면 `DMText.Pack($"…")`. 받은 쪽이 보여 줄 때 `DMText.Of(받은 글)` (서로 언어가 다를 수 있어요) |
| 데이터 에셋의 이름과 설명 | 그냥 적어요. 새 칸을 화면에 보여 주는 코드만 `DMText.Of(data.displayName)` |
| 화면 배치(UXML), 공방 안내판 | 그냥 적어요. 목록에 넣는 조각은 `DMScreenTexts.Make(layout)`으로 만들어요 |

메뉴 **Dream Movers → 글 모으기**를 누르면 새 글이 표에 한 줄로 들어가요 (빌드할 때 저절로 돼요). 있던 번역은 지워지지 않아요. 글을 고쳐 쓰면 옛 번역은 표 맨 아래에 `(안 쓰임)`으로 남으니 새 줄로 옮겨 적어요.

**언어를 넣을 때**

1. `Resources/DMLanguages`의 목록에 한 줄: 칸 이름(`en`), 보이는 이름(`English`). 영어는 이미 있어요.
2. 글 모으기를 누르면 표에 그 칸이 생겨요. 엑셀이나 구글 시트로 채우고 **CSV UTF-8**로 저장해요. `{0}` `{back}` 같은 자리는 그대로 두고, 순서는 바꿔도 돼요.
3. 지금 글꼴에 없는 글자를 쓰는 언어(일본어 등)는 목록의 `body`에 보통 글꼴을 넣고, `UI_Fonts.uss`에 `.dm-lang-ja { --dm-font-title: url(…); }`를 더해요.
4. 다 채웠으면 `ready`를 켜요. 두 언어부터 설정에 "언어" 쪽이 나와요. 고른 언어는 게임을 껐다 켜면 바뀌어요.

확인: `DMTextTests`, 프로젝트 점검(표를 거치지 않는 글, 예전 표, `{ }`가 다른 번역, 켜 둔 언어의 빈 칸을 찾아요). 빌드를 `-dmlanguage=test -dmuishot=폴더`로 켜면 모든 글이 영어만 한 길이의 가짜 말로 나오고, 한글로 남은 글과 넘치는 글을 `[DMLayout] PROBLEM`으로 알려 줘요. 준비 중인 언어는 `-dmlanguage=en`으로 봐요.

## 저장 파일

저장하는 것은 모두 `Scripts/Runtime/Saving`의 `DMSafeFile`을 거친다. 새로 저장할 것이 생기면 `DMSave`를 물려받는 클래스를 만들고 `DMSafeFile.Load` · `Write`를 부른다.

1. **칸을 더할 때**: 그냥 더한다. 옛 파일에서는 기본값이 된다.
2. **칸의 뜻이 바뀔 때**: `NewestVersion`을 하나 올리고, `UpgradeFrom(옛 번호)`에 옛 값을 새 값으로 바꾸는 한 단계를 적는다. 단계는 지우지 않는다.
3. 쓰는 도중 꺼져도 파일이 반만 남지 않는다. 바로 전 파일은 `.previous`로 남아 있고, 읽을 수 없는 파일은 `.날짜.bak`으로 치워 둔 뒤 바로 전 것을 쓰며 플레이어에게 알린다.
4. 더 새 게임에서 만든 파일은 읽지 않고 치워 둔다.

공방은 세 곳까지 따로 저장된다. 몇 곳인지와 파일 이름은 `Workshop/DMWorkshopSlots`, 고르는 화면은 `UI_Workshops.uxml`과 `Menu/DMWorkshopPicker`에 있다. 첫 번째 공방은 예전부터 쓰던 파일 이름 그대로라 하던 공방이 이어진다. "비우기"는 파일을 지우지 않고 `.날짜.bak`으로 치워 둔다. 공방마다 달라야 하는 것은 `DMWorkshopSave`에, 플레이어의 것은 `DMCollectionSave`에 넣는다.

떠나기 전에 세는 초는 `DMWorkshopRules_Default`의 `departSeconds`다(0이면 바로 떠난다). 세는 규칙은 `Workshop/DMDeparture`, 보이는 것은 `DMDepartureView`와 `UI_Departure.uxml`, 친구들이 가고 싶은 의뢰는 `DMQuestWishes`에 있다.

## 불러오는 화면의 도움말

`Scripts/Runtime/Menu/DMLoadingTips.cs`의 `HowTo`에 한 줄을 더한다. 규칙을 없애거나 바꾸면 여기 말도 함께 고친다. 몬스터 이야기는 `DMCaughtWords`의 도움말을 그대로 쓴다.

## 의뢰 고르기와 출발

- 의뢰 게시판은 **고르기만** 하고(`DMQuestChoice`), 출발은 출동 장치의 문(`DMDreamGate`)에서 한다. 떠나기 전에 세는 초는 `DMDeparture`가 맡는다. 셋은 서로 다른 부품이라 하나씩 바꿀 수 있다.
- 출발하는 곳을 옮기거나 더하려면 `DMInteractable`이 있는 자리에 `DMDreamGate`를 붙인다. `sign`에 글자를 끼우면 고른 의뢰가 거기에 보인다.

확인: `DMQuestWishTests`.

## 공방 안내판

`WorkshopSceneBuilder.AddSigns`에 한 줄을 더하고 메뉴 Dream Movers > Build Workshop Scene을 누른다. 판의 크기는 글자 수에 맞춰진다.

## 공방 장난감 (코드 없음)

`Data/Toys/DMToys_Default`의 목록에 골동품과 같은 에셋(메뉴 Create > Dream Movers > Valuable)을 한 줄 더한다. 자리는 네 칸이라, 더 놓으려면 `WorkshopToys`에서 자리를 늘린다. 튀는 정도, 돌아오는 시간, 세어 주는 거리도 이 에셋에서 바꾼다. `enabled`를 끄면 장난감이 나오지 않고, 장면의 `Toys` 오브젝트를 지우면 바구니까지 빠진다.

## 공방 자수 벽 (코드 없음)

꿈에 성공할 때마다 의뢰 게시판 위의 벽에 작은 자수 조각이 하나 붙는다. 공방 저장에 남고, 방에 있는 모두에게 같은 벽이 보인다.

1. **새 조각 그리기**: 메뉴 Create > Dream Movers > Workshop > Patch(자수 조각). `picture`에 열한 글자씩 열한 줄을 적는다. `.`은 빈 곳, `#`은 첫째 실, `o`는 둘째 실이다. 크기가 틀리면 프로젝트 검사가 알려 준다.
2. **의뢰에 붙이기**: 의뢰 에셋(`Data/Workshop/DMQuest_…`)의 `patch`에 넣는다. 비우면 기본 조각(별)이 붙는다.
3. **테두리 실 색**은 꿈의 세기 에셋(`Data/Strength`)의 `patchSeam`이다.
4. **칸 수, 수놓는 시간, 끄기**는 `Data/Patchwork/DMPatchwork_Default`다. `on`을 끄면 벽이 사라지고, 붙은 조각은 저장에 남는다. 칸 수를 바꾸면 메뉴 Dream Movers > Build Workshop Scene을 눌러 벽의 비율을 맞춘다.

벽 위의 문장과 놓는 자리는 `Editor/WorkshopQuilt`, 장면에서는 `Patchwork` 오브젝트 하나다. 그림을 그리는 코드는 `Patchwork/DMPatchPainter`, 벽은 `DMPatchworkWall`이다. 확인: `DMPatchworkTests`.

## 갖추면 달라지는 공방 (코드 없음)

시설을 창고의 골동품으로 갖출 때 얼마로 치는지는 `DMWorkshopRules_Default`의 `goodsWorth`에서 바꾼다(0이면 끔). 무엇부터 쓰는지는 `Scripts/Runtime/Workshop/DMGoodsForWork.cs` 한 곳에서 정한다.

단계마다 드는 돈은 `Data/Workshop/DMFacility_…`의 `cost`다. 시설 값, 의뢰 보수, 골동품 값을 바꾼 뒤에는 메뉴 **Dream Movers > 공방 성장 속도 재기**를 누른다. 게임의 장부 코드로 네 가지 팀이 400번씩 해 본 것으로 치고, 몇 번째 꿈에 무엇을 갖추는지 Console에 적는다. 너무 빠르거나 늦으면 프로젝트 점검도 알려 준다. 팀마다 몇 개를 가져오고 얼마나 성공하는지, 몇 번이 알맞은지는 `Editor/Growth/GrowthCrew` 위쪽 표에 있다. 이 숫자는 짐작이라서, 판 기록이 쌓이면 실제에 맞춘다.

장면의 `Growth` 아래에 단계마다 오브젝트가 하나씩 있다(부품 `DMShowWithLevel`). 보여 줄 모델을 그 밑에 넣기만 하면 그 단계에 나타난다. 새 단계는 오브젝트를 하나 복사해 시설과 단계를 고른다. 장면을 다시 만들 때도 남기려면 `Editor/WorkshopGrowth`에도 적는다.

## 새 꿈 맵 추가하기

의뢰마다 다른 곳으로 갈 수 있다. 의뢰는 **꿈의 맵**(`DMDreamMap`) 에셋만 알고, 그 에셋은 씬 이름만 안다. 씬에는 **꿈의 바닥**(`DMDreamGround`) 부품이 하나 있고, 골동품 · 얼룩 · 도구 · 서랍장 · 몬스터를 놓는 코드(`Filling`)는 이 바닥에게 자리만 묻는다. 그래서 바닥만 갈아 끼우면 나머지는 그대로다.

| 바닥 부품 | 언제 |
|---|---|
| `DMGroundFromGenerator` | 맵 생성기가 판마다 새로 만드는 집. 지금의 저택 |
| `DMGroundByHand` | 손으로 만든 건물이나 야외. 자리는 씬에 표시로 놓는다 |

### 손으로 만든 맵 (코드 없음)

1. 메뉴 **Dream Movers → New Dream Map Scene (새 꿈 맵)**. 입구, 시작 자리, 오르골, 화면, 네트워크가 다 든 씬이 만들어진다. 입구는 한가운데의 10×10m이고 몬스터가 들어오지 않는다. 시작한 사람들은 +Z를 본다.
2. **Ground (꿈의 바닥)** 아래에 바닥과 벽을 만든다. 지형(Terrain)도 여기에 넣는다. 콜라이더가 있어야 걸을 수 있다. 임시 `Floor`는 지워도 된다.
3. Ground 아래에 빈 오브젝트를 놓고 `DMSpotMarker`를 붙여 자리를 표시한다. 복제(Ctrl+D)하면 빠르다.

   | 종류 | 놓이는 것 | 몇 개 |
   |---|---|---|
   | `Item` | 골동품, 얼룩, 떨어진 도구. 매번 섞인다 | 20개 이상 (저택은 40개쯤) |
   | `HideSmall`, `HideLarge` | 한 명, 두 명 서랍장. 앞쪽이 +Z | 마음대로 |
   | `Guard` | 말이 시작하는 자리. 그다음은 걸을 수 있는 모든 곳을 스스로 돌아다닌다 | 하나 |
   | `Patrol` | 집사가 도는 자리. 목록 순서대로 돌고 첫 자리에서 시작한다 | 네 개쯤 |

4. 방 이름을 보이고 싶은 곳에는 `DMRoomArea`를 놓고, `DMRoomNames_Default`에 있는 방 이름(`room`)을 적는다. 골동품의 `homeRoom`, 소리가 퍼지는 정도도 이 이름을 따른다. 없어도 된다.
5. Ground의 `NavMeshSurface`에서 **Bake**를 누른다. 바닥이나 벽을 고치면 다시 누른다.
6. 지도 기계에 나올 그림을 굽는다 (위의 "새 맵에 지도 붙이기").
7. `Data/Maps`에서 우클릭 → Create → Dream Movers → **Dream Map (꿈의 맵)**, `scene`에 씬 파일 이름을 적는다.
8. 메뉴 **Dream Movers → 프로젝트 점검**. 빠진 자리, 굽지 않은 바닥, 빌드 설정에 없는 씬을 알려 준다. 씬은 File → Build Profiles의 씬 목록에 넣는다.
9. 의뢰 에셋의 `map`에 7번 에셋을 끌어다 넣는다.

### 맵 생성기로 만드는 다른 집

`ProcGen` 씬을 복제해서 생성기의 방 틀, 테마, 방 수를 바꾸고 위의 7~9번을 한다. 표시를 놓거나 바닥을 구울 필요가 없다.

### 새로운 방식의 바닥

`DMDreamGround`를 이어받아 자리(`SpotsFor`), 집사의 길(`ButlerRound`), 방(`RoomAt`), 걸을 준비가 됐는지(`IsNavigationReady`), 세우기(`Build`)를 쓴다. 다른 코드는 고치지 않는다.

### 아직 없는 것

- 걸어가면서 이어 불러오는 아주 넓은 오픈월드. 한 씬이 한 번에 다 열린다.
- 회전목마, 어두운 방, 시계 방, 벽 낙서는 생성된 집에만 놓인다. 손으로 만든 맵에는 씬에 직접 놓는다.

확인: `DMHandMapTests`(의뢰가 시험 맵으로 가서 할 일을 끝내고 돌아오는 한 판). 빌드로 다른 맵에서 한 판을 시켜 보려면 `-dmplaythrough=폴더 -dmdream=씬이름`. 본보기는 `Scenes/HandMadeTest`이고 의뢰 게시판에는 없다.

## 꿈속 방의 규칙

방마다 하는 일이 다르다. 모두 `Data/Rules/DMRoundSettings_Default`에서 연결하고, 칸을 비우면 그 규칙만 꺼진다.

| 방 | 하는 일 | 고치는 곳 |
|---|---|---|
| 회전목마 홀 | 도는 말이 밀어낸다 | `carousel` → `Data/Rooms/DMCarousel_Default` (빠르기, 수, 크기) |
| 성물 예배실 | 어두워서 눈에 덜 띈다 | `darkRoom` → `Data/Rooms/DMDarkRoom_Default` (촛불의 수, 밝기) |
| 시계 서재 | 시계가 울리는 동안 소리가 묻힌다 | `clockRoom` → `Data/Rooms/DMClockRoom_Default` (간격, 길이, 묻히는 정도) |
| 여러 방의 벽 | 꿈마다 다른 짧은 낙서가 남아 있다. 모두의 화면에서 같은 자리에 같은 말이다 | `wallWords` → `Data/Rooms/DMWallWords_Default` (문구, 한 꿈에 보이는 수, 크기, 높이, 색. 수가 0이면 없다) |
| 유리 진열실 | 부딪히는 소리가 멀리 퍼진다 | `DMRoomNames_Default`의 `bumpNoise` |
| 다락 침실 | 집사가 순찰하다 들른다 | `butlerVisitsAttic` |

- **방의 특징 한 줄 (코드 없음)**: `Data/Rules/DMRoomNames_Default`의 `note`. 규칙을 바꾸면 이 말도 함께 고친다. 현관 말고 비어 있는 방이 있으면 `DMPlacesTests`가 알려 준다.
- **규칙을 다른 방으로 옮기기 (코드 없음)**: 그 에셋의 `room`에 다른 방 이름을 적는다. 이름은 `DMRoomNames_Default`에 있는 `room`과 같다.
- **테마의 가구 (코드 없음)**: `ProcGen` 씬의 생성기 → Themes → 테마 → Props. `Module`에는 방 틀(`RoomSmall`, `RoomLarge`)을 적고, 자리와 크기는 cm다. 문 앞, 한가운데, 물건이 놓이는 자리는 비워 둔다. 씬을 새로 만들어도 남게 하려면 `ProcGenSceneBuilder`의 `ThemeProps`에도 같은 줄을 적는다.
- **책상의 높이와 테이블보 (코드 없음)**: `ProcGen` 씬의 생성기 → **Desk** 하나가 모든 방의 책상 모양이다. `Clearance`는 상판 아래 높이, `ClothBottom`은 테이블보가 끝나는 높이(cm). 웅크린 인형은 60이다. 방마다의 자리와 크기는 그 방 틀의 `Desks`에 있다.
- **낮은 가구 밑**: 웅크린 인형은 앞이 낮으면 계단 오르듯 몸을 들지 않는다(`DMDollMover`). 그래서 60cm보다 조금만 높아도 들어간다. 확인: `DMLowPlacesTests`.
- **골동품이 어울리는 방 (코드 없음)**: 골동품 에셋의 `homeRoom`. 그 방에 놓일 확률은 `homeRoomChance`다. 0이면 어디에나 놓인다.
- **새 규칙 만들기**: `Places/DMClockRoom`과 `DMClockRoomSettings`를 본보기로 삼는다. `DMRoundSettings`에 칸을 하나 만들고, `DMLevelSync.PutThingsIn`에 한 줄을 더한다. 모든 컴퓨터가 제 맵에 스스로 놓고 서버 시계로 맞추므로 네트워크로 보낼 것이 없다. 벽에 거는 것은 `DMWallSpots.Find`가 자리를 찾아 준다.

가구나 규칙을 바꾼 뒤에는 아래 "맵 검사"를 돌린다. 확인: `DMPlacesTests`.

## 맵 검사

맵 조각이나 놓는 물건을 바꾸면 빌드로 돌려 본다. 끼이거나 막힌 곳이 있으면 `FAIL`과 씨앗 번호가 적힌다.

`DreamMovers.exe -batchmode -nographics -dmendure=DMQuest_DeepManor -dmendurerounds=12 -dmendureseconds=0 -dmendureseed=1 -logFile map.log`
