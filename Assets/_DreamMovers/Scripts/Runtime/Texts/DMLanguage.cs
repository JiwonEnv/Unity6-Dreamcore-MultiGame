using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One language the game can be shown in.</summary>
    [Serializable]
    public class DMLanguage
    {
        [Tooltip("글 표(Resources/DMTexts.csv)의 칸 이름. 예: en, ja")]
        public string code = "";
        [Tooltip("설정 화면에 보이는 이름. 그 나라 말로 쓴다. 예: English")]
        public string label = "";
        [Tooltip("켜면 설정에서 고를 수 있다. 번역이 다 들어온 뒤에 켠다 (프로젝트 점검이 빈 칸을 알려 준다).")]
        public bool ready;
        [Tooltip("이 언어의 보통 글꼴. 비우면 한국어와 같은 글꼴(Resources/DMFonts). 제목 글꼴은 Theme/UI_Fonts.uss에서 바꾼다.")]
        public Font body;
    }
}
