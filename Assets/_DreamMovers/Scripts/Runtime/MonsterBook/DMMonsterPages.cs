using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Every page of the monster notebook, in its order (Assets/_DreamMovers/Resources/DMMonsterPages.asset).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Monsters/Notebook (몬스터 수첩 목록)", fileName = "DMMonsterPages")]
    public class DMMonsterPages : ScriptableObject
    {
        public const string ResourceName = "DMMonsterPages";

        [Tooltip("수첩에 나오는 순서. 여기에 없는 몬스터는 수첩에 적히지 않는다.")]
        public List<DMMonsterPage> pages = new List<DMMonsterPage>();

        static DMMonsterPages current;

        public static DMMonsterPages Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMMonsterPages>(ResourceName);
                    if (current == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing: the monster notebook stays empty");
                        current = CreateInstance<DMMonsterPages>();
                    }
                }
                return current;
            }
        }

        /// <summary>Null for a monster nobody wrote a page about.</summary>
        public DMMonsterPage Of(DMMonster monster) =>
            pages.Find(page => page != null && page.monster != null && page.monster.Profile == monster.Profile) ?? pages.Find(page => page != null && page.IsAbout(monster));

        public DMMonsterPage Called(string displayName) => pages.Find(page => page != null && page.Title == displayName);
    }
}
