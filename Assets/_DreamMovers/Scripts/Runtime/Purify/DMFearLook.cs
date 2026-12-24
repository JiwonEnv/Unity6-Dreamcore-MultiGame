using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: how a frightened antique shows it. Dark bits dart around it, fewer, smaller and slower the calmer it gets; when it
    /// is calm the last of them burst into light. Every machine draws its own from the synced state.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMFear))]
    public class DMFearLook : MonoBehaviour
    {
        DMFear fear;
        DMValuable item;
        Transform wisps;

        void Awake()
        {
            fear = GetComponent<DMFear>();
            item = GetComponent<DMValuable>();
        }

        void LateUpdate()
        {
            if (!fear.IsSpawned)
            {
                return;
            }
            if (!fear.IsScared)
            {
                if (wisps != null)
                {
                    Destroy(wisps.gameObject);
                    wisps = null;
                    Shine();
                }
                return;
            }
            if (wisps == null)
            {
                Make();
            }
            Fly();
        }

        void OnDestroy()
        {
            if (wisps != null)
            {
                Destroy(wisps.gameObject);
            }
        }

        /// <summary>Beside the antique, not under it: they do not tumble along with it.</summary>
        void Make()
        {
            wisps = new GameObject("Fear").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(wisps.gameObject, gameObject.scene);
            for (int i = 0; i < fear.Settings.wisps; i++)
            {
                DMShapes.AddPart(wisps, "Wisp", DMShape.Sphere, Vector3.zero, Vector3.one, fear.Settings.fearColor, 1f)
                    .shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void Fly()
        {
            float left = 1f - fear.Calm;
            float reach = item.Size.magnitude * 0.5f + 0.1f;
            float speed = Mathf.Lerp(0.6f, 2.2f, left);
            Vector3 middle = transform.position;
            for (int i = 0; i < wisps.childCount; i++)
            {
                Transform wisp = wisps.GetChild(i);
                // Each on a loop of its own, never quite the same twice.
                float t = Time.time * speed + i * 2.4f;
                var way = new Vector3(Mathf.Sin(t * 1.3f + i), Mathf.Sin(t * 0.9f + i * 1.7f) * 0.8f, Mathf.Cos(t * 1.1f + i * 0.6f));
                // The last ones to go shrink last.
                float size = fear.Settings.wispSize * Mathf.Clamp01(left * 1.6f - 0.6f * i / wisps.childCount) * (0.8f + 0.2f * Mathf.Sin(t * 5f));
                wisp.position = middle + way.normalized * reach;
                wisp.localScale = Vector3.one * size;
            }
        }

        void Shine()
        {
            if (DMRoundEffects.Shards == null)
            {
                return;
            }
            DMRoundEffects.Shards.Emit(new DMShardBurstData
            {
                Position = transform.position,
                Rotation = Quaternion.identity,
                Size = item.Size,
                Tint = fear.Settings.calmColor,
                Count = 24,
                PieceSize = 0.06f,
                Speed = 1.8f,
                Lifetime = 1.4f
            });
        }
    }
}
