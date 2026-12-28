using System;
using UnityEngine;
using UnityEngine.AI;

namespace DreamMovers
{
    /// <summary>
    /// Ears for anything: put it on an object, give it settings and listen to <see cref="Heard"/>. Server only, like the sounds
    /// themselves (<see cref="DMNoise"/>). Hearing as blind hunters in other games do it (Lethal Company's eyeless dog and
    /// the like): walls muffle, faint sounds from one place add up to a loud one (<see cref="DMSoundMemory"/>), and where it came from is
    /// only roughly known.
    /// Monsters get theirs from their profile.
    /// </summary>
    [DisallowMultipleComponent]
    public class DMHearingSense : MonoBehaviour
    {
        [SerializeField] DMHearingSettings settings;

        readonly DMSoundMemory memory = new DMSoundMemory();
        NavMeshPath path;

        public event Action<DMHeardNoise> Heard;

        public DMHearingSettings Settings { get => settings; set => settings = value; }

        /// <summary>Asked at every sound; null: always listening.</summary>
        public Func<bool> Listens { get; set; }

        /// <summary>Where it can walk, for the way around a wall.</summary>
        public int AreaMask { get; set; } = NavMesh.AllAreas;

        void OnEnable() => DMNoise.Heard += OnNoise;

        void OnDisable() => DMNoise.Heard -= OnNoise;

        /// <summary>The next faint sound is the first one again.</summary>
        public void Forget() => memory.Clear();

        /// <summary>How sure it is that someone is near there (0..1), from faint sounds.</summary>
        public float SuspicionAt(Vector3 at) => settings != null ? memory.LevelAt(at, Time.time, settings) : 0f;

        void OnNoise(Vector3 location, float radius, GameObject source, DMNoiseKind kind)
        {
            // A sound from a safe zone leads nowhere a monster may go.
            if (settings == null || source == gameObject || (Listens != null && !Listens()) || DMSafeZone.Contains(location))
            {
                return;
            }
            float distance = Vector3.Distance(location, transform.position);
            DMLoudness loudness = settings.InTheOpen(kind, radius, distance);
            if (loudness == DMLoudness.Unheard)
            {
                return;
            }
            DMHearingSettings.Rule rule = settings.RuleFor(kind);
            radius *= rule.reach;
            float heard = rule.throughWalls ? distance : HeardDistance(location, distance, radius, source);
            if (heard > radius)
            {
                return;
            }
            bool loud = loudness == DMLoudness.Loud || memory.Add(location, settings.FaintStrength(kind, heard, radius), Time.time, settings);
            Vector2 off = UnityEngine.Random.insideUnitCircle * Mathf.Min(settings.maxAimError, heard * settings.aimErrorShare);
            Heard?.Invoke(new DMHeardNoise(kind, location + new Vector3(off.x, 0f, off.y), loud));
        }

        /// <summary>
        /// How far away a sound seems: straight-line distance in the open; with something solid in between, the walk
        /// around it (through doorways) or the straight distance times Wall Muffle, whichever is longer.
        /// </summary>
        float HeardDistance(Vector3 location, float straight, float radius, GameObject source)
        {
            Vector3 ear = transform.position + Vector3.up * settings.earHeight;
            // Up to just short of the sound: a door creak comes from inside the wardrobe and a bump from the surface it
            // hit, and neither the source itself nor that surface counts as a wall in between.
            Vector3 from = location + Vector3.up * 0.1f;
            Vector3 toEar = ear - from;
            Vector3 end = from + toEar.normalized * Mathf.Min(0.3f, toEar.magnitude * 0.5f);
            if (!DMPhysics.StaticLinecast(ear, end, transform, source != null ? source.transform : null))
            {
                return straight;
            }
            float muffled = straight * settings.wallMuffle;
            if (muffled > radius)
            {
                // Already out of earshot through the wall: no need to work out the walk around.
                return muffled;
            }
            path ??= new NavMeshPath();
            Vector3 walkable = NavMesh.SamplePosition(location, out NavMeshHit hit, 2.5f, AreaMask) ? hit.position : location;
            return DMSearchPlanner.TryWalkLength(transform.position, walkable, AreaMask, path, out float walk) ? Mathf.Max(walk, muffled) : muffled;
        }

        void OnDrawGizmosSelected()
        {
            if (settings != null)
            {
                Gizmos.color = new Color(1f, 0.55f, 0f, 0.8f);
                Gizmos.DrawWireSphere(transform.position, settings.ignoreWithin);
                Gizmos.DrawSphere(transform.position + Vector3.up * settings.earHeight, 0.06f);
            }
        }
    }
}
