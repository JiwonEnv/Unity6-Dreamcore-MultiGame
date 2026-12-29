using UnityEngine;

namespace DreamMovers
{
    /// <summary>What becomes of a tool that was used as often as it can be.</summary>
    public enum DMUsedUp
    {
        /// <summary>It stays where it is and does nothing any more.</summary>
        Stays = 0,
        /// <summary>It is gone.</summary>
        Gone = 1
    }

    /// <summary>How often one kind of tool can be used (<see cref="DMUses"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Tool Uses (도구 쓰는 횟수)", fileName = "DMUses_New")]
    public class DMUseSettings : ScriptableObject
    {
        [Tooltip("한 꿈에서 쓸 수 있는 횟수. 무기는 한 번 쓰기, 정화 도구는 물건 하나 달래기, 대걸레는 얼룩 하나 닦기가 한 번이다. 0이면 끝없이 쓴다.")]
        [Min(0)] public int uses = 5;
        [Tooltip("다 쓰면. Stays: 남아 있지만 쓸 수 없다. Gone: 사라진다.")]
        public DMUsedUp whenUsedUp = DMUsedUp.Stays;
        [Tooltip("사라지는 것이면, 마지막으로 쓰고 몇 초 뒤에 사라지는지. 휘두르는 동작이 끝날 만큼은 둔다.")]
        [Range(0f, 5f)] public float goneAfter = 0.8f;
    }
}
