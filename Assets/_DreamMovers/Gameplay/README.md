# 네트워크 프리팹 (Gameplay)

게임 중에 모두의 화면에 함께 나타나는 것들이에요. 모양은 대부분 코드가 만드는 임시 도형이라, 프리팹에는 부품과 데이터 연결만 있어요.

| 프리팹 | 무엇 | 숫자는 |
|---|---|---|
| `DollPlayer` | 인형 | `Data/Doll` |
| `GameState` | 판의 상태, 공방, 음성, 친구 화면 | `Data/Rules`, `Data/Workshop` |
| `Valuable` | 골동품 (이름·무게는 나올 때 정해짐) | `Data/Valuables` |
| `CottonBall` | 잡힌 인형이 남긴 솜뭉치 | |
| `HidingSpot` | 서랍장 | 프리팹 안 |
| `CandleButler`, `BellHorse` | 촛대 집사, 종 달린 말 | `Data/Monsters` |
| `Cart`, `Decoy` | 손수레, 미끼 오르골 | `Data/Workshop`의 `DMEffect_…` |
| `Mop`, `Bucket`, `BucketSpawned`, `StainField`, `StainMarker`, `StainSpawnPoint` | 청소 도구와 얼룩 | `Data/Cleaning` |

- **`NetworkPrefabs`** 는 게임 중에 소환할 수 있는 프리팹의 목록이에요. 새 네트워크 프리팹은 꼭 여기에 넣어요. 빠지면 소환할 때 오류가 나고, **프로젝트 점검**이 알려 줘요.
- 프리팹의 `NetworkObject`는 지우지 마세요.
