using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// A spot on skinned clothes where a charm is worn. Cloth near the arms is moved by several bones at once, so a
    /// charm parented to just one of them drifts off it; this spot follows the same blend of bones as the cloth.
    /// +Z points out of the cloth. Runs before <see cref="DMDangle"/>, which hangs from it.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class DMClothSocket : MonoBehaviour
    {
        [System.Serializable]
        struct Pull
        {
            public Transform bone;
            public float weight;
            public Vector3 position;
            public Quaternion rotation;
        }

        [SerializeField] Pull[] pulls;

        /// <summary>Remembers where the socket is now, in the space of each bone. Call it in the pose the weights belong to.</summary>
        public void Bind(IReadOnlyDictionary<Transform, float> boneWeights)
        {
            var list = new List<Pull>();
            foreach (KeyValuePair<Transform, float> pair in boneWeights)
            {
                if (pair.Value <= 0f) continue;
                list.Add(new Pull
                {
                    bone = pair.Key,
                    weight = pair.Value,
                    position = pair.Key.InverseTransformPoint(transform.position),
                    rotation = Quaternion.Inverse(pair.Key.rotation) * transform.rotation
                });
            }
            pulls = list.ToArray();
        }

        void LateUpdate() => Follow();

        /// <summary>Moves to where the bones have carried the cloth.</summary>
        public void Follow()
        {
            Vector3 position = Vector3.zero;
            Vector3 forward = Vector3.zero;
            Vector3 up = Vector3.zero;
            float total = 0f;
            foreach (Pull pull in pulls)
            {
                Quaternion rotation = pull.bone.rotation * pull.rotation;
                position += pull.bone.TransformPoint(pull.position) * pull.weight;
                forward += rotation * Vector3.forward * pull.weight;
                up += rotation * Vector3.up * pull.weight;
                total += pull.weight;
            }
            transform.SetPositionAndRotation(position / total, Quaternion.LookRotation(forward, up));
        }
    }
}
