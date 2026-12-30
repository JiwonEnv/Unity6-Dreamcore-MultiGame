using UnityEngine;

namespace DreamMovers
{
    /// <summary>Marks one spot of a place built by hand (<see cref="DMGroundByHand"/>). Put it on the floor, under the ground.</summary>
    public class DMSpotMarker : MonoBehaviour
    {
        [Tooltip("이 자리에 놓이는 것. Item: 골동품·얼룩·떨어진 도구, HideSmall / HideLarge: 한 명 / 두 명 서랍장(앞쪽이 +Z), Guard: 말이 시작하는 자리, Patrol: 집사가 도는 자리(목록 순서대로, 첫 자리에서 시작).")]
        [SerializeField] DMSpotKind kind;

        public DMSpotKind Kind => kind;

        public void SetUp(DMSpotKind spotKind) => kind = spotKind;

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = kind switch
            {
                DMSpotKind.Item => new Color(1f, 0.85f, 0.3f),
                DMSpotKind.Guard => new Color(1f, 0.35f, 0.3f),
                DMSpotKind.Patrol => new Color(1f, 0.6f, 0.3f),
                _ => new Color(0.4f, 0.7f, 1f)
            };
            Vector3 size = kind switch
            {
                DMSpotKind.HideSmall => new Vector3(0.7f, 1.8f, 0.7f),
                DMSpotKind.HideLarge => new Vector3(1.3f, 2f, 0.7f),
                DMSpotKind.Guard => new Vector3(1f, 2f, 2f),
                DMSpotKind.Patrol => new Vector3(0.4f, 2f, 0.4f),
                _ => Vector3.one * 0.5f
            };
            Gizmos.DrawWireCube(Vector3.up * size.y * 0.5f, size);
            Gizmos.DrawLine(Vector3.zero, Vector3.forward);
        }
#endif
    }
}
