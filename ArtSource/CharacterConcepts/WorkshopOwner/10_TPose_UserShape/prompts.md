# 공방 주인 T포즈 사용자 체형판 — 프롬프트 (2026-12-15)

도구: Codex CLI 이미지 생성 (`codex exec --sandbox read-only --skip-git-repo-check -i <참고> ... - < 프롬프트파일`). 체형 기준은 사용자가 09 측면 위에 그린 주황 선 (`09_TPose_Volume/00_user_markup_side.png`).

## 01_tpose_base_v1.png (1차, 실패 — 측면이 다시 일자)

참고: 표시 이미지 가운데 칸 잘라낸 것 · `09_TPose_Volume/01_tpose_base.png` · `08_TPose_Fix/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png`

```
Generate one image (use the image generation tool). Reference images:
1st = SHAPE MASTER for the SIDE view. It is the old side view with ORANGE LINES drawn by the user over it. The orange lines ARE the new body outline in profile: the left orange line is the new FRONT outline (chest, belly, front of thigh down to the knee), the right orange line is the new BACK outline (back, bottom, back of thigh down to the knee), and the small orange cloud shape on the back is where the tail sits. Every part of the dark body that sticks out beyond the orange lines must be removed; where the orange line is outside the body, fill out to it.
2nd = the current turnaround sheet: copy its layout, T-pose, head, ears, eyes, mitten paws, colors, line style, total height and leg split height.
3rd = an older, flatter turnaround sheet: its FRONT and BACK views show the right straight tube-like width.
4th = the user's own hand drawing, the PROPORTION MASTER for the front view.

Redraw the character turnaround sheet (FRONT, SIDE left profile, BACK; labels 정면 / 측면 / 후면 under the views, no other text; one ground line).

SIDE view — follow the orange lines exactly. Read them like this:
- front line: the chest is FLAT and almost vertical from the neck down (no breasts, no bust); below the chest a GENTLE, SMALL belly curve bulges forward only a little (much less than in the 2nd image, roughly one third of that bulge), fullest around the navel; then the line runs smoothly and diagonally back in along the front of the thigh to the knee. No dent at the crotch.
- back line: the back is fairly STRAIGHT and vertical from the nape down to the lower back; the small fluffy tail sits on the lower back, just above the bottom; below the tail a MODEST rounded bottom bulges out a little; then the back of the thigh tapers smoothly in to the knee.
- the result is a soft, slight S-curve body, narrower in profile than the 2nd image, a little fuller than the 3rd image. Thighs only a little fuller than in the 3rd image. Lower legs, knees, feet unchanged.
FRONT and BACK views: a simple straight TUBE-like torso as in the 3rd and 4th images: shoulders, waist and hips almost the same width, NO waist pinch, NO hourglass, NO pear shape, NO wide hips; only very slightly fuller at belly/hip level to match the side volume. Legs straight and fairly thick, slightly apart.

Keep: big round head about 1/4 of total height and wider than the shoulders; long floppy sheep ears hanging below the chin; short thick neck; long fairly thick legs, leg split a little below the middle of the body; small rounded feet. Hands are rounded MITTEN-LIKE PAWS with a small thumb nub, 3 short finger notches and a pink oval pad, pad visible in the front view only (back view = plain back of the paw), NOT human fingers, NOT claws; arms straight out horizontally. Smooth short dark charcoal-plum fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No wool, no hair, no back hair, no clothes. Do NOT draw any orange lines in the output. Not taller, not slimmer overall, not more feminine. Soft painted style with clean dark outlines, flat light gray background, even neutral lighting, gentle form shading.
```

## 00_side_pasteup_guide.png (생성 아님, 파이썬 합성)

주황 선 픽셀을 뽑아 09 좌표로 옮김(표시 이미지 → 09 원본: x+233, y−31, 머리 모양 맞춤으로 찾음). 09 측면 몸을 줄마다 주황 앞선~뒷선 폭으로 다시 칠하고 꼬리를 주황 꼬리 자리로 옮긴 뒤, 정면·후면은 1차(v1)의 일자 통 몸을 붙임. 거친 가이드용.

## 01_tpose_base.png (2차, 최종 — 가이드 정리)

참고: `00_side_pasteup_guide.png` · 표시 이미지 가운데 칸

```
Generate one image (use the image generation tool). Reference images:
1st = a rough PASTE-UP of the turnaround sheet. Its SIDE view silhouette was cut by hand to match the user's drawn outline exactly, so it has rough edges, a broken outline and patchy shading. Treat this as an EDIT / CLEAN-UP of the 1st image.
2nd = the user's markup: orange lines drawn over an older side view. The orange lines are the target body outline in profile (front line = chest/belly/front of thigh, back line = back/bottom/back of thigh, small orange cloud = tail position). The 1st image already follows them.

Task: redraw the 1st image as a clean, finished turnaround sheet (FRONT, SIDE left profile, BACK; labels 정면 / 측면 / 후면, no other text, one ground line), keeping EVERY SILHOUETTE EXACTLY as it is in the 1st image — same outline positions, same widths, same heights. Only clean the lines and shading:
- SIDE view: keep its exact outline: flat almost vertical chest, then a gentle SMALL belly that bulges forward a little (fullest around the navel), then a smooth diagonal taper along the front of the thigh to the knee; a fairly straight back, the small fluffy tail on the lower back, a modest rounded bottom just below the tail, the back of the thigh tapering smoothly to the knee. A soft slight S-curve. Do NOT straighten it into a plank and do NOT enlarge the belly or bottom. Draw one continuous clean dark outline around the whole side body, smooth soft form shading on the belly, bottom and thigh so the volume reads. The tail is a small dark fluffy cloud attached to the lower back with its own outline.
- FRONT and BACK views: keep them as they are (straight tube-like torso, no waist pinch, no hourglass, no wide hips).
Keep everything else: big round head, long floppy sheep ears, short thick neck, mitten-like paws with a small thumb nub, 3 finger notches and a pink pad in front view only, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS, small dark nose and mouth, dark charcoal-plum short fur, flat chest. No wool, no hair, no clothes, no orange lines. Soft painted style with clean dark outlines, flat light gray background, even neutral lighting.
```

## 02_tpose_headwool.png

참고: `10_TPose_UserShape/01_tpose_base.png` · `08_TPose_Fix/02_tpose_wool.png`(머리 양털 모양·크기만)

```
Generate one image (use the image generation tool). Reference images: 1st = the final bare-body T-pose turnaround sheet (MAIN reference); 2nd = an older sheet, used ONLY for the shape, size and color of the dusty-pink head wool cap and bangs (ignore its body and IGNORE its long back-hair wool mass).
Treat this as an EDIT of the 1st image: keep EVERYTHING of the 1st image exactly — same layout, same three views (FRONT, SIDE left profile, BACK), same labels 정면 / 측면 / 후면, same ground line, same body silhouettes pixel for pixel. In particular the SIDE view keeps its exact outline: flat chest, a gentle small belly, fairly straight back, small tail on the lower back, modest rounded bottom, thighs tapering to the knee. The FRONT and BACK views keep the straight tube-like torso. Do not change the body, paws, eyes, ears, tail, colors or line style.
The ONLY addition: the 머리 양털 (head wool): a dusty-pink cloud-shaped sheep-wool cap on top of the skull between the ears, with fluffy bangs over the forehead (above the eyes, not covering them), ending at the BACK OF THE HEAD above the nape. Same size as on the head in the 2nd image (a compact cap, NOT a big afro, it adds only a little to the head height). NO back hair: nothing hangs from the nape, no wool down the neck, shoulders or back, no mane, no ponytail. Neck and back stay bare dark fur in every view. The long floppy ears hang out from under the wool at the sides.
Soft painted style with clean dark outlines, flat light gray background, even neutral lighting.
```

## 03_parts_v1.png

참고: 01 · 02 · `09_TPose_Volume/03_parts.png`(배치만)

```
Generate one image (use the image generation tool). Reference images: 1st = bare-body T-pose turnaround sheet; 2nd = the same body with the head wool on; 3rd = an older parts sheet, ONLY for the panel layout (it is wrong in the body).
Make a character parts breakdown sheet for 3D modeling, landscape, light gray background: EXACTLY THREE panels in a row titled 바디 / 머리 양털 / 조립, each with front, side and back views labeled 정면 / 측면 / 후면. No other text, no fourth panel.
(1) 바디: copy the three views of the 1st image EXACTLY, only scaled down. (3) 조립: copy the three views of the 2nd image EXACTLY, only scaled down. Do not redraw these bodies from scratch: in the SIDE view keep the flat chest, the gentle small belly, the fairly straight back, the small tail on the lower back, the modest rounded bottom and the thighs tapering to the knee; FRONT/BACK keep the straight tube-like torso with no waist pinch.
(2) 머리 양털: the dusty-pink cloud wool cap alone, the same shape and size as on the head in the 2nd image: a rounded cloud cap with fluffy bangs at the front, ending at the back of the head; show its inner hollow / attachment edge where it sits on the skull. Front, side, back views. No flaps hanging at the sides, no back hair.
No back hair anywhere. Clean painted style with dark outlines, all at the same scale and as large as possible.
```

## 03_parts.png (최종, 합성)

생성 아님. 바디 = 01 원본, 머리 양털 = 03_parts_v1 가운데 칸, 조립 = 02 원본을 이어 붙임 (작은 그림에서 몸이 바뀌지 않도록).

## 04_pbr_tpose_v1.png

참고: 02 · `09_TPose_Volume/04_pbr_tpose.png`(재질만)

```
Generate one image (use the image generation tool). Reference images: 1st = T-pose turnaround sheet with the head wool (MAIN reference, copy every silhouette exactly); 2nd = older PBR render, ONLY for the materials and render look (its body shape is wrong and it has a back-hair wool mass that must NOT be drawn).
Physically based 3D render (PBR, like a Substance / Marmoset turntable) of the character in the 1st image, T-pose, front, side (left profile) and back views side by side at the same scale, landscape, same layout, labels 정면 / 측면 / 후면. Keep the silhouettes of the 1st image exactly: SIDE view = flat chest, a gentle small belly bulging forward a little, fairly straight back, small fluffy tail on the lower back, a modest rounded bottom just below it, thighs tapering smoothly to the knee (a soft slight S-curve, not a plank, not a big belly); FRONT/BACK = straight tube-like torso, no waist pinch, no hourglass, no wide hips. Big round head, long floppy ears, mitten-like paws with a small thumb nub, 3 finger notches and a pink pad (front view only), golden eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS, flat chest, compact dusty-pink head wool cap with bangs ending at the back of the head. NO back hair, neck and back bare fur. No clothes.
Neutral studio lighting with soft key and rim light so the belly, bottom and thighs read as gentle volume, light gray seamless background. Materials: body = short dense natural animal fur with fine hair strands and soft sheen, like a black-faced sheep's face fur, NOT felt, NOT velvet, NOT plush; inner ears slightly lighter; head wool = soft curly sheep fleece of fine fibers with clumped curls, dusty pink, matte, slight fuzz at edges; eyes = glossy wet cornea with a specular highlight over a golden iris with a horizontal rectangular dark pupil; paw pads = soft pink leathery skin, slightly glossy; tail = dark curly fleece clump.
```

## 04_pbr_tpose.png (2차, 최종)

참고: 02 · 04_pbr_tpose_v1. 위 프롬프트의 Materials 앞에 아래 문장 추가:

```
IMPORTANT fixes vs a previous attempt: (a) the SIDE-view belly must bulge forward a little more, exactly like the 1st image (the previous render was too flat in profile); (b) the head wool must be the SAME compact size as in the 1st image, NOT a big afro — it adds only a little height above the skull.
```

## 05_side_compare.png

생성 아님. 왼쪽 = 사용자 표시 가운데 칸, 가운데 = 01 측면(같은 좌표로 자름), 오른쪽 = 01 측면 위에 주황 선 겹침.
