using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Puts the size options (<see cref="DMSettings"/>) on every screen: how large the UI is drawn, how large its texts
    /// are, the margin at the edges and high contrast. A screen joins with one line, <see cref="Attach"/>; the rest is in
    /// the styles (Art/UI/Theme): sizes are --dm-size-… variables, what sits at the edge is inside a "dm-safe" element,
    /// "dm-compact" is on the panel while there is little room, and "dm-still" while the player wants nothing to move.
    /// The panel is never smaller than 1920 x 1080 divided by the UI size, on any screen shape.
    /// </summary>
    public static class DMScreenScale
    {
        const float DesignWidth = 1920f;
        const float DesignHeight = 1080f;
        const string TextClass = "dm-text-";

        static readonly List<UIDocument> documents = new List<UIDocument>();
        static readonly List<PanelSettings> panels = new List<PanelSettings>();

        /// <summary>How large the UI is drawn, 1..2.</summary>
        public static float Ui => DMSettings.Current.uiSize;

        /// <summary>Texts on top of that. Both together stop at <see cref="DMScreenSettings.largestTogether"/>.</summary>
        public static float Text => TextBeside(DMSettings.Current.uiSize, DMSettings.Current.textSize);

        /// <summary>The narrow arrangement is on.</summary>
        public static bool IsCompact => Ui * Text >= DMScreenSettings.Current.compactFrom - 0.001f;

        /// <summary>The edge kept free, as a part of the screen.</summary>
        public static float Margin => DMSettings.Current.screenMargin;

        /// <summary>Screen pixels for one pixel of the 1920 x 1080 design.</summary>
        public static float PixelsPerUnit => Mathf.Min(Screen.width / DesignWidth, Screen.height / DesignHeight) * Ui;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            documents.Clear();
            panels.Clear();
            DMSettings.Changed -= Apply;
            DMSettings.Changed += Apply;
            Application.quitting -= PutBack;
            Application.quitting += PutBack;
        }

        /// <summary>The text size that is left beside a UI size, on a 10% step.</summary>
        public static float TextBeside(float ui, float text)
        {
            float room = DMScreenSettings.Current.largestTogether / ui;
            return Mathf.Max(1f, Mathf.Floor(Mathf.Min(text, room) * 10f + 0.01f) / 10f);
        }

        /// <summary>For every screen, as soon as it has its elements: the font, the size options and the language.</summary>
        public static VisualElement Attach(UIDocument document)
        {
            VisualElement root = document.rootVisualElement;
            root.style.unityFontDefinition = FontDefinition.FromFont(DMLanguageStart.BodyFont);
            documents.RemoveAll(d => d == null);
            if (!documents.Contains(document))
            {
                documents.Add(document);
            }
            if (document.panelSettings != null && !panels.Contains(document.panelSettings))
            {
                panels.Add(document.panelSettings);
            }
            if (root.panel == null)
            {
                root.RegisterCallbackOnce<AttachToPanelEvent>(_ =>
                {
                    Apply(document);
                    DMKeyText.Add(root);
                });
            }
            Apply(document);
            DMScreenTexts.Add(root);
            DMKeyText.Add(root);
            return root;
        }

        static void Apply()
        {
            foreach (UIDocument document in documents)
            {
                if (document != null)
                {
                    Apply(document);
                }
            }
        }

        static void Apply(UIDocument document)
        {
            VisualElement root = document.rootVisualElement;
            if (root == null)
            {
                return;
            }
            if (document.panelSettings != null && !Mathf.Approximately(document.panelSettings.scale, Ui))
            {
                document.panelSettings.scale = Ui;
            }
            root.Query(className: "dm-safe").ForEach(Inset);
            root.Query(className: "dm-safe-inside").ForEach(InsetInside);
            if (root.panel != null)
            {
                // On the panel itself: drop-down lists open there, above every screen.
                VisualElement top = root.panel.visualTree;
                top.style.unityFontDefinition = FontDefinition.FromFont(DMLanguageStart.BodyFont);
                // For what a language needs of its own, such as its title font (Theme/UI_Fonts.uss).
                top.AddToClassList("dm-lang-" + DMLanguageStart.Shown?.code);
                top.EnableInClassList("dm-compact", IsCompact);
                top.EnableInClassList("dm-contrast", DMSettings.Current.highContrast);
                top.EnableInClassList("dm-still", DMSettings.Current.reduceMotion);
                int percent = Mathf.RoundToInt(Text * 100f);
                for (int step = 110; step <= 200; step += 10)
                {
                    top.EnableInClassList(TextClass + step, step == percent);
                }
            }
        }

        /// <summary>For parts that lie at the edge.</summary>
        static void Inset(VisualElement element)
        {
            Length by = Length.Percent(Margin * 100f);
            element.style.left = by;
            element.style.right = by;
            element.style.top = by;
            element.style.bottom = by;
        }

        /// <summary>For screens that cover everything: the shade stays whole, what is on it moves in.</summary>
        static void InsetInside(VisualElement element)
        {
            // No margin: whatever the style says. Padding is measured by the width, on all four sides.
            bool any = Margin > 0f;
            StyleLength side = any ? new StyleLength(Length.Percent(Margin * 100f)) : new StyleLength(StyleKeyword.Null);
            StyleLength end = any ? new StyleLength(Length.Percent(Margin * 100f * DesignHeight / DesignWidth)) : new StyleLength(StyleKeyword.Null);
            element.style.paddingLeft = side;
            element.style.paddingRight = side;
            element.style.paddingTop = end;
            element.style.paddingBottom = end;
        }

        /// <summary>The panel settings are an asset: the editor would keep the size after playing.</summary>
        static void PutBack()
        {
            foreach (PanelSettings panel in panels)
            {
                if (panel != null)
                {
                    panel.scale = 1f;
                }
            }
        }
    }
}
