using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// What the monsters of this dream have learned from the players, on the room's state object (as Alien: Isolation unlocks
    /// parts of the alien for tricks used too often), and forget again when a trick is left alone (as the enemies of ECHO do).
    /// The host counts tricks that worked, all monsters share it, and everyone is told the moment something is learned, so it
    /// never comes out of nowhere; <see cref="DMLearnedList"/> keeps it to read again. Whoever a trick is used on asks for
    /// <see cref="Amount"/>. Without this part nobody learns anything.
    /// </summary>
    [RequireComponent(typeof(DMGameState))]
    public class DMLearning : NetworkBehaviour
    {
        const int BitsEach = 4;
        const ulong Mask = (1ul << BitsEach) - 1;

        /// <summary>Where and when one trick worked.</summary>
        class Notes
        {
            public readonly List<Vector3> Places = new List<Vector3>();
            public float CountedAt = float.NegativeInfinity;
            /// <summary>When it last worked, or a level was last forgotten.</summary>
            public float FreshAt;
            /// <summary>Where it has worked most.</summary>
            public Vector3 Favorite;
            public int Most;
        }

        public static DMLearning Instance { get; private set; }

        [SerializeField] DMLearningSettings settings;

        /// <summary>The level of every trick, four bits each.</summary>
        readonly NetworkVariable<ulong> levels = new NetworkVariable<ulong>();
        readonly Dictionary<DMTrick, Notes> notes = new Dictionary<DMTrick, Notes>();
        float nextLook;

        public DMLearningSettings Settings => settings;

        /// <summary>Changes whenever something is learned or forgotten; 0 while nothing is known.</summary>
        public static ulong State => Instance != null ? Instance.levels.Value : 0;

        /// <summary>How well the monsters know this trick; 0: not at all.</summary>
        public static int Level(DMTrick trick) => Instance != null ? LevelIn(Instance.levels.Value, trick) : 0;

        /// <summary>What knowing it changes (see <see cref="DMLearningSettings.lessons"/>), or that when they do not know it.</summary>
        public static float Amount(DMTrick trick, float otherwise)
        {
            int level = Level(trick);
            DMLesson lesson = level > 0 ? Instance.settings.Of(trick) : null;
            return lesson != null && level <= lesson.steps.Count ? lesson.steps[level - 1].amount : otherwise;
        }

        /// <summary>Host: a trick just worked on a monster, here.</summary>
        public static void Saw(DMTrick trick, Vector3 where)
        {
            if (Instance != null && Instance.IsServer)
            {
                Instance.Count(trick, where);
            }
        }

        /// <summary>Host: how often it worked within that many meters of a place.</summary>
        public static int TimesAt(DMTrick trick, Vector3 place, float within) =>
            Instance != null && Instance.notes.TryGetValue(trick, out Notes seen) ? CountNear(seen.Places, place, within) : 0;

        /// <summary>Host: where it has worked most, for a trick they know.</summary>
        public static bool TryGetFavorite(DMTrick trick, out Vector3 place)
        {
            place = default;
            if (Level(trick) == 0 || !Instance.notes.TryGetValue(trick, out Notes seen))
            {
                return false;
            }
            place = seen.Favorite;
            return true;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            levels.OnValueChanged += OnLearned;
            if (IsServer)
            {
                GetComponent<DMGameState>().Started += OnStarted;
            }
        }

        public override void OnNetworkDespawn()
        {
            levels.OnValueChanged -= OnLearned;
            GetComponent<DMGameState>().Started -= OnStarted;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        void OnStarted()
        {
            if (settings.keepsToNextDream)
            {
                // Known, but not where: this is another house.
                notes.Clear();
                return;
            }
            notes.Clear();
            levels.Value = 0;
        }

        void Count(DMTrick trick, Vector3 where)
        {
            DMLesson lesson = settings.Of(trick);
            if (lesson == null || !DMMonster.RoundIsOn || !DMStrength.Learns)
            {
                return;
            }
            if (!notes.TryGetValue(trick, out Notes seen))
            {
                notes.Add(trick, seen = new Notes());
            }
            seen.FreshAt = Time.time;
            if (Time.time - seen.CountedAt < lesson.restSeconds)
            {
                return;
            }
            seen.CountedAt = Time.time;
            seen.Places.Add(where);
            int here = Weigh(lesson, seen, where);
            int level = lesson.LevelAt(here);
            Debug.Log($"[DreamMovers] learning: {trick} worked {here} times, level {level}");
            if (level > Level(trick))
            {
                SetLevel(trick, level);
            }
        }

        /// <summary>How often it worked here, noting the place if that is the most so far.</summary>
        static int Weigh(DMLesson lesson, Notes seen, Vector3 where)
        {
            int here = lesson.samePlace > 0f ? CountNear(seen.Places, where, lesson.samePlace) : seen.Places.Count;
            if (here >= seen.Most)
            {
                seen.Most = here;
                seen.Favorite = where;
            }
            return here;
        }

        void SetLevel(DMTrick trick, int level)
        {
            int shift = (int)trick * BitsEach;
            levels.Value = (levels.Value & ~(Mask << shift)) | ((ulong)level << shift);
        }

        /// <summary>Host: a trick nobody uses any more slips the monsters' minds, a level at a time.</summary>
        void Update()
        {
            if (!IsServer || Time.time < nextLook)
            {
                return;
            }
            nextLook = Time.time + 1f;
            if (settings.forgetSeconds <= 0f || !DMMonster.RoundIsOn)
            {
                return;
            }
            foreach (KeyValuePair<DMTrick, Notes> one in notes)
            {
                int level = LevelIn(levels.Value, one.Key);
                DMLesson lesson = settings.Of(one.Key);
                if (level > 0 && lesson != null && Time.time - one.Value.FreshAt >= settings.forgetSeconds)
                {
                    Forget(lesson, one.Value, level - 1);
                }
            }
        }

        /// <summary>Drops the oldest times until what is left makes this level: used again, it is soon learned again.</summary>
        void Forget(DMLesson lesson, Notes seen, int level)
        {
            while (seen.Places.Count > 0 && lesson.LevelAt(seen.Most) > level)
            {
                seen.Places.RemoveAt(0);
                seen.Most = 0;
                foreach (Vector3 place in seen.Places)
                {
                    Weigh(lesson, seen, place);
                }
            }
            seen.FreshAt = Time.time;
            Debug.Log($"[DreamMovers] learning: {lesson.trick} forgotten, level {level}");
            SetLevel(lesson.trick, level);
            ForgotRpc(lesson.trick);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ForgotRpc(DMTrick trick)
        {
            string words = settings.Of(trick)?.forgotten;
            if (!string.IsNullOrEmpty(words))
            {
                DMHud.ShowMessage(DMText.Of(words));
            }
        }

        /// <summary>On every machine: a warning, before it matters.</summary>
        void OnLearned(ulong before, ulong now)
        {
            foreach (DMLesson lesson in settings.lessons)
            {
                int level = LevelIn(now, lesson.trick);
                if (level > LevelIn(before, lesson.trick) && level <= lesson.steps.Count)
                {
                    DMSounds.Play(settings.sound);
                    DMHud.ShowMessage(DMText.Of(lesson.steps[level - 1].words));
                }
            }
        }

        internal static int LevelIn(ulong packed, DMTrick trick) => (int)((packed >> ((int)trick * BitsEach)) & Mask);

        static int CountNear(List<Vector3> places, Vector3 place, float within)
        {
            int count = 0;
            foreach (Vector3 one in places)
            {
                if ((one - place).sqrMagnitude <= within * within)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
