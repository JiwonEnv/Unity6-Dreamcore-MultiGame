using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: moves the whole body with the monster's abilities (rearing up, leaning into a run, sagging when winded), on
    /// every machine, from the synced phase. A stand-in until the models bring their own animations: then this part goes
    /// and one that tells the Animator the phase comes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DMMonster))]
    public class DMMonsterPose : MonoBehaviour
    {
        [Tooltip("자세가 바뀌는 데 걸리는 시간(초).")]
        [SerializeField, Min(0.01f)] float easeSeconds = 0.12f;

        DMMonster monster;
        float lean;
        float lift;
        float shake;
        float beat;

        void Awake() => monster = GetComponent<DMMonster>();

        void LateUpdate()
        {
            DMAbilityPose wanted = default;
            // The one that shows most wins; two at once would look like neither.
            foreach (DMMonsterAbility ability in monster.Abilities)
            {
                DMAbilityPose pose = ability.Pose;
                if (Mathf.Abs(pose.lean) + pose.shake > Mathf.Abs(wanted.lean) + wanted.shake)
                {
                    wanted = pose;
                }
            }
            float ease = 1f - Mathf.Exp(-3f * Time.deltaTime / easeSeconds);
            lean = Mathf.Lerp(lean, wanted.lean, ease);
            lift = Mathf.Lerp(lift, wanted.lift, ease);
            shake = Mathf.Lerp(shake, wanted.shake, ease);
            beat += wanted.shakesPerSecond * Time.deltaTime * Mathf.PI * 2f;
            monster.PoseRoot.localPosition = Vector3.up * lift;
            monster.PoseRoot.localRotation = Quaternion.Euler(lean + Mathf.Sin(beat) * shake, 0f, 0f);
        }
    }
}
