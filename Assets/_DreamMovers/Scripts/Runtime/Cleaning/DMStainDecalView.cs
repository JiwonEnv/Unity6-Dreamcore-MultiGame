using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DreamMovers
{
    /// <summary>A projected stain visual.</summary>
    public sealed class DMStainDecalView : IDMStainView
    {
        public const string MaterialPath = "Assets/_DreamMovers/Data/Cleaning/M_StainDecal.mat";
        const float Depth = 0.3f;
        readonly GameObject part;
        readonly DecalProjector projector;
        readonly Material material;
        public DMStainDecalView(Transform parent, Material source)
        {
#if UNITY_EDITOR
            if (source == null) source = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
#endif
            part = new GameObject("Stain Decal");
            part.transform.SetParent(parent, false);
            projector = part.AddComponent<DecalProjector>();
            projector.pivot = Vector3.zero;
            if (source != null)
            {
                material = new Material(source);
                projector.material = material;
            }
            else
            {
                Debug.LogWarning("[DreamMovers] Stain decal material is missing.");
            }
        }

        public void Refresh(DMStainState state, Color color, float disappearingScale)
        {
            float scale = state.Remaining > 0 ? 1f : disappearingScale;
            part.SetActive(scale > 0f && material != null);
            part.transform.SetPositionAndRotation(state.Position + state.Normal * (Depth * 0.5f), Quaternion.LookRotation(-state.Normal));
            projector.size = new Vector3(state.Diameter * scale, state.Diameter * scale, Depth);
            projector.fadeFactor = state.Remaining > 0 ? state.Remaining / 100f : 1f;
            if (material != null)
            {
                material.SetColor("_BaseColor", color);
            }
        }

        public void Dispose()
        {
            Object.Destroy(part);
            if (material != null)
            {
                Object.Destroy(material);
            }
        }
    }
}
