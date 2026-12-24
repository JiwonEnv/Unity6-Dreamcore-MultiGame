using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// One piece of equipment as the workshop's shelf sells it. The asset's name is its key in the save file: do not rename
    /// it later.
    /// </summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Equipment (장비)", fileName = "DMEquipment_New")]
    public class DMEquipmentData : ScriptableObject
    {
        [Tooltip("화면에 나오는 이름.")]
        public string displayName = "장비";
        [Tooltip("아래 칸과 선반에 나오는 그림 (흰 그림, 128 × 128). 비워 두면 이름을 적는다.")]
        public Texture2D icon;
        [TextArea] public string description = "";
        [Tooltip("끄면 선반에 나오지 않는다. 이미 산 것은 남는다.")]
        public bool forSale = true;
        [Min(0)] public int price = 500;
        [Tooltip("공방에 함께 둘 수 있는 개수.")]
        [Range(1, 20)] public int most = 4;
        [Tooltip("살 수 있는 조건 (모두 채워야 한다). 의뢰와 같은 조건 에셋을 넣는다.")]
        public List<DMQuestCondition> conditions = new List<DMQuestCondition>();
        [Header("꿈에서")]
        [Tooltip("무엇을 하는지. 비워 두면 아무 일도 하지 않는다.")]
        public DMEquipmentEffect effect;
        [Tooltip("Stays: 계속 쓴다. OncePerDream: 꿈마다 한 번, 끝나면 돌아온다. UsedUp: 쓰면 없어진다.")]
        public DMEquipmentUse afterUse;
        [Tooltip("몇 번의 꿈에 가져갈 수 있는지. 그만큼 다녀오면 (실패해도) 없어진다. 0이면 닳지 않는다.")]
        [Range(0, 50)] public int dreams;
        [Tooltip("실패하면 장비를 잃는 규칙일 때(공방 규칙), 이것은 잃지 않는다.")]
        public bool keptOnFailure;
        public DMSoundCue useSound = DMSoundCue.EquipmentUse;

        public bool Wears => dreams > 0;
    }
}
