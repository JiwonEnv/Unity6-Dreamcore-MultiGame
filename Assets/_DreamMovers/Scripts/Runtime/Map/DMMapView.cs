using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>
    /// A map screen: a flat square one meter wide (scale it), with the plan, the cover over unknown places, the names and the
    /// signs on it. It works only when told to (<see cref="Refresh"/>), and only from what every machine knows already.
    /// </summary>
    public class DMMapView : MonoBehaviour
    {
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        const int NameFontSize = 48;

        readonly Vector2[] uv = new Vector2[4];
        readonly List<TextMesh> names = new List<TextMesh>();
        DMMapSettings settings;
        DMMapSigns signs;
        Mesh sheet;
        MeshRenderer plan;
        MeshRenderer cover;
        MaterialPropertyBlock block;
        DMMapGround namesOf;

        static readonly Vector2[] Corners = { new Vector2(-0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.5f) };

        /// <summary>How many signs are on it.</summary>
        public int SignCount => signs.Count;
        public DMMapWindow Window { get; private set; }

        public static DMMapView Create(Transform parent, DMMapSettings settings)
        {
            var view = new GameObject("Map").AddComponent<DMMapView>();
            view.transform.SetParent(parent, false);
            view.Build(settings);
            return view;
        }

        void Build(DMMapSettings from)
        {
            settings = from;
            block = new MaterialPropertyBlock();
            sheet = new Mesh { name = "Map sheet" };
            sheet.SetVertices(System.Array.ConvertAll(Corners, c => (Vector3)c));
            sheet.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            sheet.SetUVs(0, uv);
            sheet.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            signs = new DMMapSigns();
            plan = Layer("Plan", sheet, 0);
            cover = Layer("Cover", sheet, 1);
            Layer("Signs", signs.Mesh, 3);
        }

        MeshRenderer Layer(string layer, Mesh mesh, int order)
        {
            var part = new GameObject(layer);
            part.transform.SetParent(transform, false);
            // Toward whoever looks at it: a hair before the one below.
            part.transform.localPosition = Vector3.back * (order * 0.002f);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = part.AddComponent<MeshRenderer>();
            look.sharedMaterial = settings.material;
            look.sortingOrder = order;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.lightProbeUsage = LightProbeUsage.Off;
            look.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return look;
        }

        /// <summary>Everything to where it is now.</summary>
        /// <param name="reader">Who holds the map.</param>
        public void Refresh(DMMapGround ground, DMDoll reader)
        {
            Vector3 me = reader.transform.position;
            Window = DMMapWindow.Of(ground.Area, settings, me, reader.ViewRotation.eulerAngles.y);
            int floor = ground.FloorAt(me.y);
            Lay(ground, floor);
            Write(ground);
            signs.Clear();
            Put(ground, floor, reader);
            signs.Draw();
        }

        void Lay(DMMapGround ground, int floor)
        {
            Rect area = ground.Area;
            for (int i = 0; i < uv.Length; i++)
            {
                uv[i] = (Window.ToWorld(Corners[i]) - area.min) / area.size;
            }
            sheet.SetUVs(0, uv);
            Show(plan, ground.PictureOf(floor), Color.white);
            bool covers = settings.reveal != null && settings.reveal.CoversPlan;
            cover.enabled = covers;
            if (covers)
            {
                Show(cover, ground.Memory.CoverOf(floor), settings.paper);
            }
        }

        void Show(MeshRenderer layer, Texture picture, Color color)
        {
            layer.enabled = picture != null;
            if (picture != null)
            {
                block.SetTexture(MainTex, picture);
                block.SetColor("_Color", color);
                layer.SetPropertyBlock(block);
            }
        }

        // ---- Names ----

        void Write(DMMapGround ground)
        {
            if (!settings.showsNames || settings.font == null)
            {
                return;
            }
            if (namesOf != ground)
            {
                namesOf = ground;
                foreach (TextMesh old in names)
                {
                    Destroy(old.gameObject);
                }
                names.Clear();
                foreach (DMMapGround.Name name in ground.Names)
                {
                    names.Add(MakeName(name.text));
                }
            }
            for (int i = 0; i < names.Count; i++)
            {
                Vector3 at = ground.Names[i].at;
                Vector2 spot = Window.ToScreen(at);
                bool shows = DMMapWindow.IsOn(spot, 0.04f) && (settings.reveal == null || !settings.reveal.CoversPlan || ground.Memory.Knows(at));
                names[i].gameObject.SetActive(shows);
                names[i].transform.localPosition = new Vector3(spot.x, spot.y, -0.004f);
            }
        }

        TextMesh MakeName(string text)
        {
            var letters = new GameObject("Name").AddComponent<TextMesh>();
            letters.transform.SetParent(transform, false);
            letters.text = text;
            letters.font = settings.font;
            letters.fontSize = NameFontSize;
            letters.characterSize = settings.nameSize * 10f / NameFontSize;
            letters.anchor = TextAnchor.MiddleCenter;
            letters.color = settings.nameColor;
            var look = letters.GetComponent<MeshRenderer>();
            look.sharedMaterial = settings.nameMaterial != null ? settings.nameMaterial : settings.font.material;
            look.sortingOrder = 2;
            look.shadowCastingMode = ShadowCastingMode.Off;
            return letters;
        }

        // ---- Signs, the most important ones last: they lie on top ----

        void Put(DMMapGround ground, int floor, DMDoll reader)
        {
            foreach (DMValuable item in DMValuable.All)
            {
                Vector3 at = item.transform.position;
                if (item.ShowsPrice && !item.IsPocketed && ground.FloorAt(at.y) == floor && (settings.reveal == null || settings.reveal.Tells(ground, at)))
                {
                    PutItem(item, at);
                }
            }
            if (DMExtractionZone.Instance != null)
            {
                Sign(settings.wayOut, DMExtractionZone.Instance.transform.position);
            }
            foreach (DMMonster monster in DMMonster.All)
            {
                Sign(settings.monster, monster.transform.position);
            }
            foreach (DMValuable item in DMValuable.All)
            {
                if (item is DMCottonBall)
                {
                    Sign(settings.caught, item.transform.position);
                }
            }
            foreach (DMDoll doll in DMDoll.All)
            {
                if (doll != reader && !doll.IsDowned)
                {
                    Sign(settings.friend, doll.transform.position, doll.ViewRotation.eulerAngles.y);
                }
                if (doll.Pointer != null && doll.Pointer.Pointed != null)
                {
                    Sign(settings.pointed, doll.Pointer.Pointed.Position);
                }
            }
            Sign(settings.me, reader.transform.position, reader.ViewRotation.eulerAngles.y);
        }

        void PutItem(DMValuable item, Vector3 at)
        {
            DMWorthSettings worth = DMWorth.Settings;
            DMWorthGrade grade = worth != null ? worth.GradeOf(item.CurrentSpec.Value) : null;
            DMMapSign sign = settings.SignOf(grade != null ? worth.grades.IndexOf(grade) : 0);
            bool wanted = DMGameState.Instance != null && DMGameState.Instance.Wants(item);
            Sign(sign, at, Window.Turn, grade != null ? grade.color : sign.color, wanted ? settings.wantedEdge : settings.edge);
        }

        void Sign(DMMapSign sign, Vector3 at) => Sign(sign, at, Window.Turn);
        void Sign(DMMapSign sign, Vector3 at, float yaw) => Sign(sign, at, yaw, sign.color, settings.edge);

        void Sign(DMMapSign sign, Vector3 at, float yaw, Color color, Color edge)
        {
            Vector2 spot = Window.ToScreen(at);
            if (sign.shown && DMMapWindow.IsOn(spot, sign.size * 0.5f))
            {
                signs.Add(spot, sign, yaw - Window.Turn, color, edge);
            }
        }

        void OnDestroy()
        {
            Destroy(sheet);
            Destroy(signs.Mesh);
        }
    }
}
