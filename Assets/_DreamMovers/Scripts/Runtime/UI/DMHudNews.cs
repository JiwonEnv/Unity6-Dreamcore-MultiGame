using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>What just happened to the crew, one line each under the tasks for a few seconds. Styles: UI_Hud.uss, "news-line".</summary>
    public class DMHudNews
    {
        const float Seconds = 5f;
        const int Most = 3;
        /// <summary>Longer than any way out (--dm-time-leave).</summary>
        const long AwayMs = 400;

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
            DMMotion.Enter(line);
            lines.Add(new KeyValuePair<Label, float>(line, Time.time));
        }

        public void Update()
        {
            while (lines.Count > 0 && Time.time - lines[0].Value >= Seconds)
            {
                RemoveOldest();
            }
        }

        /// <summary>It slides away and the ones under it move up into its place.</summary>
        void RemoveOldest()
        {
            Label line = lines[0].Key;
            lines.RemoveAt(0);
            DMMotion.Show(line, false);
            line.schedule.Execute(line.RemoveFromHierarchy).StartingIn(AwayMs);
        }
    }
}
