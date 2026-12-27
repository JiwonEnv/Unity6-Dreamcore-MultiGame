using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>How the sounds of the dream change behind a wall. Voices have their own numbers (<see cref="DMVoiceSettings"/>).</summary>
    [Serializable]
    public class DMWallSound
    {
        [Tooltip("켜면 벽 너머의 소리가 먹먹하고 작게 들린다. 끄면 벽이 없는 것처럼 들린다.")]
        public bool enabled = true;
        [Tooltip("벽으로 치는 레이어. 움직이는 물건은 벽으로 치지 않는다.")]
        public LayerMask walls = 1;
        [Tooltip("이보다 높은 소리(Hz)는 벽에 막힌다. 작을수록 먹먹하다.")]
        [Range(200f, 8000f)] public float cutoff = 1500f;
        [Tooltip("벽 너머에서의 크기. 1이면 작아지지 않는다.")]
        [Range(0f, 1f)] public float volume = 0.7f;

        public bool Muffles(DMSound sound, Vector3 position) => enabled && !sound.flat && DMEars.IsBehindWall(position, walls);
    }
}
