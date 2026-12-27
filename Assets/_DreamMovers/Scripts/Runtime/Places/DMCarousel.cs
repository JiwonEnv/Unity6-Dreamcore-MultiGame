using System.Collections.Generic;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The carousel of the carousel hall. Every machine builds its own and turns it by the server's clock, so nothing goes
    /// over the network. It shoves whatever stands in its way: things by physics (server), dolls on their owner's machine.
    /// Placeholder shapes. Numbers: <see cref="DMCarouselSettings"/>.
    /// </summary>
    public class DMCarousel : MonoBehaviour
    {
        /// <summary>Further off the server's clock than this (degrees): jump there instead of catching up.</summary>
        const float JumpBeyond = 20f;
        const float CatchUpPerSecond = 1.5f;

        /// <summary>The one in this dream, or null.</summary>
        public static DMCarousel Current { get; private set; }

        readonly List<DMCarouselHorse> horses = new List<DMCarouselHorse>();
        DMCarouselSettings settings;
        float angle;
        float nextMusic;

        public IReadOnlyList<DMCarouselHorse> Horses => horses;

        /// <summary>From its middle to the furthest anything of it gets (m).</summary>
        public float Reach => new Vector2(settings.radius + settings.size.x * 0.5f, settings.size.z * 0.5f).magnitude;

        /// <summary>Once this machine's map stands: puts the carousel in its room. Nothing without settings or that room.</summary>
        public static void PutIn(PLGGenerator map, DMCarouselSettings settings)
        {
            if (Current != null)
            {
                Destroy(Current.gameObject);
                Current = null;
            }
            if (settings == null || !DMPlaces.TryFindRoom(map, settings.room, out Pose room))
            {
                return;
            }
            // Beside the map, not in it: the monsters' navmesh reads everything under the generator.
            var made = new GameObject("Carousel");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(made, map.gameObject.scene);
            made.transform.SetPositionAndRotation(room.position, room.rotation);
            made.AddComponent<DMCarousel>().Build(settings);
        }

        void Build(DMCarouselSettings from)
        {
            Current = this;
            settings = from;
            // Where the horses pass, to be read before walking in.
            float across = (settings.radius + settings.size.x) * 2f;
            DMShapes.AddPart(transform, "Floor", DMShape.Cylinder, Vector3.up * 0.01f, new Vector3(across, 0.02f, across), new Color(0.93f, 0.78f, 0.84f));
            float inside = (settings.radius - settings.size.x) * 2f;
            DMShapes.AddPart(transform, "Middle", DMShape.Cylinder, Vector3.up * 0.015f, new Vector3(inside, 0.02f, inside), new Color(0.98f, 0.93f, 0.86f));
            angle = ClockAngle;
            for (int i = 0; i < settings.horses; i++)
            {
                DMCarouselHorse horse = new GameObject($"Horse{i}").AddComponent<DMCarouselHorse>();
                horse.transform.SetParent(transform, false);
                horse.Build(settings, i);
                horse.Stand(PlaceOf(i));
                horses.Add(horse);
            }
        }

        void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Where the server's clock says it is by now.</summary>
        float ClockAngle => (float)(DMNet.ServerTime / settings.secondsPerTurn % 1.0) * 360f;

        /// <summary>On the floor, facing the way it goes.</summary>
        Pose PlaceOf(int index)
        {
            Quaternion turn = transform.rotation * Quaternion.Euler(0f, angle + 360f / settings.horses * index, 0f);
            return new Pose(transform.position + turn * Vector3.forward * settings.radius, turn * Quaternion.Euler(0f, 90f, 0f));
        }

        void FixedUpdate()
        {
            // An even turn of its own: the network clock moves in uneven steps, and things would be hit by those.
            angle += 360f / settings.secondsPerTurn * Time.fixedDeltaTime;
            float behind = Mathf.DeltaAngle(angle, ClockAngle);
            angle = Mathf.Repeat(angle + (Mathf.Abs(behind) > JumpBeyond ? behind : behind * CatchUpPerSecond * Time.fixedDeltaTime), 360f);
            for (int i = 0; i < horses.Count; i++)
            {
                horses[i].Move(PlaceOf(i));
            }
        }

        void Update()
        {
            if (settings.music != null && Time.time >= nextMusic)
            {
                nextMusic = Time.time + settings.musicEvery;
                DMSounds.Player.Play(settings.music, transform.position + Vector3.up * 2f, 1f);
            }
        }

        /// <summary>A doll's owner, after it moved: out of the way of a horse that has come into it.</summary>
        public static void ShoveAside(CharacterController doll)
        {
            if (Current == null)
            {
                return;
            }
            foreach (DMCarouselHorse horse in Current.horses)
            {
                horse.ShoveAside(doll);
            }
        }
    }
}
