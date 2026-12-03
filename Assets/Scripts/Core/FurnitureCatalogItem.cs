using System;
using UnityEngine;

namespace ARInteriorDesigner
{
    public enum FurnitureCategory
    {
        All = 0,
        Seating = 1,
        Tables = 2,
        Bedroom = 3,
        Storage = 4,
        Decor = 5
    }

    [Serializable]
    public class FurnitureCatalogItem
    {
        public string id;
        public string displayName;
        public FurnitureCategory category;
        public string styleTag;
        [Tooltip("Real-world dimensions (Width, Depth, Height) in meters at 1.0x scale.")]
        public Vector3 dimensionsMeters = new Vector3(1f, 1f, 1f);
        public GameObject prefab;
        public Sprite thumbnail;
        public Color accentColor = new Color(0.22f, 0.74f, 0.97f, 1f);

        public string FormatDimensionsCm(float scale = 1f)
        {
            int w = Mathf.RoundToInt(dimensionsMeters.x * scale * 100f);
            int d = Mathf.RoundToInt(dimensionsMeters.y * scale * 100f);
            int h = Mathf.RoundToInt(dimensionsMeters.z * scale * 100f);
            return $"{w} \u00d7 {d} \u00d7 {h} cm";
        }
    }
}
