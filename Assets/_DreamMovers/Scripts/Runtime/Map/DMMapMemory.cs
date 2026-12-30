using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Which rooms (or squares) of the place anybody of the team has been in. Every machine keeps its own from where the dolls
    /// are; nothing goes over the network. It also draws the cover that hides the rest of the map.
    /// </summary>
    public class DMMapMemory
    {
        const float CoverPixelsPerMeter = 4f;
        const int CoverMost = 1024;

        readonly DMMapGround ground;
        readonly HashSet<(int floor, int cell)> known = new HashSet<(int, int)>();
        Texture2D cover;
        int coverFloor = -1;
        int coverOf = -1;

        public int Count => known.Count;

        public DMMapMemory(DMMapGround ground) => this.ground = ground;

        public void Visit(Vector3 at)
        {
            int cell = ground.CellAt(at);
            if (cell >= 0)
            {
                known.Add((ground.FloorAt(at.y), cell));
            }
        }

        public bool Knows(Vector3 at) => known.Contains((ground.FloorAt(at.y), ground.CellAt(at)));

        /// <summary>White where nobody has been, clear where somebody has. Drawn anew only when there is something new.</summary>
        public Texture CoverOf(int floor)
        {
            if (cover != null && coverFloor == floor && coverOf == known.Count)
            {
                return cover;
            }
            Rect area = ground.Area;
            var paper = new DMMapPaper(area, Mathf.Min(CoverPixelsPerMeter, CoverMost / Mathf.Max(area.width, area.height)), Color.white);
            foreach ((int on, int cell) in known)
            {
                if (on == floor)
                {
                    paper.Fill(ground.CellArea(cell), new Color32(255, 255, 255, 0));
                }
            }
            if (cover == null)
            {
                cover = paper.ToTexture(false);
            }
            else
            {
                paper.Onto(cover);
            }
            coverFloor = floor;
            coverOf = known.Count;
            return cover;
        }

        public void Dispose()
        {
            if (cover != null)
            {
                Object.Destroy(cover);
            }
        }
    }
}
