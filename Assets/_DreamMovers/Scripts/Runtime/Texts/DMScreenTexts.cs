using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace DreamMovers
{
    /// <summary>
    /// Turns the texts that are written in the layouts (UXML) and on signs in the scenes. Whole screens come in through
    /// <see cref="DMScreenScale.Attach"/>, the tiles and rows of lists through <see cref="Make"/>.
    /// </summary>
    public static class DMScreenTexts
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= AddSigns;
            if (DMText.IsTranslated)
            {
                SceneManager.sceneLoaded += AddSigns;
            }
        }

        /// <summary>One more of a list's layout, in the player's language.</summary>
        public static TemplateContainer Make(VisualTreeAsset layout)
        {
            TemplateContainer made = layout.Instantiate();
            Add(made);
            return made;
        }

        public static void Add(VisualElement root)
        {
            if (!DMText.IsTranslated)
            {
                return;
            }
            root.Query<TextElement>().ForEach(element =>
            {
                string text = DMText.Of(element.text);
                if (text != element.text)
                {
                    element.text = text;
                }
            });
            root.Query<VisualElement>().Where(element => !string.IsNullOrEmpty(element.tooltip)).ForEach(element => element.tooltip = DMText.Of(element.tooltip));
        }

        static void AddSigns(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (TextMesh sign in root.GetComponentsInChildren<TextMesh>(true))
                {
                    sign.text = DMText.Of(sign.text);
                }
            }
        }
    }
}
