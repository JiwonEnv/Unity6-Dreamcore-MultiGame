using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What a kind of task needs, laid out beside the starts when the dream has that task, so it can always be done.</summary>
    [Serializable]
    public class DMTaskTools
    {
        [Tooltip("어떤 할 일이 있을 때 놓이나.")]
        public DMObjectiveKind kind;
        [Tooltip("도구 프리팹 (Gameplay 폴더). 적힌 순서대로 한 줄로 놓인다.")]
        public NetworkObject[] tools = new NetworkObject[0];
        [Tooltip("첫 도구의 자리 (m, 현관 홀의 가운데가 기준. X는 오른쪽, Y는 높이, Z는 앞).")]
        public Vector3 first = new Vector3(-2.6f, 0.6f, -1.5f);
        [Tooltip("다음 도구까지의 간격 (m, 앞쪽으로).")]
        [Min(0.1f)] public float step = 1.2f;
        [Tooltip("이 인원부터 첫 번째 도구를 하나 더 놓는다. 0이면 더 놓지 않는다.")]
        [Range(0, 4)] public int oneMoreFrom;
    }
}
