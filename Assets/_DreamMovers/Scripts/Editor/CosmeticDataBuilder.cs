using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// The first cosmetics of the collection and their list (Data/Cosmetics, Resources/DMCosmetics): placeholder shapes, and
    /// chances, prices and challenges that are first values for testing. Like all game data, what exists is never touched.
    /// </summary>
    public static class CosmeticDataBuilder
    {
        const string Folder = GameDataBuilder.Folder + "/Cosmetics";

        static readonly Color Gold = new Color(1f, 0.8f, 0.3f);
        static readonly Color Red = new Color(0.86f, 0.24f, 0.26f);
        static readonly Color Dark = new Color(0.16f, 0.12f, 0.15f);
        static readonly Color White = new Color(0.98f, 0.96f, 0.92f);
        static readonly Color Leaf = new Color(0.45f, 0.75f, 0.35f);
        static readonly Color Leather = new Color(0.55f, 0.34f, 0.2f);

        public static DMCosmeticDatabase Database() =>
            GameDataBuilder.Get<DMCosmeticDatabase>(ProjectFolders.Root + "/Resources/" + DMCosmeticDatabase.ResourceName + ".asset", Fill);

        static void Fill(DMCosmeticDatabase all)
        {
            DMCosmeticSlot head = Slot("Head", "머리");
            DMCosmeticSlot face = Slot("Face", "얼굴");
            DMCosmeticSlot neck = Slot("Neck", "목");
            DMCosmeticSlot back = Slot("Back", "등");
            all.slots.AddRange(new[] { head, face, neck, back });

            // On the head: in parts of its width, the front is +z. The ears are at the sides, so these sit on the brow or between.
            all.cosmetics.Add(Dream("Ribbon", "나비 리본", head, 0.15f, null,
                Head("Left", DMShape.Sphere, new Vector3(-0.17f, 0.46f, 0.2f), new Vector3(0.34f, 0.24f, 0.14f), Red, new Vector3(0f, 0f, -18f)),
                Head("Right", DMShape.Sphere, new Vector3(0.17f, 0.46f, 0.2f), new Vector3(0.34f, 0.24f, 0.14f), Red, new Vector3(0f, 0f, 18f)),
                Head("Knot", DMShape.Sphere, new Vector3(0f, 0.46f, 0.23f), Vector3.one * 0.14f, White)));
            all.cosmetics.Add(Dream("Sprout", "머리 위 새싹", head, 0.15f, null,
                Head("Stem", DMShape.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.05f, 0.28f, 0.05f), Leaf),
                Head("LeafLeft", DMShape.Sphere, new Vector3(-0.13f, 0.75f, 0f), new Vector3(0.28f, 0.07f, 0.16f), Leaf, new Vector3(0f, 0f, -25f)),
                Head("LeafRight", DMShape.Sphere, new Vector3(0.13f, 0.75f, 0f), new Vector3(0.28f, 0.07f, 0.16f), Leaf, new Vector3(0f, 0f, 25f))));
            all.cosmetics.Add(Earned("PaperCrown", "종이 왕관", head, DMTally.DreamsWon, 3,
                Head("Band", DMShape.Cylinder, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 0.16f, 0.5f), Gold),
                Head("PointFront", DMShape.Cone, new Vector3(0f, 0.66f, 0.2f), new Vector3(0.16f, 0.2f, 0.12f), Gold),
                Head("PointBack", DMShape.Cone, new Vector3(0f, 0.66f, -0.2f), new Vector3(0.16f, 0.2f, 0.12f), Gold),
                Head("PointLeft", DMShape.Cone, new Vector3(-0.2f, 0.66f, 0f), new Vector3(0.12f, 0.2f, 0.16f), Gold),
                Head("PointRight", DMShape.Cone, new Vector3(0.2f, 0.66f, 0f), new Vector3(0.12f, 0.2f, 0.16f), Gold),
                Head("Jewel", DMShape.Sphere, new Vector3(0f, 0.5f, 0.25f), Vector3.one * 0.1f, Red)));

            all.cosmetics.Add(Sold("RoundGlasses", "동그란 안경", face, 900, 0.6f,
                Head("GlassLeft", DMShape.Cylinder, new Vector3(-0.17f, 0.08f, 0.46f), new Vector3(0.26f, 0.05f, 0.26f), Dark, new Vector3(90f, 0f, 0f)),
                Head("GlassRight", DMShape.Cylinder, new Vector3(0.17f, 0.08f, 0.46f), new Vector3(0.26f, 0.05f, 0.26f), Dark, new Vector3(90f, 0f, 0f)),
                Head("LensLeft", DMShape.Cylinder, new Vector3(-0.17f, 0.08f, 0.48f), new Vector3(0.2f, 0.05f, 0.2f), new Color(0.7f, 0.87f, 0.95f), new Vector3(90f, 0f, 0f)),
                Head("LensRight", DMShape.Cylinder, new Vector3(0.17f, 0.08f, 0.48f), new Vector3(0.2f, 0.05f, 0.2f), new Color(0.7f, 0.87f, 0.95f), new Vector3(90f, 0f, 0f)),
                Head("Bridge", DMShape.Cube, new Vector3(0f, 0.1f, 0.48f), new Vector3(0.1f, 0.03f, 0.04f), Dark)));
            all.cosmetics.Add(Dream("RedNose", "빨간 단추 코", face, 0.15f, null,
                Head("Nose", DMShape.Sphere, new Vector3(0f, -0.04f, 0.5f), Vector3.one * 0.18f, Red)));
            all.cosmetics.Add(Sold("Moustache", "멋쟁이 콧수염", face, 700, 0.6f,
                Head("Left", DMShape.Sphere, new Vector3(-0.12f, -0.12f, 0.47f), new Vector3(0.28f, 0.1f, 0.08f), Dark, new Vector3(0f, 0f, 16f)),
                Head("Right", DMShape.Sphere, new Vector3(0.12f, -0.12f, 0.47f), new Vector3(0.28f, 0.1f, 0.08f), Dark, new Vector3(0f, 0f, -16f))));

            // On the clothes: 1 wide and 2 high; the neck is at the top. The scarf takes the second color of the clothes.
            all.cosmetics.Add(Earned("Scarf", "포근한 목도리", neck, DMTally.PurifyTasks, 2,
                Body("Wrap", DMShape.Cylinder, new Vector3(0f, 0.86f, 0f), new Vector3(1.12f, 0.3f, 1.12f), null),
                Body("End", DMShape.Cube, new Vector3(0.22f, 0.45f, 0.54f), new Vector3(0.22f, 0.75f, 0.09f), null)));
            all.cosmetics.Add(Dream("BellCollar", "방울 목걸이", neck, 0.2f, new[] { "DeepManor", "DeepestManor" },
                Body("Collar", DMShape.Cylinder, new Vector3(0f, 0.9f, 0f), new Vector3(1.06f, 0.14f, 1.06f), Red),
                Body("Bell", DMShape.Sphere, new Vector3(0f, 0.74f, 0.56f), new Vector3(0.24f, 0.3f, 0.24f), Gold)));
            all.cosmetics.Add(Sold("BowTie", "큼직한 나비넥타이", neck, 800, 0.6f,
                Body("Left", DMShape.Sphere, new Vector3(-0.22f, 0.72f, 0.52f), new Vector3(0.4f, 0.36f, 0.12f), null),
                Body("Right", DMShape.Sphere, new Vector3(0.22f, 0.72f, 0.52f), new Vector3(0.4f, 0.36f, 0.12f), null),
                Body("Knot", DMShape.Sphere, new Vector3(0f, 0.72f, 0.55f), new Vector3(0.14f, 0.18f, 0.14f), Gold)));

            all.cosmetics.Add(Earned("AngelWings", "솜 날개", back, DMTally.DreamsUnbroken, 2,
                Body("Left", DMShape.Sphere, new Vector3(-0.45f, 0.4f, -0.58f), new Vector3(0.75f, 0.9f, 0.14f), White, new Vector3(0f, 0f, 24f)),
                Body("Right", DMShape.Sphere, new Vector3(0.45f, 0.4f, -0.58f), new Vector3(0.75f, 0.9f, 0.14f), White, new Vector3(0f, 0f, -24f)),
                Body("LowLeft", DMShape.Sphere, new Vector3(-0.32f, 0.02f, -0.57f), new Vector3(0.5f, 0.55f, 0.12f), White, new Vector3(0f, 0f, -10f)),
                Body("LowRight", DMShape.Sphere, new Vector3(0.32f, 0.02f, -0.57f), new Vector3(0.5f, 0.55f, 0.12f), White, new Vector3(0f, 0f, 10f))));
            all.cosmetics.Add(Earned("WindUpKey", "등 태엽", back, DMTally.DefeatTasks, 3,
                Body("Axle", DMShape.Cylinder, new Vector3(0f, 0.25f, -0.62f), new Vector3(0.1f, 0.3f, 0.1f), Gold, new Vector3(90f, 0f, 0f)),
                Body("WingLeft", DMShape.Cylinder, new Vector3(-0.2f, 0.25f, -0.78f), new Vector3(0.34f, 0.07f, 0.42f), Gold, new Vector3(90f, 0f, 0f)),
                Body("WingRight", DMShape.Cylinder, new Vector3(0.2f, 0.25f, -0.78f), new Vector3(0.34f, 0.07f, 0.42f), Gold, new Vector3(90f, 0f, 0f))));
            // Two ways: found where the work is heavy, or bought.
            DMCosmetic bag = Dream("LittleBackpack", "작은 배낭", back, 0.2f, new[] { "HeavyManor" },
                Body("Bag", DMShape.Cube, new Vector3(0f, 0.15f, -0.62f), new Vector3(0.66f, 0.95f, 0.36f), Leather),
                Body("Flap", DMShape.Cube, new Vector3(0f, 0.48f, -0.66f), new Vector3(0.7f, 0.34f, 0.38f), new Color(0.68f, 0.45f, 0.28f)),
                Body("Buckle", DMShape.Cube, new Vector3(0f, 0.34f, -0.86f), new Vector3(0.12f, 0.16f, 0.04f), Gold));
            bag.trader = new DMTraderGoods { on = true, price = 1500, chance = 0.4f };
            UnityEditor.EditorUtility.SetDirty(bag);
            all.cosmetics.Add(bag);
        }

        static DMCosmeticSlot Slot(string file, string name) => GameDataBuilder.Get<DMCosmeticSlot>($"{Folder}/DMCosmeticSlot_{file}.asset", slot => slot.displayName = name);

        static DMCosmetic Make(string file, string name, DMCosmeticSlot slot, DMLookPiece[] shapes, System.Action<DMCosmetic> way) =>
            GameDataBuilder.Get<DMCosmetic>($"{Folder}/DMCosmetic_{file}.asset", cosmetic =>
            {
                cosmetic.displayName = name;
                cosmetic.slot = slot;
                cosmetic.shapes.AddRange(shapes);
                way(cosmetic);
            });

        /// <param name="quests">File names of the quests it is found in; null for any.</param>
        static DMCosmetic Dream(string file, string name, DMCosmeticSlot slot, float chance, string[] quests, params DMLookPiece[] shapes) => Make(file, name, slot, shapes, cosmetic =>
        {
            cosmetic.dream = new DMDreamFind { on = true, chance = chance };
            foreach (string quest in quests ?? new string[0])
            {
                cosmetic.dream.quests.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<DMQuestData>($"{GameDataBuilder.Folder}/Workshop/DMQuest_{quest}.asset"));
            }
        });

        static DMCosmetic Sold(string file, string name, DMCosmeticSlot slot, int price, float chance, params DMLookPiece[] shapes) =>
            Make(file, name, slot, shapes, cosmetic => cosmetic.trader = new DMTraderGoods { on = true, price = price, chance = chance });

        static DMCosmetic Earned(string file, string name, DMCosmeticSlot slot, DMTally tally, int needed, params DMLookPiece[] shapes) =>
            Make(file, name, slot, shapes, cosmetic => cosmetic.challenge = GameDataBuilder.Get<DMTallyChallenge>($"{Folder}/DMChallenge_{tally}{needed}.asset", challenge =>
            {
                challenge.tally = tally;
                challenge.needed = needed;
            }));

        static DMLookPiece Head(string name, DMShape shape, Vector3 position, Vector3 size, Color? own, Vector3 euler = default) => new DMLookPiece
        {
            name = name, shape = shape, position = position, size = size, euler = euler,
            paint = own.HasValue ? DMLookPiece.Paint.Own : DMLookPiece.Paint.Trim, ownColor = own ?? Color.white
        };

        static DMLookPiece Body(string name, DMShape shape, Vector3 position, Vector3 size, Color? own, Vector3 euler = default)
        {
            DMLookPiece piece = Head(name, shape, position, size, own, euler);
            piece.onBody = true;
            return piece;
        }
    }
}
