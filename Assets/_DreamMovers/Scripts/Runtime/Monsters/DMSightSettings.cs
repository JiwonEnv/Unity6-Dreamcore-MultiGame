using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How something sees (<see cref="DMSightSense"/>): layers laid over each other, each with its reach, width and how fast it
    /// notices. The strongest layer a doll is in counts. The first version is the candlestick butler's.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Sight (시야)", fileName = "DMSight_New")]
    public class DMSightSettings : ScriptableObject
    {
        [Serializable]
        public class Layer
        {
            [Tooltip("기록에 나오는 이름.")]
            public string name;
            [Tooltip("보이는 거리(m).")]
            [Min(0f)] public float range = 10f;
            [Tooltip("보는 쪽에서 좌우로 이 각도까지 보인다.")]
            [Range(0f, 180f)] public float halfAngle = 30f;
            [Tooltip("알아채는 빠르기. 1이 가장 잘 보이는 빛 속이다.")]
            [Min(0f)] public float rate = 1f;
            [Tooltip("웅크린 인형을 알아채는 빠르기.")]
            [Min(0f)] public float crouchedRate = 1f;
            [Tooltip("켜면 눈이 아니라 발에서 바닥을 따라 재고, 위아래 한계를 보지 않는다. 바로 옆을 느끼는 감각에 쓴다.")]
            public bool fromFeet;
        }

        [Tooltip("눈높이(m).")]
        [Min(0f)] public float eyeHeight = 1.78f;
        [Tooltip("눈이 몸 가운데보다 앞으로 나온 거리(m).")]
        [Min(0f)] public float eyeForward = 0.1f;
        [Tooltip("아래로 내려다볼 수 있는 각도.")]
        [Range(0f, 90f)] public float lookDown = 75f;
        [Tooltip("위로 올려다볼 수 있는 각도.")]
        [Range(0f, 90f)] public float lookUp = 35f;
        [Tooltip("겹쳐 놓은 시야. 여러 겹에 들면 가장 빠른 것으로 친다. 집사는 첫 겹이 촛불 빛의 거리와 너비다.")]
        public List<Layer> layers = new List<Layer>
        {
            new Layer { name = "light", range = 10f, halfAngle = 32f },
            new Layer { name = "side", range = 6f, halfAngle = 60f, rate = 0.35f, crouchedRate = 0.35f },
            new Layer { name = "near", range = 1.5f, halfAngle = 100f, crouchedRate = 0.5f, fromFeet = true },
        };

        /// <summary>The farthest any layer reaches.</summary>
        public float Reach
        {
            get
            {
                float reach = 0f;
                foreach (Layer layer in layers)
                {
                    reach = Mathf.Max(reach, layer.range);
                }
                return reach;
            }
        }
    }
}
