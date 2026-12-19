# 06 · 플레이어 인형 최종 시안 모음 (2026-12-19)

01~05에 흩어진 최종본을 한곳에 복사해 모은 폴더. 원본과 프롬프트 기록은 원래 폴더에 그대로 있음.

| 파일 | 내용 | 원본 |
|---|---|---|
| `00_lineup` | 5종 라인업 | `05_MouseEar_BackSeam/12_lineup_5` |
| `00_front_compare` | 정면 5종 비교 | `05_MouseEar_BackSeam/00_compare_5` |
| `01_fox_front` · `01_fox_tpose` | 여우 | `03_Knit_TPose/01_fox_knit` · `06_tpose_fox` |
| `02_bear_front` · `02_bear_tpose` | 곰 | `03_Knit_TPose/02_bear_knit` · `07_tpose_bear` |
| `03_rabbit_front` · `03_rabbit_tpose` | 토끼 | `04_FiveEars_Modular/03_rabbit_knit_v2` · `05_MouseEar_BackSeam/08_tpose_rabbit` |
| `04_monkey_front` · `04_monkey_tpose` | 원숭이 | `03_Knit_TPose/04_monkey_knit` · `09_tpose_monkey` |
| `05_mouse_front` · `05_mouse_tpose` | 쥐 | `05_MouseEar_BackSeam/05_mouse_knit` · `11_tpose_mouse` |
| `06_base_front` · `06_base_tpose` | 귀 없는 베이스 | `03_Knit_TPose/00_base_knit` · `05_MouseEar_BackSeam/10_tpose_base` |
| `07_body_tpose` | 공통 맨몸 | `04_FiveEars_Modular/14_tpose_body` |
| `08_outfit_tpose` | 옷만 | `05_MouseEar_BackSeam/15_tpose_outfit` |
| `09_ear_parts` | 귀 파츠 5쌍 | `05_MouseEar_BackSeam/13_modular_parts` |

## 네 면 낱장 (`FourViews/`)

T포즈 정면 · 우측 · 좌측 · 후면을 한 장씩 나눈 것. `FourViews/<번호_이름>/<번호_이름>_front · right · left · back.png`

| 폴더 | 내용 |
|---|---|
| `01_fox` ~ `05_mouse` | 여우 · 곰 · 토끼 · 원숭이 · 쥐 |
| `06_base` | 귀 없는 베이스 |
| `07_body` | 공통 맨몸 |
| `08_outfit` | 옷만 |

- **좌우는 인형 기준**: `left` = 인형의 왼쪽 면(보라색 헝겊이 있는 쪽, 그림에서 얼굴이 왼쪽을 봄), `right` = 인형의 오른쪽 면(얼굴이 오른쪽을 봄).
- 모두 1024×1024, 흰 배경. 한 세트 안에서 키와 발 위치가 같음.
- 정면 · 좌측 · 후면은 위의 T포즈 삼면도에서 잘라낸 것. 우측은 좌측을 뒤집은 뒤 좌우가 다른 부분(헝겊 · 꿰맨 자국)을 고쳐 만든 것. 쥐 좌측은 귀의 꿰맨 자국을 더함.
- 몸 색은 공통 맨몸 색으로 통일. 그래서 삼면도 시트와 몸 색이 조금 다름.
- `00_contact_*` 는 네 면을 나란히 붙인 확인용.
