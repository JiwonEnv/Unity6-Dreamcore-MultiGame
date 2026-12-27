using UnityEngine;

namespace DreamMovers
{
    /// <summary>One wooden horse of the <see cref="DMCarousel"/>. It rises on its pole to let monsters through.</summary>
    public class DMCarouselHorse : MonoBehaviour
    {
        const float PoleHeight = 3f;
        /// <summary>The body hangs this high: a doll sees the floor under it.</summary>
        const float HangsAt = 0.12f;
        static readonly Color[] Coats = { new Color(1f, 0.93f, 0.88f), new Color(0.8f, 0.87f, 0.97f), new Color(0.98f, 0.82f, 0.86f) };
        static readonly Color Gold = new Color(0.86f, 0.7f, 0.38f);

        DMCarouselSettings settings;
        Rigidbody body;
        BoxCollider box;
        float lift;

        /// <summary>How far it has risen (m).</summary>
        public float Lift => lift;

        public void Build(DMCarouselSettings from, int index)
        {
            settings = from;
            body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 size = settings.size;
            box = gameObject.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * (HangsAt + size.y * 0.5f);

            Color coat = Coats[index % Coats.Length];
            void Part(string part, DMShape shape, Vector3 at, Vector3 big, Color color) =>
                DMShapes.AddPart(transform, part, shape, Vector3.up * HangsAt + Vector3.Scale(at, size), Vector3.Scale(big, size), color);
            Part("Trunk", DMShape.Cube, new Vector3(0f, 0.5f, -0.08f), new Vector3(0.7f, 0.32f, 0.62f), coat);
            Part("Neck", DMShape.Cube, new Vector3(0f, 0.74f, 0.26f), new Vector3(0.45f, 0.4f, 0.16f), coat);
            Part("Head", DMShape.Cube, new Vector3(0f, 0.9f, 0.36f), new Vector3(0.45f, 0.18f, 0.28f), coat);
            Part("Saddle", DMShape.Cube, new Vector3(0f, 0.68f, -0.08f), new Vector3(0.8f, 0.06f, 0.26f), Gold);
            foreach (float x in new[] { -0.25f, 0.25f })
            {
                Part("Front leg", DMShape.Cube, new Vector3(x, 0.17f, 0.17f), new Vector3(0.18f, 0.34f, 0.09f), coat);
                Part("Hind leg", DMShape.Cube, new Vector3(x, 0.17f, -0.33f), new Vector3(0.18f, 0.34f, 0.09f), coat);
            }
            DMShapes.AddPart(transform, "Pole", DMShape.Cylinder, Vector3.up * PoleHeight * 0.5f, new Vector3(0.05f, PoleHeight, 0.05f), Gold, 0.3f, 0.6f);
        }

        /// <summary>There at once.</summary>
        public void Stand(Pose place)
        {
            transform.SetPositionAndRotation(place.position, place.rotation);
            body.position = place.position;
            body.rotation = place.rotation;
        }

        /// <summary>One physics step on its way.</summary>
        public void Move(Pose place)
        {
            lift = Mathf.MoveTowards(lift, MonsterNear(place.position) ? settings.liftHeight : 0f, settings.liftSpeed * Time.fixedDeltaTime);
            body.MovePosition(place.position + Vector3.up * lift);
            body.MoveRotation(place.rotation);
        }

        bool MonsterNear(Vector3 place)
        {
            foreach (DMMonster monster in DMMonster.All)
            {
                Vector3 apart = monster.transform.position - place;
                apart.y = 0f;
                if (apart.sqrMagnitude < settings.liftNear * settings.liftNear)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Pushes the doll out of itself, along the floor.</summary>
        public void ShoveAside(CharacterController doll)
        {
            Transform at = doll.transform;
            if (!Physics.ComputePenetration(doll, at.position, at.rotation, box, body.position, body.rotation, out Vector3 way, out float depth))
            {
                return;
            }
            way.y = 0f;
            if (way.sqrMagnitude < 0.01f)
            {
                // It came down on the doll's head.
                way = at.position - body.position;
                way.y = 0f;
            }
            // A little down as well, or the doll would count as lifted off the floor.
            doll.Move(way.normalized * depth + Vector3.down * 0.02f);
        }
    }
}
