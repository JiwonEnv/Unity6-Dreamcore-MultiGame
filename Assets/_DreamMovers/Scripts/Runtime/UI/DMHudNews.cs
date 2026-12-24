using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>What just happened to the crew, one line each under the tasks for a few seconds. Styles: UI_Hud.uss, "news-line".</summary>
    public class DMHudNews
    {
        const float Seconds = 5f;
        const float FadeSeconds = 0.6f;
        const int Most = 3;

        readonly VisualElement list;
        /// <summary>Oldest first, with the time each came.</summary>
        readonly List<KeyValuePair<Label, float>> lines = new List<KeyValuePair<Label, float>>();

        public DMHudNews(VisualElement list) => this.list = list;

        public void Add(string text, bool bad)
        {
            if (lines.Count == Most)
            {
                RemoveOldest();
            }
            var line = new Label(text) { pickingMode = PickingMode.Ignore };
            line.AddToClassList("news-line");
            line.EnableInClassList("news-line--bad", bad);
            list.Add(line);
            lines.Add(new KeyValuePair<Label, float>(line, Time.time));
        }

        public void Update()
        {
            while (lines.Count > 0 && Time.time - lines[0].Value >= Seconds)
            {
                RemoveOldest();
            }
            foreach (KeyValuePair<Label, float> line in lines)
            {
                line.Key.style.opacity = Mathf.Clamp01((Seconds - (Time.time - line.Value)) / FadeSeconds);
            }
        }

        void RemoveOldest()
        {
            lines[0].Key.RemoveFromHierarchy();
            lines.RemoveAt(0);
        }
    }
}
