using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One thing a player can do with their doll for the others to see. Only looks: monsters do not mind it.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Doll/Emote (몸짓)", fileName = "DMEmote_New")]
    public class DMEmote : ScriptableObject
    {
        [Tooltip("몸짓 바퀴에 나오는 이름. 짧게.")]
        public string displayName = "몸짓";
        [Tooltip("몸짓 바퀴에 나오는 그림. 비우면 이름만 나온다.")]
        public Texture2D icon;
        [Tooltip("한 번 하는 데 걸리는 시간(초).")]
        [Min(0.1f)] public float seconds = 1.2f;
        [Tooltip("켜면 움직일 때까지 되풀이한다.")]
        public bool loops;
        [Tooltip("인형의 어디가 어떻게 움직이는지. 여러 개를 함께 쓸 수 있다.")]
        public List<DMEmoteMove> moves = new List<DMEmoteMove>();

        /// <param name="time">Seconds since it began.</param>
        public DMDollPose PoseAt(float time)
        {
            var pose = new DMDollPose();
            float share = loops ? Mathf.Repeat(time / seconds, 1f) : Mathf.Clamp01(time / seconds);
            foreach (DMEmoteMove move in moves)
            {
                move.AddTo(ref pose, share);
            }
            return pose;
        }
    }
}
