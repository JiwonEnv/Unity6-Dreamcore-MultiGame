using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// How the bell horse looks until its model comes: the placeholder parts, and the neck, which turns to a sound before the
    /// body does, casts about where it lost one, and hangs when it is out of breath.
    /// </summary>
    public class DMBellHorseBody
    {
        static readonly Color Patina = new Color(0.22f, 0.42f, 0.36f);
        static readonly Color Bronze = new Color(0.45f, 0.3f, 0.16f);
        static readonly Color BellBrass = new Color(0.85f, 0.62f, 0.26f);

        static readonly Color Cotton = new Color(0.86f, 0.83f, 0.74f);

        public Transform Neck { get; }

        readonly DMBellHorseProfile profile;
        float yaw;
        float yawVelocity;
        float droop;
        float droopVelocity;
        /// <summary>How long it has been casting about (s).</summary>
        float searched;

        public DMBellHorseBody(DMBellHorse horse, DMBellHorseProfile profile)
        {
            this.profile = profile;
            // Facing +Z. Thin legs, a long body hung with bells, drooping neck, eyeless head.
            horse.AddPart("Body", DMShape.Cube, new Vector3(0f, 0f, 30f), new Vector3(1.7f, 0.55f, 0.55f), Patina, 0.45f, 1f);
            Transform neck = horse.AddPart("NeckBone", DMShape.Cylinder, new Vector3(95f, 0f, 30f), new Vector3(0.25f, 0.25f, 0.8f), Patina, 0.45f, 1f, new Vector3(-50f, 0f, 0f)).transform;
            Transform head = horse.AddPart("Head", DMShape.Cube, new Vector3(130f, 0f, -5f), new Vector3(0.5f, 0.25f, 0.3f), Bronze, 0.4f, 1f, new Vector3(-35f, 0f, 0f)).transform;
            for (int i = 0; i < 4; ++i)
            {
                bool front = i < 2;
                bool right = i % 2 == 1;
                Vector3 at = new Vector3(front ? 65f : -65f, right ? 20f : -20f, -35f);
                // A trot: the legs across from each other go together.
                horse.AddLeg(horse.AddPart($"Leg{i}", DMShape.Cylinder, at, new Vector3(0.07f, 0.07f, 0.9f), Bronze, 0.5f, 1f), front == right ? 0 : 1);
            }
            // Bells of different sizes along the belly and back: polished, so they glint.
            float[] bellX = { -70f, -35f, 0f, 35f, 70f, -50f, 20f, 55f };
            for (int i = 0; i < bellX.Length; ++i)
            {
                bool belly = i < 5;
                float bellSize = 0.16f + 0.05f * (i % 3);
                horse.AddPart($"Bell{i}", DMShape.Cone, new Vector3(bellX[i], belly ? 0f : (i % 2 == 1 ? 30f : -30f), belly ? -8f : 50f),
                    Vector3.one * bellSize, BellBrass, 0.2f, 1f);
            }
            // The joint is where the neck leaves the body.
            Neck = new GameObject("Neck").transform;
            Neck.SetParent(horse.BodyRoot, false);
            Neck.localPosition = new Vector3(0f, 1.15f, 0.7f);
            // Once it knows a trick: a padded blanket, cotton in its ears.
            DMShowWhenLearned.On(horse.AddPart("Blanket", DMShape.Cube, new Vector3(-8f, 0f, 33f), new Vector3(1f, 0.68f, 0.6f), Cotton, 0.95f).gameObject, DMTrick.Striking);
            foreach (float side in new[] { -17f, 17f })
            {
                MeshRenderer ear = horse.AddPart("EarCotton", DMShape.Sphere, new Vector3(118f, side, 10f), Vector3.one * 0.17f, Cotton, 0.95f);
                ear.transform.SetParent(Neck, true);
                DMShowWhenLearned.On(ear.gameObject, DMTrick.Decoy);
            }
            neck.SetParent(Neck, true);
            head.SetParent(Neck, true);
        }

        /// <summary>Every frame on every machine. listeningTo: where the sound it minds came from, null for none.</summary>
        public void Move(DMBellHorse horse, Vector3? listeningTo, bool searching, bool winded, float deltaTime)
        {
            searched = searching && !winded ? searched + deltaTime : 0f;
            float wantedYaw = 0f;
            if (searched > 0f)
            {
                wantedYaw = Mathf.Sin(searched / profile.neckSweepSeconds * Mathf.PI * 2f) * profile.neckSweep;
            }
            else if (listeningTo.HasValue && !winded)
            {
                Vector3 toward = horse.transform.InverseTransformPoint(listeningTo.Value);
                wantedYaw = Mathf.Clamp(Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg, -profile.neckLimit, profile.neckLimit);
            }
            yaw = Mathf.SmoothDamp(yaw, wantedYaw, ref yawVelocity, profile.neckSmooth, Mathf.Infinity, deltaTime);
            droop = Mathf.SmoothDamp(droop, winded ? profile.windedDroop : 0f, ref droopVelocity, profile.neckSmooth, Mathf.Infinity, deltaTime);
            Neck.localRotation = Quaternion.Euler(droop, yaw, 0f);
        }
    }
}
