using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>Gives every button under a screen its click, including buttons added later.</summary>
    public static class DMUISounds
    {
        public static void Attach(VisualElement root) => root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);

        static void OnClick(ClickEvent click)
        {
            var element = click.target as VisualElement;
            Button button = element as Button ?? element?.GetFirstAncestorOfType<Button>();
            if (button != null && button.enabledInHierarchy)
            {
                DMSounds.Play(DMSoundCue.Click);
            }
        }
    }
}
