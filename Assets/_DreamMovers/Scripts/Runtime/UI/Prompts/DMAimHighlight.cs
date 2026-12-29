using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreamMovers
{
    /// <summary>
    /// A line around what this player could take or use right now, so it is clear which of several things the key is for.
    /// Yellow when the dream's list wants it. Drawn beside the object (SH_Outline.shader): nothing on it is changed.
    /// </summary>
    [DefaultExecutionOrder(101)]
    public class DMAimHighlight : MonoBehaviour
    {
        const float GrowSeconds = 0.1f;

        [SerializeField] Material outline;
        [Tooltip("테두리 굵기 (1080p에서의 픽셀).")]
        [SerializeField, Min(0f)] float width = 4f;
        [SerializeField] Color plain = new Color(1f, 0.97f, 0.9f);
        [Tooltip("이 꿈의 할 일에 있는 물건.")]
        [SerializeField] Color wanted = new Color(1f, 0.78f, 0.24f);

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int WidthId = Shader.PropertyToID("_Width");
        static readonly int MiddleId = Shader.PropertyToID("_Middle");

        static readonly List<Material> Materials = new List<Material>();
        readonly List<MeshFilter> meshes = new List<MeshFilter>();
        MaterialPropertyBlock properties;
        Component target;
        float shownAt;

        /// <summary>What has the line around it, or null (tests).</summary>
        public Component Target => target;

        void Awake() => properties = new MaterialPropertyBlock();

        void LateUpdate()
        {
            Component now = DMOutGameUI.BlocksGameInput || outline == null ? null : Find(DMDoll.Local);
            if (now != target)
            {
                target = now;
                shownAt = Time.unscaledTime;
                meshes.Clear();
                if (target != null)
                {
                    target.GetComponentsInChildren(meshes);
                }
            }
            if (target != null)
            {
                Draw();
            }
        }

        static Component Find(DMDoll doll)
        {
            // From inside the wardrobe its line would fill the picture.
            if (doll == null || doll.IsHiding || (DMViewCamera.Instance != null && DMViewCamera.Instance.PassesDoors))
            {
                return null;
            }
            // What hangs on the thread is seen well enough.
            if (doll.Grab.HeldValuable != null && doll.Grab.HeldTool == null)
            {
                return null;
            }
            DMValuable item = doll.Grab.TraceForValuable();
            if (item != null)
            {
                return item;
            }
            if (DMRoomFlow.InWorkshop)
            {
                return DMInteractable.InReach(doll);
            }
            return DMHidingSpot.FindReachable(doll);
        }

        void Draw()
        {
            bool isWanted = target is DMValuable item && DMGameState.Instance != null && DMGameState.Instance.Wants(item);
            float grown = DMSettings.Current.reduceMotion ? 1f : Mathf.Clamp01((Time.unscaledTime - shownAt) / GrowSeconds);
            properties.SetColor(ColorId, isWanted ? wanted : plain);
            properties.SetFloat(WidthId, width * DMScreenScale.PixelsPerUnit * grown);
            foreach (MeshFilter filter in meshes)
            {
                if (filter == null || filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }
                properties.SetVector(MiddleId, renderer.bounds.center);
                var how = new RenderParams(outline)
                {
                    layer = renderer.gameObject.layer, matProps = properties, shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false, worldBounds = renderer.bounds
                };
                PartOf(filter, renderer, out int first, out int count, out Matrix4x4 place);
                for (int i = first; i < first + count; i++)
                {
                    Graphics.RenderMesh(how, filter.sharedMesh, i, place);
                }
            }
        }

        /// <summary>
        /// Which parts of its mesh are this thing's own, and where they go. What never moves is joined with others into one
        /// mesh (static batching): there only the parts from its own first one on belong to it, and they are in place already.
        /// </summary>
        public static void PartOf(MeshFilter filter, MeshRenderer renderer, out int first, out int count, out Matrix4x4 place)
        {
            bool joined = renderer.isPartOfStaticBatch;
            first = joined ? renderer.subMeshStartIndex : 0;
            renderer.GetSharedMaterials(Materials);
            count = joined ? Mathf.Min(Materials.Count, filter.sharedMesh.subMeshCount - first) : filter.sharedMesh.subMeshCount;
            // The renderer knows where a joined mesh stands; the transform does not.
            place = renderer.localToWorldMatrix;
        }
    }
}
