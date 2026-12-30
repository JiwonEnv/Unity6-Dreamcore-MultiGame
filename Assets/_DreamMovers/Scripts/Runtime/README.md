# 게임 코드 (Scripts/Runtime)

게임이 실행되는 동안 쓰는 코드예요. **숫자를 바꾸는 것이라면 여기가 아니라 [Data](../../Data/README.md)** 를 열어 주세요.
새 골동품·몬스터·장비·의뢰를 만드는 순서는 [새로 만들기](../../../../Docs/AddingContent.md)에 있어요.

## 폴더

| 폴더 | 하는 일 | 처음 열 파일 |
|---|---|---|
| (바로 아래) | 인형, 거미줄, 몬스터, 판의 진행, 방, 메뉴 | 아래 표 |
| `Grab` | 실로 잡기: 잡아도 되는지(`DMGrabReach`), 당기는 힘(`DMThreadPull`), 돌리기(`DMHeldTurn`), 손잡이로 쥐는 긴 도구(`DMToolGrip`), 실의 모습(`DMThread`), 숫자(`DMGrabSettings`) | `DMGrab` |
| `Doll` | 인형의 조작, 걷기와 뛰기, 발소리, 모양과 옷, 몬스터 눈에 보이는 몸 부위, 숫자 | `DMDollSettings` |
| `Monsters` | 몬스터의 눈·귀·기억·수색, 집사의 몸·고개·의심·옷장 열기·긴장 조절 | `DMPerception` |
| `Parts` | 오브젝트에 붙이는 부품 (깨짐, 소음, 가격표…). [부품 설명서](Parts/README.md) | `DMBreakable` |
| `Emotes` | 몸짓: 하나하나의 움직임, 인형에게 시키기 | `DMDollEmote` |
| `Talk` | 빠른 말: 보내기, 머리 위와 왼쪽 아래에 보여 주기 | `DMQuickTalk` |
| `Wheel` | 몸짓과 빠른 말을 고르는 바퀴. 새 바퀴는 `IDMWheelPage` 하나 | `DMWheel` |
| `Spectate` | 잡힌 동안 친구 화면 보기와 그 아래 막대 | `DMSpectator` |
| `Rules` | 탈출 지점, 안전한 방, 혼자 할 때 일시정지와 한 번 다시 일어나기 | `DMEscapePoint` |
| `Learning` | 배우는 몬스터: 되풀이된 수법을 방장이 세고, 배우면 모두에게 알린다. 수법을 쓰는 곳이 `Saw`, 달라지는 곳이 `Amount`를 부른다 | `DMLearning` |
| `Defeat` | 몬스터의 체력: 맞기, 비틀거림, 사라짐과 그 모양. 어떤 방법으로 물리치든 여기로 온다 | `DMMonsterHealth` |
| `Weapons` | 손에 드는 무기와 숫자. 휘두르기(`DMMeleeWeapon`)는 날이 실제로 지나간 자리를, 쏘기(`DMRangedWeapon`)는 날아가는 단추(`DMWeaponShot`)를 본다 | `DMWeapon` |
| `HandTools` | 손에 남는 도구. 집기, 들고 있기, 바닥에 놓이기는 `DMHandTool`이, 하는 일(휘두르기, 쏘기, 달래기)은 옆에 붙인 부품 `DMToolWork` 하나가 한다 | `DMHandTool`, `DMToolWork` |
| `Purify` | 겁먹은 물건과 달래는 도구, 깨졌을 때 터지는 겁 | `DMFear` |
| `Ground` | 꿈의 바닥: 생성기로 만든 집과 손으로 만든 곳. 놓을 자리, 집사의 길, 방을 알려 준다. 의뢰가 고르는 맵은 `DMDreamMap` | `DMDreamGround` |
| `Filling` | 꿈의 바닥을 채우기: 종류마다 놓는 부품 하나. 무엇을 어떤 순서로 놓는지는 `DMLevelFiller` | `DMAntiqueFiller` |
| `Tasks` | 꿈마다 뽑는 할 일: 나르기, 청소, 정화, 퇴치 | `DMObjectiveSet` |
| `Cleaning` | 얼룩, 대걸레, 양동이 | `DMStainField` |
| `Patchwork` | 공방 벽에 붙는 자수 조각 | `DMPatchworkWall` |
| `Workshop` | 공방: 돈, 의뢰, 시설, 저장. `Equipment`는 장비 | `DMWorkshop` |
| `Shop` | 골동품상 화면과 값 매기기 | `DMMerchantView` |
| `Session` | 방에 누구를 받을지(문지기), 통신 켜기, 접속이 안 될 때 하는 말, 방에 있는 사람 명단 | `DMJoinRules` |
| `Menu` | 메뉴의 조각: 팝업, 로딩 화면, 일시정지 화면, 방 만들기 칸, 마우스 | `DMRoomQuestions` |
| `Friends` | 핑, 참가자 목록, 나갔거나 내보낸 사람 기억 | `DMConnectionWatch` |
| `Steam` | Steam 연결, 로비, 초대 | `DMSteam` |
| `Voice` | 음성 채팅 | `DMVoiceChat` |
| `Sound` | 소리 내기, 음악, 발소리 | `DMSounds` |
| `Antiques` | 골동품 도감: 지금까지 가져온 골동품, 사진, 화면 | `DMAntiqueBook` |
| `Collection` | 장식품 도감: 목록, 얻는 방법, 사람마다의 저장, 거울 화면 | `DMCollection` |
| `Titles` | 결과 화면의 이름: 꿈에서 한 일 세기(`DMDeeds`), 한 사람에 하나씩 나누기(`DMTitlePicker`) | `DMTitles` |
| `MonsterBook` | 몬스터 수첩: 만난 몬스터 적기, 사람마다의 저장, 공방의 수첩 화면 | `DMMonsterBook` |
| `Wardrobe` | 옷, 모자, 이름표, 탈의실 | `DMWardrobeData` |
| `UI` | 꿈속 화면의 조각 (가격표, 할 일). `Hotbar`는 가운데 아래의 주머니와 장비 칸, `Tool`은 조준점 둘레의 고리, `Card`는 물건 카드, `Keys`는 키 안내 | `DMHudView` |
| `Quirks` | 골동품의 버릇: 뽑기, 들고 있을 때 하는 일, 모습 | `DMQuirky` |
| `Favors` | 의뢰에 붙는 특별 부탁: 뽑기, 지켰는지 보기 | `DMFavors` |
| `Strength` | 방장이 고르는 꿈의 세기(몬스터의 빠르기, 알아채기, 보수) | `DMStrength` |
| `Weather` | 꿈의 날씨: 뽑기, 모습, 바뀌는 숫자 | `DMDreamWeather` |
| `Pointing` | 친구에게 가리키기: 누르기, 무엇인지 찾기, 화면의 표시 | `DMPointer` |
| `Rescue` | 잡힌 친구 구하기: 솜뭉치와 오르골의 표시, 혼자 남았을 때의 안내 | `DMRescueMarks` |
| `Places` | 꿈속 방: 어느 방인지 찾기, 이름과 특징 보여 주기, 방마다 다른 규칙(회전목마, 어두운 방, 울리는 시계), 골동품이 어울리는 방 | `DMPlaces` |
| `Photo` | 사진 찍기: 멈춤 화면에서 카메라를 움직이고 UI 없이 저장 | `DMPhotoView` |
| `Throwing` | 잡은 물건을 누른 만큼 세게 던지기 | `DMThrow` |
| `Pocket` | 인형의 주머니: 도구와 작은 골동품을 넣고 꺼내기 | `DMPocket` |
| `Environment` | 하늘과 시간대 | `DMSkyWorld` |

## 무엇을 고치려면 어디를 여나

| 고치고 싶은 것 | 파일 |
|---|---|
| 인형의 숨기, 잡히기, 순간 이동 | `DMDoll` |
| 어느 단추가 무슨 일을 하는지 | `Doll/DMDollActions` |
| 인형의 걷기와 점프 / 발소리 / 모양과 옷 | `Doll/DMDollMover` / `DMDollFootsteps` / `DMDollBody` |
| 키보드와 마우스 읽기 / 키와 버튼 목록 | `Doll/DMDollControls` / `DMControls` |
| 한 번 눌러 켜고 끄기: 달리기 · 웅크리기 / 잡기 | `Doll/DMLatchedMoves` / `Doll/DMLatchedGrab` |
| 게임패드: 달리기 · 웅크리기 · 칸 옮기기 / 막대로 보기 / 조준 도움 (숫자는 `Resources/DMPad`) | `Pad/DMPadMoves` / `Doll/DMLookInput` / `Pad/DMAimHelp` |
| 게임패드 진동: 잡혔을 때, 가까이에서 깨졌을 때 (숫자는 `Resources/DMPad`) | `Pad/DMPadRumble` |
| 플레이어가 읽는 글과 언어 (넣는 법은 `Docs/AddingContent.md`의 "글과 언어") | `Texts/DMText`, 표는 `Resources/DMTexts.csv`, 언어 목록은 `Resources/DMLanguages` |
| 지금 쓰는 장치가 무엇인지 / 글 속의 키를 버튼 그림으로 | `Pad/DMLastInput` / `Pad/DMKeyText`, `DMPadGlyphs` |
| 메뉴에서 화살표와 게임패드로 고르기 / 키 바꾸기 목록 | `Menu/DMMenuFocus`, `DMMenuKeys` / `Menu/DMKeyList` |
| 잡힌 동안 누구의 화면을 보는지 / 아래 막대의 모양 | `Spectate/DMSpectator` / `Spectate/DMSpectateBar` |
| 몸짓이 언제 멈추는지 / 바퀴에서 고르기 (몸짓 자체는 `Data/Emotes`) | `Emotes/DMDollEmote` / `Wheel/DMWheel` |
| 결과 화면의 이름: 무엇을 세는지 / 누가 받는지 (말은 `Data/Titles`) | `Titles/DMDeed`, `DMDeedWatch` / `DMTitlePicker` |
| 언제 몬스터를 만난 것으로 치는지 / 수첩 화면 (글은 `Data/MonsterBook`) | `MonsterBook/DMMonsterSighting` / `DMMonsterStand` |
| 내 몸짓을 볼 때 카메라가 서는 곳 (거리와 시간은 `DMEmoteSet_Default`) | `Emotes/DMEmoteView` |
| 혼자일 때 다시 일어나기 (횟수와 초는 `DMRoundSettings`) | `Rules/DMSoloGetUp` |
| 실로 잡고 들고 돌리기 | `Grab/DMGrab` |
| 든 물건을 돌려 둔 채로 유지하기 | `Grab/DMHeldTurn` |
| 대걸레를 쥐는 자세와 바닥을 따라가는 것 | `Grab/DMToolGrip` (숫자는 `Data/Doll/DMToolGrip_Mop`) |
| 꿈의 날씨: 언제 무엇이 나오는지 / 빛 · 안개 · 중력을 바꾸고 되돌리기 / 규칙이 물어보는 곳 | `Weather/DMDreamWeatherSet` / `DMWeatherSky` / `DMWeather` |
| 특별 부탁: 무엇을 지키는지 / 지켰는지 보기 / 화면의 한 줄 | `Favors/DMFavorRule` / `DMFavors` / `UI/DMFavorLine` |
| 소리 자막 | 말은 소리 에셋의 `caption`, 화면은 `Sound/Captions/DMSoundCaptions` |
| 가리키기 표시 | `Pointing/DMPointer`(누르기), `DMPointed`(이름), `DMPointMark`(화면), 숫자는 `DMPointSettings` |
| 잡힌 친구 · 오르골의 표시, "혼자 남았다!" | `Rescue/DMRescueMarks`(표시), `DMLastStanding`(혼자인지), 오르골 표시가 언제 보이는지는 `DMMusicBoxGuide`, 켜고 끄기와 숫자는 `DMRescueSettings`. 표시의 모양과 자리는 `UI/DMSpotMark` |
| 보고 있거나 든 물건의 키 안내 말 | `UI/Keys/DMHandKeys` (그리는 것은 `DMKeyHints`) |
| 첫 꿈 전에 장비 선반을 알려 주는 표시 | `Workshop/DMOldToolsGuide`, 켜고 끄기는 `DMWorkshopRules.pointsToOldTools` |
| 시설을 갖추면 공방에 생기는 것 | `Workshop/DMShowWithLevel` (놓는 곳은 `Editor/WorkshopGrowth`) |
| 공방의 실뭉치: 놓기 / 제자리로 돌아오기 / 바구니에 들어갔는지 / 가장 멀리 넣은 기록 | `Toys/DMToyShelf` / `DMToy` / `DMToyBasket` / `DMTossBoard`(안내판은 `DMTossSign`), 숫자는 `DMToySettings` |
| 성공한 꿈마다 벽에 붙는 자수 조각: 붙이는 규칙 / 벽 / 그림 | `Workshop/DMWorkshopBook.SewOn` / `Patchwork/DMPatchworkWall` / `DMPatchPainter`, 조각은 `DMPatchMotif`, 숫자는 `DMPatchworkSettings` |
| 잡은 물건 던지기 | `Throwing/DMThrow`, 숫자는 `DMThrowSettings` |
| 주머니에 넣고 꺼내기 / 주머니 칸의 그림 | `Pocket/DMPocket` / `UI/Hotbar/DMHotbarSlot`, `DMItemGlyph` |
| 모든 몬스터가 함께 쓰는 것 (걷기, 잡기, 상태) | `DMMonster` |
| 집사가 지금 무엇을 할지 고르기 / 순찰 / 추격 | `DMButler` / `Monsters/DMButlerPatrol` / `Monsters/DMButlerChase` |
| 집사의 고개와 몸 돌리기 / 언제 쉬고 어디로 가는지 | `Monsters/DMButlerGaze` / `Monsters/DMButlerDirector` |
| 말이 집을 돌아다니며 다음 갈 곳 고르기 | `Monsters/DMRoaming` (숫자 `DMRoamSettings`) |
| 집사의 의심과 확인 / 찾는 자리 돌기 / 옷장 열기 / 모양과 촛불 | `Monsters/DMButlerSuspicion` / `DMButlerSpots` / `DMButlerWardrobe` / `DMButlerBody` |
| 종 달린 말이 지금 무엇을 할지 고르기 / 편안할 때 돌아다니고 멈춰 듣기 | `DMBellHorse` / `Monsters/DMBellHorseWander` |
| 판의 시작과 끝, 인형 소환 | `DMGameMode` |
| 할 일을 뽑는 방법 / 하나하나의 조건 / 얼마나 했는지 재기 | `Tasks/DMObjectiveSet` / `DMCarryObjective`, `DMCleanObjective`, `DMDefeatObjective` / `DMDreamTasks` |
| 생성된 맵에 무엇을 어떤 순서로 놓는지 | `DMLevelFiller` |
| 골동품 / 도구 / 얼룩 / 몬스터 / 장식품을 실제로 놓기 | `Filling/DMAntiqueFiller` / `DMToolFiller` / `DMStainFiller` / `DMMonsterFiller` / `DMCosmeticFiller` |
| 바닥의 빈 곳 찾기 / 맵 밖으로 떨어진 것 되돌리기 | `Filling/DMFloorRoom` / `DMPlacedThings` |
| 모두에게 맞추는 판의 상태 (할 일, 점수) | `DMGameState` |
| 대기실 → 공방 → 꿈으로 옮겨 가기 / 혼자일 때 대기실을 건너뛸지 | `DMRoomFlow` / `Session/DMRoomFlowSettings` (`Resources/DMRoomFlow`) |
| 방 만들기, 참가, 나가기 | `DMSession` |
| 들여보내기, 내보내기 / Steam이나 주소로 통신 켜기 | `Session/DMDoorkeeper` / `Session/DMNetworkStart` |
| 어느 메뉴 화면이 뜨는지, Esc | `DMOutGameUI` |
| 팝업이 묻는 말 / 접속이 안 될 때 하는 말 | `Menu/DMRoomQuestions` / `Session/DMConnectionMessages` |
| 로딩 화면의 말과 도움말 | `Menu/DMLoadingView` |
| 설정 화면 / 저장되는 설정 | `DMSettingsScreen` / `DMSettings` |
| 조준점, 안내 말, 몬스터 신호 | `DMHud` |
| 화면 크기 · 글자 크기 · 여백 · 고대비를 모든 화면에 / 고를 수 있는 범위 | `UI/Scale/DMScreenScale` / `Resources/DMScreen` |
| 방금 일어난 일 알리기 (납품, 금, 깨짐, 잡힌 친구) / 소식 줄 / 떠오르는 숫자 | `UI/DMHudMoments` / `UI/DMHudNews` / `UI/DMFloatingNotes` |

## 지키는 것

- 파일 하나에 클래스 하나, 이름은 `DM`으로 시작해요.
- **판정은 방장만** 해요 (`IsServer`). 참가자는 부탁(`Rpc`)만 하고 결과를 받아요.
- 바꿀 만한 숫자는 코드에 쓰지 않고 에셋(ScriptableObject)에 둬요. 설명(`Tooltip`)은 한국어로 달아요.
- 한 파일이 두 가지 일을 하기 시작하면 나눠요. 나눌 때는 움직임을 바꾸지 않고, 테스트가 그대로 통과하는지 봐요.
- `UI/DMGlyphWarmup`은 게임이 켜질 때 쓰는 글자를 조금씩 미리 만들어요. 처음 나오는 한글을 놀이 중에 만들면 화면이 멈칫하기 때문이에요. 글자 목록은 빌드할 때 `GlyphListBuilder`가 저절로 다시 써요.
- 자동 점검은 `Checks`에 있어요. 실행할 때 옵션을 줄 때만 움직여요. 큰 점검은 폴더 하나씩이고, 시작하는 클래스는 순서만 정하고 할 일은 부분(`…Part`를 물려받는 클래스)이 해요.
  - `Checks/Crew`: 네 명이 한 판. 모이기 `DMCrewGathering`, 방장 `DMCrewHost`(구하기 `DMCrewRescue` · 화면 `DMCrewLooks` · 할 일 `DMCrewTasks` · 나가기 `DMCrewLeaving`), 참가자 `DMCrewClient`
  - `Checks/Playthrough`: 혼자 처음부터 끝까지. 공방 `DMPlaythroughWorkshop`, 한 판 `DMPlaythroughRound`, 도구로 하는 일 `DMPlaythroughFight`, 가져간 장비 `DMPlaythroughGear`
  - `Checks/Pictures`: 모든 화면 찍기. 새 화면이나 안내를 만들면 `DMUIShotMenu` · `DMUIShotWorkshop` · `DMUIShotDream` · `DMUIShotResults` 가운데 맞는 곳에 한 장을 더해요
  - `Checks/Endurance`: 오래 돌리기. 혼자 여러 꿈 `DMEndurance`, 여럿이 아무 때나 드나들기 `DMComeAndGo`, 아무 단추나 눌러 보는 인형 `DMFoolingAbout`. 새 조작을 만들면 `DMFoolingAbout`에 한 줄을 더해요
  - `DMNetSmokeTest`(두 명 접속), `Checks/DMLayoutCheck`(잘리거나 겹친 글자 찾기)
