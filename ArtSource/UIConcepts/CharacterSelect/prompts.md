# 캐릭터 선택 — 코덱스에 보낸 프롬프트 (2026-12-10)

codex-cli 0.162.1, `codex exec --sandbox read-only`. 각 요청 = 공통 + 배치별. 재시도 없음.

## common
```
Generate ONE image with your image generation tool (do not write code, do not edit or create any files). Wide 16:9 landscape (1920x1080 feel).
An ACTUAL IN-GAME SCREENSHOT of a shipped PC co-op game's CHARACTER SELECT screen made in Unity, with two clearly separate layers:
(1) BACKGROUND: a real-time 3D scene (Unity URP) with a STRONG oil-pastel and colored-pencil post-process (visible pastel strokes and paper grain over everything, overexposed soft pastels, darkness only as contrast, floating dust, depth of field). Setting: a night dream-request sewing workshop inside an antique mansion, whose owner sews plush dolls and brings them to life.
FOUR ORIGINAL handmade plush clown dolls stand in a row, left to right, each on its own small round pedestal, all facing the camera, evenly spaced across the middle of the screen: a grey MOUSE clown (big round ears, long thin tail, red and blue patchwork outfit), a brown BEAR clown (round ears, brown and blue outfit), a green FROG clown (wide head, yellow and sky-blue outfit), a white RABBIT clown (long floppy ears, light pink and violet outfit). All dolls: linen/felt bodies, round sewn-on button eyes, small X-stitched mouths, visible stitched seams, clown collars. The 2nd doll (bear) is the one this player picked: it is lit by a warm spotlight and stands slightly taller. The 4th doll (rabbit) is taken by another player: dimmed and greyish.
(2) UI: STRICTLY FLAT 2D GRAPHICS AND TEXT, crisp and clean, no pastel strokes on it, clearly on top of the scene. Allowed: flat single-color shapes, dashed running-stitch outlines, flat circular 2-hole button icons, flat rectangular clothing-label / name-tag shapes, thin thread lines, typography. FORBIDDEN in the UI: 3D props, perspective, bevels, fake-depth drop shadows, realistic fabric texture. Cream text on dark, plum accents, same family as a menu that uses cream labels with dashed stitch borders and plum color-inverted selection.
Fonts: title in a rounded handwritten / embroidery-like Korean display font; everything else a readable rounded Korean gothic font.
Exact Korean text, rendered exactly and legibly, no other text at all:
Title: 캐릭터 선택
Under each doll, a small flat name label: 쥐 광대 / 곰 광대 / 개구리 광대 / 토끼 광대
Small owner tags: under 곰 광대 the tag 인형2655 ; under 토끼 광대 the tag 솜뭉치
Bottom bar: flat arrow icons left and right of the big selected name 곰 광대, and a flat button 준비
Small panel heading: 방에 있는 사람 , listing 인형2655 and 솜뭉치
All UI inside a 5% safe margin; UI covers at most 30% of the screen, the 3D staging is the star. Do NOT copy any existing game's logo, characters or layout. No castle silhouettes.
```

## a
```
Background A "작업대 진열 (workbench display)": the same night workshop as the main menu, camera at worktable height. The four dolls stand on four big wooden THREAD SPOOLS used as pedestals, on a long worktable, under one warm desk lamp, with scissors, pincushion, measuring tape and paper dream-request letters around. A window with a pink-violet moon halo behind. Cozy, warm, calm.
Layout: title 캐릭터 선택 at top-left. Name labels as small flat cream clothing-label rectangles with dashed stitch outline under each doll; the selected 곰 광대 label is color-inverted (plum with cream text). The room panel 방에 있는 사람 small at top-right. Bottom-center bar: arrows, big selected name, and a flat plum 준비 button with a dashed stitch outline.
```

## b
```
Background B "옷장 피팅룸 (wardrobe fitting room)": a huge antique wardrobe stands wide open like a small theatre stage, its inside lined with faded floral wallpaper, hanging tiny doll costumes and hats in the back. The four dolls stand on four small velvet hat-boxes inside the open wardrobe, an oval antique mirror on one door, a dress form on the side, warm candle-like light from inside the wardrobe, the rest of the room dark and dreamy. Slightly theatrical, fairy-tale.
Layout: title 캐릭터 선택 at top-center. Name labels as small flat cream name tags hanging from a thin flat thread line that runs straight across the screen above the dolls' heads (flat 2D line, not 3D); the selected 곰 광대 tag is plum with cream text and a flat button icon. The room panel 방에 있는 사람 at the left edge, vertical. Bottom-right: arrows with the big selected name and the 준비 button.
```

## c
```
Background C "괘종시계 앞 (before the grandfather clock)": a tall antique grandfather clock dominates the center back, its glass door open, the pendulum slowly swinging, a pale glowing dial like a moon, patched with fabric and stitches. The clock is the gate the dolls go through to enter dreams. The four dolls stand on four round wooden platforms in a shallow arc in front of it, on an old mansion parquet floor; dim mansion hallway with wallpaper and picture frames fading into darkness at the sides, soft pastel glow from the clock. Dreamcore, quiet, a bit eerie but gentle.
Layout: title 캐릭터 선택 at top-left, small. Name labels as flat cream rounded rectangles with dashed stitch outline under each doll; selected 곰 광대 label is plum with cream text. The room panel 방에 있는 사람 small at top-right with flat button icons as bullets. Bottom-center bar on a soft flat dark band: arrows, big selected name, and the 준비 button.
```
