using System.Collections.Generic;
using System.Linq;
using ProcLevelGen;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DreamMovers
{
    /// <summary>
    /// A few short words on the walls of this dream, others in the next. Every machine picks the same ones from the map's
    /// seed; nothing goes over the network. Looks only. What they say: <see cref="DMWallWordsSettings"/>.
    /// </summary>
    public class DMWallWords : MonoBehaviour
    {
        const int SpotsPerWall = 3;
        /// <summary>This much (m) in front of the wall has to be free.</summary>
        const float FreeInFront = 0.5f;
        const int FontSize = 64;

        /// <summary>The ones in this dream, or null.</summary>
        public static DMWallWords Current { get; private set; }

        readonly List<TextMesh> written = new List<TextMesh>();

        public IReadOnlyList<TextMesh> Written => written;

        /// <summary>Once this machine's map stands, after everything else that hangs on walls.</summary>
        public static void PutIn(PLGGenerator map, DMWallWordsSettings settings)
        {
            if (Current != null)
            {
                Destroy(Current.gameObject);
                Current = null;
            }
            if (settings == null || settings.perDream == 0 || settings.words.Count == 0 || settings.font == null)
            {
                return;
            }
            var made = new GameObject("WallWords");
            SceneManager.MoveGameObjectToScene(made, map.gameObject.scene);
            Current = made.AddComponent<DMWallWords>();
            Current.Write(map, settings);
        }

        void Write(PLGGenerator map, DMWallWordsSettings settings)
        {
            var random = new System.Random(map.Layout.Seed);
            List<string> words = Shuffled(settings.words, random);
            var rooms = new List<int>();
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                if (!map.Layout.Modules[i].Removed)
                {
                    rooms.Add(i);
                }
            }
            int wanted = Mathf.Min(settings.perDream, words.Count);
            foreach (int room in Shuffled(rooms, random))
            {
                if (written.Count == wanted)
                {
                    return;
                }
                TextMesh letters = Make(DMText.Of(words[written.Count]), settings, random);
                // Straight on, so that this is how wide and high it is.
                Vector3 size = letters.GetComponent<MeshRenderer>().bounds.size;
                bool fits = false;
                foreach (Pose spot in Shuffled(DMWallSpots.Find(map.GetModulePose(room), DMPlaces.SizeOf(map, room), SpotsPerWall, settings.height), random))
                {
                    if (Fits(spot, size))
                    {
                        float tilt = Mathf.Lerp(-settings.tilt, settings.tilt, (float)random.NextDouble());
                        letters.transform.SetPositionAndRotation(spot.position + spot.rotation * Vector3.forward * 0.012f,
                            Quaternion.LookRotation(-(spot.rotation * Vector3.forward)) * Quaternion.Euler(0f, 0f, tilt));
                        written.Add(letters);
                        fits = true;
                        break;
                    }
                }
                if (!fits)
                {
                    Destroy(letters.gameObject);
                }
            }
        }

        TextMesh Make(string text, DMWallWordsSettings settings, System.Random random)
        {
            var letters = new GameObject("Words").AddComponent<TextMesh>();
            letters.transform.SetParent(transform, false);
            letters.text = text;
            letters.font = settings.font;
            letters.fontSize = FontSize;
            letters.characterSize = settings.letterHeight * 10f / FontSize;
            letters.anchor = TextAnchor.MiddleCenter;
            letters.alignment = TextAlignment.Center;
            letters.color = settings.colors.Count > 0 ? settings.colors[random.Next(settings.colors.Count)] : Color.black;
            var look = letters.GetComponent<MeshRenderer>();
            look.sharedMaterial = settings.material != null ? settings.material : settings.font.material;
            look.shadowCastingMode = ShadowCastingMode.Off;
            return letters;
        }

        /// <summary>
        /// Wall behind both ends, and no part of the house in front. Nothing else counts: it may stand somewhere else on another
        /// machine, and the words would be different there.
        /// </summary>
        static bool Fits(Pose spot, Vector3 size)
        {
            Vector3 off = spot.rotation * Vector3.forward;
            Vector3 side = spot.rotation * Vector3.right * (size.x * 0.5f + 0.1f);
            for (int end = -1; end <= 1; end += 2)
            {
                if (!DMPhysics.HouseRaycast(spot.position + off * 0.1f + side * end, -off, 0.15f, out _))
                {
                    return false;
                }
            }
            var half = new Vector3(size.x * 0.5f, size.y * 0.5f, FreeInFront * 0.5f - 0.02f);
            return !Physics.OverlapBox(spot.position + off * (FreeInFront * 0.5f + 0.02f), half, spot.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(DMPhysics.IsOfTheHouse);
        }

        static List<T> Shuffled<T>(IEnumerable<T> from, System.Random random)
        {
            var list = new List<T>(from);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (list[i], list[other]) = (list[other], list[i]);
            }
            return list;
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
