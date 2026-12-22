using UnityEngine;

namespace DreamMovers
{
    /// <summary>The merchant pays the value that is left: the full value less what its cracks cost it.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Merchant/Appraisal: Remaining Value (남은 가치대로)", fileName = "DMAppraisal_RemainingValue")]
    public class DMRemainingValueAppraisal : DMAppraisalRule
    {
        public override int Appraise(in DMMerchantItem item) => Mathf.Max(0, item.RemainingValue);
    }
}
