using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>What there is to play with in the workshop, and what counts as a good throw (<see cref="DMToyShelf"/>, <see cref="DMToyBasket"/>).</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Toys (공방 장난감)", fileName = "DMToys_New")]
    public class DMToySettings : ScriptableObject
    {
        [Tooltip("끄면 공방에 장난감이 나오지 않는다.")]
        public bool enabled = true;
        [Tooltip("선반에 놓이는 것. 하나에 한 줄. 골동품과 같은 에셋이고(모양, 무게, 색), 값은 쓰지 않는다.")]
        public List<DMValuableData> toys = new List<DMValuableData>();
        [Tooltip("튀는 정도. 0이면 튀지 않는다.")]
        [Range(0f, 1f)] public float bounciness = 0.5f;

        [Header("제자리로 돌아오기")]
        [Tooltip("아무도 만지지 않고 이만큼(초) 지나면 선반으로 돌아온다. 0이면 돌아오지 않는다.")]
        [Min(0f)] public float homeSeconds = 25f;
        [Tooltip("바구니에 들어간 것은 이만큼(초) 뒤에 돌아온다.")]
        [Min(0f)] public float scoredSeconds = 2.5f;
        [Tooltip("이 높이(m)보다 아래로 떨어지면 바로 돌아온다. 섬 밖으로 던졌을 때.")]
        public float lostBelow = -4f;

        [Header("바구니에 넣기")]
        [Tooltip("이만큼(m)은 떨어져서 던져야 세어 준다.")]
        [Min(0f)] public float leastDistance = 1.5f;
        public DMSoundCue scoredSound = DMSoundCue.Banked;
        [Tooltip("이 방에서 가장 멀리 넣었을 때.")]
        public DMSoundCue recordSound = DMSoundCue.Success;
        [Tooltip("방금 넣은 것을 안내판에 보여 주는 시간(초).")]
        [Min(0f)] public float shownSeconds = 5f;
    }
}
