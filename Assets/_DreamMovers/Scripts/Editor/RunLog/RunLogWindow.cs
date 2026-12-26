using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>Menu Dream Movers > 판 기록 보기: the runs played on this PC, and whether the monsters are where they should be.</summary>
    public class RunLogWindow : EditorWindow
    {
        static readonly (string Column, string Title, float Width)[] Shown =
        {
            ("date", "언제", 110f), ("quest", "의뢰", 150f), ("strength", "세기", 120f), ("players", "인원", 40f), ("result", "결과", 60f), ("seconds", "초", 45f),
            ("suspected", "의심", 40f), ("chases", "추격", 40f), ("chaseCatches", "잡힘", 40f), ("charges", "돌진", 40f), ("chargeCatches", "잡힘", 40f), ("hidIn", "숨음", 40f)
        };
        const float MapButtonWidth = 40f;
        static readonly int[] Lasts = { 10, 30, 100, int.MaxValue };
        static readonly string[] LastNames = { "마지막 10판", "마지막 30판", "마지막 100판", "모두" };

        List<RunLogRow> rows = new List<RunLogRow>();
        int last;
        string quest = string.Empty;
        Vector2 scroll;
        string picked = string.Empty;
        List<RunLogRow> moments = new List<RunLogRow>();

        [MenuItem("Dream Movers/판 기록 보기", priority = 60)]
        static void Open() => GetWindow<RunLogWindow>("판 기록").Show();

        void OnEnable() => Read();
        void OnFocus() => Read();

        void Read() => rows = RunLogRow.ReadAll(DMRunFile.SummaryPath);

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                last = EditorGUILayout.Popup(last, LastNames, EditorStyles.toolbarPopup, GUILayout.Width(100f));
                string[] quests = new[] { "모든 의뢰" }.Concat(rows.Select(r => r.Text("quest")).Where(q => q.Length > 0).Distinct().OrderBy(q => q)).ToArray();
                int chosen = EditorGUILayout.Popup(Mathf.Max(0, System.Array.IndexOf(quests, quest)), quests, EditorStyles.toolbarPopup, GUILayout.Width(180f));
                quest = chosen > 0 ? quests[chosen] : string.Empty;
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("폴더 열기", EditorStyles.toolbarButton))
                {
                    Directory.CreateDirectory(DMRunFile.Folder);
                    EditorUtility.RevealInFinder(DMRunFile.SummaryPath);
                }
            }
            List<RunLogRow> wanted = rows.Where(r => quest.Length == 0 || r.Text("quest") == quest).Reverse().Take(Lasts[last]).ToList();
            if (wanted.Count == 0)
            {
                EditorGUILayout.HelpBox("아직 적힌 판이 없습니다. 개발용 빌드나 에디터에서 방장으로 한 판을 끝내면 여기에 나옵니다.", MessageType.Info);
                return;
            }
            DrawGoals(wanted);
            DrawRuns(wanted);
            if (moments.Count > 0)
            {
                RunLogMap.Draw(moments, GUILayoutUtility.GetRect(100f, 10000f, 320f, 320f));
            }
        }

        void Pick(string file)
        {
            picked = picked == file ? string.Empty : file;
            moments = picked.Length > 0 ? RunLogRow.ReadAll(Path.Combine(DMRunFile.Folder, picked)) : new List<RunLogRow>();
        }

        static void DrawGoals(List<RunLogRow> wanted)
        {
            EditorGUILayout.LabelField($"목표와 비교 ({wanted.Count}판)", EditorStyles.boldLabel);
            foreach (RunLogGoal goal in RunLogGoal.All)
            {
                float? value = goal.Of(wanted);
                bool met = value.HasValue && goal.IsMet(value.Value);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(goal.Name, GUILayout.Width(170f));
                    GUILayout.Label(value.HasValue ? goal.Show(value.Value) : "기록 없음", EditorStyles.boldLabel, GUILayout.Width(70f));
                    GUILayout.Label($"목표 {goal.Wanted}", GUILayout.Width(120f));
                    GUILayout.Label(!value.HasValue ? string.Empty : met ? "알맞음" : goal.Advice);
                }
            }
            EditorGUILayout.Space();
        }

        void DrawRuns(List<RunLogRow> wanted)
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(MapButtonWidth + 6f);
                DrawLine(c => c.Title, EditorStyles.boldLabel);
            }
            foreach (RunLogRow row in wanted)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(picked == row.Text("file") ? "닫기" : "맵", EditorStyles.miniButton, GUILayout.Width(MapButtonWidth)))
                    {
                        Pick(row.Text("file"));
                    }
                    DrawLine(c => row.Text(c.Column), EditorStyles.label);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        static void DrawLine(System.Func<(string Column, string Title, float Width), string> text, GUIStyle style)
        {
            foreach ((string Column, string Title, float Width) column in Shown)
            {
                GUILayout.Label(text(column), style, GUILayout.Width(column.Width));
            }
        }
    }
}
