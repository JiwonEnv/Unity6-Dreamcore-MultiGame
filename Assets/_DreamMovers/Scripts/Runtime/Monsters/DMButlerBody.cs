using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How the butler looks until its model comes: the placeholder parts, the head that turns with its look, and the candle
    /// light on it, redder and brighter the more alarmed it is.
    /// </summary>
    public class DMButlerBody
    {
        static readonly Color Velvet = new Color(0.42f, 0.04f, 0.06f);
        static readonly Color Brass = new Color(0.85f, 0.62f, 0.28f);
        static readonly Color Wax = new Color(0.95f, 0.92f, 0.82f);
        static readonly Color Shadow = new Color(0.07f, 0.06f, 0.06f);
        static readonly Color CalmLight = new Color(1f, 0.72f, 0.42f);
        static readonly Color AlarmLight = new Color(1f, 0.3f, 0.15f);
        /// <summary>The light leans this far down from where the head looks.</summary>
        const float LightPitch = 14f;

        /// <summary>Turns with the look: the dish, the candle, the light and the eyes hang on it.</summary>
        public Transform Head { get; }
        public Transform Eyes { get; }
        public Light Candlelight { get; }

        public DMButlerBody(DMButler butler, DMButlerProfile profile)
        {
            Vector3 thin = new Vector3(0.07f, 0.07f, 0.95f);
            butler.AddPart("LegL", DMShape.Cylinder, new Vector3(0f, -12f, -47f), thin, Shadow);
            butler.AddPart("LegR", DMShape.Cylinder, new Vector3(0f, 12f, -47f), thin, Shadow);
            butler.AddPart("Coat", DMShape.Cylinder, new Vector3(0f, 0f, 25f), new Vector3(0.42f, 0.36f, 0.7f), Velvet, 0.85f);
            butler.AddPart("WaxL", DMShape.Cylinder, new Vector3(10f, -20f, 5f), new Vector3(0.12f, 0.12f, 0.35f), Wax, 0.4f);
            butler.AddPart("WaxR", DMShape.Cylinder, new Vector3(10f, 20f, 5f), new Vector3(0.12f, 0.12f, 0.35f), Wax, 0.4f);
            butler.AddPart("ArmL", DMShape.Cylinder, new Vector3(12f, -30f, 25f), new Vector3(0.05f, 0.05f, 0.6f), Shadow, 0.6f, 0f, new Vector3(0f, 0f, -20f));
            butler.AddPart("ArmR", DMShape.Cylinder, new Vector3(12f, 30f, 25f), new Vector3(0.05f, 0.05f, 0.6f), Shadow, 0.6f, 0f, new Vector3(0f, 0f, 20f));
            butler.AddPart("BellL", DMShape.Cone, new Vector3(18f, -40f, -8f), Vector3.one * 0.14f, Brass, 0.2f, 1f);
            butler.AddPart("BellR", DMShape.Cone, new Vector3(18f, 40f, -8f), Vector3.one * 0.14f, Brass, 0.2f, 1f);
            Head = new GameObject("Head").transform;
            Head.SetParent(butler.transform, false);
            Head.localPosition = new Vector3(0f, 1.55f, 0f);
            butler.AddPart("Dish", DMShape.Cylinder, new Vector3(0f, 0f, 64f), new Vector3(0.7f, 0.7f, 0.03f), Brass, 0.2f, 1f).transform.SetParent(Head, true);
            butler.AddPart("Cup", DMShape.Cylinder, new Vector3(0f, 0f, 78f), new Vector3(0.18f, 0.18f, 0.25f), Brass, 0.2f, 1f).transform.SetParent(Head, true);
            butler.AddPart("Candle", DMShape.Cylinder, new Vector3(0f, 0f, 100f), new Vector3(0.1f, 0.1f, 0.25f), Wax, 0.5f).transform.SetParent(Head, true);
            butler.AddPart("Flame", DMShape.Sphere, new Vector3(0f, 0f, 118f), new Vector3(0.07f, 0.07f, 0.13f), new Color(1f, 0.65f, 0.2f), 0.9f).transform.SetParent(Head, true);

            // A stand-in until the model brings its own socket (an "Eyes" bone or empty on the head).
            Eyes = new GameObject("Eyes").transform;
            Eyes.SetParent(Head, false);
            Eyes.localPosition = new Vector3(0f, profile.sight.eyeHeight - Head.localPosition.y, profile.sight.eyeForward);

            var lightObject = new GameObject("Candlelight");
            lightObject.transform.SetParent(Head, false);
            lightObject.transform.localPosition = new Vector3(0f, 0.95f + 1.12f - Head.localPosition.y, 0.12f);
            lightObject.transform.localRotation = Quaternion.Euler(LightPitch, 0f, 0f);
            Candlelight = lightObject.AddComponent<Light>();
            Candlelight.type = LightType.Spot;
            Candlelight.range = profile.candleRange;
            Candlelight.spotAngle = profile.candleHalfAngle * 2f;
            Candlelight.innerSpotAngle = profile.candleHalfAngle * 1.2f;
            Candlelight.color = CalmLight;
            Candlelight.intensity = 3f;
            Candlelight.shadows = LightShadows.Soft;
        }

        public void Show(DMMonsterState state)
        {
            bool alarmed = state == DMMonsterState.Chase;
            bool uneasy = state == DMMonsterState.Suspicious || state == DMMonsterState.Wary || state == DMMonsterState.Search;
            Candlelight.color = alarmed ? AlarmLight : uneasy ? Color.Lerp(CalmLight, AlarmLight, 0.35f) : CalmLight;
            Candlelight.intensity = alarmed ? 6f : uneasy ? 4f : 3f;
        }
    }
}
