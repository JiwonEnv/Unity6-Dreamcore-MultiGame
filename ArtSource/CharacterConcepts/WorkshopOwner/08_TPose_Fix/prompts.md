# 공방 주인 T포즈 수정본 — 프롬프트 (2026-12-15)

도구: Codex CLI 이미지 생성 (`codex exec --sandbox read-only -i <참고> ... - < 프롬프트파일`). 비율 기준은 사용자가 그린 `05_UserSketch/03_body_base_v2.png`.

## 01_tpose_base.png (2차, 최종)

참고: `05_UserSketch/03_body_base_v2.png` + 1차 결과(`01_tpose_base_v1.png`)

```
Generate one image (use the image generation tool). The attached image is the user's own hand drawing of the character and is the PROPORTION MASTER. Treat this as an EDIT of that drawing: copy its body exactly and ONLY rotate the arms up into a horizontal T-pose.

Make a character turnaround sheet for 3D modeling, landscape, three full-body views side by side at the same scale on one ground line: FRONT, SIDE (left profile), BACK. Small labels 정면 / 측면 / 후면 under the views, no other text.

PROPORTIONS — match the drawing exactly, do not beautify, do not make it taller, slimmer or more feminine:
- big round head, about 1/4 of the total height (about 4 heads tall total); the head is WIDER than the torso
- long floppy sheep ears hanging from the sides of the head down to below the chin / shoulder level
- short thick neck
- torso is a simple straight tube like a plush toy or a bean: shoulders, waist and hips almost the same width, NO waist pinch, NO hourglass, NO wide hips
- COMPLETELY FLAT CHEST: no breasts, no bust, no chest bulge, no chest shading, in front view AND side view. The side profile of the chest is a straight vertical line from neck to belly
- the leg split (crotch) is a little below the middle of the body; legs are long, straight, fairly thick, parallel, slightly apart
- small simple rounded feet like the drawing
- small fluffy tail on the lower back

HANDS — copy the hands from the drawing: simple rounded MITTEN-LIKE PAWS, a small separate thumb and 3 short finger notches drawn as little lines at the tip, a pink oval pad. NOT human fingers, NOT long fingers, NOT claws. In the T-pose, arms straight out horizontally, hands relaxed and open, palms facing FORWARD like in the drawing: in the FRONT view we see the palm with the pink pad, the small thumb on the top edge and short finger notches at the tip; in the BACK view we see only the plain dark back of the paw with NO pink pad; in the side view the paw is seen from its edge. Thumb clearly visible as a small rounded nub.

LOOK: smooth short dark charcoal-plum gray fur over the whole body, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (real sheep eyes, NOT buttons, no stitch holes), small dark sheep nose and mouth as in the drawing. No wool, no clothes, no glasses. Same soft painted style as the drawing with clean dark outlines, flat light gray background, even neutral lighting.
```

## 01_tpose_base_v1.png (1차)

참고: `05_UserSketch/03_body_base_v2.png`. 위 프롬프트에서 HANDS 마지막 문장만 "palms facing down; show the mitten paw silhouette clearly in front and back views" 였음 → 뒷면에도 분홍 발바닥이 보여서 다시 뽑음.

## 02_tpose_wool.png

참고: `08_TPose_Fix/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png` · `06_TPose/02_tpose_wool.png`(양털 모양만)

```
Generate one image (use the image generation tool) from the attached reference images (1st = new bare-body T-pose sheet, main reference; 2nd = the user's own drawing, proportion master; 3rd = older sheet, only for the wool shape).
BODY RULES (must hold in every view): copy the body of the 1st reference image (new T-pose sheet) and the 2nd reference (the user's own hand drawing, the proportion master) exactly. Big round head about 1/4 of total height and wider than the torso; long floppy sheep ears hanging below the chin; short thick neck; simple straight tube-like torso with NO waist pinch and NO wide hips; COMPLETELY FLAT CHEST with no breasts, no bust, no chest bulge, straight chest line in side view; leg split a little below the middle of the body; long straight fairly thick legs; small rounded feet; small fluffy tail. Hands are simple rounded MITTEN-LIKE PAWS with a small thumb, 3 short finger notches and a pink pad, NOT human fingers, NOT claws; arms straight out horizontally, palms facing down. Dark charcoal-plum short fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No clothes, no glasses. Do not make the body taller, slimmer, curvier or more feminine.
WOOL: dusty-pink cloud-shaped sheep wool in TWO separate parts (shape as in the 3rd reference image): (a) 머리 양털 — a cloud cap on top of the skull between the ears with fluffy bangs over the forehead, ending at the back of the head; (b) 뒷머리 양털 — a separate back-hair mass of a few large stacked cloud clumps hanging from the nape down the back to about knee height, narrower than the body at the top and tapering toward the bottom, so it can swing with physics bones; a visible seam where it attaches at the nape, the head cap overlapping it slightly.
Make a character turnaround sheet for 3D modeling, landscape: the same character in the same T-pose with both wool parts on, three full-body views side by side at the same scale on one ground line: FRONT, SIDE (left profile), BACK, labels 정면 / 측면 / 후면, no other text. In the side view keep the flat chest and show the back-hair wool hanging behind the back. Same soft painted style with clean dark outlines, flat light gray background, even neutral lighting.
```

## 03_wool_parts.png

참고: `08_TPose_Fix/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png` · `07_PartsPBR/04_wool_parts.png`(양털 모양·배치만)

```
Generate one image (use the image generation tool) from the attached reference images (1st = new bare-body T-pose sheet, main reference; 2nd = the user's own drawing, proportion master; 3rd = older parts sheet, only for the wool shape and layout).
BODY RULES (must hold in every view): copy the body of the 1st reference image (new T-pose sheet) and the 2nd reference (the user's own hand drawing, the proportion master) exactly. Big round head about 1/4 of total height and wider than the torso; long floppy sheep ears hanging below the chin; short thick neck; simple straight tube-like torso with NO waist pinch and NO wide hips; COMPLETELY FLAT CHEST with no breasts, no bust, no chest bulge, straight chest line in side view; leg split a little below the middle of the body; long straight fairly thick legs; small rounded feet; small fluffy tail. Hands are simple rounded MITTEN-LIKE PAWS with a small thumb, 3 short finger notches and a pink pad, NOT human fingers, NOT claws; arms straight out horizontally, palms facing down. Dark charcoal-plum short fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No clothes, no glasses. Do not make the body taller, slimmer, curvier or more feminine.
WOOL: dusty-pink cloud-shaped sheep wool in TWO separate parts (shape as in the 3rd reference image): (a) 머리 양털 — a cloud cap on top of the skull between the ears with fluffy bangs over the forehead, ending at the back of the head; (b) 뒷머리 양털 — a separate back-hair mass of a few large stacked cloud clumps hanging from the nape down the back to about knee height, narrower than the body at the top and tapering toward the bottom, so it can swing with physics bones; a visible seam where it attaches at the nape, the head cap overlapping it slightly.
Make a character parts breakdown sheet for 3D modeling, landscape, light gray background, small Korean labels only (no long sentences). Four panels in a row, each showing front, side and back views (labels 정면 / 측면 / 후면): (1) 바디 — the bare body in T-pose with ears and tail, no wool; (2) 머리 양털 — the head wool cap alone; (3) 뒷머리 양털 — the back-hair wool alone, with its nape attachment line marked; (4) 조립 — body with both wool parts assembled. All bodies at the same scale. Clean painted style with dark outlines.
CRITICAL: copy the body silhouette from the 1st reference pixel-for-pixel in every panel: the torso outline is two nearly straight parallel vertical lines from armpit to crotch, NO narrowing at the waist, NO hourglass, NO hip flare, NO chest shape. Hands are rounded mitten paws as big as in the 1st reference. The bodies in 바디 and 조립 must look identical to the 1st reference.
```
(1차는 마지막 CRITICAL 문단이 없었음)

## 04_pbr_tpose.png

참고: `08_TPose_Fix/01_tpose_base.png` · `05_UserSketch/03_body_base_v2.png` · `07_PartsPBR/05_pbr_tpose.png`(재질만)

```
Generate one image (use the image generation tool) from the attached reference images (1st = new bare-body T-pose sheet, main reference; 2nd = the user's own drawing, proportion master; 3rd = older PBR render, only for materials and wool shape).
BODY RULES (must hold in every view): copy the body of the 1st reference image (new T-pose sheet) and the 2nd reference (the user's own hand drawing, the proportion master) exactly. Big round head about 1/4 of total height and wider than the torso; long floppy sheep ears hanging below the chin; short thick neck; simple straight tube-like torso with NO waist pinch and NO wide hips; COMPLETELY FLAT CHEST with no breasts, no bust, no chest bulge, straight chest line in side view; leg split a little below the middle of the body; long straight fairly thick legs; small rounded feet; small fluffy tail. Hands are simple rounded MITTEN-LIKE PAWS with a small thumb, 3 short finger notches and a pink pad, NOT human fingers, NOT claws; arms straight out horizontally, palms facing down. Dark charcoal-plum short fur, golden-yellow eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (NOT buttons), small dark sheep nose and mouth. No clothes, no glasses. Do not make the body taller, slimmer, curvier or more feminine.
WOOL: dusty-pink cloud-shaped sheep wool in TWO separate parts (shape as in the 3rd reference image): (a) 머리 양털 — a cloud cap on top of the skull between the ears with fluffy bangs over the forehead, ending at the back of the head; (b) 뒷머리 양털 — a separate back-hair mass of a few large stacked cloud clumps hanging from the nape down the back to about knee height, narrower than the body at the top and tapering toward the bottom, so it can swing with physics bones; a visible seam where it attaches at the nape, the head cap overlapping it slightly.
Physically based 3D render (PBR, like a Substance/Marmoset turntable) of this character in T-pose with both wool parts, front, side and back views side by side at the same scale, landscape, neutral studio lighting with soft key and rim light, light gray seamless background, labels 정면 / 측면 / 후면. Stylized proportions exactly from the references, not realistic anatomy. Materials: body = short dense natural animal fur with visible fine hair strands and soft sheen, like a real black-faced sheep's face fur, NOT needle felt, NOT velvet fabric, NOT plush; inner ears slightly lighter; wool = soft curly sheep fleece of fine fibers with clumped curls, dusty pink, slight fuzz at edges, matte; eyes = glossy wet cornea with a specular highlight over a golden iris with a horizontal rectangular dark pupil; paw pads = soft pink leathery skin, slightly glossy; tail = dark curly fleece clump. Make the separation between the head wool cap and the back-hair wool readable in side and back views.
```
