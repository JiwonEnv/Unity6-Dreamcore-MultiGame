using UnityEngine;

namespace DreamMovers
{
    /// <summary>Playing with friends: pings, the bad connection notice and how long everyone waits for a slow PC.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Connection Settings (접속)", fileName = "DMConnectionSettings_New")]
    public class DMConnectionSettings : ScriptableObject
    {
        [Header("핑")]
        [Tooltip("핑을 재는 간격(초).")]
        [Range(0.5f, 10f)] public float pingSeconds = 2f;
        [Tooltip("이보다 느리면(ms) 핑이 붉게 보이고 연결 안내가 뜬다.")]
        [Range(50, 1000)] public int badPing = 200;

        [Header("연결이 나쁠 때")]
        [Tooltip("방장에게서 이만큼(초) 소식이 없으면 안내가 뜬다. 핑 간격보다 길어야 한다.")]
        [Range(1f, 20f)] public float silentSeconds = 5f;
        public string slowText = "연결이 느려요";
        public string silentText = "방장과 연결이 불안정해요…";

        [Header("같이 들어가기")]
        [Tooltip("모두의 맵이 다 만들어질 때까지 기다리는 최대 시간(초). 지나면 먼저 시작한다.")]
        [Range(5f, 120f)] public float mapWaitSeconds = 45f;
    }
}
