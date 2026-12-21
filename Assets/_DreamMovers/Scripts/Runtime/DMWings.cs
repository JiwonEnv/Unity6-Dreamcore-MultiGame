using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Opens and closes a pair of wings worn on the back. Looks only. +Z points away from the back, as on the
    /// <see cref="DMClothSocket"/> it sits under, and each wing turns about its own root.
    /// </summary>
    public class DMWings : MonoBehaviour
    {
        [Tooltip("The wing on the -X side.")]
        [SerializeField] Transform left;
        [Tooltip("The wing on the +X side.")]
        [SerializeField] Transform right;
        [Tooltip("How far the wings sweep back from flat, on average (degrees).")]
        [SerializeField, Range(0f, 60f)] float sweep = 22f;
        [Tooltip("How far they move to each side of that (degrees).")]
        [SerializeField, Range(0f, 45f)] float swing = 13f;
        [Tooltip("Beats per second.")]
        [SerializeField, Min(0f)] float rate = 0.9f;

        float beat;

        public void Setup(Transform left, Transform right)
        {
            this.left = left;
            this.right = right;
            Step(0f);
        }

        void LateUpdate() => Step(Time.deltaTime);

        public void Step(float deltaTime)
        {
            beat = Mathf.Repeat(beat + deltaTime * rate, 1f);
            float angle = sweep + swing * Mathf.Sin(beat * 2f * Mathf.PI);
            left.localRotation = Quaternion.Euler(0f, angle, 0f);
            right.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }
    }
}
