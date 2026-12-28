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
        static readonly Color Quilt = new Color(0.82f, 0.78f, 0.66f);
        static readonly Color CalmLight = new Color(1f, 0.72f, 0.42f);
        static readonly Color AlarmLight = new Color(1f, 0.3f, 0.15f);
        /// <summary>The light leans this far down from where the head looks.</summary>
        const float LightPitch = 14f;

        /// <summary>Turns with the look: the dish, the candle, the light and the eyes hang on it.</summary>
        public Transform Head { get; }
        public Transform Eyes { get; }
        public Light Candlelight { get; }
        /// <summary>Raised to reach (both) or to ring (the right one); degrees, forward and up.</summary>
        readonly Transform armLeft;
        readonly Transform armRight;
        float leftUp;
        float rightUp;
        /// <summary>Glows in the colour of the light, so that what the butler is up to is seen from behind and afar, too.</summary>
        readonly MeshRenderer flame;
        readonly Vector3 flameSize;
        float light = 3f;
        /// <summary>The candle without its blush and flicker, eased.</summary>
        readonly DMSteadyLight calm;
        Color glow = CalmLight;
        /// <summary>How far it noticed someone, eased: that comes over the network in steps.</summary>
        float noticing;
        readonly DMButlerProfile profile;
        const float ReachUp = 80f;
        const float BellUp = 140f;
        const float BellSwing = 28f;
        const float SwingsPerSecond = 5f;

        public DMButlerBody(DMButler butler, DMButlerProfile profile)
        {
            this.profile = profile;
            Vector3 thin = new Vector3(0.07f, 0.07f, 0.95f);
            butler.AddLeg(butler.AddPart("LegL", DMShape.Cylinder, new Vector3(0f, -12f, -47f), thin, Shadow), 0);
            butler.AddLeg(butler.AddPart("LegR", DMShape.Cylinder, new Vector3(0f, 12f, -47f), thin, Shadow), 1);
            butler.AddPart("Coat", DMShape.Cylinder, new Vector3(0f, 0f, 25f), new Vector3(0.42f, 0.36f, 0.7f), Velvet, 0.85f);
            butler.AddPart("WaxL", DMShape.Cylinder, new Vector3(10f, -20f, 5f), new Vector3(0.12f, 0.12f, 0.35f), Wax, 0.4f);
            butler.AddPart("WaxR", DMShape.Cylinder, new Vector3(10f, 20f, 5f), new Vector3(0.12f, 0.12f, 0.35f), Wax, 0.4f);
            butler.AddPart("ArmL", DMShape.Cylinder, new Vector3(12f, -30f, 25f), new Vector3(0.05f, 0.05f, 0.6f), Shadow, 0.6f, 0f, new Vector3(0f, 0f, -20f));
            butler.AddPart("ArmR", DMShape.Cylinder, new Vector3(12f, 30f, 25f), new Vector3(0.05f, 0.05f, 0.6f), Shadow, 0.6f, 0f, new Vector3(0f, 0f, 20f));
            butler.AddPart("BellL", DMShape.Cone, new Vector3(18f, -40f, -8f), Vector3.one * 0.14f, Brass, 0.2f, 1f);
            butler.AddPart("BellR", DMShape.Cone, new Vector3(18f, 40f, -8f), Vector3.one * 0.14f, Brass, 0.2f, 1f);
            armLeft = Shoulder(butler, "ShoulderL", -0.2f, "ArmL", "BellL");
            armRight = Shoulder(butler, "ShoulderR", 0.2f, "ArmR", "BellR");
            Head = new GameObject("Head").transform;
            Head.SetParent(butler.BodyRoot, false);
            Head.localPosition = new Vector3(0f, 1.55f, 0f);
            butler.AddPart("Dish", DMShape.Cylinder, new Vector3(0f, 0f, 64f), new Vector3(0.7f, 0.7f, 0.03f), Brass, 0.2f, 1f).transform.SetParent(Head, true);
            butler.AddPart("Cup", DMShape.Cylinder, new Vector3(0f, 0f, 78f), new Vector3(0.18f, 0.18f, 0.25f), Brass, 0.2f, 1f).transform.SetParent(Head, true);
            butler.AddPart("Candle", DMShape.Cylinder, new Vector3(0f, 0f, 100f), new Vector3(0.1f, 0.1f, 0.25f), Wax, 0.5f).transform.SetParent(Head, true);
            flame = butler.AddPart("Flame", DMShape.Sphere, new Vector3(0f, 0f, 118f), new Vector3(0.07f, 0.07f, 0.13f), CalmLight);
            flame.transform.SetParent(Head, true);
            flame.sharedMaterial = DMShapes.GlowingMaterial;
            flame.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flameSize = flame.transform.localScale;

            // What it puts on once it knows a trick: a padded vest, keys to the wardrobes, an eyeglass, a map on its back.
            Vector3 lens = new Vector3(37f, 0f, 78f);
            DMShowWhenLearned.On(butler.AddPart("Vest", DMShape.Cylinder, new Vector3(0f, 0f, 26f), new Vector3(0.52f, 0.46f, 0.4f), Quilt, 0.95f).gameObject, DMTrick.Striking);
            DMShowWhenLearned.On(butler.AddPart("Key0", DMShape.Cube, new Vector3(20f, 9f, -8f), new Vector3(0.03f, 0.05f, 0.2f), Brass, 0.2f, 1f).gameObject, DMTrick.Hiding);
            DMShowWhenLearned.On(butler.AddPart("Key1", DMShape.Cube, new Vector3(20f, 15f, -10f), new Vector3(0.03f, 0.05f, 0.24f), Brass, 0.2f, 1f).gameObject, DMTrick.Hiding);
            DMShowWhenLearned.On(butler.AddPart("Key2", DMShape.Cube, new Vector3(19f, 3f, -7f), new Vector3(0.03f, 0.05f, 0.18f), Brass, 0.2f, 1f).gameObject, DMTrick.Hiding);
            MeshRenderer glass = butler.AddPart("Eyeglass", DMShape.Cylinder, lens, new Vector3(0.2f, 0.2f, 0.03f), new Color(0.7f, 0.9f, 1f), 0.05f, 0.2f, new Vector3(90f, 0f, 0f));
            glass.transform.SetParent(Head, true);
            DMShowWhenLearned.On(glass.gameObject, DMTrick.Sneaking);
            DMShowWhenLearned.On(butler.AddPart("Map", DMShape.Cylinder, new Vector3(-24f, 0f, 38f), new Vector3(0.12f, 0.12f, 0.8f), Wax, 0.9f, 0f, new Vector3(0f, 0f, 35f)).gameObject, DMTrick.Losing);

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
            calm = lightObject.AddComponent<DMSteadyLight>();
            calm.Color = CalmLight;
            calm.Intensity = light;
        }

        public void Show(DMMonsterState state)
        {
            bool alarmed = state == DMMonsterState.Chase;
            bool uneasy = state == DMMonsterState.Suspicious || state == DMMonsterState.Wary || state == DMMonsterState.Search;
            glow = alarmed ? AlarmLight : uneasy ? Color.Lerp(CalmLight, AlarmLight, 0.35f) : CalmLight;
            calm.Color = glow;
            light = alarmed ? 6f : uneasy ? 4f : 3f;
        }

        /// <summary>Every frame on every machine: the arms go up before it grabs or rings, the candle flares as it reaches, and blushes and flickers the more it notices someone.</summary>
        /// <param name="suspicion">0..1; 0 once it is after them.</param>
        public void Move(DMCatchAbility reach, DMBellAbility bell, float suspicion, float deltaTime)
        {
            bool reaching = reach != null && reach.IsReaching;
            bool raised = bell != null && bell.Phase == DMAbilityPhase.Windup;
            bool ringing = bell != null && (bell.Phase == DMAbilityPhase.Active || bell.Phase == DMAbilityPhase.Recovery);
            float ease = 1f - Mathf.Exp(-14f * deltaTime);
            leftUp = Mathf.Lerp(leftUp, reaching ? ReachUp : 0f, ease);
            rightUp = Mathf.Lerp(rightUp, reaching ? ReachUp : raised || ringing ? BellUp : 0f, ease);
            float swing = ringing && !reaching ? Mathf.Sin(bell.PhaseAge * SwingsPerSecond * Mathf.PI * 2f) * BellSwing : 0f;
            armLeft.localRotation = Quaternion.Euler(-leftUp, 0f, 0f);
            armRight.localRotation = Quaternion.Euler(-rightUp, 0f, swing);
            noticing = Mathf.Lerp(noticing, suspicion, 1f - Mathf.Exp(-6f * deltaTime));
            float flicker = DMSettings.Current.reduceMotion ? 0f : profile.candleFlicker * noticing * Mathf.PerlinNoise(Time.time * profile.candleFlickersPerSecond, 0.5f);
            Color wanted = Color.Lerp(glow, AlarmLight, profile.candleBlush * noticing);
            Candlelight.color = Color.Lerp(Candlelight.color, wanted, ease);
            calm.Intensity = Mathf.Lerp(calm.Intensity, reaching ? light * 1.8f : light, ease);
            Candlelight.intensity = calm.Intensity * (1f - flicker);
            DMShapes.Tint(flame, Candlelight.color);
            flame.transform.localScale = Vector3.Scale(flameSize, new Vector3(1f, 1f - flicker, 1f));
        }

        /// <summary>A joint at the top of the arm, with the arm and what it carries under it.</summary>
        static Transform Shoulder(DMButler butler, string name, float side, params string[] parts)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(butler.BodyRoot, false);
            joint.localPosition = new Vector3(side, 1.45f, 0.12f);
            foreach (string part in parts)
            {
                butler.BodyRoot.Find(part).SetParent(joint, true);
            }
            return joint;
        }
    }
}
