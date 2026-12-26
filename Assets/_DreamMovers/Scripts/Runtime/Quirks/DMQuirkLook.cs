using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: shows from afar that an antique has a quirk. A few bits in its color drift around it, and one that shines carries a
    /// light. Every machine draws its own from the synced state; in a pocket there is nothing to see.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMQuirky))]
    public class DMQuirkLook : MonoBehaviour
    {
        const int Bits = 4;
        const float BitSize = 0.035f;

        DMQuirky quirky;
        DMValuable item;
        DMQuirk shown;
        Transform look;

        void Awake()
        {
            quirky = GetComponent<DMQuirky>();
            item = GetComponent<DMValuable>();
        }

        void LateUpdate()
        {
            DMQuirk quirk = quirky.IsSpawned && !item.IsPocketed ? quirky.Quirk : null;
            if (quirk != shown)
            {
                shown = quirk;
                Clear();
                if (quirk != null)
                {
                    Make(quirk);
                }
            }
            if (look != null)
            {
                Drift();
            }
        }

        void OnDestroy() => Clear();

        void Clear()
        {
            if (look != null)
            {
                Destroy(look.gameObject);
                look = null;
            }
        }

        /// <summary>Beside the antique, not under it: it does not tumble along.</summary>
        void Make(DMQuirk quirk)
        {
            look = new GameObject("Quirk").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(look.gameObject, gameObject.scene);
            for (int i = 0; i < Bits; i++)
            {
                DMShapes.AddPart(look, "Bit", DMShape.Sphere, Vector3.zero, Vector3.one * BitSize, quirk.color, 1f)
                    .shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (quirk.glow > 0f)
            {
                var light = look.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = quirk.color;
                light.intensity = quirk.glow;
                light.range = quirk.glowRange;
                light.shadows = LightShadows.None;
            }
        }

        void Drift()
        {
            look.position = transform.position;
            float reach = item.Size.magnitude * 0.5f + 0.08f;
            for (int i = 0; i < look.childCount; i++)
            {
                float t = Time.time * 0.7f + i * Mathf.PI * 2f / look.childCount;
                look.GetChild(i).localPosition = new Vector3(Mathf.Cos(t) * reach, Mathf.Sin(t * 1.7f + i) * reach * 0.5f, Mathf.Sin(t) * reach);
            }
        }
    }
}
