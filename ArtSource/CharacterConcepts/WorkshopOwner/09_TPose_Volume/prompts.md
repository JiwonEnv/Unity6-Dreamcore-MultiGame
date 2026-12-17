# 공방 주인 T포즈 볼륨판 — 프롬프트 (2026-12-15)

도구: Codex CLI 이미지 생성 (`codex exec --sandbox read-only -i <참고> ... - < 프롬프트파일`). 비율 기준은 `05_UserSketch/03_body_base_v2.png`.

## 01_tpose_base_v1.png (1차)

참고: `08_TPose_Fix/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png`

```
Generate one image (use the image generation tool). Reference images: 1st = the current bare-body T-pose sheet (main reference for pose, layout, face, ears, hands, style); 2nd = the user's own hand drawing, the PROPORTION MASTER (head size, leg split height, leg length).
Treat this as an EDIT of the 1st image: keep the same layout, same T-pose, same head, ears, eyes, hands, tail, colors, line style, same total height and the same leg split height. The ONLY change: give the body more soft rounded VOLUME so it reads as a 3D form, especially in the SIDE view. The current side view looks like a straight plank; that is the problem to fix.

SIDE view (left profile) changes — most important:
- a soft round BELLY that bulges forward clearly in front of the chest line, lowest-fullest point around the navel/lower belly, then curving back in to the crotch (like a gentle pot belly of a sleepy middle-aged animal)
- CHEST STAYS FLAT: from the neck down to the top of the belly the front line is flat/straight; NO breasts, NO bust, NO chest bulge. The volume is in the belly, not the chest
- a gentle soft curve in the back (slight S: upper back softly rounded, small lower back dip), and a ROUND full bottom/rump where the small fluffy tail sits
- fuller, rounder THIGHS: the thigh in profile is clearly thicker than the shin, a soft rounded shape tapering to the knee
FRONT and BACK view changes: slightly fuller hips and rounder thighs, the torso softly widens toward the belly/hips (pear/bean shape), still NO waist pinch and NO hourglass, chest flat. Do not make it taller, slimmer or more feminine.

Keep: big round head about 1/4 of total height and wider than the shoulders; long floppy sheep ears hanging below the chin; short thick neck; long fairly thick legs, leg split a little below the middle of the body; small rounded feet; small fluffy tail. Hands are simple rounded MITTEN-LIKE PAWS with a small thumb nub, 3 short finger notches and a pink oval pad, NOT human fingers, NOT claws; arms straight out horizontally, palms facing forward: front view shows the pink pads, back view shows the plain back of the paw with no pink pad. Smooth short dark charcoal-plum fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No wool, no hair, no clothes, no glasses.

Character turnaround sheet for 3D modeling, landscape, three full-body views side by side at the same scale on one ground line: FRONT, SIDE (left profile), BACK. Labels 정면 / 측면 / 후면 under the views, no other text. Soft painted style with clean dark outlines, flat light gray background, even neutral lighting, add a little soft form shading on belly and thighs so the volume reads.
```

## 01_tpose_base.png (2차, 최종)

참고: `09_TPose_Volume/01_tpose_base_v1.png` · `08_TPose_Fix/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png`

```
Generate one image (use the image generation tool). Reference images: 1st = draft turnaround with added volume (keep its SIDE-view belly); 2nd = the older flat turnaround (keep its FRONT/BACK width and overall silhouette); 3rd = the user's own hand drawing, the PROPORTION MASTER.
Redraw the same character turnaround sheet (FRONT, SIDE left profile, BACK; labels 정면 / 측면 / 후면, no other text; same layout, T-pose, head, ears, eyes, mitten paws, colors, line style, total height and leg split height as the references).
Fix two things from the 1st image:
1) FRONT and BACK views: the hips flare too wide and the waist pinches like an hourglass. Make it a soft BEAN / gently pear-shaped torso: only a LITTLE wider at the belly and hips than at the shoulders, NO waist pinch at all, the torso sides are gentle convex curves (bulging outward slightly), and the thighs a little fuller and rounder than in the 2nd image. Much closer to the 2nd image and the 3rd drawing than to the 1st.
2) SIDE view: keep the soft round belly bulging forward below a FLAT chest (no breasts, no bust, no chest bulge). ADD volume at the back too: a soft rounded back and a clearly ROUND full bottom/rump that sticks out behind, with the small fluffy tail sitting on the rump. Rounded thighs, thicker than the shins. The profile should read as a soft round 3D body (belly in front, rump behind), not a plank.
Keep: big round head about 1/4 of total height and wider than the shoulders; long floppy sheep ears; short thick neck; long fairly thick legs; small rounded feet. Hands are rounded MITTEN-LIKE PAWS with a small thumb nub, 3 short finger notches, pink oval pad in the front view only (back view = plain back of paw), NOT human fingers, NOT claws. Smooth short dark charcoal-plum fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons). No wool, no hair, no clothes. Not taller, not slimmer, not more feminine. Soft painted style with clean dark outlines, flat light gray background, gentle form shading on belly, rump and thighs.
```

## 02_tpose_headwool.png

참고: `09_TPose_Volume/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png` · `08_TPose_Fix/02_tpose_wool.png`(머리 양털 모양만)

```
Generate one image (use the image generation tool) from the attached reference images (1st = new bare-body T-pose sheet, main reference; 2nd = the user's own drawing, proportion master; 3rd = older sheet, only for the shape and color of the head wool cap and bangs).
BODY RULES (must hold in every view): copy the body of the 1st reference image (new bare-body T-pose sheet) exactly, including its volume: big round head about 1/4 of total height and wider than the shoulders; long floppy sheep ears hanging below the chin; short thick neck; soft bean-shaped torso slightly wider at belly and hips, NO waist pinch, NO hourglass; COMPLETELY FLAT CHEST (no breasts, no bust, no chest bulge); in the SIDE view a soft round belly bulging forward below the flat chest, a gently rounded back and a round full rump behind with the small fluffy tail on it; full rounded thighs; leg split a little below the middle of the body; long fairly thick legs; small rounded feet. Hands are rounded MITTEN-LIKE PAWS with a small thumb nub, 3 short finger notches and a pink oval pad (pad visible in front view only), NOT human fingers, NOT claws; arms straight out horizontally. Dark charcoal-plum short fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No clothes, no glasses. Do not make the body taller, slimmer, flatter in profile or more feminine.
WOOL: ONLY ONE wool part, the 머리 양털 (head wool): a dusty-pink cloud-shaped sheep-wool cap on top of the skull between the ears with fluffy bangs over the forehead, ending at the BACK OF THE HEAD (above the nape). There is NO back hair: NO wool hanging from the nape, NO wool down the neck or back, NO wool mane, NO ponytail. The neck, shoulders and back are bare dark fur in every view. (The older reference sheet has a long back-hair wool mass — do NOT draw it.)
Make a character turnaround sheet for 3D modeling, landscape: the same character in the same T-pose with the head wool on, three full-body views side by side at the same scale on one ground line: FRONT, SIDE (left profile), BACK, labels 정면 / 측면 / 후면, no other text. In the side view show the belly and rump volume and that the wool stops at the back of the head. Same soft painted style with clean dark outlines, flat light gray background, even neutral lighting.
```

## 03_parts_v1.png (1차)

참고: `09_TPose_Volume/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png` · `08_TPose_Fix/03_wool_parts.png`(배치만)

```
Generate one image (use the image generation tool) from the attached reference images (1st = new bare-body T-pose sheet, main reference; 2nd = the user's own drawing, proportion master; 3rd = older parts sheet, only for the head wool shape and the panel layout — but it has a back-hair panel that must NOT be drawn).
BODY RULES (must hold in every view): copy the body of the 1st reference image (new bare-body T-pose sheet) exactly, including its volume: big round head about 1/4 of total height and wider than the shoulders; long floppy sheep ears hanging below the chin; short thick neck; soft bean-shaped torso slightly wider at belly and hips, NO waist pinch, NO hourglass; COMPLETELY FLAT CHEST (no breasts, no bust, no chest bulge); in the SIDE view a soft round belly bulging forward below the flat chest, a gently rounded back and a round full rump behind with the small fluffy tail on it; full rounded thighs; leg split a little below the middle of the body; long fairly thick legs; small rounded feet. Hands are rounded MITTEN-LIKE PAWS with a small thumb nub, 3 short finger notches and a pink oval pad (pad visible in front view only), NOT human fingers, NOT claws; arms straight out horizontally. Dark charcoal-plum short fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No clothes, no glasses. Do not make the body taller, slimmer, flatter in profile or more feminine.
WOOL: ONLY ONE wool part, the 머리 양털 (head wool): a dusty-pink cloud-shaped sheep-wool cap on top of the skull between the ears with fluffy bangs over the forehead, ending at the BACK OF THE HEAD (above the nape). There is NO back hair: NO wool hanging from the nape, NO wool down the neck or back, NO wool mane, NO ponytail. The neck, shoulders and back are bare dark fur in every view. (The older reference sheet has a long back-hair wool mass — do NOT draw it.)
Make a character parts breakdown sheet for 3D modeling, landscape, light gray background, small Korean labels only (no long sentences). EXACTLY THREE panels in a row, each showing front, side and back views (labels 정면 / 측면 / 후면): (1) 바디 — the bare body in T-pose with ears and tail, no wool; (2) 머리 양털 — the head wool cap alone, with its attachment edge on the skull shown; (3) 조립 — body with the head wool assembled. No fourth panel, no back-hair panel. All bodies at the same scale and as large as possible so the paws and the side-view belly/rump read clearly. Bodies in 바디 and 조립 identical to the 1st reference. Clean painted style with dark outlines.
```

## 03_parts_v2.png (2차)

참고: `09_TPose_Volume/01_tpose_base.png` · `09_TPose_Volume/02_tpose_headwool.png` · `09_TPose_Volume/03_parts_v1.png`

```
Generate one image (use the image generation tool) from the attached reference images (1st = bare-body T-pose sheet; 2nd = the same body with the head wool on; 3rd = a draft parts sheet whose LAYOUT is right but whose bodies are wrong).
Make a character parts breakdown sheet for 3D modeling, landscape, light gray background, layout like the 3rd image: EXACTLY THREE panels in a row titled 바디 / 머리 양털 / 조립, each with front, side and back views labeled 정면 / 측면 / 후면. No other text, no fourth panel.
(1) 바디: copy the three views of the 1st image EXACTLY (trace them), only scaled down. (3) 조립: copy the three views of the 2nd image EXACTLY, only scaled down. Do NOT redraw these bodies from scratch.
CRITICAL body silhouette (the 3rd image got this wrong): in the SIDE view the soft round BELLY must bulge clearly forward below a FLAT chest, and a round full rump must stick out behind with the small tail on it, exactly as in the 1st and 2nd images — the profile is a round bean, NOT a straight plank. In the FRONT and BACK views the torso is a soft bean/pear: NO waist pinch, NO hourglass, the sides curve gently outward. COMPLETELY FLAT CHEST, no breasts. Rounded thighs. Mitten paws with pink pads (front only), golden eyes with horizontal rectangular sheep pupils, long floppy ears, dark charcoal-plum fur.
(2) 머리 양털: the dusty-pink cloud wool cap alone, the same shape as on the head in the 2nd image: a rounded cloud cap with fluffy bangs at the front, ending at the back of the head. It does NOT have flaps or lobes hanging down at the sides like ears; it does NOT have any back hair. Show its inner hollow / attachment edge where it sits on the skull. Front, side, back views.
NO back hair anywhere: nothing hangs from the nape; neck and back are bare fur. Clean painted style with dark outlines, all bodies at the same scale and as large as possible.
```

## 03_parts.png (최종, 합성)

이미지 생성 아님. 파이썬(PIL)으로 바디 = `01_tpose_base.png`, 머리 양털 = `03_parts_v2.png` 가운데 칸, 조립 = `02_tpose_headwool.png` 를 그대로 붙임. 1·2차 모두 작은 그림에서 측면 배가 덜 나오고 정면 허리가 잘록해져서, 01·02 원본 실루엣을 그대로 쓰려고 합성함.

## 04_pbr_tpose.png

참고: `09_TPose_Volume/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png` · `08_TPose_Fix/04_pbr_tpose.png`(재질만)

```
Generate one image (use the image generation tool) from the attached reference images (1st = new bare-body T-pose sheet, main reference; 2nd = the user's own drawing, proportion master; 3rd = older PBR render, only for materials — it has a back-hair wool mass that must NOT be drawn).
BODY RULES (must hold in every view): copy the body of the 1st reference image (new bare-body T-pose sheet) exactly, including its volume: big round head about 1/4 of total height and wider than the shoulders; long floppy sheep ears hanging below the chin; short thick neck; soft bean-shaped torso slightly wider at belly and hips, NO waist pinch, NO hourglass; COMPLETELY FLAT CHEST (no breasts, no bust, no chest bulge); in the SIDE view a soft round belly bulging forward below the flat chest, a gently rounded back and a round full rump behind with the small fluffy tail on it; full rounded thighs; leg split a little below the middle of the body; long fairly thick legs; small rounded feet. Hands are rounded MITTEN-LIKE PAWS with a small thumb nub, 3 short finger notches and a pink oval pad (pad visible in front view only), NOT human fingers, NOT claws; arms straight out horizontally. Dark charcoal-plum short fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No clothes, no glasses. Do not make the body taller, slimmer, flatter in profile or more feminine.
WOOL: ONLY ONE wool part, the 머리 양털 (head wool): a dusty-pink cloud-shaped sheep-wool cap on top of the skull between the ears with fluffy bangs over the forehead, ending at the BACK OF THE HEAD (above the nape). There is NO back hair: NO wool hanging from the nape, NO wool down the neck or back, NO wool mane, NO ponytail. The neck, shoulders and back are bare dark fur in every view. (The older reference sheet has a long back-hair wool mass — do NOT draw it.)
Physically based 3D render (PBR, like a Substance/Marmoset turntable) of this character in T-pose with the head wool only, front, side and back views side by side at the same scale, landscape, neutral studio lighting with soft key and rim light so the round belly, rump and thighs read as volume, light gray seamless background, labels 정면 / 측면 / 후면. Stylized proportions exactly from the references, not realistic anatomy. Materials: body = short dense natural animal fur with visible fine hair strands and soft sheen, like a real black-faced sheep's face fur, NOT needle felt, NOT felt, NOT velvet fabric, NOT plush; inner ears slightly lighter; head wool = soft curly sheep fleece of fine fibers with clumped curls, dusty pink, slight fuzz at edges, matte; eyes = glossy wet cornea with a specular highlight over a golden iris with a horizontal rectangular dark pupil; paw pads = soft pink leathery skin, slightly glossy; tail = dark curly fleece clump.
```

## 05_side_compare.png

이미지 생성 아님. `08_TPose_Fix/01_tpose_base.png` 와 `09_TPose_Volume/01_tpose_base.png` 의 측면 칸(같은 좌표 x 608~928)을 잘라 나란히 + 겹침(빨간 선 = 08 외곽선).
