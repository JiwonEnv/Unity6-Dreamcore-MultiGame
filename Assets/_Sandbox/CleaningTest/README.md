# 청소 샌드박스

- **CleaningTest**: 대걸레, 양동이, 골동품과 고정·무작위 얼룩이 있는 10m 방. 청소 임무는 80%, 제한 시간은 600초입니다.
- **CleaningPlayground**: 직접 꾸미는 빈 방. 빌더를 다시 실행해도 기존 씬을 보존합니다. 스폰 지점은 처음에 없습니다. 무작위 얼룩을 없애려면 설정의 기본 개수도 0으로 바꾸세요.
- **CleaningCompare_Quad / CleaningCompare_Decal**: 같은 지형과 얼룩을 두 그리기 방식으로 비교합니다. `CamOverview`, `CamCorners`, `CamAngle`은 카메라 위치와 방향의 기준점입니다.

`Assets/_DreamMovers/Gameplay`의 StainField, Mop, Bucket, StainMarker, StainSpawnPoint 프리팹을 씬에 놓을 수 있습니다. Marker의 위쪽 방향이 표면 법선이며 종류와 지름을 지정합니다. SpawnPoint는 StainField의 자식으로 놓고 아래쪽을 표면으로 향하게 합니다. 스폰 지점이 부족해도 필드는 영역 안에서 무작위로 표면을 찾습니다.

`Assets/_DreamMovers/Data/Cleaning`의 설정 SO에서 그리기 방식, 재질, 얼룩 종류, 개수와 청소 규칙을 조절합니다. 얼룩 종류 SO는 색, 크기, 내구도와 도구를 정합니다. 기존 SO와 재질은 빌더가 덮어쓰지 않습니다.

Unity 메뉴 **Dream Movers > Sandbox > Build Cleaning Test (청소 테스트)** 또는 배치 `-executeMethod DreamMovers.Editor.CleaningTestBuilder.Build`로 생성합니다. Playground를 제외한 세 씬과 프리팹은 다시 만들어지므로 직접 고친 내용은 별도 씬에 보관하세요. 렌더러에 없는 Decal 기능을 추가하고 네 씬을 Build Settings에 등록합니다.