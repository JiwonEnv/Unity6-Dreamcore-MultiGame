using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Part: rolls when the dream stirs (<see cref="DMDreamStir"/>). Resting bodies sleep and would not notice the tilted
    /// gravity, so the server keeps this one awake while it lasts. Round things roll; flat ones only if Push is set.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class DMStirReaction : MonoBehaviour
    {
        public static readonly List<DMStirReaction> All = new List<DMStirReaction>();

        [Tooltip("기울어진 쪽으로 더 미는 힘(m/s²). 0이면 기울기만으로 굴러간다. 6 이상이면 네모난 물건도 미끄러진다.")]
        [SerializeField, Range(0f, 20f)] float push;

        Rigidbody body;

        void Awake() => body = GetComponent<Rigidbody>();

        void OnEnable() => All.Add(this);

        void OnDisable() => All.Remove(this);

        /// <summary>Server, every physics step of a stir. direction: flat, downhill, length 0..1.</summary>
        public void ServerStir(Vector3 direction)
        {
            if (body.isKinematic)
            {
                return;
            }
            body.WakeUp();
            if (push > 0f)
            {
                body.AddForce(direction * push, ForceMode.Acceleration);
            }
        }
    }
}
