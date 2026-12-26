using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One part of the doll along one curve; an emote is a few of these at once.</summary>
    [Serializable]
    public class DMEmoteMove
    {
        [Tooltip("움직일 곳. HeadPitch 고개 숙이기, HeadTurn 고개 돌리기, Lean 옆으로 기울기, Bow 앞으로 숙이기, Turn 제자리 돌기, Lift 뛰어오르기.")]
        public DMEmotePart part;
        [Tooltip("가로는 몸짓의 처음(0)부터 끝(1)까지, 세로는 아래 크기에 곱하는 값(-1~1). 0에서 시작해 0으로 끝나야 부드럽다.")]
        public AnimationCurve curve = AnimationCurve.Constant(0f, 1f, 0f);
        [Tooltip("가장 크게 움직였을 때의 각도(도). Lift만 높이(m).")]
        public float amount = 20f;

        /// <param name="share">How far into the emote, 0..1.</param>
        public void AddTo(ref DMDollPose pose, float share)
        {
            float value = curve.Evaluate(share) * amount;
            switch (part)
            {
                case DMEmotePart.HeadPitch: pose.headPitch += value; break;
                case DMEmotePart.HeadTurn: pose.headTurn += value; break;
                case DMEmotePart.Lean: pose.lean += value; break;
                case DMEmotePart.Bow: pose.bow += value; break;
                case DMEmotePart.Turn: pose.turn += value; break;
                case DMEmotePart.Lift: pose.lift += value; break;
            }
        }
    }
}
