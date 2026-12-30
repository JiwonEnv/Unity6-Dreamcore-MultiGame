using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A room, or a corner of a garden, in a place built by hand: what it is called, how far noise carries there and which antiques
    /// belong there come from its key (<see cref="DMRoomNames"/>). Under the <see cref="DMGroundByHand"/>.
    /// </summary>
    public class DMRoomArea : MonoBehaviour
    {
        [Tooltip("방 이름표(DMRoomNames)에 적은 이 곳의 열쇠말.")]
        [SerializeField] string room;
        [Tooltip("크기(m). 가운데 아래가 이 물건의 자리다.")]
        [SerializeField] Vector3 size = new Vector3(8f, 4f, 8f);

        public string Room => room;

        public void SetUp(string key, Vector3 meters)
        {
            room = key;
            size = meters;
        }

        public bool Contains(Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(transform.rotation) * (point - transform.position);
            // Somebody on the floor is in it, whatever rounding says.
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f && local.y >= -0.5f && local.y <= size.y;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.color = new Color(0.6f, 1f, 0.6f, 0.6f);
            Gizmos.DrawWireCube(Vector3.up * size.y * 0.5f, size);
            UnityEditor.Handles.Label(transform.position, room);
        }
#endif
    }
}
