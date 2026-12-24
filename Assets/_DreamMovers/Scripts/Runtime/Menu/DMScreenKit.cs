using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>What every menu screen does with its layout: put it up, find buttons and labels by name, show and hide.</summary>
    public static class DMScreenKit
    {
        public static VisualElement Holder(VisualElement root, VisualTreeAsset asset, string name)
        {
            if (asset == null)
            {
                Debug.LogWarning($"[DreamMovers] out-game screen '{name}' has no layout assigned");
                return null;
            }
            var holder = new VisualElement { name = $"{name}-holder", pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.left = 0;
            holder.style.top = 0;
            holder.style.right = 0;
            holder.style.bottom = 0;
            asset.CloneTree(holder);
            root.Add(holder);
            return holder;
        }

        public static void OnClick(VisualElement screen, string name, Action action)
        {
            Button button = screen?.Q<Button>(name);
            if (button == null)
            {
                if (screen != null)
                {
                    Debug.LogWarning($"[DreamMovers] button '{name}' is missing from {screen.name}");
                }
                return;
            }
            button.clicked += action;
        }

        public static void SetText(VisualElement screen, string name, string text)
        {
            Label label = screen?.Q<Label>(name);
            if (label != null)
            {
                label.text = text;
            }
        }

        public static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
            {
                element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>Fades a screen in instead of popping it up. How long: ".fades" in UI_Common.uss.</summary>
        public static void FadeIn(VisualElement element)
        {
            if (element == null)
            {
                return;
            }
            const int shownFirstMs = 16;
            element.AddToClassList("fades");
            element.AddToClassList("fades--from");
            element.schedule.Execute(() => element.RemoveFromClassList("fades--from")).StartingIn(shownFirstMs);
        }

        /// <summary>
        /// A clicked button keeps keyboard focus, and Enter or the arrow keys would then press it again even after its
        /// screen is gone (opening the Steam invite again, say). Every screen change starts without focus.
        /// </summary>
        public static void DropFocus(VisualElement anyInPanel)
        {
            Focusable focused = anyInPanel?.focusController?.focusedElement;
            focused?.Blur();
        }
    }
}
