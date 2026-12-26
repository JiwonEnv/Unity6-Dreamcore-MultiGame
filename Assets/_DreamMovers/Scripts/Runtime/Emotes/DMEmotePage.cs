using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>The emotes on the wheel: what the own doll can do.</summary>
    public class DMEmotePage : IDMWheelPage
    {
        static DMDollEmote Emote => DMDoll.Local != null ? DMDoll.Local.Emote : null;

        public InputAction Key => DMControls.Emote;
        public string Title => DMText.Of("몸짓");
        public bool IsUsable => Emote != null && Emote.Set != null && !DMDoll.Local.IsHiding;
        public int Count => Emote.Set.emotes.Count;
        public string NameOf(int slot) => Emote.Set.At(slot) != null ? DMText.Of(Emote.Set.At(slot).displayName) : null;
        public Texture2D IconOf(int slot) => Emote.Set.At(slot) != null ? Emote.Set.At(slot).icon : null;
        public void Pick(int slot) => Emote.Play(slot);
    }
}
