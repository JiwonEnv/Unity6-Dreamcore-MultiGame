using UnityEngine;

namespace DreamMovers
{
    /// <summary>The floor of the music box. It lights up while someone holds an item where letting go would count. Every machine for itself.</summary>
    public class DMDeliveryPad : MonoBehaviour
    {
        const float LookSeconds = 0.1f;
        static readonly Color Plain = new Color(0.95f, 0.75f, 0.35f);

        DMExtractionZone zone;
        MeshRenderer pad;
        Vector3 size;
        float lit;
        float shown = -1f;
        float nextLook;

        /// <summary>Letting go now would count.</summary>
        public bool IsReady { get; private set; }

        public static DMDeliveryPad Create(DMExtractionZone zone)
        {
            MeshRenderer floor = DMShapes.AddPart(zone.transform, "Pad", DMShape.Cylinder, new Vector3(0f, -zone.Size.y * 0.5f + 0.02f, 0f),
                new Vector3(zone.Size.x, 0.04f, zone.Size.z), Plain);
            floor.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var made = floor.gameObject.AddComponent<DMDeliveryPad>();
            made.zone = zone;
            made.pad = floor;
            made.size = floor.transform.localScale;
            return made;
        }

        void Update()
        {
            DMDeliveryLook look = DMRoundEffects.Delivery;
            if (look == null)
            {
                return;
            }
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookSeconds;
                IsReady = AnyHeldInside();
            }
            lit = Mathf.MoveTowards(lit, IsReady ? 1f : 0f, Time.deltaTime / look.readySeconds);
            if (Mathf.Approximately(lit, shown))
            {
                return;
            }
            shown = lit;
            DMShapes.Tint(pad, Color.Lerp(Plain, look.ready, lit));
            float wide = Mathf.Lerp(1f, look.readySize, lit);
            transform.localScale = new Vector3(size.x * wide, size.y, size.z * wide);
        }

        bool AnyHeldInside()
        {
            foreach (DMValuable item in DMValuable.All)
            {
                if (item != null && item.NumHolders > 0 && item.CanExtract && zone.Contains(item.transform.position))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
