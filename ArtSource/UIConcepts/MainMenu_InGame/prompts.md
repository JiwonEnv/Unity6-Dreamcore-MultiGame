# 실제 게임 화면 메인 메뉴 — 코덱스에 보낸 프롬프트 (2026-12-10)

codex-cli 0.162.1, `codex exec --sandbox read-only`. 각 요청 = 공통 + 시안별. 인형 초안 파일은 첨부하지 않고 글로만 설명.

## 본 시안 3장 — 공통
```
Generate ONE image with your image generation tool (do not write code, do not edit or create any files). Wide 16:9 landscape (1920x1080 aspect).
It must look like an ACTUAL IN-GAME SCREENSHOT of a shipped PC game main menu made in Unity: a real-time 3D background scene (Unity URP, stylized 3D, with an oil-pastel and colored-pencil post-process look, overexposed soft pastels, darkness used only as contrast, real-time lighting, depth of field, floating dust) and on top a separate flat 2D UI overlay (UI Toolkit style). Not a painted illustration, not a poster. The UI covers only 30-40% of the screen; the background staging is the star. All UI stays inside a 5% safe margin from the screen edges. The menu is a VERTICAL list (gamepad up/down), and the currently selected item is clearly highlighted.
Game: original co-op physics game "꿈 수거반" (Dream Movers). A fantasy dream-request workshop whose owner sews plush dolls and brings them to life; the players are these plush doll workers.
Player doll (original design): small handmade plush of linen and cotton stuffing, round sewn-on button eyes, small X-stitched mouth, stitched seam across the belly, a hood with big round mouse ears, a long thin tail.
Sewing-workshop UI language: fabric patches, dashed running-stitch borders, buttons, name-tag / clothing labels.
Exact Korean text, rendered exactly and legibly, and no other text at all:
Title: 꿈 수거반
Menu (top to bottom): 혼자 하기 / 친구와 하기 / 친구 방 참가 / 설정 / 크레딧 / 종료
Small player nickname tag: 인형2655
Tiny version text at bottom-right: v0.1
Do NOT copy any existing game's characters, logos or layouts. No castle silhouettes.
```

### d1
```
Concept 1 "밤의 공방 작업대" (night workshop worktable): camera at the height of the worktable, framed as if slowly trucking sideways. A single desk lamp is the only warm light, dust in the air, a window behind showing dreamy pink-violet moon halo light. On the worktable the plush doll sits dozing, with thread spools, a pincushion and paper dream-request letters around it. UI: on the left, a vertical fabric ribbon hangs from the top with cloth label menu items sewn onto it; the selected item 혼자 하기 has a sewing pin next to it and brighter fabric. The menu area has a soft dark gradient behind it for legibility. Title 꿈 수거반 embroidered above the ribbon. Nickname tag 인형2655 small near the bottom-left. Background dark and warm.
```

### d2
```
Concept 2 "옷장 문틈" (wardrobe door gap, dark fairy tale): the camera is inside a wardrobe looking out through the gap of a slightly open door into the workshop. Foreground: dark silhouettes of clothes on hangers. Through the gap: the moment the shadow of a tall butler monster passes by, an ORIGINAL design with a candlestick for a head (a lit candle where the head should be), long thin limbs, holding a candle; its long shadow falls across the workshop floor. UI: on the left side, a hanger rail where cream fabric labels hang vertically one under another as the menu; only the selected label 친구와 하기 is lit warmly by candlelight, the others are dim but still readable. Title 꿈 수거반 as an embroidered label at the top-left. Nickname tag 인형2655 on a small tag. Tense but text crisp and legible.
```

### d3
```
Concept 3 "출동 장치 앞" (in front of the dispatch device, border between workshop and dream): on the right side of the screen stands the dispatch device, a large antique music-box / mirror-door machine that was struck by lightning and patched with fabric and stitches; it glows, and through it you see an overexposed oil-pastel colored dream: a corridor of an antique mansion in bright pastel light. The left side is the dark, warm workshop; the right side is the bright pastel dream: this contrast is the key. Three or four plush dolls (same doll design in different fabric colors) gather in front of the device, seen from behind or three-quarter. UI: the menu sits on a stitched patchwork fabric panel at the bottom-left; selected item 혼자 하기 highlighted with a stitch outline. Title 꿈 수거반 embroidered at the top-center. Nickname tag 인형2655 near the menu panel.
```

## 추가: 상태별 연출 화면 6장 (extra_states/) — 공통
```
Generate ONE image with your image generation tool (do not write code, do not edit or create any files). Wide 16:9 landscape (about 1672x941).
This must look like an ACTUAL IN-GAME SCREENSHOT of a shipped PC game main menu: a real-time 3D background scene (stylized 3D rendered in Unity URP, soft real-time lighting, depth of field, volumetric light, slight film grain) with a separate flat 2D UI overlay layer on top, aligned to a clean grid inside safe margins. The UI must be readable over the 3D scene (use a soft dark vignette or a fabric panel behind the UI). Not a flat illustration, not a poster.
Game: original co-op physics game "꿈 수거반" (Dream Movers). Story: a fantasy dream-request workshop. Its owner sews plush dolls and brings them to life. Lightning broke the workshop's dispatch device, so the owner woke up more dolls: the players are these plush doll workers.
Player doll (original design): small handmade plush, linen/felt body, round sewn-on button eyes, little X-stitched mouth, hooded outfit with big round mouse-like ears on the hood, long thin tail, stitched seam across the belly, cross-stitches on the arms.
Mood: dreamcore + dark fairy tale. Overexposed soft pastels (cream, plum, dusty pink, faded lilac), darkness only as contrast. Sewing-workshop UI language: fabric patch buttons, dashed running-stitch borders, buttons, thread, sewing pins, clothing labels.
Exact Korean text, rendered exactly and legibly, no other text:
Title: 꿈 수거반
Menu: 혼자 하기 / 친구와 하기 / 친구 방 참가 / 설정 / 크레딧 / 종료
Small player nickname tag: 인형2655
Do NOT copy existing games' characters, logos or screen layouts (no Sackboy, Kirby, Yoshi, Tearaway, It Takes Two, Little Nightmares characters or logos). No castles.
```

### a1
```
Concept A "깨어나는 작업대" (the waking worktable), IDLE state. 3D background: the owner's sewing worktable at night, seen at eye level from slightly above, camera placed right of center. The player doll lies half-finished on the table among fabric scraps, a needle still in thread, an old sewing lamp casting a warm cone of light; a tall window behind shows a stormy purple dream sky with a faint distant lightning flash. Foreground spools and scissors are blurred by depth of field. UI overlay on the LEFT third: title 꿈 수거반 as an embroidered fabric label at top-left, then a vertical list of six fabric-patch buttons; 혼자 하기 is highlighted (a running stitch drawn around it, a sewing pin beside it). Nickname tag 인형2655 bottom-right as a small clothing label. Generous empty space so the scene breathes.
```

### a2
```
Concept A "깨어나는 작업대" (the waking worktable), TRANSITION moment after pressing 혼자 하기. Same 3D worktable scene at night, but the camera has pushed in close on the plush doll: a lightning flash from the window fills the room with cold light, the doll's button eyes catch a glint and it is sitting up, waking. Loose threads float in the air. The UI overlay is fading out: the six fabric-patch menu buttons on the left are sliding left and becoming transparent, only the pressed button 혼자 하기 is still visible with its stitch border complete. Title 꿈 수거반 small and faded at the top-left. No other text.
```

### b1
```
Concept B "고장 난 출동 장치" (the broken dispatch device), IDLE state. 3D background: the center of the workshop is a huge broken dispatch device made from an antique sewing machine fused with a wardrobe door; a swirling soft-pastel dream portal glows weakly inside, patched with fabric and tape, small sparks. Dream-request letters (envelopes sealed with buttons) slowly float out of it. In front, four empty wooden spool stools in a row; the player doll sits on one of them, the other three are empty (seats for friends). Wide shot, low camera, slow-motion particles. UI overlay at the BOTTOM-LEFT: title 꿈 수거반 as a stitched fabric banner above a vertical list of six patch buttons; 친구와 하기 highlighted with a thread running around it. Nickname tag 인형2655 top-right as a small fabric label.
```

### b2
```
Concept B "고장 난 출동 장치" (the broken dispatch device), FRIENDS state after pressing 친구와 하기. Same 3D scene: the broken sewing-machine wardrobe dispatch device now glows brighter, the portal turns brighter pastel. On the four spool stools, the player doll sits and three more plush dolls (same doll design but in different fabric colors: mint, mustard, lilac) are appearing as ghostly stitched outlines being sewn into existence, needle-and-thread light lines. UI overlay: the left menu is collapsed; a small fabric panel at the bottom-left shows a stitched label 친구와 하기, and under each spool stool there is a small name tag; only the player's tag shows 인형2655, the other three tags are blank. Title 꿈 수거반 small at the top-left.
```

### c1
```
Concept C "진열장 선반" (the display shelf), IDLE state. 3D background: a tall old glass display cabinet in the workshop, partly cracked, its shelves lit from inside with soft overexposed pastel light, dust floating. On the middle shelf, the player doll stands in a little spotlight like an exhibit; other shelves hold recovered dream objects (a tiny carousel horse, a music box, a moon-shaped lamp, a jar of stars) as silhouettes. The camera looks straight at the cabinet with slight parallax, glass reflections, very shallow depth of field. UI overlay on the RIGHT side over a translucent linen panel: title 꿈 수거반 embroidered at top, then six fabric-tag buttons, 친구 방 참가 highlighted with a pin. Nickname tag 인형2655 hanging from the doll's wrist as a tiny clothing label in the 3D scene.
```

### c2
```
Concept C "진열장 선반" (the display shelf), SETTINGS state after pressing 설정. Same 3D display cabinet scene, but the camera has rotated and slid to the side so the cabinet glass door swings open toward the viewer; the background goes darker and blurrier, warm candle light on one side. The UI overlay becomes a large open sewing-box lid panel in the center-right with a stitched title label 설정 and a few blank fabric slider tracks made of thread with button knobs (no extra text on them). The small title 꿈 수거반 remains at top-left. Nickname tag 인형2655 small at bottom-right.
```
