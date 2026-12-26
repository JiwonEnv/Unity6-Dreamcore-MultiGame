using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Reads the player's language when the game starts, before anything is shown. It stays until the next start: another
    /// language would have to reach every text that is already on a screen. Dev builds: -dmlanguage=en for one that is not
    /// ready yet, -dmlanguage=test for made-up words (<see cref="DMTextTable.Pretend"/>).
    /// </summary>
    public static class DMLanguageStart
    {
        const string TestCode = "test";

        /// <summary>The language on the screens now.</summary>
        public static DMLanguage Shown { get; private set; }

        public static Font BodyFont => Shown != null && Shown.body != null ? Shown.body : DMFontSet.Current.body;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void Start()
        {
            DMLanguages all = DMLanguages.Current;
            string code = DMArgs.TryGet("dmlanguage=", out string asked) ? asked : DMSettings.Current.language;
            Shown = all.Find(code) ?? (code == TestCode ? new DMLanguage { code = TestCode, label = TestCode } : all.languages[0]);
            DMText.Use(Shown == all.languages[0] ? null : Table());
        }

        static DMTextTable Table()
        {
            var csv = Resources.Load<TextAsset>(DMTextTable.ResourceName);
            if (csv == null)
            {
                Debug.LogError($"[DreamMovers] Resources/{DMTextTable.ResourceName} is missing: the game stays Korean");
                return null;
            }
            DMTextTable table = Shown.code == TestCode ? DMTextTable.Pretend(csv.text) : DMTextTable.Read(csv.text, Shown.code);
            Debug.Log($"[DreamMovers] language {Shown.code}: {table.Count} texts");
            return table;
        }
    }
}
