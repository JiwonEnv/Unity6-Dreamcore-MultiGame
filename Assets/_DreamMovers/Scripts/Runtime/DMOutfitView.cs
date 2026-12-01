using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// The wardrobe screen (UI_Outfit.uxml): color set and hat for the character this player has, tried on in the
    /// dressing room (<see cref="DMDressingRoom"/>), which it fades in to. The character itself cannot change here.
    /// </summary>
    public class DMOutfitView
    {
        readonly Label character;
        readonly Label outfitName;
        readonly Label hatName;
        readonly VisualElement fade;
        /// <summary>Seconds of the fade from black when the screen opens.</summary>
        const float FadeSeconds = 0.35f;
        float fadeLeft;

        public DMOutfitView(VisualElement screen, System.Action close)
        {
            character = screen.Q<Label>("outfit-character");
            outfitName = screen.Q<Label>("outfit-name");
            hatName = screen.Q<Label>("hat-name");
            fade = screen.Q("outfit-fade");
            Hook(screen, "outfit-prev", () => DMCharacterSelect.StepOutfit(-1));
            Hook(screen, "outfit-next", () => DMCharacterSelect.StepOutfit(1));
            Hook(screen, "hat-prev", () => DMCharacterSelect.StepHat(-1));
            Hook(screen, "hat-next", () => DMCharacterSelect.StepHat(1));
            Hook(screen, "outfit-done", close);
        }

        static void Hook(VisualElement screen, string name, System.Action action)
        {
            Button button = screen.Q<Button>(name);
            if (button == null)
            {
                Debug.LogWarning($"[DreamMovers] outfit screen: button '{name}' is missing");
                return;
            }
            // No focus, so Enter and the keys below always mean the same thing.
            button.focusable = false;
            button.clicked += action;
        }

        /// <summary>The screen just opened: start from black, as stepping into the dressing room.</summary>
        public void Open()
        {
            fadeLeft = FadeSeconds;
            if (fade != null)
            {
                fade.style.opacity = 1f;
            }
        }

        /// <summary>Every frame while open. Returns true when the player asked to close (Enter).</summary>
        public bool Tick(bool acceptKeys)
        {
            if (fade != null && fadeLeft > 0f)
            {
                fadeLeft = Mathf.Max(0f, fadeLeft - Time.unscaledDeltaTime);
                fade.style.opacity = fadeLeft / FadeSeconds;
            }
            bool close = false;
            Keyboard keyboard = Keyboard.current;
            if (acceptKeys && keyboard != null)
            {
                if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                {
                    DMCharacterSelect.StepOutfit(-1);
                }
                else if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                {
                    DMCharacterSelect.StepOutfit(1);
                }
                else if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                {
                    DMCharacterSelect.StepHat(-1);
                }
                else if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                {
                    DMCharacterSelect.StepHat(1);
                }
                else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    close = true;
                }
            }
            int current = DMCharacterSelect.Current;
            DMCharacterSelect.GetOutfit(out int outfit, out int hat);
            if (character != null)
            {
                character.text = DMCharacters.IsValid(current) ? DMCharacters.All[current].Name : string.Empty;
            }
            if (outfitName != null)
            {
                outfitName.text = DMCharacters.IsValid(current) ? DMCharacters.GetOutfit(current, outfit).Name : string.Empty;
            }
            if (hatName != null)
            {
                hatName.text = DMCharacters.HatName(hat);
            }
            return close;
        }
    }
}
