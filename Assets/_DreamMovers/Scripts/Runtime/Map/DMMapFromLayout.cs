using System.Collections.Generic;
using ProcLevelGen;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The map of a generated house: drawn once when the house stands, from the same plan it was built from. So it costs nothing
    /// while playing, shows no ceiling, and is right in every new dream. Furniture that moves is not on it.
    /// </summary>
    [RequireComponent(typeof(PLGGenerator))]
    public class DMMapFromLayout : DMMapGround
    {
        /// <summary>Paper around the house (m).</summary>
        const float Margin = 1.5f;
        const float WallMeters = 0.35f;

        readonly List<Name> names = new List<Name>();
        PLGGenerator map;
        Texture2D picture;
        Rect area;

        public override Rect Area => area;
        public override Texture PictureOf(int floor) => picture;
        public override IReadOnlyList<Name> Names => names;
        public override int CellAt(Vector3 at) => DMPlaces.IndexAt(map, at);
        public override Rect CellArea(int cell) => InWorld(map.GetModulePose(cell), Vector2.zero, map.Modules[map.Layout.Modules[cell].Def].Size);

        /// <summary>Once this machine's house stands. Nothing without settings.</summary>
        public static void PutIn(PLGGenerator map, DMMapSettings settings)
        {
            if (map.TryGetComponent(out DMMapFromLayout old))
            {
                Destroy(old);
            }
            if (settings != null)
            {
                map.gameObject.AddComponent<DMMapFromLayout>().Draw(map, settings);
            }
        }

        void Draw(PLGGenerator from, DMMapSettings settings)
        {
            map = from;
            DMMapPaper paper = Paint(map, settings);
            area = paper.Area;
            picture = paper.ToTexture(true);
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                Vector3 middle = map.GetModulePose(i).position;
                string name = map.Layout.Modules[i].Removed ? null : DMPlaces.NameAt(middle);
                if (name != null)
                {
                    names.Add(new Name { at = middle, text = name });
                }
            }
        }

        /// <summary>The plan by itself: floors, furniture, then the walls with a gap at every door.</summary>
        public static DMMapPaper Paint(PLGGenerator map, DMMapSettings settings)
        {
            var paper = new DMMapPaper(AreaOf(map), settings.pixelsPerMeter, settings.paper);
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                PLGPlacedModule placed = map.Layout.Modules[i];
                if (!placed.Removed)
                {
                    PaintRoom(paper, map, i, placed, settings);
                }
            }
            return paper;
        }

        static void PaintRoom(DMMapPaper paper, PLGGenerator map, int index, PLGPlacedModule placed, DMMapSettings settings)
        {
            PLGModuleDef def = map.Modules[placed.Def];
            PLGTheme theme = placed.Theme >= 0 && placed.Theme < map.Themes.Count ? map.Themes[placed.Theme] : null;
            Pose room = map.GetModulePose(index);
            Color floor = def.Role == PLGRole.Corridor ? settings.corridor : theme != null ? Color.Lerp(settings.room, theme.FloorColor, settings.roomTint) : settings.room;
            void Box(Vector2 center, Vector2 size, Color color) => paper.Fill(InWorld(room, center, size), color);

            Box(Vector2.zero, def.Size, floor);
            foreach (PLGPropBox prop in def.Props)
            {
                Box(prop.Center, prop.Size, settings.furniture);
            }
            foreach (PLGDesk desk in def.Desks)
            {
                Box(desk.Center, desk.Size, settings.furniture);
            }
            if (theme != null)
            {
                foreach (PLGThemeProp prop in theme.Props)
                {
                    if (prop.Module == def.Name)
                    {
                        Box(prop.Box.Center, prop.Box.Size, settings.furniture);
                    }
                }
            }

            // Drawn thicker than they are, half on each side: the room next door draws the other half.
            float thick = WallMeters * 0.5f / PLGSpace.CmToM;
            Box(new Vector2((def.Size.x - thick) * 0.5f, 0f), new Vector2(thick, def.Size.y), settings.wall);
            Box(new Vector2((thick - def.Size.x) * 0.5f, 0f), new Vector2(thick, def.Size.y), settings.wall);
            Box(new Vector2(0f, (def.Size.y - thick) * 0.5f), new Vector2(def.Size.x, thick), settings.wall);
            Box(new Vector2(0f, (thick - def.Size.y) * 0.5f), new Vector2(def.Size.x, thick), settings.wall);
            for (int s = 0; s < def.Sockets.Count && s < placed.Links.Count; s++)
            {
                if (placed.Links[s] == PLG.IndexNone)
                {
                    continue;
                }
                PLGSocket door = def.Sockets[s];
                float sign = door.Edge == PLGEdge.PosX || door.Edge == PLGEdge.PosY ? 1f : -1f;
                if (door.Edge == PLGEdge.PosX || door.Edge == PLGEdge.NegX)
                {
                    Box(new Vector2(sign * (def.Size.x - thick) * 0.5f, door.Offset), new Vector2(thick, door.Width), floor);
                }
                else
                {
                    Box(new Vector2(door.Offset, sign * (def.Size.y - thick) * 0.5f), new Vector2(door.Width, thick), floor);
                }
            }
        }

        static Rect AreaOf(PLGGenerator map)
        {
            Rect all = default;
            bool first = true;
            for (int i = 0; i < map.Layout.Modules.Count; i++)
            {
                if (map.Layout.Modules[i].Removed)
                {
                    continue;
                }
                Rect one = InWorld(map.GetModulePose(i), Vector2.zero, map.Modules[map.Layout.Modules[i].Def].Size);
                all = first ? one : Rect.MinMaxRect(Mathf.Min(all.xMin, one.xMin), Mathf.Min(all.yMin, one.yMin), Mathf.Max(all.xMax, one.xMax), Mathf.Max(all.yMax, one.yMax));
                first = false;
            }
            return Rect.MinMaxRect(all.xMin - Margin, all.yMin - Margin, all.xMax + Margin, all.yMax + Margin);
        }

        /// <summary>A box of a room's own plan (cm), seen from above. Rooms only ever turn by quarters.</summary>
        static Rect InWorld(Pose room, Vector2 center, Vector2 size)
        {
            Vector3 a = room.position + room.rotation * PLGSpace.ToUnity(center - size * 0.5f);
            Vector3 b = room.position + room.rotation * PLGSpace.ToUnity(center + size * 0.5f);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (picture != null)
            {
                Destroy(picture);
            }
        }
    }
}
