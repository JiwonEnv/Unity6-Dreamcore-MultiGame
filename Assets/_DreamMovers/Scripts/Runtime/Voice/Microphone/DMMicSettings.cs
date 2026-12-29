using UnityEngine;

namespace DreamMovers
{
    /// <summary>How the own voice is recorded and sent (every number of it). How others sound: <see cref="DMVoiceSettings"/>.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Microphone (마이크)", fileName = "DMMic")]
    public class DMMicSettings : ScriptableObject
    {
        const string ResourceName = "DMMic";
        static DMMicSettings current;

        [Header("보내기")]
        [Tooltip("켜면 게임이 직접 녹음하지 않고 Steam의 음성을 쓴다. 이때 마이크는 Steam 설정에서만 고를 수 있다. 같은 방의 모두가 같아야 한다.")]
        public bool useSteam;
        [Tooltip("1초에 보내는 점의 수. 16000이면 전화보다 또렷하다. 높이면 그만큼 인터넷을 더 쓴다. 같은 방의 모두가 같아야 한다.")]
        [Range(8000, 24000)] public int rate = 16000;
        [Tooltip("한 번에 보내는 길이(초). 길면 인터넷을 조금 덜 쓰고 늦게 들린다.")]
        [Range(0.01f, 0.04f)] public float pieceSeconds = 0.02f;

        [Header("잡음")]
        [Tooltip("이보다 작은 소리는 보내지 않는다. 컴퓨터 팬 소리가 들리면 올리고, 작은 말이 끊기면 내린다.")]
        [Range(0f, 0.05f)] public float quietBelow = 0.004f;
        [Tooltip("조용해지고도 이만큼(초)은 더 보낸다. 말끝이 잘리지 않게.")]
        [Range(0f, 2f)] public float quietAfter = 0.4f;
        [Tooltip("이보다 낮은 소리(Hz)를 줄인다. 책상 울림 같은 웅웅거림.")]
        [Range(20f, 200f)] public float lowCut = 80f;

        [Header("켜고 끄기")]
        [Tooltip("말하기 키를 뗀 뒤에도 이만큼(초)은 더 보낸다.")]
        [Range(0f, 1f)] public float tailSeconds = 0.2f;
        [Tooltip("말하기를 멈춘 뒤 마이크를 이만큼(초) 켜 둔다. 켤 때마다 잠깐 걸려서, 바로 다시 말할 때 첫마디가 잘리지 않게.")]
        [Range(0f, 120f)] public float keepOpenSeconds = 20f;

        [Header("설정의 마이크 테스트")]
        [Tooltip("이 크기의 목소리에서 막대가 가득 찬다. 작게 하면 조용히 말해도 가득 찬다.")]
        [Range(0.01f, 0.5f)] public float barFull = 0.12f;
        [Tooltip("말을 멈추면 막대가 줄어드는 빠르기. 1 = 1초에 가득에서 빈 칸까지.")]
        [Range(0.2f, 10f)] public float barFall = 2f;
        [Tooltip("내 목소리를 들려줄 때 쓰는 음성 설정. 친구가 듣는 것과 같은 것.")]
        public DMVoiceSettings heardWith;

        public int PieceSamples => Mathf.RoundToInt(rate * pieceSeconds) & ~1;

        public static DMMicSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMMicSettings>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: using the default numbers");
                        current = CreateInstance<DMMicSettings>();
                    }
                }
                return current;
            }
        }
    }
}
