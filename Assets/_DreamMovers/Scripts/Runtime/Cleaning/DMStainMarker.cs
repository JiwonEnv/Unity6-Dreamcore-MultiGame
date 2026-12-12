using UnityEngine;

namespace DreamMovers
{
    /// <summary>A hand-placed stain; up is the surface normal.</summary>
    public class DMStainMarker : MonoBehaviour
    {
        [Tooltip("얼룩 종류")]
        public DMStainType stainType;
        [Tooltip("얼룩 지름 (m)"), Min(0.01f)]
        public float diameter = 0.6f;
        void OnDrawGizmos()
        {
            if (Application.isPlaying)
            {
                return;
            }

            Gizmos.color = stainType != null ? stainType.color : Color.black;
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.matrix *= Matrix4x4.Scale(new Vector3(diameter, 0.01f, diameter));
            Gizmos.DrawSphere(Vector3.zero, 0.5f);
            Gizmos.matrix = previous;
        }
    }
}
