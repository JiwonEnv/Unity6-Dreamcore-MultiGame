using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The four clown dolls players pick from (GDD 5.1): same body, told apart by the animal head. One character per
    /// player in a room, picked once when entering it. What they wear can change in the waiting room's wardrobe:
    /// one of three color sets (clothes and the clown parts) and one of three hats. Until the Tripo models are in,
    /// each is the graybox doll: a sphere head in the animal's fur color with simple shapes for ears, eyes and snout,
    /// a cylinder body in the clothes color, a ruff and a hat in the second color.
    /// </summary>
    public static class DMCharacters
    {
        public const int Count = 4;
        public const int OutfitCount = 3;
        public const int HatCount = 3;

        public const int HatCone = 0;
        public const int HatBowler = 1;
        public const int HatNone = 2;

        public static readonly string[] HatNames = { "고깔모자", "중절모", "모자 없음" };

        public readonly struct Outfit
        {
            public readonly string Name;
            /// <summary>The clothes (body).</summary>
            public readonly Color Main;
            /// <summary>The ruff and the hat.</summary>
            public readonly Color Accent;

            public Outfit(string name, Color main, Color accent)
            {
                Name = name;
                Main = main;
                Accent = accent;
            }
        }

        public readonly struct Info
        {
            public readonly string Id;
            public readonly string Name;
            /// <summary>The animal head (and ears); stays the same whatever is worn.</summary>
            public readonly Color Fur;
            /// <summary><see cref="OutfitCount"/> color sets; the first is the GDD's color theme.</summary>
            public readonly Outfit[] Outfits;

            public Info(string id, string name, Color fur, params Outfit[] outfits)
            {
                Id = id;
                Name = name;
                Fur = fur;
                Outfits = outfits;
            }
        }

        public static readonly Info[] All =
        {
            new Info("PC_Mouse", "쥐 광대", new Color(0.72f, 0.7f, 0.72f),
                new Outfit("빨강 · 파랑", new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.35f, 0.85f)),
                new Outfit("남색 · 빨강", new Color(0.18f, 0.22f, 0.45f), new Color(0.85f, 0.2f, 0.2f)),
                new Outfit("크림 · 초록", new Color(0.95f, 0.9f, 0.78f), new Color(0.3f, 0.6f, 0.35f))),
            new Info("PC_Bear", "곰 광대", new Color(0.45f, 0.3f, 0.2f),
                new Outfit("갈색 · 파랑", new Color(0.6f, 0.4f, 0.25f), new Color(0.3f, 0.5f, 0.85f)),
                new Outfit("초록 · 노랑", new Color(0.25f, 0.45f, 0.3f), new Color(0.95f, 0.8f, 0.3f)),
                new Outfit("회색 · 주황", new Color(0.5f, 0.5f, 0.52f), new Color(0.95f, 0.55f, 0.2f))),
            new Info("PC_Frog", "개구리 광대", new Color(0.5f, 0.75f, 0.3f),
                new Outfit("노랑 · 하늘", new Color(0.92f, 0.8f, 0.25f), new Color(0.5f, 0.8f, 0.95f)),
                new Outfit("청록 · 분홍", new Color(0.2f, 0.6f, 0.6f), new Color(0.95f, 0.6f, 0.75f)),
                new Outfit("보라 · 노랑", new Color(0.45f, 0.3f, 0.6f), new Color(0.95f, 0.85f, 0.3f))),
            new Info("PC_Rabbit", "토끼 광대", new Color(0.97f, 0.92f, 0.93f),
                new Outfit("연분홍 · 보라", new Color(0.95f, 0.72f, 0.82f), new Color(0.6f, 0.4f, 0.8f)),
                new Outfit("하늘 · 흰색", new Color(0.55f, 0.75f, 0.95f), new Color(0.97f, 0.97f, 0.97f)),
                new Outfit("검정 · 빨강", new Color(0.15f, 0.13f, 0.15f), new Color(0.85f, 0.2f, 0.25f))),
        };

        public static bool IsValid(int character) => character >= 0 && character < Count;

        public static Info Get(int character) => All[IsValid(character) ? character : 0];

        public static Outfit GetOutfit(int character, int outfit) => Get(character).Outfits[Mathf.Clamp(outfit, 0, OutfitCount - 1)];

        public static string HatName(int hat) => HatNames[Mathf.Clamp(hat, 0, HatCount - 1)];

        /// <summary>The first character nobody has, or -1 when all are taken (a room of four never gets there).</summary>
        public static int FirstFree(Func<int, bool> isTaken)
        {
            for (int c = 0; c < Count; c++)
            {
                if (!isTaken(c))
                {
                    return c;
                }
            }
            return -1;
        }

        /// <summary>
        /// Stepping left (-1) or right (+1) from <paramref name="current"/>: the next character nobody else has,
        /// wrapping around. Stays on <paramref name="current"/> when every other one is taken.
        /// </summary>
        public static int NextFree(int current, int direction, Func<int, bool> isTakenByOther)
        {
            int step = direction < 0 ? -1 : 1;
            for (int k = 1; k < Count; k++)
            {
                int c = Wrap(current + step * k, Count);
                if (!isTakenByOther(c))
                {
                    return c;
                }
            }
            return current;
        }

        /// <summary>0..count-1, wrapping both ways (outfit and hat arrows).</summary>
        public static int Wrap(int value, int count) => (value % count + count) % count;

        /// <summary>
        /// Puts the character on a doll body as worn: fur on the head and the animal parts, clothes on the torso, the
        /// ruff and the hat in the second color. The previous parts in <paramref name="parts"/> are removed first.
        /// The parts hang under the head and torso, so they follow crouching.
        /// </summary>
        public static void Dress(int character, int outfit, int hat, Renderer torso, Renderer head, List<Renderer> parts)
        {
            foreach (Renderer part in parts)
            {
                if (part != null)
                {
                    UnityEngine.Object.Destroy(part.gameObject);
                }
            }
            parts.Clear();
            Info info = Get(character);
            Outfit clothes = GetOutfit(character, outfit);
            DMShapes.Tint(torso, clothes.Main);
            DMShapes.Tint(head, info.Fur);

            // Positions are in the head's and torso's own units: the head sphere is 1 across, the torso cylinder runs
            // from -1 to 1 (Unity's cylinder mesh is 2 tall).
            Transform h = head.transform;
            Transform t = torso.transform;
            Color dark = new Color(0.12f, 0.1f, 0.1f);
            switch (character)
            {
                case 0: // mouse: big round ears
                    parts.Add(DMShapes.AddPart(h, "Ear_L", DMShape.Sphere, new Vector3(-0.38f, 0.42f, 0f), new Vector3(0.5f, 0.5f, 0.14f), info.Fur));
                    parts.Add(DMShapes.AddPart(h, "Ear_R", DMShape.Sphere, new Vector3(0.38f, 0.42f, 0f), new Vector3(0.5f, 0.5f, 0.14f), info.Fur));
                    parts.Add(DMShapes.AddPart(h, "Nose", DMShape.Sphere, new Vector3(0f, -0.05f, 0.5f), Vector3.one * 0.14f, new Color(0.9f, 0.55f, 0.6f)));
                    break;
                case 1: // bear: small round ears and a snout
                    parts.Add(DMShapes.AddPart(h, "Ear_L", DMShape.Sphere, new Vector3(-0.33f, 0.4f, 0f), Vector3.one * 0.28f, info.Fur));
                    parts.Add(DMShapes.AddPart(h, "Ear_R", DMShape.Sphere, new Vector3(0.33f, 0.4f, 0f), Vector3.one * 0.28f, info.Fur));
                    parts.Add(DMShapes.AddPart(h, "Snout", DMShape.Sphere, new Vector3(0f, -0.08f, 0.42f), new Vector3(0.36f, 0.28f, 0.28f), new Color(0.75f, 0.6f, 0.45f)));
                    parts.Add(DMShapes.AddPart(h, "Nose", DMShape.Sphere, new Vector3(0f, -0.02f, 0.56f), Vector3.one * 0.1f, dark));
                    break;
                case 2: // frog: eyes on top
                    parts.Add(DMShapes.AddPart(h, "Eye_L", DMShape.Sphere, new Vector3(-0.22f, 0.42f, 0.18f), Vector3.one * 0.32f, info.Fur));
                    parts.Add(DMShapes.AddPart(h, "Eye_R", DMShape.Sphere, new Vector3(0.22f, 0.42f, 0.18f), Vector3.one * 0.32f, info.Fur));
                    parts.Add(DMShapes.AddPart(h, "Pupil_L", DMShape.Sphere, new Vector3(-0.22f, 0.46f, 0.33f), Vector3.one * 0.12f, dark));
                    parts.Add(DMShapes.AddPart(h, "Pupil_R", DMShape.Sphere, new Vector3(0.22f, 0.46f, 0.33f), Vector3.one * 0.12f, dark));
                    break;
                default: // rabbit: long ears
                    parts.Add(DMShapes.AddPart(h, "Ear_L", DMShape.Cylinder, new Vector3(-0.16f, 0.78f, 0f), new Vector3(0.16f, 0.75f, 0.1f), info.Fur, euler: new Vector3(0f, 0f, 8f)));
                    parts.Add(DMShapes.AddPart(h, "Ear_R", DMShape.Cylinder, new Vector3(0.16f, 0.78f, 0f), new Vector3(0.16f, 0.75f, 0.1f), info.Fur, euler: new Vector3(0f, 0f, -8f)));
                    parts.Add(DMShapes.AddPart(h, "Nose", DMShape.Sphere, new Vector3(0f, -0.05f, 0.5f), Vector3.one * 0.1f, new Color(0.9f, 0.55f, 0.6f)));
                    break;
            }
            // Clown parts in the second color: a ruff at the neck, and the hat.
            parts.Add(DMShapes.AddPart(t, "Ruff", DMShape.Cylinder, new Vector3(0f, 1f, 0f), new Vector3(1.5f, 0.12f, 1.5f), clothes.Accent));
            // Long rabbit ears go through the middle of a hat: hats sit a little back on the rabbit.
            float back = character == 3 ? -0.1f : 0f;
            switch (Mathf.Clamp(hat, 0, HatCount - 1))
            {
                case HatCone:
                    float coneHeight = 0.5f;
                    parts.Add(DMShapes.AddPart(h, "Hat", DMShape.Cone, new Vector3(0.05f, 0.45f + coneHeight * 0.5f, -0.05f + back), new Vector3(0.45f, coneHeight, 0.45f), clothes.Accent, euler: new Vector3(-10f, 0f, -8f)));
                    break;
                case HatBowler:
                    parts.Add(DMShapes.AddPart(h, "HatBrim", DMShape.Cylinder, new Vector3(0f, 0.42f, back), new Vector3(0.75f, 0.04f, 0.75f), clothes.Accent));
                    parts.Add(DMShapes.AddPart(h, "HatCrown", DMShape.Cylinder, new Vector3(0f, 0.56f, back), new Vector3(0.48f, 0.26f, 0.48f), clothes.Accent));
                    parts.Add(DMShapes.AddPart(h, "HatBand", DMShape.Cylinder, new Vector3(0f, 0.46f, back), new Vector3(0.49f, 0.06f, 0.49f), dark));
                    break;
            }
        }
    }
}
