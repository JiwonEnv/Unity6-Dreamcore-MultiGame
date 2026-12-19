# 01 · Tripo H3.5 클로즈업 (클레이 렌더)

- 날짜: 2026-12-19
- 모델: Tripo H3.5 여우 인형, 삼각형 4,900,202개 (메시 1개)
- 원본: `ArtSource/Blender/Fluff Busters_Cha.blend` (수정하지 않음)
- 컬렉션: `H3.5` (처음 렌더할 때는 이름이 `Collection`이었음. 이름이 바뀐 파일로 2장을 다시 렌더해 같은 결과임을 확인)
- 재질: 텍스처 없이 회색 클레이 한 가지 (밝기 약 0.7, 거칠기 0.6)
- 렌즈: 전신 85mm, 클로즈업 100mm (36mm 센서)
- 조명: 부드러운 원형 면광원 3개(키 · 필 · 림) + 어두운 환경광 0.05. 카메라와 촬영 부위를 따라 같이 움직임
- 렌더: Blender 5.1.1 Cycles, 128 샘플 + 노이즈 제거(OIDN), 1600x1600, RTX 3070 Ti (OptiX)

| 파일 | 내용 | 렌더 시간 |
|---|---|---|
| 00_full_front | 전신 앞 | 7.0초 |
| 01_full_side | 전신 옆 | 4.9초 |
| 02_full_back | 전신 뒤 | 5.3초 |
| 03_full_34 | 전신 반측면 | 5.2초 |
| 10_eyes_buttons | 단추 눈 | 9.4초 |
| 11_ear_hood_seam | 귀 · 후드 바느질 | 7.5초 |
| 12_knit_jacket_front | 재킷 앞 · 패치 | 8.0초 |
| 13_mitten_hand | 손 | 6.0초 |
| 14_jacket_back_seam | 재킷 등 솔기 | 7.6초 |
| 15_legs_feet | 다리 · 발 | 5.9초 |

합계 약 67초 (파일 여는 시간 제외).

## H3.1을 같은 구도로 렌더하기

구도는 모델 크기에 대한 비율로 잡혀 있어 같은 컷이 나온다. 모델은 똑같이 -Y를 보고 서 있어야 한다.
.blend에 `H3.1` 컬렉션을 만들고 저장한 뒤, 저장소 폴더의 PowerShell에서:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" -b --factory-startup "ArtSource\Blender\Fluff Busters_Cha.blend" --python "ArtSource\Blender\Renders\01_H35_Closeups\render_closeups.py" -- --collection "H3.1" --out "ArtSource\Blender\Renders\02_H31_Closeups"
```
