# 공방 주인 옷 — 프롬프트 (2026-12-15)

도구: `codex exec --sandbox read-only --skip-git-repo-check -i <참고>... - < 프롬프트`

## 01_outfit_tpose.png

참고: 10/02_tpose_headwool · 10/01_tpose_base · 00_ref_gpt_outfit_sheet · 05_UserSketch/02_outfit · 00_ref_gpt_material

```
Generate one image (use the image generation tool). Reference images:
1st = BASE BODY MASTER: the character's T-pose turnaround sheet with her head wool (FRONT, SIDE left profile, BACK). Copy its layout, pose, scale, head, ears, eyes, paws, body silhouettes, height, ground line and painted style EXACTLY.
2nd = the same base body without head wool (for the body outline under the clothes).
3rd = an older OUTFIT design sheet: use it ONLY for the clothing design and colors. IGNORE its hood/headscarf, IGNORE its long pink back hair, IGNORE its body proportions and its button eyes.
4th = the user's own drawing of the outfit (same rules: ignore hood, back hair, glasses).
5th = material and palette strip.

Task: dress the base body from the 1st image in the outfit. Output a clean T-pose turnaround sheet, landscape, flat light gray background, three views FRONT / SIDE (left profile) / BACK at the same scale, labels 정면 / 측면 / 후면 under the views, one ground line, no other text.

ABSOLUTE RULES:
- NO HOOD, NO headscarf, NO kerchief. The head is exactly as in the 1st image: compact dusty-pink head wool cap with bangs, long floppy dark sheep ears hanging out visibly at the sides.
- NO BACK HAIR: no long wool mass behind the body, nothing hanging from the nape. Back of the neck is bare fur / blouse collar.
- Do not change her proportions, height, head size, leg length or leg split height. Arms straight out horizontally (T-pose). Flat chest (no bust). Mitten-like paws with small thumb nub and pink pad (front only), golden eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS (not button eyes), no glasses.
- The clothes wrap HER body: in the SIDE view her gentle round belly and modest round bottom stay visible under the clothes (the bloomers and apron follow the belly curve), not a slimmer body, not a straight plank.

OUTFIT (layered, real cloth, NOT knitted doll fabric):
1. Short plum (#3A2C47) shoulder CAPELET, a separate short cape covering only the shoulders and upper chest/back, with a cream dashed stitch line along its hem. Not attached to any hood.
2. Teal (#6FBAA6) ribbon bow at the collar with long tails hanging down the chest, a small gold (#C9983E) bell at the knot.
3. Cream (#F2E8DB) linen/cotton blouse: puffed at the shoulders, long sleeves along the horizontal arms ending in gathered cuffs at the wrists, cream collar.
4. Coral-red (#F16C66) canvas apron: bib on the chest, skirt down to mid-thigh, big front pocket with stitch line, cream frill along the apron hem, cream dashed stitch lines. Two teal straps over the shoulders crossing at the back (X shape in BACK view), fastened in front with 2 gold buttons with an X stitch. Apron ties in a small bow at the back waist.
5. Plum (#3A2C47) soft wool-felt BLOOMERS (puffy short pants) from waist to just above the knee, gathered at the leg openings, with small cream X stitch marks on the sides. The small dark fluffy tail pokes out through the back of the bloomers.
6. Cream leg CUFFS: a cream band around each leg just below the bloomers, with a red dashed stitch line.
Below the cuffs her lower legs and feet are her own dark fur (no boots, no shoes).

Style: same soft painted style as the 1st image with clean dark outlines, gentle form shading, even neutral lighting. Fabric reads as real cloth: linen blouse with soft folds, canvas apron, soft felt bloomers.
```

## 02_outfit_parts_v1.png / 02_outfit_parts.png

참고: 01_outfit_tpose · 10/01_tpose_base · 00_ref_gpt_outfit_sheet. 2차는 끝에 IMPORTANT 문단 추가.

```
Generate one image (use the image generation tool). Reference images:
1st = the clothed T-pose turnaround of the character (MAIN reference for every garment's shape, color and size).
2nd = her bare base body T-pose (the body the clothes are skinned to).
3rd = an older outfit design sheet, only for garment details (ignore its hood and its back hair).

Make a RIG-READY OUTFIT PARTS SHEET for 3D modeling and rigging, landscape, flat light gray background, clean painted style with dark outlines (same style as the 1st image). Every garment is drawn ALONE, with NO body inside it, floating / exploded in T-pose orientation (sleeves pointing straight out sideways like the arms in the T-pose), each in its own labeled cell, all at the same scale as each other. Show FRONT and BACK of each piece side by side (small label 앞 / 뒤). Show the inner opening / hollow where the body goes, so it reads as a 3D shell, not a flat sticker.

Cells (Korean title in a small rounded label above each, and one small note line under each with the rig method):
1. 블라우스(몸통) — cream blouse torso shell with collar, no sleeves. note: 몸 스킨
2. 소매 좌 / 소매 우 — two separate cream sleeves, puffed at the shoulder, long, gathered cuff at the wrist, pointing horizontally outward. note: 팔 본 따라감
3. 케이프 — short plum shoulder capelet with cream dashed stitch line on the hem, ring-shaped with a neck hole. NO hood. note: 물리 흔들림 (약하게)
4. 리본+방울 — teal bow with two hanging tails and a small gold bell. note: 리본 꼬리·방울 = 물리
5. 앞치마 — coral-red apron split into 가슴판 (bib) and 치마 (skirt with big pocket and cream frill hem), plus the waist tie bow at the back. note: 가슴판 = 몸 스킨, 치마·프릴 = 물리
6. 멜빵 끈 좌 / 우 — two teal straps, shown crossing as an X at the back. note: 몸 스킨
7. 단추 — the 2 gold buttons with X stitch, close-up. note: 고정 (가슴판에 붙음)
8. 블루머(반바지) — plum puffy bloomers with gathered leg openings, small cream X stitch marks, a small hole at the back for the tail. note: 몸 스킨 + 아랫단 약한 물리
9. 다리 커프 좌 / 우 — two cream leg bands with a red dashed stitch line. note: 다리 본 따라감

No hood anywhere, no hair, no body, no character drawn — only the garments. Keep each garment's size consistent with how it fits the body in the 1st image (sized for her round flat-chested body, not a slim figure). Real cloth look: linen blouse, canvas apron, soft wool-felt bloomers. Korean labels must be spelled exactly as given. No other text.

IMPORTANT fixes vs a previous attempt: (a) the sleeves must be STRAIGHT and HORIZONTAL like T-pose arms (a straight tube pointing sideways, shoulder opening on the inner end, cuff on the outer end), NOT bent or hanging; draw 소매 좌 pointing left and 소매 우 pointing right. (b) in the 앞치마 cell draw ONLY the apron (bib + skirt + back waist tie), WITHOUT the straps and WITHOUT buttons, because straps and buttons have their own cells; mark small dots where they attach.
```

## 03_outfit_layers_v1.png / 03_outfit_layers.png

참고: 01_outfit_tpose · 10/01_tpose_base. 2차는 끝에 IMPORTANT 문단 추가.

```
Generate one image (use the image generation tool). Reference images:
1st = the clothed T-pose turnaround of the character (MAIN reference for garments).
2nd = her bare base body T-pose (body shape under the clothes).

Make a LAYER ORDER DIAGRAM for 3D modeling, landscape, flat light gray background, clean painted style with dark outlines, same style as the references.
LEFT half: a row of 6 small standing figures in front view showing the dressing order from inside to outside, each step adding one layer, with a small arrow between them and a Korean label under each: 1 몸 → 2 블루머 → 3 블라우스 → 4 앞치마 → 5 케이프 → 6 리본. Each figure is the SAME base body (same head with compact pink head wool, floppy ears, golden eyes with horizontal sheep pupils, T-pose arms, flat chest), only the clothing changes. NO hood, NO back hair on any figure.
RIGHT half: a large CUT-AWAY SIDE VIEW (left profile) of the fully clothed character, sliced through the middle, showing the dark body silhouette inside (flat chest, gentle round belly, modest round bottom, tail) and each garment as a thin shell around it with a small visible gap, never cutting into the body: bloomers closest to the body on the hips, blouse over the torso (tucked into the bloomers), apron bib and skirt over the front, capelet over the shoulders, ribbon on top at the collar. Thin leader lines from each layer to a Korean label: 몸, 블루머, 블라우스, 앞치마, 케이프, 리본, 다리 커프. Title above: 레이어 순서 (안 → 밖).
Colors: body dark charcoal-plum fur, head wool dusty pink, blouse cream, apron coral-red, straps and ribbon teal, bloomers and capelet plum, bell and buttons gold. Korean text spelled exactly as given, no other text.

IMPORTANT fixes vs a previous attempt: the cut-away must be a TRUE CROSS-SECTION cut down the middle (like a sliced cake seen from the side): the dark body cross-section is in the center and every garment layer wraps around BOTH the front AND the back of the body (bloomers around the belly and the bottom, blouse around chest and back, capelet over shoulders front and back, apron only on the front, straps crossing on the back), each layer drawn as a thin colored band with a small even gap to the next. The body in profile has a flat chest, a gentle round belly and a modest round bottom, the tail poking out through the bloomers at the back. Keep the left row of 6 figures as before.
```

## 04_outfit_pbr_tpose_v1.png / 04_outfit_pbr_tpose.png

참고: 01_outfit_tpose · 10/04_pbr_tpose_v1. 2차는 끝에 IMPORTANT 문단 추가.

```
Generate one image (use the image generation tool). Reference images:
1st = the clothed T-pose turnaround of the character (MAIN reference: copy every silhouette, garment, color and the layout exactly).
2nd = an older PBR render of the same character's bare body with head wool, ONLY for the render look, lighting and fur/wool materials.

Physically based 3D render (PBR, like a Substance / Marmoset turntable) of the clothed character in the 1st image, T-pose, FRONT, SIDE (left profile) and BACK side by side at the same scale, landscape, labels 정면 / 측면 / 후면, neutral studio lighting with soft key and rim light, light gray seamless background.
Keep exactly: proportions and height of the 1st image, compact dusty-pink head wool cap (NOT a big afro), floppy ears visible, golden eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS, mitten paws with pink pad, flat chest, the side-view gentle round belly and bottom under the clothes. NO hood, NO back hair.
Materials: body = short dense natural animal fur; head wool = soft curly sheep fleece, matte; blouse = cream linen/cotton with soft folds and a fine weave; apron = coral-red cotton canvas with visible weave and cream stitching, cream cotton frill; straps and ribbon = teal cotton/satin ribbon; bloomers and capelet = plum soft wool felt, matte; bell and buttons = slightly worn brass, glossy; leg cuffs = cream cotton with red thread stitches. Real cloth, NOT knitted doll fabric, NOT plush toy.

IMPORTANT fixes vs a previous attempt: (a) it looked like a felt plush toy; make it read as a REAL creature wearing REAL clothes: body fur = fine natural short hair with sheen like a black-faced sheep's face, NOT felt, NOT fuzzy plush; cloth with real folds, seams, weave and thickness; (b) the head wool must be the compact size of the 1st image, not a larger afro.
```

# 2라운드 — 재질표 (2026-12-15)

## 05_outfit_tpose_mat (최종 = 3차)

참고: 01_outfit_tpose · 00_ref_gpt_material · 10/02_tpose_headwool. 1차는 재질 지시만, 2차부터 아래 프롬프트, 3차는 끝에 IMPORTANT 문단 추가.

```
Generate one image (use the image generation tool). Reference images:
1st = the clothed T-pose turnaround the user approved (DESIGN MASTER: copy layout, scale, painted style, labels, every garment shape and color).
2nd = material swatch strip with color palette (MATERIAL AND COLOR MASTER).
3rd = the bare base body turnaround with head wool (BODY PROPORTION and HEAD WOOL SIZE MASTER; its side view shows the arm end-on as a round shape at the shoulder).

Make a clean stylized painted T-pose turnaround sheet of the clothed character: FRONT, SIDE (left profile), BACK at the same scale, labels 정면 / 측면 / 후면, one ground line, flat light gray background, dark outlines, gentle shading. Show the materials with painted texture hints (knit stitches as small V marks, chunky yarn texture on the bloomers, canvas weave, crimped wool locks in the head wool). No other text.
MATERIALS AND COLORS — follow the material swatch strip reference closely (read its Korean labels):
- 블루머 (label 니트(하의)): CHUNKY hand-knit wool of thick twisted yarn, visible big knit stitches, matte, color burgundy-plum #6B2E49 (NOT dark purple). Knit-rib gathered leg openings.
- 블라우스 (label 니트(블라우스)): fine soft cream knit #F2E6DB with visible small knit rib / V-stitch texture, puffed shoulders, rib-knit cuffs and collar. NO zipper, NO center line down the front.
- 앞치마 (label 린넨/캔버스): coral-red #F16C66 linen-canvas with a visible woven texture, plus a small cream embroidered laurel-branch motif on the pocket (like the swatch). Cream cotton frill at the hem.
- 케이프: burgundy-plum #6B2E49 dense felted wool with a thick cream running stitch along the hem.
- 스티치 장식 (label 스티치): thick cream yarn running stitches, slightly raised; small accent stitches and X marks in dusty pink #D9A4A4.
- 리본 and 멜빵 끈: teal #6FBAA6 cotton ribbon tape.
- 단추 (label 단추 나무/수지): round wood/resin buttons, warm brown-amber, sewn with cream thread in a cross-stitch X.
- 방울 (label 금속): polished gold metal jingle bell #C89B3E with a slit and specular highlight.
- 다리 커프: cream knit rib bands with pink-red yarn running stitches.
- 머리 양털: REAL sheep fleece of dense crimped wool locks (like a real sheep's wool), dusty cream-pink, matte. NOT felt balls, NOT an afro of fine curly hair. SAME SIZE and silhouette as the head wool in the base body reference (compact cap with bangs), NOT bigger.
- 피부·귀: IGNORE the felt swatch for the body. She is a living creature, NOT a doll or plush toy: short fine natural animal fur with individual hairs and a soft sheen, like a black-faced sheep's face, color #4E4657. No seams on the body. Only the CLOTHES are knit/felt/cloth.
KEEP THE OUTFIT DESIGN EXACTLY as in the 1st reference (the user likes it): same garment shapes, sizes, lengths, puffiness, straps, pocket, frills, X marks and the same COLORS as the 1st reference (bloomers and capelet stay the same dark plum as there). Change ONLY the material textures as listed above (the hex colors above are only a guide; where they differ, keep the 1st reference colors).
SIDE VIEW ARM FIX (important): in a T-pose seen from the side the near arm points straight AT the viewer. Do NOT draw a sleeve hanging down and do not omit the hand. At SHOULDER HEIGHT draw the near arm end-on: the round puffed sleeve seen head-on with the cuff opening, and the mitten paw foreshortened in the middle of it, as one round shape overlapping the shoulder, at exactly the height of the arms in the front view. The far arm is hidden behind the body.
KEEP: proportions, height, head size, leg length of the base body; long floppy ears visible; golden eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS; mitten paws with pink pad in the front view; flat chest; tail poking out of the bloomers at the back. NO hood, NO back hair, NO glasses.

IMPORTANT fixes vs a previous attempt: (a) the head wool looked like knitted yarn / cable knit. The head wool is NOT knit and NOT yarn: paint it like the 3rd image's head wool (soft cloud-shaped sheep fleece, same size and outline), only adding fine crimped fleece-lock texture. (b) the blouse knit was too chunky (looked like a cable sweater): make it a FINE, thin cream knit with small stitches; only the bloomers are chunky knit. (c) keep the side-view arm end-on exactly as done: round sleeve opening with the paw inside, at shoulder height.
```

## 06_outfit_pbr_mat (최종 = 3차)

참고: 05(2차 또는 최종) · 00_ref_gpt_material · 10/02_tpose_headwool · 10/04_pbr_tpose_v1

```
Generate one image (use the image generation tool). Reference images:
1st = the clothed painted T-pose turnaround (MAIN reference: copy layout, silhouettes, garments, colors and the side-view end-on arm exactly).
2nd = material swatch strip with color palette (MATERIAL MASTER).
3rd = the bare base body turnaround with head wool (body proportions and head wool size master).
4th = an older PBR render (lighting and render look only; its head wool is too big, ignore that).

Physically based 3D render (PBR, Substance / Marmoset turntable look) of the clothed character: FRONT, SIDE (left profile), BACK at the same scale in the upper ~78% of a landscape image, labels 정면 / 측면 / 후면, one ground line, neutral studio lighting with soft key and rim light, light gray seamless background.
BOTTOM ROW: a material swatch row of small rounded square PBR swatches, each labeled in Korean under it: 블루머 니트, 블라우스 니트, 앞치마 린넨/캔버스, 케이프 펠트, 머리 양털, 피부·귀 털, 리본·끈, 단추 나무/수지, 방울 금속, 스티치. Spell the Korean exactly. No other text.
MATERIALS AND COLORS — follow the material swatch strip reference closely (read its Korean labels):
- 블루머 (label 니트(하의)): CHUNKY hand-knit wool of thick twisted yarn, visible big knit stitches, matte, color burgundy-plum #6B2E49 (NOT dark purple). Knit-rib gathered leg openings.
- 블라우스 (label 니트(블라우스)): fine soft cream knit #F2E6DB with visible small knit rib / V-stitch texture, puffed shoulders, rib-knit cuffs and collar. NO zipper, NO center line down the front.
- 앞치마 (label 린넨/캔버스): coral-red #F16C66 linen-canvas with a visible woven texture, plus a small cream embroidered laurel-branch motif on the pocket (like the swatch). Cream cotton frill at the hem.
- 케이프: burgundy-plum #6B2E49 dense felted wool with a thick cream running stitch along the hem.
- 스티치 장식 (label 스티치): thick cream yarn running stitches, slightly raised; small accent stitches and X marks in dusty pink #D9A4A4.
- 리본 and 멜빵 끈: teal #6FBAA6 cotton ribbon tape.
- 단추 (label 단추 나무/수지): round wood/resin buttons, warm brown-amber, sewn with cream thread in a cross-stitch X.
- 방울 (label 금속): polished gold metal jingle bell #C89B3E with a slit and specular highlight.
- 다리 커프: cream knit rib bands with pink-red yarn running stitches.
- 머리 양털: REAL sheep fleece of dense crimped wool locks (like a real sheep's wool), dusty cream-pink, matte. NOT felt balls, NOT an afro of fine curly hair. SAME SIZE and silhouette as the head wool in the base body reference (compact cap with bangs), NOT bigger.
- 피부·귀: IGNORE the felt swatch for the body. She is a living creature, NOT a doll or plush toy: short fine natural animal fur with individual hairs and a soft sheen, like a black-faced sheep's face, color #4E4657. No seams on the body. Only the CLOTHES are knit/felt/cloth.
KEEP THE OUTFIT DESIGN EXACTLY as in the 1st reference (the user likes it): same garment shapes, sizes, lengths, puffiness, straps, pocket, frills, X marks and the same COLORS as the 1st reference (bloomers and capelet stay the same dark plum as there). Change ONLY the material textures as listed above (the hex colors above are only a guide; where they differ, keep the 1st reference colors).
SIDE VIEW ARM FIX (important): in a T-pose seen from the side the near arm points straight AT the viewer. Do NOT draw a sleeve hanging down and do not omit the hand. At SHOULDER HEIGHT draw the near arm end-on: the round puffed sleeve seen head-on with the cuff opening, and the mitten paw foreshortened in the middle of it, as one round shape overlapping the shoulder, at exactly the height of the arms in the front view. The far arm is hidden behind the body.
KEEP: proportions, height, head size, leg length of the base body; long floppy ears visible; golden eyes with HORIZONTAL RECTANGULAR SHEEP PUPILS; mitten paws with pink pad in the front view; flat chest; tail poking out of the bloomers at the back. NO hood, NO back hair, NO glasses.

IMPORTANT: the head wool is REAL sheep fleece (crimped locks), NOT knitted yarn, NOT an afro of fine curls, same outline as the 3rd image. Blouse = FINE thin knit; only the bloomers are chunky knit. Body fur = real short animal hair, not plush. Side-view arm end-on at shoulder height with the paw visible inside the sleeve opening, exactly like the 1st image.
Second-attempt fixes: in the previous render (a) the head wool still looked like knitted yarn balls; render it as natural sheep fleece: crimped wavy wool locks with fine fibers, soft and airy, like a freshly sheared sheep, pinkish cream; (b) the blouse looked like a chunky cable sweater; make it a thin fine-gauge knit like a light cardigan; (c) the body fur looked like plush; render real short sheep face hair, sleek, lying flat, with fine strands and natural sheen. Keep everything else, including the swatch row.
```

## 07_outfit_parts_mat

참고: 05_outfit_tpose_mat · 02_outfit_parts · 00_ref_gpt_material

```
Generate one image (use the image generation tool). Reference images:
1st = the clothed T-pose turnaround with the final materials (MASTER for every garment's shape, color and material).
2nd = the previous rig-ready outfit parts sheet (copy its EXACT layout, cells, Korean titles, 앞/뒤 labels and rig-method notes).
3rd = material swatch strip.

Redraw the 2nd image with the SAME layout, cells, titles and notes, but every garment now uses the materials and colors of the 1st image:
블라우스(몸통) and 소매 좌/우 = fine cream knit with rib cuffs and collar, no zipper or center line; sleeves straight and horizontal as in the 2nd image.
케이프 = burgundy-plum felted wool with thick cream running stitch.
리본+방울 = teal cotton ribbon, polished gold metal bell.
앞치마 = coral-red linen-canvas with woven texture, cream embroidered laurel on the pocket, cream frill, back waist bow; no straps or buttons in this cell.
멜빵 끈 좌/우 = teal ribbon tape; draw only ONE style: two straight straps, plus a small inset showing how they cross in an X at the back.
단추 = round warm brown wood/resin buttons with cream thread cross-stitch X, front and back.
블루머(반바지) = chunky burgundy-plum hand knit, rib-knit leg openings, dusty-pink X stitch marks, tail hole at the back; no cuffs attached.
다리 커프 좌/우 = cream knit rib bands with pink-red running stitch.
Garments only, no body, no hood, no hair. Painted style with dark outlines, flat light gray background. Korean text spelled exactly as in the 2nd image.
```

# 3라운드 — 측면 손 (2026-12-15)

참고: 고칠 원본 한 장. 결과에서 측면 소매·손 둘레만 원본에 합성.

```
Generate one image (use the image generation tool). Reference image: the 1st image is the user-APPROVED character turnaround. Treat this as a precise EDIT of the 1st image.

Keep EVERYTHING exactly as in the 1st image: layout, size, all three views, the FRONT and BACK views untouched, the whole SIDE view untouched (head, head wool, ears, eyes, clothes, materials, colors, body, legs, tail, labels, ground line, swatch row if there is one), same rendering style.

The ONLY change: the near arm/hand in the SIDE view (the round sleeve-end shape at shoulder height). The character is in T-pose with arms straight out sideways and PALMS FACING DOWN, so in the side view the near arm points straight at the viewer and we look at the END of the arm:
- keep the round puffed sleeve with its cuff ring, seen head-on, at the same spot and size;
- inside the cuff, show the mitten paw seen from its FINGERTIPS: a dark furred rounded shape with 3 short finger notches along its front edge, the small thumb nub on the side toward her face (pointing forward);
- the PINK PALM PAD must NOT be visible (it faces the floor); at most a thin sliver of pink at the bottom edge of the paw;
- the paw is the same dark charcoal-plum fur as the rest of her body.
Nothing else changes.
```

# 4라운드 — 앞치마 문양 제거 (2026-12-15)

참고: 고칠 원본 한 장. 결과에서 바뀐 문양 자리만 원본에 합성.

```
Generate one image (use the image generation tool). Reference image: the 1st image is the user-APPROVED sheet. Treat this as a precise EDIT of the 1st image.

Keep EVERYTHING exactly as in the 1st image: layout, size, every view and every element, all materials, colors, labels, text and (if present) the material swatch row, same rendering style.

The ONLY change: REMOVE the small cream embroidered laurel / wheat-branch emblem from the coral-red apron, wherever it appears (on the apron pocket in the front view, on the side-view pocket, on the apron in any parts drawing, and on the apron canvas swatch in the swatch row if there is one). Where the emblem was, show plain coral-red linen-canvas with the same woven texture and shading. Keep the pocket itself, its outline and its dashed stitch line exactly as they are. Nothing else changes.
```
