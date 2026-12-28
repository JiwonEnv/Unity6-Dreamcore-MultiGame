using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// The picture of a delivered item going into the music box: a little up, then down into the middle while it shrinks.
    /// The item itself is gone by then, so this touches nothing. Every machine draws its own.
    /// </summary>
    public class DMSinkingItem : MonoBehaviour
    {
        DMDeliveryLook look;
        Vector3 from;
        Vector3 to;
        Quaternion facing;
        float started;
        Action<Vector3> arrived;

        /// <param name="arrived">Called once where it went in.</param>
        public static DMSinkingItem Create(GameObject item, Vector3 into, DMDeliveryLook look, Action<Vector3> arrived)
        {
            var go = new GameObject("Sinking " + item.name);
            go.transform.SetPositionAndRotation(item.transform.position, item.transform.rotation);
            var block = new MaterialPropertyBlock();
            foreach (MeshRenderer source in item.GetComponentsInChildren<MeshRenderer>())
            {
                var filter = source.GetComponent<MeshFilter>();
                if (!source.enabled || filter == null)
                {
                    continue;
                }
                var part = new GameObject(source.name);
                part.transform.SetParent(go.transform, false);
                part.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                part.transform.localScale = source.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = source.sharedMaterials;
                source.GetPropertyBlock(block);
                renderer.SetPropertyBlock(block);
            }
            var sinking = go.AddComponent<DMSinkingItem>();
            sinking.look = look;
            sinking.from = item.transform.position;
            sinking.to = into;
            sinking.facing = item.transform.rotation;
            sinking.started = Time.time;
            sinking.arrived = arrived;
            return sinking;
        }

        void Update()
        {
            float t = (Time.time - started) / look.seconds;
            if (t >= 1f)
            {
                arrived?.Invoke(to);
                Destroy(gameObject);
                return;
            }
            // Slow at the top, fast at the end: pulled in.
            float pulled = t * t;
            transform.SetPositionAndRotation(
                Vector3.Lerp(from, to, pulled) + Vector3.up * (look.hop * 4f * t * (1f - t)),
                Quaternion.AngleAxis(360f * look.turns * pulled, Vector3.up) * facing);
            transform.localScale = Vector3.one * (1f - pulled * t);
        }
    }
}
