using UnityEngine;

namespace DreamMovers
{
    /// <summary>How the merchant prices an antique. A different rule is a new class and asset; screen and selling stay the same.</summary>
    public abstract class DMAppraisalRule : ScriptableObject
    {
        public abstract int Appraise(in DMMerchantItem item);
    }
}
