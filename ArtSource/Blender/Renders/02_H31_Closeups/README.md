# 02 · Tripo H3.1 클로즈업 (클레이 렌더)

- 날짜: 2026-12-19
- 모델: Tripo H3.1 여우 인형, 삼각형 1,991,058개 (메시 1개)
- 원본: `ArtSource/Blender/Fluff Busters_Cha.blend`의 `H3.1` 컬렉션 (수정하지 않음)
- 스크립트: `../01_H35_Closeups/render_closeups.py`를 그대로 사용. 재질 · 렌즈 · 조명 · 샘플 수가 H3.5와 같음
- 방향과 크기: H3.5와 같은 방향(-Y)이고 높이 차이는 약 0.1%라 구도를 따로 고치지 않음
- 렌더: Blender 5.1.1 Cycles, 128 샘플 + 노이즈 제거, 1600x1600, RTX 3070 Ti (OptiX)

| 파일 | 내용 | 렌더 시간 |
|---|---|---|
| 00_full_front | 전신 앞 | 6.3초 |
| 01_full_side | 전신 옆 | 4.8초 |
| 02_full_back | 전신 뒤 | 4.9초 |
| 03_full_34 | 전신 반측면 | 5.1초 |
| 10_eyes_buttons | 단추 눈 | 8.8초 |
| 11_ear_hood_seam | 귀 · 후드 바느질 | 7.1초 |
| 12_knit_jacket_front | 재킷 앞 · 패치 | 8.5초 |
| 13_mitten_hand | 손 | 6.3초 |
| 14_jacket_back_seam | 재킷 등 솔기 | 8.0초 |
| 15_legs_feet | 다리 · 발 | 6.1초 |

합계 약 66초 (파일 여는 시간 제외).
