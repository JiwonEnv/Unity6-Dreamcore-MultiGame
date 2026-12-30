# 자동 테스트 (Scripts/Tests)

**Window → General → Test Runner → PlayMode**에서 실행해요. 무엇을 고쳤는지에 따라 먼저 돌릴 것이에요.

| 고친 것 | 돌릴 테스트 |
|---|---|
| 인형, 거미줄, 판의 진행, 맵 채우기 | `DMGameplayTests`, `DMRulesTests` |
| 몬스터의 행동 | `DMMonsterTests`, `DMSenseTests` |
| 몬스터의 숫자 (`Data/Monsters`) | `DMSightTableTests` (들키는 시간을 표로 보여 줘요) |
| 방, 메뉴, 설정 | `DMOutGameTests`, `DMFriendsTests` |
| 결과 화면의 이름, 몬스터 수첩 | `DMDreamNotesTests` |
| 글, 언어, 번역 표 | `DMTextTests` |
| 꿈의 바닥, 새 꿈 맵 | `DMHandMapTests`, `DMPlacesTests` |
| 공방, 의뢰, 저장 | `DMWorkshopTests` |
| 장비 / 골동품상 / 청소 / 소리 | `DMEquipmentTests` / `DMMerchantTests` / `DMCleaningTests` / `DMSoundTests` |
| 장식 모델 굽기 (`DMDecorAtlas`) | **EditMode** 탭의 `DecorBakeTests` (Tests/Editor) |

- 합치기 전에는 전부 돌려요 (5분쯤).
- 두 사람이 있어야 보이는 것은 두 프로세스 점검(`-dmnettest`)으로 봐요. 실행 방법은 저장소 [README](../../../../README.md)에 있어요.
- 숫자를 일부러 바꿨는데 테스트가 막으면, 테스트가 적어 둔 바라는 범위도 함께 바꿔요.
