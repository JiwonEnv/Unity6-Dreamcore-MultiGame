using System.Collections.Generic;
using ProcLevelGen;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// Clocks on the walls of a room, each with a time of its own. By the server's clock they strike all at once, and what
    /// is done there meanwhile is hardly heard: the moment to carry something heavy past. Every machine builds its own;
    /// nothing goes over the network. Placeholder shapes. Numbers: <see cref="DMClockRoomSettings"/>.
    /// </summary>
    public class DMClockRoom : MonoBehaviour
    {
        /// <summary>How fast the minute hands run while they strike (degrees a second); the rest of the time they stand still.</summary>
        const float HandsRun = 240f;

        static readonly Color Case = new Color(0.4f, 0.26f, 0.15f);
        // The faces light up while the clocks strike: to be seen by who cannot hear it.
        static readonly Color FaceResting = new Color(0.5f, 0.47f, 0.4f);
        static readonly Color FaceStriking = new Color(1f, 0.9f, 0.6f);
        static readonly Color Ink = new Color(0.12f, 0.1f, 0.1f);

        /// <summary>The one in this dream, or null.</summary>
        public static DMClockRoom Current { get; private set; }

        readonly List<Transform> minuteHands = new List<Transform>();
        readonly List<MeshRenderer> faces = new List<MeshRenderer>();
        DMClockRoomSettings settings;
        Vector3 size;
        float nextStrike;
        bool lit;

        public int Clocks => minuteHands.Count;

        public bool IsStriking => settings.seconds > DMNet.ServerTime % settings.every;

        /// <summary>Once this machine's map stands. Nothing without settings or that room.</summary>
        public static void PutIn(PLGGenerator map, DMClockRoomSettings settings)
        {
            if (Current != null)
            {
                Destroy(Current.gameObject);
                Current = null;
            }
            if (settings == null || !DMPlaces.TryFindRoom(map, settings.room, out Pose room, out Vector3 size))
            {
                return;
            }
            // Beside the map, not in it: the monsters' navmesh reads everything under the generator.
            var made = new GameObject("ClockRoom");
            SceneManager.MoveGameObjectToScene(made, map.gameObject.scene);
            made.transform.SetPositionAndRotation(room.position, room.rotation);
            Current = made.AddComponent<DMClockRoom>();
            Current.settings = settings;
            Current.size = size;
            Current.Build();
        }

        /// <summary>How much of a noise made there gets out (1: all of it).</summary>
        public static float NoiseAt(Vector3 point, DMNoiseKind kind) =>
            Current != null && kind != DMNoiseKind.Bell && Current.IsStriking && DMPlaces.IsIn(new Pose(Current.transform.position, Current.transform.rotation), Current.size, point)
                ? Current.settings.noise
                : 1f;

        void Build()
        {
            foreach (Pose spot in DMWallSpots.Find(new Pose(transform.position, transform.rotation), size, settings.clocksPerWall, settings.clockHeight))
            {
                var clock = new GameObject("Clock").transform;
                clock.SetParent(transform, false);
                clock.SetPositionAndRotation(spot.position, spot.rotation);
                float across = settings.clockSize;
                Vector3 flat = new Vector3(90f, 0f, 0f);
                DMShapes.AddPart(clock, "Case", DMShape.Cylinder, Vector3.forward * 0.04f, new Vector3(across, 0.08f, across), Case, euler: flat);
                MeshRenderer face = DMShapes.AddPart(clock, "Face", DMShape.Cylinder, Vector3.forward * 0.085f, new Vector3(across * 0.85f, 0.01f, across * 0.85f), FaceResting, euler: flat);
                face.sharedMaterial = DMShapes.GlowingMaterial;
                face.shadowCastingMode = ShadowCastingMode.Off;
                faces.Add(face);
                // Every clock another time, the same on every machine.
                int number = minuteHands.Count;
                Hand(clock, across * 0.22f, 0.035f, number * 97f);
                minuteHands.Add(Hand(clock, across * 0.36f, 0.02f, number * 61f));
            }
        }

        static Transform Hand(Transform clock, float length, float width, float angle)
        {
            var hand = new GameObject("Hand").transform;
            hand.SetParent(clock, false);
            hand.localPosition = Vector3.forward * 0.1f;
            hand.localRotation = Quaternion.Euler(0f, 0f, angle);
            DMShapes.AddPart(hand, "Bar", DMShape.Cube, Vector3.up * length * 0.5f, new Vector3(width, length, 0.01f), Ink);
            return hand;
        }

        void Update()
        {
            if (IsStriking != lit)
            {
                lit = !lit;
                faces.ForEach(face => DMShapes.Tint(face, lit ? FaceStriking : FaceResting));
            }
            if (!lit)
            {
                return;
            }
            foreach (Transform hand in minuteHands)
            {
                hand.Rotate(0f, 0f, HandsRun * Time.deltaTime, Space.Self);
            }
            if (settings.strike != null && Time.time >= nextStrike)
            {
                nextStrike = Time.time + settings.strikeEvery;
                DMSounds.Player.Play(settings.strike, transform.position + Vector3.up * settings.clockHeight, 1f);
            }
        }

        void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }
    }
}
