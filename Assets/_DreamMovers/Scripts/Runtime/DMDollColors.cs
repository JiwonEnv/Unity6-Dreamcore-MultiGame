using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>
    /// Colors the parts of a doll that shares one body: outfit, ears and buttons each take one color.
    /// Every tinted part has a grey texture, so the color shows as it is picked. Patches and thread keep their own material.
    /// </summary>
    [ExecuteAlways]
    public sealed class DMDollColors : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Serializable]
        public struct Part
        {
            public string name;
            public Renderer renderer;
            public int materialIndex;
            public Color color;
        }

        [SerializeField] Part[] parts = Array.Empty<Part>();

        public void Setup(Part[] tinted)
        {
            parts = tinted;
            Apply();
        }

        public void AddPart(Part part)
        {
            Array.Resize(ref parts, parts.Length + 1);
            parts[^1] = part;
            Apply();
        }

        public void SetColor(string part, Color color)
        {
            int i = Array.FindIndex(parts, p => p.name == part);
            if (i < 0) throw new ArgumentException($"{name} has no part called {part}");
            parts[i].color = color;
            Apply();
        }

        void OnEnable() => Apply();

        void OnValidate() => Apply();

        void Apply()
        {
            var block = new MaterialPropertyBlock();
            foreach (Part part in parts)
            {
                if (part.renderer == null) continue;
                block.SetColor(BaseColor, part.color);
                part.renderer.SetPropertyBlock(block, part.materialIndex);
            }
        }
    }
}
