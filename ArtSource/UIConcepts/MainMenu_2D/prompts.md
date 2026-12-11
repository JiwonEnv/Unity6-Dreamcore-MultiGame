# 메인 메뉴 2D·텍스트 UI — 코덱스에 보낸 프롬프트 (2026-12-10)

codex-cli 0.162.1, `codex exec --sandbox read-only`. 각 요청 = 공통 + 배치별. 인형 초안 파일은 첨부하지 않고 글로만 설명.

## 본 시안 3장 — 공통
```
Generate ONE image with your image generation tool (do not write code, do not edit or create any files). Wide 16:9 landscape (1920x1080 feel).
An ACTUAL IN-GAME SCREENSHOT of a shipped PC game MAIN MENU made in Unity, with two clearly separate layers:
(1) BACKGROUND: a real-time 3D scene (Unity URP) with a STRONG oil-pastel and colored-pencil post-process (visible pastel strokes and paper grain over everything, overexposed soft pastels, darkness only as contrast). Scene: a night dream-request workshop, a single warm desk lamp, dust floating in the light, a window with a pink-violet moon halo. On the worktable sits a dozing small handmade plush doll (ORIGINAL design: linen body, round sewn-on button eyes, small X-stitched mouth, stitched seam across the belly, hood with big round mouse ears, long thin tail) among thread spools, a pincushion and paper letters. Depth of field.
(2) UI: STRICTLY FLAT 2D GRAPHICS AND TEXT, crisp and clean, no pastel strokes on it, clearly on top of the scene. Allowed: flat single-color shapes, dashed running-stitch outlines, flat circular 2-hole button icons, flat rectangular name-tag / clothing-label shapes, thin thread lines, typography. FORBIDDEN in the UI: 3D props (hangers, pincushions, ribbons), perspective, bevels, drop shadows that fake depth, realistic fabric texture.
Menu is a VERTICAL list (gamepad up/down) with a clearly visible selected item. Fonts: title in a rounded handwritten / embroidery-like Korean display font; menu in a readable rounded Korean gothic font.
Exact Korean text, rendered exactly and legibly, no other text at all:
Title: 꿈 수거반
Menu (top to bottom): 혼자 하기 / 친구와 하기 / 친구 방 참가 / 설정 / 크레딧 / 종료
Small player nickname: 인형2655
Tiny version text at bottom-right: v0.1
All UI inside a 5% safe margin. Do NOT copy any existing game's logo, characters or unique ornaments. No castle silhouettes.
```

### l1
```
Layout 01 "left list" (structure inspired by text-only gothic indie main menus: plain text vertical list, small ornaments flanking only the selected item, background is the star). Title 꿈 수거반 at top-left. Below it, menu items as plain cream text with no backgrounds. Only the selected item 혼자 하기 sits on a flat cream clothing-label rectangle with a dashed stitch outline, with a small flat button icon on its left and a short flat thread line on its right. Only the left side of the screen gets a soft dark gradient. Nickname 인형2655 small at bottom-left. The doll and lamp on the right two-thirds.
```

### l2
```
Layout 02 "center label" (structure inspired by fabric-patch craft-game menus: flat cloth labels with bold rounded letters, dashed stitch borders, selected item color-inverted). In the lower center, one large flat clothing-label-shaped panel: flat cream fill, dashed stitch border, two small button holes at the top edge. Inside it, the vertical menu in bold rounded dark plum letters; the selected item 친구와 하기 is color-inverted (flat plum bar with cream text, dashed stitch outline). Title 꿈 수거반 above the panel, centered, in large cream letters. Nickname 인형2655 as a small flat name-tag shape at top-right. The doll and lamp visible above and around the panel.
```

### l3
```
Layout 03 "minimal text" (structure inspired by hand-drawn cozy indie game menus: bold hand-lettered title, simple flat hand-drawn icons, only 2-3 flat color areas). Most minimal: text only. Title 꿈 수거반 large at the upper center in bold rounded hand-lettering (cream with a thin plum outline). Menu small, right-aligned at the bottom-right. In front of the selected item 설정 a thin thread line is drawn ending in one small flat button icon. No panels at all, just a very soft flat dark band behind the menu. Nickname 인형2655 tiny at bottom-left. The background staging is the star: the doll and lamp fill the frame.
```

## 추가: 배경이 다른 3장 (extra_other_bg/) — 공통
```
Generate ONE image with your image generation tool (do not write code, do not edit or create any files). Wide 16:9 landscape.
An ACTUAL IN-GAME SCREENSHOT of a shipped PC game MAIN MENU made in Unity: real-time stylized 3D background scene (Unity URP, oil-pastel / colored-pencil post-process look, overexposed soft pastels, darkness only as contrast, depth of field, floating dust).
THE UI IS STRICTLY FLAT 2D GRAPHICS AND TEXT, like a clean modern game HUD overlay: flat vector shapes, flat color fills, thin lines, typography. NO 3D objects in the UI, NO photoreal fabric, NO hanging tags, NO ribbons with depth, NO drop-shadowed props, NO embossed buttons. The menu items are just text lines. The sewing theme is shown only with minimal flat 2D motifs: a thin dashed running-stitch line, a small flat 2-hole button icon, a tiny flat needle-and-thread icon. A soft flat dark gradient behind the UI for legibility. UI covers only 25-35% of the screen, inside a 5% safe margin; the 3D background staging is the star.
Menu is a VERTICAL list for gamepad up/down; the selected item is clearly highlighted (brighter cream text plus a flat button icon marker and a dashed stitch underline); unselected items are muted.
Typography: a rounded, slightly handwritten Korean display font for the title, a clean readable Korean sans/rounded font for menu items. Cream text on dark.
Exact Korean text, rendered exactly and legibly, no other text at all:
Title: 꿈 수거반
Menu (top to bottom): 혼자 하기 / 친구와 하기 / 친구 방 참가 / 설정 / 크레딧 / 종료
Small player nickname: 인형2655
Tiny version text at bottom-right: v0.1
Game: original co-op physics game; a fantasy dream-request workshop whose owner sews plush dolls and brings them to life; players are these plush doll workers. Player doll (original design): small handmade linen plush, round sewn-on button eyes, small X-stitched mouth, stitched seam across the belly, a hood with big round mouse ears, long thin tail.
Do NOT copy any existing game's characters, logos or layouts. No castle silhouettes.
```

### p1
```
Background "밤의 공방 작업대": camera at worktable height, a single warm desk lamp, dust in the light, a window with pink-violet moon halo. The plush doll sits dozing on the worktable among thread spools, a pincushion and paper dream-request letters, placed in the right two-thirds. Layout: title 꿈 수거반 at top-left, menu list left-aligned under it on the left, selected item 혼자 하기. Nickname 인형2655 bottom-left with a tiny flat button icon. v0.1 bottom-right.
```

### p2
```
Background "옷장 문틈" (dark fairy tale): the camera is inside a dark wardrobe looking out through the gap of a slightly open door; dark hanging-clothes silhouettes in the foreground; through the gap, a NIGHT workshop lit by a single candle, and the long shadow of a tall original butler monster with a lit candlestick for a head passing by. Tense, dim, but the UI text stays crisp. Layout: title 꿈 수거반 at top-left, menu list on the left over the dark wardrobe interior, selected item 친구와 하기 (its button icon marker glows warm like candlelight). Nickname 인형2655 at top-right, small. v0.1 bottom-right.
```

### p3
```
Background "출동 장치 앞": the right half shows a large antique music-box / mirror-door dispatch machine, struck by lightning and patched with fabric and stitches, glowing; through it an overexposed pastel dream: an antique mansion corridor. The left half is a DARK, warm, dim workshop (strong contrast: dark left, bright right). Three or four plush dolls in different fabric colors stand in front of the machine, seen from behind. Layout: title 꿈 수거반 centered at the top, menu list at the bottom-left over the dark side, selected item 혼자 하기. Nickname 인형2655 above the menu, small. v0.1 bottom-right.
```
