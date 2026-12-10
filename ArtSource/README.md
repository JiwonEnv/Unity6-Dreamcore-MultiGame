# ArtSource

게임에 직접 쓰이지 않는 아트 원본(포토샵 등)을 두는 곳입니다.
`Assets/` 밖에 있어서 Unity가 임포트하지 않습니다.

| 폴더 | 내용 |
| --- | --- |
| `ConceptArt/` | 컨셉아트 원본 `.psd` (필요하면 미리보기용 `.png`도 함께) |
| `Reference/` | 레퍼런스 보드 `.pur` (PureRef) |
| `Blender/` | Blender 원본 `.blend` |
| `UIConcepts/` | AI(코덱스)로 만든 UI · 로고 시안 이미지와 프롬프트 · 검토 메모 |

- `.psd` / `.pur` / `.blend` / `.png` / `.jpg` 는 `.gitattributes` 설정에 따라 Git LFS로 올라갑니다.
- 게임에 들어갈 텍스처로 내보낸 결과물은 `Assets/_DreamMovers/Art/` 쪽에 둡니다.
