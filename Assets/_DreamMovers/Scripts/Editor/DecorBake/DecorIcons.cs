using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamMovers.Editor
{
    /// <summary>
    /// A small picture of each baked decor for the shop and dressing screens, saved as a file at bake time, so those
    /// screens can list hundreds of decor without loading their models or atlases. Taken in a preview scene of its own,
    /// so the open scene is not touched. Needs a graphics device (not -nographics).
    /// </summary>
    public static class DecorIcons
    {
        const float FieldOfView = 20f;

        /// <summary>Saves the picture of one decor, as it looks with the baked meshes and the atlas material.</summary>
        public static Texture2D Take(DMDecorAtlas atlas, DMDecorEntry entry, string path, int pixels)
        {
            Scene studio = EditorSceneManager.NewPreviewScene();
            RenderTexture target = null;
            try
            {
                var decor = (GameObject)Object.Instantiate(entry.model);
                SceneManager.MoveGameObjectToScene(decor, studio);
                DecorPrefabs.Swap(decor, DecorPrefabs.MapOf(atlas));
                Bounds bounds = Measure(decor);
                if (bounds.size == Vector3.zero)
                {
                    return null;
                }

                target = new RenderTexture(pixels, pixels, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                Camera camera = Eye(studio, target);
                // From the front (+z) a little to the side and above, like the collection's pictures.
                Quaternion towards = Quaternion.Euler(12f, 205f, 0f);
                float distance = bounds.extents.magnitude / Mathf.Sin(FieldOfView * 0.5f * Mathf.Deg2Rad);
                camera.transform.SetPositionAndRotation(bounds.center - towards * Vector3.forward * distance, towards);
                camera.nearClipPlane = Mathf.Max(0.01f, distance * 0.05f);
                camera.farClipPlane = distance * 3f;
                camera.Render();

                RenderTexture before = RenderTexture.active;
                RenderTexture.active = target;
                var picture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false);
                picture.ReadPixels(new Rect(0, 0, pixels, pixels), 0, 0);
                picture.Apply();
                RenderTexture.active = before;
                System.IO.File.WriteAllBytes(path, picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
            }
            finally
            {
                if (target != null)
                {
                    target.Release();
                    Object.DestroyImmediate(target);
                }
                EditorSceneManager.ClosePreviewScene(studio);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = Mathf.Max(32, pixels);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Bounds Measure(GameObject decor)
        {
            Renderer[] renderers = decor.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return default;
            }
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return bounds;
        }

        /// <summary>A camera on a see-through background with a warm lamp beside it, both in the preview scene.</summary>
        static Camera Eye(Scene studio, RenderTexture target)
        {
            var eye = new GameObject("Eye", typeof(Camera));
            SceneManager.MoveGameObjectToScene(eye, studio);
            Camera camera = eye.GetComponent<Camera>();
            camera.enabled = false;
            camera.scene = studio;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            // Keeps the see-through background: the formats for HDR have none.
            camera.allowHDR = false;
            camera.fieldOfView = FieldOfView;
            camera.targetTexture = target;

            var lamp = new GameObject("Lamp", typeof(Light)).GetComponent<Light>();
            SceneManager.MoveGameObjectToScene(lamp.gameObject, studio);
            lamp.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
            lamp.type = LightType.Directional;
            lamp.intensity = 1.6f;
            lamp.color = new Color(1f, 0.94f, 0.85f);
            return camera;
        }
    }
}
