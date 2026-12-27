using UnityEngine;

namespace DreamMovers
{
    /// <summary>One antique: its name, value, weight, look and how it breaks. One asset per antique (Data/Valuables).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Valuable (골동품)", fileName = "DMValuable_New")]
    public class DMValuableData : ScriptableObject
    {
        [Header("기본")]
        [Tooltip("화면에 나오는 이름 (20자 안쪽).")]
        public string displayName = "골동품";
        [Tooltip("온전할 때의 가치.")]
        [Min(0)] public int value = 1000;
        [Tooltip("무게(kg). 한 명이 드는 힘은 20kg이라, 넘으면 둘이 필요하다.")]
        [Min(0.1f)] public float massKg = 2f;
        [Tooltip("이 속도(m/s) 이상으로 부딪히면 금이 간다. 낮을수록 약하다.")]
        [Min(0.5f)] public float crackSpeed = 3.5f;

        [Tooltip("어울리는 방. 맵 생성기에 적힌 이름(ClockStudy 등, 방 이름 목록과 같은 이름). 여기에 놓일 때가 많다. 비우면 어디에나 놓인다.")]
        public string homeRoom = "";

        [Header("모양 (모델이 생기기 전까지 쓰는 도형)")]
        public DMShape shape = DMShape.Cube;
        [Tooltip("전체 크기(m): 너비, 높이, 깊이.")]
        public Vector3 size = new Vector3(0.3f, 0.3f, 0.3f);
        public Color tint = new Color(0.9f, 0.75f, 0.45f);
        [Tooltip("0 = 반짝임(유리·광낸 금속), 1 = 무광.")]
        [Range(0f, 1f)] public float roughness = 0.6f;
        [Range(0f, 1f)] public float metallic;

        [Header("부품 프리셋 (비우면 프리팹에 있는 것)")]
        public DMBreakPreset breakPreset;
        public DMNoisePreset noisePreset;
        public DMShardPreset shardPreset;

        /// <summary>What every machine needs to know, sent with the spawn.</summary>
        public DMValuableSpec ToSpec() => new DMValuableSpec
        {
            Name = displayName,
            Shape = shape,
            Size = size,
            MassKg = massKg,
            Value = value,
            Tint = tint,
            Roughness = roughness,
            Metallic = metallic
        };
    }
}
