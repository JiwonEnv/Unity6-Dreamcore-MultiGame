using System;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>A tool that lies somewhere in every dream.</summary>
    [Serializable]
    public class DMFoundTool
    {
        [Tooltip("도구 프리팹 (Gameplay 폴더).")]
        public NetworkObject prefab;
        [Tooltip("꿈마다 몇 개. 0이면 놓지 않는다.")]
        [Range(0, 5)] public int count = 1;
    }
}
