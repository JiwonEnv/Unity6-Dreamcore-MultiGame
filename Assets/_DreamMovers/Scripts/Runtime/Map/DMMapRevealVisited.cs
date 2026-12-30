using UnityEngine;

namespace DreamMovers
{
    /// <summary>Only the rooms (or squares) somebody of the team has been in.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Map/Reveal: Visited (가 본 곳만)", fileName = "DMMapReveal_Visited")]
    public class DMMapRevealVisited : DMMapReveal
    {
        [Tooltip("켜면 가 보지 않은 곳은 방 모양도 가린다. 끄면 지도는 다 보이고 물건만 숨는다.")]
        [SerializeField] bool coversPlan = true;

        public override bool CoversPlan => coversPlan;
        public override bool Tells(DMMapGround ground, Vector3 at) => ground.Memory.Knows(at);
    }
}
