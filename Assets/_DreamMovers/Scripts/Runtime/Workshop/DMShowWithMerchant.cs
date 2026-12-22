using UnityEngine;

namespace DreamMovers
{
    /// <summary>Shows these objects only while the merchant is at the window (his figure, the dream carriage).</summary>
    public class DMShowWithMerchant : MonoBehaviour
    {
        [SerializeField] GameObject[] objects;

        void Update()
        {
            bool here = DMWorkshop.Instance != null && DMWorkshop.Instance.Status.MerchantHere;
            foreach (GameObject target in objects)
            {
                if (target != null && target.activeSelf != here)
                {
                    target.SetActive(here);
                }
            }
        }
    }
}
