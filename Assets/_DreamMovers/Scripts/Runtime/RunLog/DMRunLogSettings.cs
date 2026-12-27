using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Whether runs are written down (<see cref="DMRunRecorder"/>). The files stay on the host's PC (RunLogs beside the
    /// settings), hold no names, and are sent nowhere.
    /// </summary>
    [Serializable]
    public class DMRunLogSettings
    {
        [Tooltip("켜면 판마다 들킴, 쫓김, 잡힘 같은 일을 방장 컴퓨터의 RunLogs 폴더에 적는다. 이름은 적지 않고 어디로도 보내지 않는다.")]
        public bool enabled = true;
        [Tooltip("켜면 개발용 빌드와 에디터에서만 적는다. 친구에게 준 출시용 빌드에서도 적으려면 끈다.")]
        public bool onlyWhileDeveloping = true;
        [Tooltip("남겨 두는 판의 수. 넘으면 오래된 것부터 지운다. 한 줄 요약은 지우지 않는다.")]
        [Range(1, 500)] public int keepRuns = 100;
    }
}
