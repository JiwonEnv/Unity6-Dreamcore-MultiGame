using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace DreamMovers
{
    /// <summary>
    /// Makes any object usable: a doll that stands at it, facing it, sees the prompt and presses the interact key. Runs on
    /// that player's machine only; whatever it starts asks the server itself. Hook things up in the inspector (Used) or
    /// from a part beside it (<see cref="WasUsed"/>, <see cref="IDMPromptSource"/>).
    /// </summary>
    public class DMInteractable : MonoBehaviour
    {
        static readonly List<DMInteractable> All = new List<DMInteractable>();

        [Tooltip("화면에 '키: ' 뒤로 나오는 말.")]
        [SerializeField] string prompt = "사용하기";
        [Tooltip("서서 쓰는 자리. 비우면 이 오브젝트의 위치.")]
        [SerializeField] Transform front;
        [Tooltip("그 자리에서 이만큼(m) 안에 있으면 쓸 수 있다.")]
        [SerializeField, Min(0.1f)] float reach = 1.6f;
        [Tooltip("이 각도(좌우) 안으로 바라봐야 한다.")]
        [SerializeField, Range(10f, 180f)] float facingAngle = 60f;
        [SerializeField] UnityEvent used = new UnityEvent();

        IDMPromptSource source;

        public event Action WasUsed;

        public string Prompt => source != null ? source.Prompt : prompt;
        public Vector3 Front => front != null ? front.position : transform.position;

        void Awake() => source = GetComponent<IDMPromptSource>();

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        public void Use()
        {
            used.Invoke();
            WasUsed?.Invoke();
        }

        /// <summary>The closest one this doll stands at and faces, if any.</summary>
        public static DMInteractable InReach(DMDoll doll)
        {
            if (doll == null)
            {
                return null;
            }
            Vector3 at = doll.transform.position;
            Vector3 facing = doll.transform.forward;
            facing.y = 0f;
            DMInteractable best = null;
            float bestDistance = float.MaxValue;
            foreach (DMInteractable candidate in All)
            {
                Vector3 toFront = candidate.Front - at;
                // Another storey is out of reach.
                if (Mathf.Abs(toFront.y) > 1.5f)
                {
                    continue;
                }
                toFront.y = 0f;
                Vector3 to = candidate.transform.position - at;
                to.y = 0f;
                float distance = toFront.magnitude;
                if (distance <= candidate.reach && distance < bestDistance && Vector3.Angle(facing, to) <= candidate.facingAngle)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }
            return best;
        }
    }
}
