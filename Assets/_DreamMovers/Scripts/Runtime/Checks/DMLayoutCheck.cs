using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// For the automatic runs: reads the screens that are up now and tells which texts are cut off, leave the screen or lie
    /// over each other, and in another language which texts stayed Korean. Prints [DMLayout] lines; what is scrolled out of
    /// sight is fine.
    /// </summary>
    public static class DMLayoutCheck
    {
        const float Slack = 2f;

        readonly struct Piece
        {
            public readonly TextElement Text;
            public readonly Rect Box;

            public Piece(TextElement text, Rect box)
            {
                Text = text;
                Box = box;
            }
        }

        /// <summary>How many problems the picture has; each is logged with the name of the shot.</summary>
        public static int Look(string shot)
        {
            var pieces = new List<Piece>();
            int problems = 0;
            foreach (UIDocument document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                VisualElement root = document.rootVisualElement;
                if (root == null || root.panel == null)
                {
                    continue;
                }
                Rect screen = root.panel.visualTree.worldBound;
                root.Query<TextElement>().ForEach(text =>
                {
                    if (string.IsNullOrWhiteSpace(text.text) || !IsSeen(text))
                    {
                        return;
                    }
                    Rect box = Letters(text);
                    if (DMText.IsTranslated && HasKorean(text.text))
                    {
                        problems += Say(shot, "is still Korean (DMText)", text, box);
                    }
                    if (IsInWorld(text))
                    {
                        VisualElement tasks = root.Q("tasks");
                        if (tasks != null && text.name == "tag-text" && Overlap(box, tasks.parent.worldBound))
                        {
                            problems += Say(shot, "shows through the task list", text, box);
                        }
                        return;
                    }
                    ScrollView scroll = text.GetFirstAncestorOfType<ScrollView>();
                    if (scroll != null)
                    {
                        Rect window = scroll.contentViewport.worldBound;
                        if (box.yMax < window.yMin || box.yMin > window.yMax)
                        {
                            return;
                        }
                        // Half in sight at the edge of the list is how a list looks.
                        box.yMin = Mathf.Max(box.yMin, window.yMin);
                        box.yMax = Mathf.Min(box.yMax, window.yMax);
                        if (box.xMin < window.xMin - Slack || box.xMax > window.xMax + Slack)
                        {
                            problems += Say(shot, "cut off sideways", text, box);
                        }
                    }
                    if (box.xMin < screen.xMin - Slack || box.xMax > screen.xMax + Slack || box.yMin < screen.yMin - Slack || box.yMax > screen.yMax + Slack)
                    {
                        problems += Say(shot, "off the screen", text, box);
                    }
                    Rect own = text.worldBound;
                    if (box.width > own.width + Slack || (scroll == null && box.height > own.height + Slack))
                    {
                        problems += Say(shot, "too large for its box", text, box);
                    }
                    pieces.Add(new Piece(text, box));
                });
            }
            for (int i = 0; i < pieces.Count; i++)
            {
                for (int j = i + 1; j < pieces.Count; j++)
                {
                    if (Overlap(pieces[i].Box, pieces[j].Box) && SameLayer(pieces[i].Text, pieces[j].Text))
                    {
                        problems += Say(shot, $"over \"{Short(pieces[j].Text.text)}\"", pieces[i].Text, pieces[i].Box);
                    }
                }
            }
            return problems;
        }

        static int Say(string shot, string what, TextElement text, Rect box)
        {
            Debug.Log($"[DMLayout] PROBLEM {shot}: \"{Short(text.text)}\" ({text.name}) {what}, at {box.x:0},{box.y:0} {box.width:0}x{box.height:0}");
            return 1;
        }

        /// <summary>Korean words that are nobody's name.</summary>
        static bool HasKorean(string text)
        {
            if (DMGameState.Instance != null)
            {
                foreach (DMPlayerEntry player in DMGameState.Instance.Players)
                {
                    text = text.Replace(player.Name.ToString(), string.Empty);
                }
            }
            foreach (char c in text)
            {
                if (c >= '\uAC00' && c <= '\uD7A3')
                {
                    return true;
                }
            }
            return false;
        }

        static string Short(string text)
        {
            text = text.Replace('\n', ' ');
            return text.Length > 24 ? text.Substring(0, 24) + "…" : text;
        }

        /// <summary>Where the letters are, not the element around them.</summary>
        static Rect Letters(TextElement text)
        {
            Rect inside = text.LocalToWorld(text.contentRect);
            // One more unit of room: the width is rounded to whole pixels, and a hair less would count as a second line.
            bool wraps = text.resolvedStyle.whiteSpace == WhiteSpace.Normal;
            Vector2 size = text.MeasureTextSize(text.text, text.contentRect.width + 1f, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
            if (text.resolvedStyle.textOverflow == TextOverflow.Ellipsis && !wraps)
            {
                // Shortened with "…" on purpose.
                size.x = Mathf.Min(size.x, inside.width);
            }
            TextAnchor align = text.resolvedStyle.unityTextAlign;
            int column = (int)align % 3;
            int row = (int)align / 3;
            float x = inside.x + (inside.width - size.x) * 0.5f * column;
            float y = inside.y + (inside.height - size.y) * 0.5f * row;
            return new Rect(x, y, size.x, size.y);
        }

        static bool IsSeen(VisualElement element)
        {
            if (element.resolvedStyle.visibility == Visibility.Hidden)
            {
                return false;
            }
            for (VisualElement e = element; e != null; e = e.hierarchy.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < 0.05f)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Price tags, names over heads and rising numbers follow the world and may lie over anything but, for the tags, the task list.</summary>
        static bool IsInWorld(VisualElement element)
        {
            for (VisualElement e = element; e != null; e = e.hierarchy.parent)
            {
                if (e.name == "tags" || e.name == "notes" || e.name == "name-tags" || e.name == "point-marks")
                {
                    return true;
                }
            }
            return false;
        }

        static bool Overlap(Rect a, Rect b)
        {
            float width = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float height = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return width > Slack * 2f && height > Slack * 2f;
        }

        /// <summary>A pop-up or a menu lies over the rest on purpose: then only texts of one screen are compared.</summary>
        static bool SameLayer(TextElement a, TextElement b) => !DMOutGameUI.BlocksGameInput && !DMResultView.IsShowing || Screen(a) == Screen(b);

        static VisualElement Screen(VisualElement element)
        {
            VisualElement last = element;
            for (VisualElement e = element; e != null; e = e.hierarchy.parent)
            {
                if (e.name != null && e.name.EndsWith("-holder"))
                {
                    return e;
                }
                if (e is TemplateContainer)
                {
                    last = e;
                }
            }
            return last;
        }
    }
}
