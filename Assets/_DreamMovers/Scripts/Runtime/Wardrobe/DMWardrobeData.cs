using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Everything that hangs in the wardrobe. The one in Resources (Assets/_DreamMovers/Resources/DMWardrobe.asset) is the
    /// game's: dolls in every scene need it and nothing has to reference it. Players' choices are saved and sent as
    /// places in these lists, so add new ones at the end.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Wardrobe (옷장)", fileName = "DMWardrobe")]
    public class DMWardrobeData : ScriptableObject
    {
        public const string ResourceName = "DMWardrobe";

        [Serializable]
        public class Piece
        {
            public string displayName;
            public List<DMLookPiece> shapes = new List<DMLookPiece>();
        }

        [Serializable]
        public class ColorSet
        {
            public string displayName;
            [Tooltip("옷과 귀")]
            public Color clothes = Color.white;
            [Tooltip("목 장식과 모자")]
            public Color trim = Color.gray;
        }

        [Tooltip("인형 몸(얼굴)의 천 색. 모두 같다.")]
        public Color dollCloth = new Color(0.96f, 0.9f, 0.8f);
        [Tooltip("동물 귀가 달린 옷. 새 옷은 맨 아래에 더한다 (저장된 옷이 순서로 기억된다).")]
        public List<Piece> costumes = new List<Piece>();
        [Tooltip("옷 색. 새 색은 맨 아래에 더한다.")]
        public List<ColorSet> colors = new List<ColorSet>();
        [Tooltip("모자. 새 모자는 맨 아래에 더한다. 모양이 비어 있으면 모자 없음.")]
        public List<Piece> hats = new List<Piece>();

        static DMWardrobeData current;

        public static DMWardrobeData Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMWardrobeData>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: dolls have nothing to wear");
                        current = CreateInstance<DMWardrobeData>();
                    }
                }
                return current;
            }
        }

        public bool Has(DMLook look) => look.costume < costumes.Count && look.color < colors.Count && look.hat < hats.Count;

        /// <summary>For someone who never picked: any clothes and color, no hat (the first).</summary>
        public DMLook Random() => new DMLook(UnityEngine.Random.Range(0, costumes.Count), UnityEngine.Random.Range(0, colors.Count), 0);

        public string CostumeName(DMLook look) => look.costume < costumes.Count ? DMText.Of(costumes[look.costume].displayName) : "?";

        /// <summary>
        /// Puts the look on a doll body: the picked color on the torso, then the shapes of the clothes, the hat and the cosmetics. The
        /// previous parts in <paramref name="parts"/> are removed first. They hang under the head and torso, so they
        /// follow crouching.
        /// </summary>
        public void Dress(DMLook look, Renderer torso, Renderer head, List<Renderer> parts)
        {
            foreach (Renderer part in parts)
            {
                if (part != null)
                {
                    Destroy(part.gameObject);
                }
            }
            parts.Clear();
            if (!Has(look))
            {
                return;
            }
            ColorSet set = colors[look.color];
            DMShapes.Tint(torso, set.clothes);
            DMShapes.Tint(head, dollCloth);
            Add(costumes[look.costume].shapes, set, torso, head, parts);
            Add(hats[look.hat].shapes, set, torso, head, parts);
            DMCosmeticDatabase cosmetics = DMCosmeticDatabase.Current;
            for (int slot = 0; slot < cosmetics.slots.Count; slot++)
            {
                DMCosmetic worn = cosmetics.Worn(look.extras, slot);
                if (worn != null)
                {
                    Add(worn.shapes, set, torso, head, parts);
                }
            }
        }

        /// <summary>These shapes on a doll's head and torso.</summary>
        public static void Add(List<DMLookPiece> shapes, ColorSet set, Renderer torso, Renderer head, List<Renderer> parts)
        {
            foreach (DMLookPiece shape in shapes)
            {
                Color color = shape.paint == DMLookPiece.Paint.Clothes ? set.clothes : shape.paint == DMLookPiece.Paint.Trim ? set.trim : shape.ownColor;
                parts.Add(DMShapes.AddPart(shape.onBody ? torso.transform : head.transform, shape.name, shape.shape, shape.position, shape.size, color, euler: shape.euler));
            }
        }
    }
}
