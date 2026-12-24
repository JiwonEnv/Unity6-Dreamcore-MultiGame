using UnityEngine;

namespace DreamMovers
{
    /// <summary>The dotted line a drawn shot would take, up to the first thing in its way, and a ring there. Only its shooter sees it.</summary>
    public class DMShotPath
    {
        const int Dots = 40;
        /// <summary>Between two dots (m).</summary>
        const float Spacing = 0.4f;

        readonly GameObject root = new GameObject("Shot Path");
        readonly Transform[] dots = new Transform[Dots];
        readonly Transform landing;
        readonly Material material;

        /// <param name="material">Unlit: it has to be seen in a dark room, too.</param>
        public DMShotPath(Material material)
        {
            this.material = material;
            for (int i = 0; i < Dots; i++)
            {
                dots[i] = Mark("Dot", DMShape.Sphere, Vector3.one);
            }
            landing = Mark("Landing", DMShape.Cylinder, new Vector3(0.1f, 0.006f, 0.1f));
        }

        Transform Mark(string name, DMShape shape, Vector3 size)
        {
            MeshRenderer mark = DMShapes.AddPart(root.transform, name, shape, Vector3.zero, size, Color.white, 1f);
            mark.sharedMaterial = material;
            mark.SetPropertyBlock(null);
            mark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mark.receiveShadows = false;
            return mark.transform;
        }

        public bool IsShown => root.activeSelf;
        public Vector3 Landing => landing.position;

        public void Show(Vector3 from, Vector3 velocity, Vector3 gravity, Transform by, Transform weapon)
        {
            root.SetActive(true);
            Vector3 at = from;
            bool stopped = false;
            float secondsPerDot = Spacing / Mathf.Max(velocity.magnitude, 1f);
            for (int i = 0; i < Dots; i++)
            {
                float time = (i + 1) * secondsPerDot;
                Vector3 next = from + velocity * time + gravity * (0.5f * time * time);
                if (!stopped && DMPhysics.Linecast(at, next, by, weapon, out RaycastHit hit))
                {
                    stopped = true;
                    landing.SetPositionAndRotation(hit.point + hit.normal * 0.01f, Quaternion.FromToRotation(Vector3.up, hit.normal));
                }
                dots[i].gameObject.SetActive(!stopped);
                dots[i].position = next;
                // Bigger further away, so they stay readable.
                dots[i].localScale = Vector3.one * Mathf.Lerp(0.014f, 0.09f, (float)i / Dots);
                at = next;
            }
            landing.gameObject.SetActive(stopped);
        }

        public void Hide()
        {
            if (root.activeSelf)
            {
                root.SetActive(false);
            }
        }

        public void Destroy()
        {
            if (root != null)
            {
                Object.Destroy(root);
            }
        }
    }
}
