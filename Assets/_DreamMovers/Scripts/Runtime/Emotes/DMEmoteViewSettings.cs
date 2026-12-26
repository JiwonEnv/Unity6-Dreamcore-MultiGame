using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>How the camera steps back while this player's doll does an emote; used by <see cref="DMEmoteView"/>.</summary>
    [Serializable]
    public class DMEmoteViewSettings
    {
        [Tooltip("몸짓하는 동안 카메라가 뒤로 물러나는 거리(m). 0이면 물러나지 않고 1인칭 그대로다.")]
        [Range(0f, 5f)] public float distance = 2.4f;
        [Tooltip("물러나는 데 걸리는 시간(초). \"화면 움직임 줄이기\"를 켜면 바로 바뀐다.")]
        [Range(0f, 1f)] public float outSeconds = 0.35f;
        [Tooltip("몸짓이 끝나고 1인칭으로 돌아오는 시간(초). 짧을수록 바로 움직이기 좋다.")]
        [Range(0f, 1f)] public float backSeconds = 0.25f;
        [Tooltip("처음에 내려다보는 각도.")]
        [Range(-20f, 60f)] public float startPitch = 14f;
        [Tooltip("마우스로 돌려 볼 때 올려다볼 수 있는 각도(음수가 위쪽)와 내려다볼 수 있는 각도.")]
        public Vector2 pitchRange = new Vector2(-15f, 70f);
        [Tooltip("벽과 가구에서 떨어지는 거리(m). 카메라가 벽에 박히지 않게 한다.")]
        [Range(0.05f, 0.5f)] public float wallGap = 0.15f;
        [Tooltip("카메라가 눈에서 이만큼(m) 떨어져야 내 몸이 보인다. 벽이 바로 뒤에 있을 때 몸이 화면을 가리지 않게 한다.")]
        [Range(0.3f, 1.5f)] public float showBodyFrom = 0.7f;
    }
}
