using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The languages of the game (one asset: Resources/DMLanguages). The first is the one the texts are written in; the
    /// others are columns of Resources/DMTexts.csv. How to add one: Docs/AddingContent.md.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/UI/Languages (언어)", fileName = "DMLanguages")]
    public class DMLanguages : ScriptableObject
    {
        const string ResourceName = "DMLanguages";
        static DMLanguages current;

        [Tooltip("맨 위는 글을 쓰는 언어(한국어)로 둔다.")]
        public List<DMLanguage> languages = new List<DMLanguage>
        {
            new DMLanguage { code = DMTextTable.KeyColumn, label = "한국어", ready = true },
            new DMLanguage { code = "en", label = "English" },
        };

        public static DMLanguages Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMLanguages>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: only Korean");
                        current = CreateInstance<DMLanguages>();
                    }
                }
                return current;
            }
        }

        /// <summary>What the player can choose from.</summary>
        public List<DMLanguage> Ready => languages.FindAll(language => language.ready);

        public DMLanguage Find(string code) => languages.Find(language => language.code == code);

        /// <summary>That code if it can be chosen, or else the first language.</summary>
        public string Fit(string code) => Find(code) is { ready: true } ? code : languages[0].code;
    }
}
