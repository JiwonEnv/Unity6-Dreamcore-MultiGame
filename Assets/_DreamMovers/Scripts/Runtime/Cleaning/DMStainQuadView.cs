using UnityEngine;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>A transparent, flat stain visual.</summary>
    public sealed class DMStainQuadView : IDMStainView
    {
        public const string MaterialPath = "Assets/_DreamMovers/Data/Cleaning/M_StainQuad.mat";
        readonly GameObject part;
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public DMStainQuadView(Transform parent, Material source)
        {
#if UNITY_EDITOR
            if (source == null) source = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
#endif
            part = new GameObject("Stain Quad");
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            renderer = part.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (source == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                material = new Material(shader);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
                renderer.sharedMaterial = material;
            }
            else
            {
                renderer.sharedMaterial = source;
            }
        }

        static Mesh QuadMesh()
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Mesh mesh = quad.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(quad);
            return mesh;
        }

        public void Refresh(DMStainState state, Color color, float disappearingScale)
        {
            float scale = state.Remaining > 0 ? 1f : disappearingScale;
            part.SetActive(scale > 0f);
            part.transform.SetPositionAndRotation(state.Position + state.Normal * 0.006f, Quaternion.LookRotation(-state.Normal));
            part.transform.localScale = Vector3.one * (state.Diameter * scale);
            color.a *= state.Remaining > 0 ? state.Remaining / 100f : 1f;
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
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
