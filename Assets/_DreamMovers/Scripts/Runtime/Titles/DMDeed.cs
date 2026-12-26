namespace DreamMovers
{
    /// <summary>What is counted for each player during a dream (<see cref="DMDeeds"/>), for the titles at its end. Kept in assets by number: new ones at the end.</summary>
    public enum DMDeed : byte
    {
        /// <summary>A title nobody has to do anything for.</summary>
        [UnityEngine.InspectorName("없음 (남은 사람에게)")] None = 0,
        [UnityEngine.InspectorName("깨뜨린 골동품 (개)")] Broke = 1,
        [UnityEngine.InspectorName("오르골에 올린 물건 (개)")] Delivered = 2,
        [UnityEngine.InspectorName("일으킨 친구 (번)")] Revived = 3,
        [UnityEngine.InspectorName("잡힌 횟수 (번)")] Caught = 4,
        [UnityEngine.InspectorName("몬스터를 맞힌 횟수 (번)")] Hit = 5,
        [UnityEngine.InspectorName("지운 얼룩 (개)")] Cleaned = 6,
        [UnityEngine.InspectorName("달랜 물건 (개)")] Soothed = 7,
        [UnityEngine.InspectorName("골동품을 들고 간 거리 (m)")] Carried = 8,
        [UnityEngine.InspectorName("돌아다닌 거리 (m)")] Walked = 9,
        [UnityEngine.InspectorName("숨어 있던 시간 (초)")] Hid = 10,
        [UnityEngine.InspectorName("한 몸짓 (번)")] Emoted = 11,
    }
}
