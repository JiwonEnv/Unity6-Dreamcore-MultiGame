using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamMovers
{
    /// <summary>The things to say on the wheel.</summary>
    public class DMTalkPage : IDMWheelPage
    {
        static DMQuickTalk Talk => DMQuickTalk.Instance;

        public InputAction Key => DMControls.Say;
        public string Title => DMText.Of("빠른 말");
        public bool IsUsable => Talk != null && Enumerable.Range(0, Count).Any(slot => NameOf(slot) != null);
        public int Count => Talk.Set.phrases.Count;
        public string NameOf(int slot) => Talk.Set.At(slot);
        public Texture2D IconOf(int slot) => null;
        public void Pick(int slot) => Talk.Say(slot);
    }
}
