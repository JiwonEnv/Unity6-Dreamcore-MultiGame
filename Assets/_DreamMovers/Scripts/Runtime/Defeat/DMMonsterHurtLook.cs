using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: how a monster shows that it was hurt. It jolts and loses a few bits at every blow, sways while it reels, and
    /// spins away to nothing when it is driven off. Every machine draws it from the synced health.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMMonsterHealth))]
    public class DMMonsterHurtLook : MonoBehaviour
    {
        const float JoltSeconds = 0.35f;
        const float JoltDegrees = 14f;
        const float SwayDegrees = 9f;
        /// <summary>Turns it makes while it goes.</summary>
        const float VanishTurns = 1.5f;

        DMMonster monster;
        DMMonsterHealth health;
        Transform body;
        int shownLeft = -1;
        float hurtAt = -100f;
        float goneAt;

        void Awake()
        {
            monster = GetComponent<DMMonster>();
            health = GetComponent<DMMonsterHealth>();
        }

        void Update()
        {
            if (!monster.IsSpawned)
            {
                return;
            }
            if (body == null)
            {
                body = monster.BodyRoot;
            }
            int left = health.Left;
            if (left != shownLeft)
            {
                // The first look at one that is gone already (someone who came in late): no show.
                bool first = shownLeft < 0;
                bool hurt = !first && left < shownLeft;
                shownLeft = left;
                goneAt = first ? -100f : Time.time;
                if (hurt)
                {
                    hurtAt = Time.time;
                    Puff(left == 0 ? 36 : 8, left == 0 ? monster.Height * 0.7f : 0.35f);
                }
                body.gameObject.SetActive(true);
            }
            if (left == 0)
            {
                Vanish((Time.time - goneAt) / health.Settings.vanishSeconds);
                return;
            }
            float jolt = Mathf.Clamp01(1f - (Time.time - hurtAt) / JoltSeconds);
            var tilt = new Vector3(-JoltDegrees * jolt * jolt, 0f, JoltDegrees * jolt * Mathf.Sin(Time.time * 45f));
            if (health.IsStaggered)
            {
                tilt += new Vector3(Mathf.Sin(Time.time * 5f), 0f, Mathf.Cos(Time.time * 4f)) * SwayDegrees;
            }
            body.localScale = Vector3.one;
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.Euler(tilt);
        }

        void Vanish(float part)
        {
            if (part >= 1f)
            {
                body.gameObject.SetActive(false);
                return;
            }
            // Swells a little, then shrinks away around its middle.
            float size = part < 0.2f ? 1f + part * 0.6f : Mathf.SmoothStep(1.12f, 0f, (part - 0.2f) / 0.8f);
            body.localScale = Vector3.one * size;
            body.localRotation = Quaternion.Euler(0f, 360f * VanishTurns * part * part, 0f);
            body.localPosition = Vector3.up * (monster.Height * 0.5f * (1f - size));
        }

        void Puff(int count, float size)
        {
            if (DMRoundEffects.Shards == null)
            {
                return;
            }
            DMRoundEffects.Shards.Emit(new DMShardBurstData
            {
                Shape = DMPieceShape.Puff,
                Position = transform.position + Vector3.up * (monster.Height * 0.6f),
                Rotation = Quaternion.identity,
                Size = Vector3.one * size,
                Tint = health.Settings.puffColor,
                Count = (byte)count,
                PieceSize = 0.09f,
                Speed = 2.6f,
                Lifetime = 1.4f
            });
        }
    }
}
