using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The thread between a doll's hand and what it holds, drawn on every machine: it shoots out of the hand, hangs a little
    /// when the item follows easily, and turns thin, straight and red, and trembles, the closer it is to snapping. Let go it
    /// springs back into the hand; let go taut, it parts in the middle and both ends fly back.
    /// </summary>
    public class DMThread
    {
        const int Points = 14;
        /// <summary>From this much strain on (0..1) it trembles, and parts when it is let go.</summary>
        const float Taut = 0.5f;
        /// <summary>At the hand, right before the eyes, it is this much of its width.</summary>
        const float AtTheHand = 0.35f;

        readonly Transform doll;
        readonly LineRenderer line;
        /// <summary>The item's end of a parted thread; null until the first time.</summary>
        LineRenderer farEnd;
        readonly DMGrabSettings settings;
        readonly Vector3[] points = new Vector3[Points];
        float strain;
        int shownColor = -1;
        /// <summary>How long it has been drawn, or, let go, how long that is ago.</summary>
        float age;
        bool isLetGo;
        bool isParted;
        Vector3 itemEnd;

        public DMThread(Transform doll, DMGrabSettings settings)
        {
            this.doll = doll;
            this.settings = settings;
            line = MakeLine("Grab Thread");
            line.widthCurve = AnimationCurve.Linear(0f, AtTheHand, 1f, 1f);
        }

        LineRenderer MakeLine(string name)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(doll, false);
            LineRenderer made = holder.AddComponent<LineRenderer>();
            made.useWorldSpace = true;
            made.positionCount = Points;
            made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            made.sharedMaterial = settings.threadMaterial;
            made.enabled = false;
            return made;
        }

        /// <summary>Gone at once.</summary>
        public void Hide()
        {
            line.enabled = false;
            if (farEnd != null)
            {
                farEnd.enabled = false;
            }
            strain = 0f;
            age = 0f;
            isLetGo = false;
        }

        /// <param name="wanted">How near it is to snapping, 0..1.</param>
        public void Draw(Vector3 from, Vector3 to, float wanted, float deltaTime)
        {
            if (isLetGo)
            {
                Hide();
            }
            age += deltaTime;
            strain = Mathf.Lerp(strain, wanted, 1f - Mathf.Exp(-12f * deltaTime));
            itemEnd = to;
            float reach = settings.castSeconds > 0f ? Mathf.Clamp01(age / settings.castSeconds) : 1f;
            Vector3 along = (to - from) * reach;
            // On its way out it still ripples.
            float swings = settings.recoilWave * (1f - reach) + settings.threadTremble * Mathf.InverseLerp(Taut, 1f, strain);
            Lay(line, from, along, settings.threadSag * along.magnitude * (1f - strain), swings);
            line.widthMultiplier = Mathf.Lerp(settings.threadWidth, settings.threadWidth * 0.55f, strain);
            int color = Mathf.RoundToInt(strain * 16f);
            if (color != shownColor)
            {
                shownColor = color;
                DMShapes.Tint(line, StrainColor, 0.9f);
            }
            line.enabled = true;
        }

        Color StrainColor => Color.Lerp(settings.threadColor, settings.strainedColor, shownColor / 16f);

        /// <summary>Every frame while nothing hangs on it: what is left of the thread flies back.</summary>
        public void DrawLetGo(Vector3 hand, float deltaTime)
        {
            if (!line.enabled)
            {
                return;
            }
            if (!isLetGo)
            {
                isLetGo = true;
                isParted = strain >= Taut;
                age = 0f;
                if (isParted)
                {
                    farEnd ??= MakeLine("Grab Thread End");
                    farEnd.widthMultiplier = line.widthMultiplier;
                    DMShapes.Tint(farEnd, StrainColor, 0.9f);
                }
            }
            age += deltaTime;
            float gone = settings.recoilSeconds > 0f ? age / settings.recoilSeconds : 1f;
            if (gone >= 1f)
            {
                Hide();
                return;
            }
            // Quick at first, as something that was stretched.
            float left = (1f - gone) * (1f - gone);
            Vector3 whole = itemEnd - hand;
            float wave = settings.recoilWave * Mathf.Sin(gone * Mathf.PI);
            Lay(line, hand, whole * (isParted ? left * 0.5f : left), 0f, wave);
            if (isParted)
            {
                Lay(farEnd, itemEnd, whole * (-0.5f * left), 0f, wave);
                farEnd.enabled = true;
            }
        }

        /// <param name="sag">How far it hangs in the middle (m).</param>
        /// <param name="wave">How far it swings to the sides (m).</param>
        void Lay(LineRenderer on, Vector3 from, Vector3 along, float sag, float wave)
        {
            Vector3 side = DMSettings.Current.reduceMotion ? Vector3.zero : Vector3.Cross(along, Vector3.up).normalized;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                float belly = 4f * t * (1f - t);
                points[i] = from + along * t + Vector3.down * (sag * belly) + side * (wave * belly * Mathf.Sin(Time.time * 90f + t * 9f));
            }
            on.SetPositions(points);
        }
    }
}
