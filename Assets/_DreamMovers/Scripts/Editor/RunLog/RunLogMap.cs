using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DreamMovers.Editor
{
    /// <summary>One run from above: where monsters noticed, chased and caught someone. Hold the mouse over a dot to read it.</summary>
    public static class RunLogMap
    {
        const float Dot = 9f;
        const float LegendWidth = 130f;

        static readonly (DMRunEvent Event, string Title, Color Color)[] Shown =
        {
            (DMRunEvent.Suspected, "의심", new Color(0.95f, 0.8f, 0.3f)), (DMRunEvent.Chase, "추격 시작", new Color(1f, 0.5f, 0.2f)),
            (DMRunEvent.Charge, "돌진 시작", new Color(0.75f, 0.45f, 1f)), (DMRunEvent.GotNobody, "놓침", new Color(0.45f, 0.85f, 0.5f)),
            (DMRunEvent.Caught, "잡힘", new Color(1f, 0.25f, 0.3f)), (DMRunEvent.HidIn, "숨음", new Color(0.4f, 0.7f, 1f)),
            (DMRunEvent.Delivered, "올린 물건", new Color(0.8f, 0.8f, 0.8f))
        };

        public static void Draw(IReadOnlyList<RunLogRow> moments, Rect area)
        {
            EditorGUI.DrawRect(area, new Color(0.13f, 0.13f, 0.15f));
            for (int i = 0; i < Shown.Length; i++)
            {
                var line = new Rect(area.x + 8f, area.y + 8f + i * 18f, LegendWidth - 16f, 16f);
                EditorGUI.DrawRect(new Rect(line.x, line.y + 4f, Dot, Dot), Shown[i].Color);
                GUI.Label(new Rect(line.x + 16f, line.y, line.width, line.height), Shown[i].Title, EditorStyles.whiteLabel);
            }
            var dots = moments.SelectMany(m => Shown.Where(s => s.Event.ToString() == m.Text("event")).Select(s => (Row: m, s.Title, s.Color))).ToList();
            if (dots.Count == 0)
            {
                return;
            }
            float left = dots.Min(d => d.Row.Number("x")), right = dots.Max(d => d.Row.Number("x"));
            float near = dots.Min(d => d.Row.Number("z")), far = dots.Max(d => d.Row.Number("z"));
            var map = new Rect(area.x + LegendWidth, area.y + 16f, area.width - LegendWidth - 16f, area.height - 32f);
            // As many pixels to a metre both ways.
            float scale = Mathf.Min(map.width / Mathf.Max(right - left, 1f), map.height / Mathf.Max(far - near, 1f));
            foreach ((RunLogRow row, string title, Color color) in dots)
            {
                var at = new Vector2(map.x + (row.Number("x") - left) * scale, map.yMax - (row.Number("z") - near) * scale);
                var box = new Rect(at.x - Dot * 0.5f, at.y - Dot * 0.5f, Dot, Dot);
                EditorGUI.DrawRect(box, color);
                GUI.Label(box, new GUIContent(string.Empty, $"{title} {row.Number("seconds"):0}초\n{row.Text("monster")} {row.Text("detail")}"));
            }
        }
    }
}
