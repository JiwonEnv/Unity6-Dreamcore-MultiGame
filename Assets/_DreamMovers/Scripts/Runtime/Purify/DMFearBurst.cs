using UnityEngine;

namespace DreamMovers
{
    /// <summary>What a frightened antique does to the dream when it breaks (server): stains all around, and every monster near comes to look.</summary>
    public static class DMFearBurst
    {
        public static void Spread(DMFearSettings settings, Vector3 at, Transform source)
        {
            Stain(settings, at, source);
            for (int i = DMMonster.All.Count - 1; i >= 0; i--)
            {
                DMMonster monster = DMMonster.All[i];
                if (Vector3.Distance(monster.transform.position, at) <= settings.wakeRadius)
                {
                    monster.ServerCall(at);
                }
            }
            DMRoundEffects.Shatter(new DMShardBurstData
            {
                Position = at,
                Rotation = Quaternion.identity,
                Size = Vector3.one * 0.6f,
                Tint = settings.fearColor,
                Count = 40,
                PieceSize = 0.1f,
                Speed = 4f,
                Lifetime = 1.6f
            });
            DMSounds.PlayForEveryone(DMSoundCue.FearBurst, at);
            foreach (DMDoll doll in DMDoll.All)
            {
                doll.ServerTellOwner(DMText.Key("겁이 터졌다! 얼룩이 번지고 몬스터가 온다"));
            }
        }

        /// <summary>On the floor around it, not through walls, spread like seeds in a sunflower.</summary>
        static void Stain(DMFearSettings settings, Vector3 at, Transform source)
        {
            DMStainField field = DMStainField.Instance;
            if (field == null)
            {
                return;
            }
            const float GoldenAngle = 137.5f;
            int count = Random.Range(settings.stains.x, settings.stains.y + 1);
            float turn = Random.Range(0f, 360f);
            Vector3 from = at + Vector3.up * 0.4f;
            for (int i = 0; i < count; i++)
            {
                Vector3 way = Quaternion.Euler(0f, turn + i * GoldenAngle, 0f) * Vector3.forward;
                float far = settings.stainRadius * Mathf.Sqrt((i + 0.5f) / count);
                if (DMPhysics.Linecast(from, from + way * far, source, out RaycastHit wall))
                {
                    far = Mathf.Max(0f, wall.distance - 0.3f);
                }
                Vector3 over = from + way * far;
                if (DMPhysics.Linecast(over, over + Vector3.down * 4f, source, out RaycastHit floor) && DMPhysics.IsStatic(floor.collider) && floor.normal.y > 0.7f)
                {
                    field.ServerAddRandom(floor.point, floor.normal);
                }
            }
        }
    }
}
