using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The game's two fonts, for what code writes (one asset: Resources/DMFonts). The styles use the same files
    /// (Theme/UI_Fonts.uss): to change a font, put another file in place of the one in Art/UI/Fonts.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/UI/Fonts (글꼴)", fileName = "DMFonts")]
    public class DMFontSet : ScriptableObject
    {
        const string ResourceName = "DMFonts";
        static DMFontSet current;

        [Tooltip("보통 글자. 한글이 모두 들어 있는 글꼴이어야 친구 이름이 깨지지 않는다.")]
        public Font body;
        [Tooltip("제목, 키, 큰 글자. 두꺼운 글꼴.")]
        public Font title;

        public static DMFontSet Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<DMFontSet>(ResourceName);
                    if (current == null || current.body == null || current.title == null)
                    {
                        Debug.LogError($"[DreamMovers] Resources/{ResourceName} is missing or has no fonts: using a system font");
                        current = CreateInstance<DMFontSet>();
                        current.body = current.title = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 16);
                    }
                }
                return current;
            }
        }
    }
}
