using UnityEngine;

namespace DreamMovers
{
    /// <summary>A shot on its way, only to look at: the server has already decided what it hit.</summary>
    public class DMWeaponShot : MonoBehaviour
    {
        Vector3 end;
        float speed;
        Color color;

        public static void Fly(Vector3 from, Vector3 end, float speed, float size, Color color)
        {
            MeshRenderer look = DMShapes.AddPart(null, "Shot", DMShape.Cylinder, from, new Vector3(size, size * 0.3f, size), color, 0.4f);
            var shot = look.gameObject.AddComponent<DMWeaponShot>();
            shot.end = end;
            shot.speed = speed;
            shot.color = color;
        }

        void Update()
        {
            transform.Rotate(720f * Time.deltaTime, 0f, 360f * Time.deltaTime, Space.Self);
            transform.position = Vector3.MoveTowards(transform.position, end, speed * Time.deltaTime);
            if (transform.position != end)
            {
                return;
            }
            if (DMRoundEffects.Shards != null)
            {
                DMRoundEffects.Shards.Emit(new DMShardBurstData
                {
                    Position = end, Rotation = Quaternion.identity, Size = Vector3.one * 0.05f, Tint = color, Count = 3, PieceSize = 0.04f, Speed = 1.5f, Lifetime = 0.8f
                });
            }
            Destroy(gameObject);
        }
    }
}
