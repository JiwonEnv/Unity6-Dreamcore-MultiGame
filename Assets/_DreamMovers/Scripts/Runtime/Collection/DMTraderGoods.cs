using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The antique dealer has a cosmetic in the carriage on some visits.</summary>
    [Serializable]
    public class DMTraderGoods
    {
        [Tooltip("켜면 골동품상이 가끔 가져온다.")]
        public bool on;
        [Min(0)] public int price = 800;
        [Tooltip("한 번 올 때 가져올 확률.")]
        [Range(0f, 1f)] public float chance = 0.6f;
    }
}
