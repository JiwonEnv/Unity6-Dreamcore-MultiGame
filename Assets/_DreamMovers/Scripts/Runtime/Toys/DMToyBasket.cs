using UnityEngine;

namespace DreamMovers
{
    /// <summary>The space inside a basket (a trigger). Server: a toy that lands in it from far enough goes on the board (<see cref="DMTossBoard"/>).</summary>
    [RequireComponent(typeof(Collider))]
    public class DMToyBasket : MonoBehaviour
    {
        void OnTriggerStay(Collider other)
        {
            if (DMTossBoard.Instance == null || !DMTossBoard.Instance.IsServer || other.attachedRigidbody == null
                || !other.attachedRigidbody.TryGetComponent(out DMToy toy) || !toy.TakeThrow(out Vector3 from))
            {
                return;
            }
            toy.GoHomeIn(toy.Settings.scoredSeconds);
            Vector3 way = transform.position - from;
            way.y = 0f;
            if (way.magnitude >= toy.Settings.leastDistance && toy.LastHolder.HasValue)
            {
                DMTossBoard.Instance.ServerScore(toy.LastHolder.Value, way.magnitude, toy.Settings);
            }
        }
    }
}
