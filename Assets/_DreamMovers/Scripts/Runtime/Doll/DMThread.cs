using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The thread between a doll's hand and what it holds, drawn on every machine: it hangs a little when the item follows
    /// easily, and turns thin, straight and red, and trembles, the closer it is to snapping.
    /// </summary>
    public class DMThread
    {
        const int Points = 14;
        /// <summary>From this much strain on (0..1) it trembles.</summary>
        const float Trembles = 0.5f;
        /// <summary>At the hand, right before the eyes, it is this much of its width.</summary>
        const float AtTheHand = 0.35f;

        readonly LineRenderer line;
        readonly DMGrabSettings settings;
        readonly Vector3[] points = new Vector3[Points];
        float strain;
        int shownColor = -1;

        public DMThread(Transform doll, DMGrabSettings settings)
        {
            this.settings = settings;
            var holder = new GameObject("Grab Thread");
            holder.transform.SetParent(doll, false);
            line = holder.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = settings.threadMaterial;
            line.widthCurve = AnimationCurve.Linear(0f, AtTheHand, 1f, 1f);
            line.enabled = false;
        }

        public void Hide()
        {
            line.enabled = false;
            strain = 0f;
        }

        /// <param name="wanted">How near it is to snapping, 0..1.</param>
        public void Draw(Vector3 from, Vector3 to, float wanted, float deltaTime)
        {
            strain = Mathf.Lerp(strain, wanted, 1f - Mathf.Exp(-12f * deltaTime));
            Vector3 along = to - from;
            float sag = settings.threadSag * along.magnitude * (1f - strain);
            float tremble = DMSettings.Current.reduceMotion ? 0f : settings.threadTremble * Mathf.InverseLerp(Trembles, 1f, strain);
            Vector3 side = Vector3.Cross(along, Vector3.up).normalized;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                float belly = 4f * t * (1f - t);
                points[i] = from + along * t + Vector3.down * (sag * belly)
                    + side * (tremble * belly * Mathf.Sin(Time.time * 90f + t * 9f));
            }
            line.SetPositions(points);
            line.widthMultiplier = Mathf.Lerp(settings.threadWidth, settings.threadWidth * 0.55f, strain);
            int color = Mathf.RoundToInt(strain * 16f);
            if (color != shownColor)
            {
                shownColor = color;
                DMShapes.Tint(line, Color.Lerp(settings.threadColor, settings.strainedColor, color / 16f), 0.9f);
            }
            line.enabled = true;
        }
    }
}
