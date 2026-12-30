using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The map of a place built by hand, also out of doors: one picture for each floor, laid over the piece of the world set here.
    /// The picture is either painted by an artist or taken once from above in the editor (the button in the inspector); no camera
    /// looks down while playing.
    /// </summary>
    public class DMMapFromPicture : DMMapGround
    {
        [Serializable]
        public struct Floor
        {
            [Tooltip("이 층 바닥의 높이(m).")]
            public float height;
            [Tooltip("위에서 본 그림. 위쪽이 월드의 +Z, 오른쪽이 +X.")]
            public Texture2D picture;
        }

        /// <summary>Somebody hopping or on a step is still on their floor (m).</summary>
        const float Below = 0.5f;

        [Tooltip("지도가 덮는 크기(m): 가로(X), 세로(Z). 가운데는 이 물건의 자리다.")]
        [SerializeField] Vector2 size = new Vector2(100f, 100f);
        [Tooltip("낮은 층부터. 한 층이면 하나.")]
        [SerializeField] List<Floor> floors = new List<Floor> { new Floor() };
        [Tooltip("'가 본 곳만' 보일 때 한 번에 밝혀지는 칸의 크기(m).")]
        [SerializeField, Min(1f)] float cellMeters = 10f;
        [Tooltip("지도에 적는 곳의 이름.")]
        [SerializeField] List<Name> names = new List<Name>();

        public override Rect Area
        {
            get
            {
                Vector3 middle = transform.position;
                return new Rect(middle.x - size.x * 0.5f, middle.z - size.y * 0.5f, size.x, size.y);
            }
        }

        public override int Floors => floors.Count;
        public float HeightOf(int floor) => floors[floor].height;
        public override Texture PictureOf(int floor) => floors[floor].picture;
        public override IReadOnlyList<Name> Names => names;

        public override int FloorAt(float height)
        {
            int best = 0;
            for (int i = 1; i < floors.Count; i++)
            {
                best = height >= floors[i].height - Below ? i : best;
            }
            return best;
        }

        public override int CellAt(Vector3 at)
        {
            Rect area = Area;
            if (!area.Contains(new Vector2(at.x, at.z)))
            {
                return -1;
            }
            int across = Mathf.CeilToInt(area.width / cellMeters);
            return Mathf.FloorToInt((at.z - area.yMin) / cellMeters) * across + Mathf.FloorToInt((at.x - area.xMin) / cellMeters);
        }

        public override Rect CellArea(int cell)
        {
            Rect area = Area;
            int across = Mathf.CeilToInt(area.width / cellMeters);
            return new Rect(area.xMin + cell % across * cellMeters, area.yMin + cell / across * cellMeters, cellMeters, cellMeters);
        }

        public void SetPicture(int floor, Texture2D picture) => floors[floor] = new Floor { height = floors[floor].height, picture = picture };

        /// <summary>For a place made in code.</summary>
        public void SetUp(Vector2 meters, IEnumerable<Floor> from, float cell)
        {
            size = meters;
            floors = new List<Floor>(from);
            cellMeters = cell;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            foreach (Floor floor in floors)
            {
                Gizmos.DrawWireCube(new Vector3(transform.position.x, floor.height, transform.position.z), new Vector3(size.x, 0f, size.y));
            }
        }
    }
}
