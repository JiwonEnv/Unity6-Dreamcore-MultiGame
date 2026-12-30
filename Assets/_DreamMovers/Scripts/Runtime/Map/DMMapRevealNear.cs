using UnityEngine;

namespace DreamMovers
{
    /// <summary>Only what is near one of the players right now.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Map/Reveal: Near (가까이 있는 것만)", fileName = "DMMapReveal_Near")]
    public class DMMapRevealNear : DMMapReveal
    {
        [Tooltip("인형에게서 이만큼(m) 안에 있는 것만 보인다.")]
        [SerializeField, Min(1f)] float meters = 12f;

        public override bool Tells(DMMapGround ground, Vector3 at)
        {
            foreach (DMDoll doll in DMDoll.All)
            {
                if ((doll.transform.position - at).sqrMagnitude <= meters * meters)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
