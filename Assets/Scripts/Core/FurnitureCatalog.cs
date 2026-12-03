using System.Collections.Generic;
using UnityEngine;

namespace ARInteriorDesigner
{
    [CreateAssetMenu(fileName = "FurnitureCatalog", menuName = "AR Interior Designer/Furniture Catalog")]
    public class FurnitureCatalog : ScriptableObject
    {
        public List<FurnitureCatalogItem> items = new List<FurnitureCatalogItem>();

        public List<FurnitureCatalogItem> GetByCategory(FurnitureCategory category)
        {
            if (category == FurnitureCategory.All)
                return items;

            var filtered = new List<FurnitureCatalogItem>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].category == category)
                    filtered.Add(items[i]);
            }
            return filtered;
        }
    }
}
