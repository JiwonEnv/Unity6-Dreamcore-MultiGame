using UnityEngine;

namespace DreamMovers
{
    /// <summary>What a doll can put into its pocket, and how much of it.</summary>
    [CreateAssetMenu(menuName = "Dream Movers/Pocket (주머니)", fileName = "DMPocketSettings_New")]
    public class DMPocketSettings : ScriptableObject
    {
        public const int MostSlots = 6;

        [Tooltip("칸 수. 화면 가운데 아래에 이만큼 보인다. 숫자 키는 4개까지 있다.")]
        [Range(1, MostSlots)] public int slots = 4;
        [Header("골동품 (새총, 뜨개바늘 같은 도구는 언제나 들어간다)")]
        [Tooltip("이 무게(kg)까지만 들어간다. 0이면 골동품은 넣을 수 없다.")]
        [Min(0f)] public float mostKg = 1f;
        [Tooltip("가장 긴 쪽이 이 길이(m)까지만 들어간다.")]
        [Min(0f)] public float mostSize = 0.45f;

        [Header("꺼내기")]
        [Tooltip("골라 둔 골동품이 보이는 자리 (눈을 기준으로 m).")]
        public Vector3 handPosition = new Vector3(0.4f, -0.32f, 0.85f);
        [Tooltip("바닥에 놓을 때 인형 앞 이만큼(m).")]
        [Min(0.2f)] public float dropDistance = 0.7f;

        /// <summary>Whether it is something for the pocket at all, free slot or not.</summary>
        public bool Fits(DMValuable item)
        {
            if (item == null)
            {
                return false;
            }
            if (item is IDMHandTool)
            {
                return true;
            }
            Vector3 size = item.Size;
            return !(item is DMCottonBall) && item.CanExtract && item.MassKg <= mostKg && Mathf.Max(size.x, size.y, size.z) <= mostSize;
        }
    }
}
