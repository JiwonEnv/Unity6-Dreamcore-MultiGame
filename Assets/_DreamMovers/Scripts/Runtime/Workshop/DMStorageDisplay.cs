using System.Collections.Generic;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Piles up what the players brought home, in its own shapes, until it is sold. Only a picture of the synced stock:
    /// nothing here can be picked up or broken. Put it on an empty object at the pile's floor.
    /// </summary>
    public class DMStorageDisplay : MonoBehaviour
    {
        [Tooltip("쌓이는 바닥의 크기(m): 너비, 깊이.")]
        [SerializeField] Vector2 area = new Vector2(2f, 3.6f);
        [SerializeField, Min(0f)] float gap = 0.08f;

        readonly Dictionary<int, GameObject> shown = new Dictionary<int, GameObject>();
        readonly HashSet<int> wanted = new HashSet<int>();
        readonly List<int> gone = new List<int>();
        DMWorkshop workshop;

        public int ShownCount => shown.Count;

        void Update()
        {
            // The state arrives with the network, after the scene.
            if (workshop == DMWorkshop.Instance)
            {
                return;
            }
            Unhook();
            workshop = DMWorkshop.Instance;
            if (workshop != null)
            {
                workshop.StockChanged += Rebuild;
                Rebuild();
            }
        }

        void OnDestroy() => Unhook();

        void Unhook()
        {
            if (!ReferenceEquals(workshop, null))
            {
                workshop.StockChanged -= Rebuild;
            }
            workshop = null;
        }

        void Rebuild()
        {
            wanted.Clear();
            // Rows along the width, rows behind each other along the depth, then a new layer on top.
            float x = 0f, z = 0f, y = 0f, rowDepth = 0f, layerHeight = 0f;
            for (int i = 0; i < workshop.Stock.Count; i++)
            {
                DMStoredEntry entry = workshop.Stock[i];
                DMValuableSpec spec = entry.Spec;
                Vector3 size = spec.Size;
                if (x > 0f && x + size.x > area.x)
                {
                    x = 0f;
                    z += rowDepth + gap;
                    rowDepth = 0f;
                }
                if (z > 0f && z + size.z > area.y)
                {
                    x = z = rowDepth = 0f;
                    y += layerHeight + 0.01f;
                    layerHeight = 0f;
                }
                if (!shown.TryGetValue(entry.Id, out GameObject item))
                {
                    MeshRenderer look = DMShapes.AddPart(transform, spec.Name.ToString(), spec.Shape, Vector3.zero, size, spec.Tint);
                    float damage = entry.MaxCracks > 0 ? (float)entry.Cracks / entry.MaxCracks : 0f;
                    DMShapes.Tint(look, Color.Lerp(spec.Tint, new Color(0.08f, 0.06f, 0.06f), damage * 0.8f), Mathf.Lerp(spec.Roughness, 0.8f, damage), spec.Metallic);
                    item = look.gameObject;
                    shown.Add(entry.Id, item);
                }
                item.transform.localPosition = new Vector3(-area.x * 0.5f + x + size.x * 0.5f, y + size.y * 0.5f, -area.y * 0.5f + z + size.z * 0.5f);
                x += size.x + gap;
                rowDepth = Mathf.Max(rowDepth, size.z);
                layerHeight = Mathf.Max(layerHeight, size.y);
                wanted.Add(entry.Id);
            }
            gone.Clear();
            foreach (int id in shown.Keys)
            {
                if (!wanted.Contains(id))
                {
                    gone.Add(id);
                }
            }
            foreach (int id in gone)
            {
                Destroy(shown[id]);
                shown.Remove(id);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.75f, 0.35f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.up * 0.5f, new Vector3(area.x, 1f, area.y));
        }
    }
}
