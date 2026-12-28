using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>The little embroidery a dream leaves on the workshop's quilt: a cloth and a cross-stitch picture. A quest points at its own (<see cref="DMQuestData.patch"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Patch (자수 조각)", fileName = "DMPatch_New")]
    public class DMPatchMotif : ScriptableObject
    {
        /// <summary>Stitches across and down.</summary>
        public const int Size = 11;
        public const char Empty = '.';

        [Tooltip("천의 색.")]
        public Color cloth = new Color(0.86f, 0.78f, 0.68f);
        [Tooltip("그림에서 #으로 적은 땀의 실 색.")]
        public Color thread = new Color(0.45f, 0.3f, 0.5f);
        [Tooltip("그림에서 o로 적은 땀의 실 색.")]
        public Color secondThread = new Color(0.95f, 0.8f, 0.45f);
        [Tooltip("십자수 그림. 열한 글자씩 열한 줄이고, 한 글자가 한 땀이다. . 은 빈 곳, # 은 첫째 실, o 는 둘째 실.")]
        [TextArea(Size, Size)] public string picture = "";

        /// <summary>The stitches in the order they are sewn: from the top, there and back again like a thread goes.</summary>
        public List<(int X, int Y, Color Thread)> Stitches()
        {
            var stitches = new List<(int, int, Color)>();
            string[] rows = Rows;
            for (int y = 0; y < Mathf.Min(rows.Length, Size); y++)
            {
                string row = rows[y];
                int across = Mathf.Min(row.Length, Size);
                for (int i = 0; i < across; i++)
                {
                    int x = y % 2 == 0 ? i : across - 1 - i;
                    if (row[x] != Empty)
                    {
                        stitches.Add((x, y, row[x] == 'o' ? secondThread : thread));
                    }
                }
            }
            return stitches;
        }

        /// <summary>As many rows and letters as there are stitches, and no letter that means nothing.</summary>
        public bool IsWellDrawn => Rows.Length == Size && System.Array.TrueForAll(Rows, row => row.Length == Size && row.Trim(Empty, '#', 'o').Length == 0);

        string[] Rows => picture.Replace("\r", "").Trim('\n').Split('\n');
    }
}
