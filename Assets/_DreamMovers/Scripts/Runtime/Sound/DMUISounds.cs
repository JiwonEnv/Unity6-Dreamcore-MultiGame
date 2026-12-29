using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>Gives every button under a screen its sounds, the pointer on it and the click, including buttons added later.</summary>
    public static class DMUISounds
    {
        public static void Attach(VisualElement root)
        {
            root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerOverEvent>(OnOver, TrickleDown.TrickleDown);
        }

        static void OnOver(PointerOverEvent over)
        {
            // Not when it only moves on to the button's own text.
            if (over.target is Button button && button.enabledInHierarchy)
            {
                DMSounds.Play(DMSoundCue.Hover);
            }
        }

        static void OnClick(ClickEvent click)
        {
            var element = click.target as VisualElement;
            Button button = element as Button ?? element?.GetFirstAncestorOfType<Button>();
            // Not for the first click on what needs two.
            if (button != null && button.enabledInHierarchy && button.clickable.activators.Exists(way => way.Matches(click)))
            {
                DMSounds.Play(DMSoundCue.Click);
            }
        }
    }
}
