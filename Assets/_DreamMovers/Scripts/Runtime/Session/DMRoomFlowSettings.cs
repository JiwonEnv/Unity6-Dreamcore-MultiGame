using UnityEngine;

namespace DreamMovers
{
    /// <summary>Which places a room goes through (<see cref="DMRoomFlow"/>). One asset: Resources/DMRoomFlow.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Room Flow (방의 순서)", fileName = "DMRoomFlow")]
    public class DMRoomFlowSettings : ScriptableObject
    {
        const string ResourceName = "DMRoomFlow";
        static DMRoomFlowSettings current;

        [Tooltip("켜면 혼자 하기는 대기실을 건너뛰고 바로 공방에서 시작한다. 끄면 대기실에서 시작한다. 친구와 하는 방은 언제나 대기실에서 시작한다.")]
        public bool soloSkipsWaitingRoom = true;

        public static DMRoomFlowSettings Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMRoomFlowSettings>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: using the default values for the way through the rooms");
                        current = CreateInstance<DMRoomFlowSettings>();
                    }
                }
                return current;
            }
        }
    }
}
