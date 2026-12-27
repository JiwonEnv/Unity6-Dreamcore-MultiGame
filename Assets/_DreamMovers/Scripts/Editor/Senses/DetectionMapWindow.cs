using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>
    /// Menu Dream Movers > 감지 지도: from how far and how fast a monster notices a doll, by what the doll does. Changes with
    /// the numbers of the settings as they are edited. Walls and hiding are not in it.
    /// </summary>
    public class DetectionMapWindow : EditorWindow
    {
        const int Size = 200;
        const float Metres = 13.5f;
        static readonly (string Name, float Speed)[] Moves = { ("가만히", 0f), ("웅크려 이동", 1.5f), ("걷기", 3.3f), ("달리기", 5.2f) };
        static readonly string[] MoveNames = Moves.Select(m => m.Name).ToArray();
        static readonly string[] SoundNames = { "걷는 발소리", "뛰는 발소리", "뛰어내리기" };

        DMMonsterProfile[] monsters = new DMMonsterProfile[0];
        DMExposureSettings exposure;
        DMDollSettings doll;
        int monster;
        int move = 2;
        bool crouched;
        bool heavy;
        float light = 0.8f;
        int sound;
        Texture2D sight;
        Texture2D hearing;

        [MenuItem("Dream Movers/감지 지도", priority = 61)]
        static void Open() => GetWindow<DetectionMapWindow>("감지 지도").Show();

        void OnEnable()
        {
            monsters = All<DMMonsterProfile>();
            exposure = All<DMExposureSettings>().FirstOrDefault();
            doll = All<DMDollSettings>().FirstOrDefault();
        }

        void OnDisable()
        {
            DestroyImmediate(sight);
            DestroyImmediate(hearing);
        }

        /// <summary>Ten times a second: numbers changed in the inspector show at once.</summary>
        void OnInspectorUpdate() => Repaint();

        static T[] All<T>() where T : Object => AssetDatabase.FindAssets($"t:{typeof(T).Name}")
            .Select(id => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(id))).Where(a => a != null).ToArray();

        void OnGUI()
        {
            if (monsters.Length == 0 || exposure == null || doll == null)
            {
                EditorGUILayout.HelpBox("Data 폴더에서 몬스터나 인형의 설정 에셋을 찾지 못했습니다.", MessageType.Warning);
                return;
            }
            monster = EditorGUILayout.Popup("몬스터", Mathf.Min(monster, monsters.Length - 1), monsters.Select(m => m.name).ToArray());
            DMMonsterProfile shown = monsters[monster];
            EditorGUILayout.LabelField("몬스터는 가운데에서 위쪽을 봅니다. 고리 하나가 3 m이고, 벽은 없는 것으로 칩니다.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (shown.sight != null && shown.awareness != null)
                {
                    using (new EditorGUILayout.VerticalScope())
                    {
                        DrawSight(shown);
                    }
                }
                if (shown.hearing != null)
                {
                    using (new EditorGUILayout.VerticalScope())
                    {
                        DrawHearing(shown);
                    }
                }
            }
        }

        void DrawSight(DMMonsterProfile shown)
        {
            GUILayout.Label("눈: 몇 초 만에 들키나", EditorStyles.boldLabel);
            move = EditorGUILayout.Popup("움직임", move, MoveNames);
            crouched = EditorGUILayout.Toggle("웅크림", crouched);
            heavy = EditorGUILayout.Toggle("큰 물건을 듦", heavy);
            light = EditorGUILayout.Slider("밝기 (0 = 캄캄함)", light, 0f, 1f);
            float spot = exposure.Spot(Moves[move].Speed, crouched ? exposure.crouchedSpot : 1f, heavy, light);
            Show(ref sight, DetectionMap.Sight(shown, spot, Size, Metres));
            foreach ((float seconds, Color32 color) in DetectionMap.Steps)
            {
                Legend(color, $"{seconds:0}초 안");
            }
        }

        void DrawHearing(DMMonsterProfile shown)
        {
            GUILayout.Label("귀: 어디까지 듣나", EditorStyles.boldLabel);
            sound = EditorGUILayout.Popup("소리", sound, SoundNames);
            (DMNoiseKind kind, float radius) = sound switch
            {
                0 => (DMNoiseKind.Footstep, doll.walkNoiseRadius),
                1 => (DMNoiseKind.Footstep, doll.sprintNoiseRadius),
                _ => (DMNoiseKind.Landing, doll.landingNoiseRadius)
            };
            Show(ref hearing, DetectionMap.Hearing(shown.hearing, kind, radius, Size, Metres));
            Legend(DetectionMap.LoudColor, "큰 소리: 바로 달려옴");
            Legend(DetectionMap.FaintColor, $"작은 소리: 돌아봄 ({shown.hearing.faintMemorySeconds:0.#}초 안에 또 나면 달려옴)");
        }

        static void Show(ref Texture2D picture, Color32[] pixels)
        {
            if (picture == null)
            {
                picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            }
            picture.SetPixels32(pixels);
            picture.Apply(false);
            GUI.DrawTexture(GUILayoutUtility.GetRect(200f, 600f, 200f, 600f, GUILayout.MaxHeight(420f)), picture, ScaleMode.ScaleToFit);
        }

        static void Legend(Color32 color, string text)
        {
            Rect line = GUILayoutUtility.GetRect(200f, 18f);
            EditorGUI.DrawRect(new Rect(line.x + 4f, line.y + 3f, 12f, 12f), color);
            GUI.Label(new Rect(line.x + 22f, line.y, line.width - 22f, line.height), text);
        }
    }
}
