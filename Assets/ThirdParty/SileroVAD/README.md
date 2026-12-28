# Silero VAD v6.3

소리에서 사람의 말이 있는 부분을 가려내는 작은 모델이에요. 몬스터가 목소리를 흉내 낼 말을 고를 때만 써요. 게임 안에서만 돌고 아무것도 밖으로 보내지 않아요.

- 만든 곳: https://github.com/snakers4/silero-vad (태그 v6.3, `src/silero_vad/data/silero_vad_16k.safetensors`. Unity가 읽도록 이름 끝만 `.bytes`로 바꿨어요)
- 라이선스: MIT (`LICENSE.txt`)
- 쓰는 코드: `Assets/_DreamMovers/Scripts/Runtime/Voice/DMSileroSpeech.cs`, `DMSileroNet.cs`
