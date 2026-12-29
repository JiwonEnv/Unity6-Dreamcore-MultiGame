using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>Every number of the workshop's economy. First values are for testing; tune them by playing.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Workshop/Rules (공방 규칙)", fileName = "DMWorkshopRules_New")]
    public class DMWorkshopRules : ScriptableObject
    {
        [Header("재화")]
        [Tooltip("재화의 이름. 화면의 모든 곳이 이 글자를 쓴다.")]
        public string currencyName = "재화";
        [Min(0)] public int startMoney = 1000;
        [Tooltip("처음 몇 번의 꿈까지 장비 선반에 공짜로 놓이는 것과 그 개수 (모두 합쳐서).")]
        public List<DMStartEquipment> startEquipment = new List<DMStartEquipment>();
        [Tooltip("공짜 도구가 놓이는 꿈의 수. 3이면 저장된 공방마다 처음 세 번의 꿈까지. 가진 것이 모자랄 때만 채운다. 0이면 주지 않는다.")]
        [Range(0, 20)] public int freeDreams = 3;
        [Tooltip("켜면 첫 꿈에 가기 전, 아무것도 챙기지 않은 사람에게 장비 선반의 자리를 표시한다.")]
        public bool pointsToOldTools = true;

        [Header("창문 거래인")]
        [Tooltip("몇 판마다 오는지.")]
        [Min(1)] public int merchantEveryRounds = 2;
        [Tooltip("오는 판에, 공방에 돌아온 뒤 몇 초 뒤에 도착하는지. 0이면 이미 와 있다.")]
        [Min(0f)] public float merchantArrivesAt = 0f;
        [Tooltip("공방에 돌아온 뒤 몇 초 뒤에 떠나는지. 거래하지 않았어도 떠난다. 0이면 다음 꿈으로 갈 때까지 머문다.")]
        [Min(0f)] public float merchantLeavesAt = 180f;
        [Tooltip("값을 매기는 규칙. 다른 규칙 에셋으로 바꿔 끼울 수 있다.")]
        public DMAppraisalRule appraisal;

        [Header("납부일")]
        [Tooltip("끄면 갚을 돈이 없다. 납부일도, 그 때문에 공방이 문을 닫는 일도 없다.")]
        public bool paymentsOn = true;
        [Tooltip("몇 판마다 내는지.")]
        [Min(1)] public int paymentEveryRounds = 3;
        [Min(0)] public int firstPayment = 3000;
        [Tooltip("낼 때마다 다음 금액이 이만큼 오른다.")]
        [Min(0)] public int paymentIncrease = 1500;

        [Header("실패")]
        [Tooltip("판에 실패하면 내는 수선비. 낼 돈이 없으면 공방이 문을 닫는다. 0이면 수선비도, 문 닫는 일도 없다.")]
        [Min(0)] public int repairFee = 800;
        [Tooltip("켜면 실패해도 오르골에 이미 납품한 골동품은 공방에 남는다.")]
        public bool keepsDeliveredOnFailure;
        [Tooltip("켜면 실패했을 때 챙겨 간 장비를 잃는다 (장비마다 '실패해도 잃지 않는다'가 켜진 것은 빼고).")]
        public bool losesEquipmentOnFailure = true;
        [Tooltip("켜면 실패했을 때 꿈으로 가져간 도구(대걸레, 새총처럼 꺼내서 쓰는 것)를 잃는다. 장비의 '쓴 뒤에'가 TakenHome인 것.")]
        public bool losesToolsOnFailure = true;

        [Header("출발")]
        [Tooltip("둘 이상일 때, 방장이 의뢰를 고르고 몇 초를 센 뒤 떠나는지. 모두의 화면에 보이고 방장이 취소할 수 있다. 0이면 바로 떠난다. 혼자면 늘 바로 떠난다.")]
        [Range(0f, 15f)] public float departSeconds = 5f;

        [Header("꿈의 세기")]
        [Tooltip("방장이 의뢰 게시판에서 고르는 몬스터의 세기. 비우면 고르는 단추가 없고 늘 보통이다.")]
        public DMDreamStrengthSet strengths;

        [Header("자수 벽")]
        [Tooltip("성공한 꿈마다 작은 자수 조각이 하나씩 벽에 붙는다. 끄는 것은 이 에셋의 on이다.")]
        public DMPatchworkSettings patchwork;

        [Header("시설, 의뢰, 장비")]
        [Tooltip("시설을 돈 대신 창고의 골동품으로 갖출 때, 골동품이 온전할 때 값의 얼마로 치는지. 금이 가도 똑같이 친다. 0이면 골동품으로 갖출 수 없다.")]
        [Range(0f, 1f)] public float goodsWorth = 0.8f;
        public List<DMFacilityData> facilities = new List<DMFacilityData>();
        public DMQuestBoardSettings questBoard;
        [Tooltip("장비 선반에서 파는 것. 비우면 선반이 빈다.")]
        public DMEquipmentCatalog equipment;

        /// <summary>Null while there is no quilt.</summary>
        public DMPatchworkSettings Quilt => patchwork != null && patchwork.on ? patchwork : null;
        public bool IsFree(DMEquipmentData item) => startEquipment.Exists(start => start.item == item);
        public int PaymentAmount(int paymentsMade) => firstPayment + paymentIncrease * paymentsMade;
        public string Money(int amount) => $"{amount:N0} {DMText.Of(currencyName)}";
        public int PriceOf(in DMMerchantItem item) => appraisal != null ? appraisal.Appraise(item) : item.RemainingValue;

        void OnValidate()
        {
            if (merchantLeavesAt > 0f)
            {
                merchantLeavesAt = Mathf.Max(merchantLeavesAt, merchantArrivesAt + 1f);
            }
        }
    }
}
