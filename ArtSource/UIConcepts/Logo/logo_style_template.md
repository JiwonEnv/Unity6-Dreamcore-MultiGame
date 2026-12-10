# 로고 스타일 템플릿 (2026-12-10 확정)

사용자가 고른 기준 시안: `04_cutout_transparent.png` (게임 로고), 블로그 헤더는 `03_blog_header.png`.
게임 이름이 바뀌어도 이 스타일로 다시 뽑을 수 있게 정리한 것. `{KO}`·`{EN}` 만 바꿔서 코덱스에 보내면 됨.

## 스타일 핵심
- 한글 제목: 굵고 둥근 털실(꽈배기 니트) 글자, 리넨 크림색, 글자마다 분홍 점선 홈질, 라벤더·분홍 얼룩 조금
- 외곽선: 두꺼운 진한 자두색(plum) 테두리 → 어떤 배경에 올려도 읽힘
- 영문 부제: 크림색 옷 라벨 리본(양 끝 V자 컷, 분홍 점선 테두리) 안에 둥근 굵은 자두색 대문자
- 장식: 리본 오른쪽 끝에서 분홍 실이 나와 X자로 꿰맨 분홍 단추 하나
- 색: 자두 #5E2A4E · 리넨 크림 #F3E7D3 · 더스티 핑크 #D9A3A8 · 약간의 라벤더
- 배경: 투명

## 게임 로고 프롬프트 (투명 배경)
```
Generate ONE image with your image generation tool (do not write code, do not edit or create any files).
A GAME LOGO / TITLE for an original indie co-op game. Exact text, spelled exactly, legible, NO other text at all:
Korean title (large, main): {KO}
English subtitle (small, under it): {EN}
Style: handmade sewing-workshop dreamcore. Korean title letters are made of chunky soft yarn / knitted cable-knit wool (visible twisted yarn strands, slightly fuzzy edges), rounded and friendly, linen-cream yarn with a pink dashed running stitch along each stroke and a few soft lavender/pink color patches, every letter wrapped in a thick solid dark plum outline. The English subtitle sits on a flat linen-cream clothing-label ribbon with V-cut ends and a pink dashed running-stitch border, in bold rounded plum capitals. A pink twisted thread trails from the right end of the ribbon to a small pink round button sewn with an X stitch. Palette ONLY: plum (#5E2A4E), linen cream (#F3E7D3), dusty pink (#D9A3A8), a touch of muted lavender. Readable at small size, strong silhouette. Do NOT copy any existing game's logo, characters, or ornaments.
Use a transparent background. If transparency is not supported, use a PERFECTLY FLAT SOLID pure white (#FFFFFF) background with NO shadows, texture, vignette or glow.
```

## 블로그 헤더 프롬프트 (3:1)
위 공통 문단 + 아래:
```
WIDE banner, about 3:1 landscape. Oil-pastel dreamcore night sewing workshop scene softly blurred behind: warm desk lamp glow, pink-violet moon window, thread spools, a dozing small original plush doll on the right side. The logo on the left-center. A dashed stitch line runs along the bottom edge of the banner. Logo must stay very legible over the scene.
```

## 후처리
- 코덱스 투명 PNG는 글자 알파가 251~253으로 나옴 → 0이 아닌 알파를 255 기준으로 늘려서 불투명하게 (`a*255/251`, 최대 255).
- 글자 속 구멍(ㅁ·ㅇ 등)은 자두색으로 채워져 나옴. 필요하면 손으로 지움.
