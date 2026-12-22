using System;
using UnityEngine;

namespace DreamMovers
{
    /// <summary>One antique kept in the workshop, as written to the save file.</summary>
    [Serializable]
    public class DMStoredItem
    {
        public int id;
        public string name;
        public DMShape shape;
        public Vector3 size;
        public float massKg;
        public int fullValue;
        public int remaining;
        public int cracks;
        public int maxCracks;
        public Color tint;
        public float roughness;
        public float metallic;

        public static DMStoredItem From(DMValuable valuable)
        {
            DMValuableSpec spec = valuable.CurrentSpec;
            return new DMStoredItem
            {
                name = spec.Name.ToString(),
                shape = spec.Shape,
                size = spec.Size,
                massKg = spec.MassKg,
                fullValue = spec.Value,
                remaining = valuable.CurrentValue,
                cracks = valuable.Cracks,
                maxCracks = valuable.MaxCracks,
                tint = spec.Tint,
                roughness = spec.Roughness,
                metallic = spec.Metallic
            };
        }

        public DMMerchantItem ToMerchantItem() => new DMMerchantItem(id, name, fullValue, remaining, cracks, maxCracks);
    }
}
