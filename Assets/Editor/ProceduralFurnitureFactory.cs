using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ARInteriorDesigner.Editor
{
    public static class ProceduralFurnitureFactory
    {
        public static FurnitureCatalog GenerateCatalogAndPrefabs(ProceduralTexturesAndMaterials.MaterialSet mats)
        {
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/Prefabs/Furniture");
            ProceduralTexturesAndMaterials.EnsureFolder("Assets/ScriptableObjects");

            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>("Assets/ScriptableObjects/FurnitureCatalog.asset");
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();
                AssetDatabase.CreateAsset(catalog, "Assets/ScriptableObjects/FurnitureCatalog.asset");
            }
            catalog.items = new List<FurnitureCatalogItem>();

            catalog.items.Add(BuildFurnitureEntry(
                "nordic_sofa", "Nordic 3-Seater Sofa", FurnitureCategory.Seating, "Scandinavian",
                new Vector3(2.10f, 0.90f, 0.82f), new Color(0.22f, 0.74f, 0.97f),
                mats, BuildNordicSofa));

            catalog.items.Add(BuildFurnitureEntry(
                "velvet_armchair", "Emerald Velvet Armchair", FurnitureCategory.Seating, "Mid-Century",
                new Vector3(0.84f, 0.82f, 0.80f), new Color(0.06f, 0.73f, 0.51f),
                mats, BuildVelvetArmchair));

            catalog.items.Add(BuildFurnitureEntry(
                "oak_coffee_table", "Oak Coffee Table", FurnitureCategory.Tables, "Minimalist",
                new Vector3(1.20f, 0.65f, 0.44f), new Color(0.85f, 0.62f, 0.35f),
                mats, BuildOakCoffeeTable));

            catalog.items.Add(BuildFurnitureEntry(
                "dining_set", "Dining Table & Chairs", FurnitureCategory.Tables, "Contemporary",
                new Vector3(1.70f, 1.15f, 0.76f), new Color(0.62f, 0.46f, 0.33f),
                mats, BuildDiningSet));

            catalog.items.Add(BuildFurnitureEntry(
                "platform_bed", "Platform Double Bed", FurnitureCategory.Bedroom, "Modern Cozy",
                new Vector3(1.68f, 2.12f, 1.05f), new Color(0.58f, 0.69f, 0.61f),
                mats, BuildPlatformBed));

            catalog.items.Add(BuildFurnitureEntry(
                "minimal_wardrobe", "Oak & Brass Wardrobe", FurnitureCategory.Storage, "Japandi",
                new Vector3(1.20f, 0.58f, 2.05f), new Color(0.76f, 0.58f, 0.40f),
                mats, BuildMinimalWardrobe));

            catalog.items.Add(BuildFurnitureEntry(
                "arc_floor_lamp", "Brass Arc Floor Lamp", FurnitureCategory.Decor, "Modern Brass",
                new Vector3(0.46f, 0.65f, 1.82f), new Color(0.95f, 0.76f, 0.32f),
                mats, BuildArcFloorLamp));

            catalog.items.Add(BuildFurnitureEntry(
                "monstera_planter", "Potted Monstera Plant", FurnitureCategory.Decor, "Botanical",
                new Vector3(0.58f, 0.58f, 0.96f), new Color(0.18f, 0.64f, 0.36f),
                mats, BuildMonsteraPlanter));

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static FurnitureCatalogItem BuildFurnitureEntry(
            string id,
            string displayName,
            FurnitureCategory category,
            string styleTag,
            Vector3 dims,
            Color accentColor,
            ProceduralTexturesAndMaterials.MaterialSet mats,
            Action<GameObject, ProceduralTexturesAndMaterials.MaterialSet> builder)
        {
            var root = new GameObject(id);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            var modelGroup = new GameObject("Geometry");
            modelGroup.transform.SetParent(root.transform, false);
            builder(modelGroup, mats);

            // Soft grounded contact shadow quad
            AddContactShadow(root.transform, dims.x * 1.18f, dims.y * 1.18f, mats.SoftShadow);

            // Fitted BoxCollider for crisp tap-to-select raycasting
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, dims.z * 0.5f, 0f);
            col.size = new Vector3(dims.x, dims.z, dims.y);

            root.AddComponent<PlacedFurnitureItem>();

            string prefabPath = $"Assets/Prefabs/Furniture/{id}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            // Render crisp 3D studio thumbnail of the actual geometry
            Sprite thumb = RenderStudioThumbnail(root, dims, $"Assets/Textures/Thumbnails/Thumb_{id}.png");

            UnityEngine.Object.DestroyImmediate(root);

            return new FurnitureCatalogItem
            {
                id = id,
                displayName = displayName,
                category = category,
                styleTag = styleTag,
                dimensionsMeters = dims,
                prefab = prefab,
                thumbnail = thumb,
                accentColor = accentColor
            };
        }

        private static void BuildNordicSofa(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // 4 Tapered Oak Legs
            AddCylinder(p, "Leg_FL", new Vector3(-0.94f, 0.08f,  0.34f), new Vector3(0.055f, 0.08f, 0.055f), m.OakWood, new Vector3(6f, 0f, 6f));
            AddCylinder(p, "Leg_FR", new Vector3( 0.94f, 0.08f,  0.34f), new Vector3(0.055f, 0.08f, 0.055f), m.OakWood, new Vector3(6f, 0f, -6f));
            AddCylinder(p, "Leg_BL", new Vector3(-0.94f, 0.08f, -0.34f), new Vector3(0.055f, 0.08f, 0.055f), m.OakWood, new Vector3(-6f, 0f, 6f));
            AddCylinder(p, "Leg_BR", new Vector3( 0.94f, 0.08f, -0.34f), new Vector3(0.055f, 0.08f, 0.055f), m.OakWood, new Vector3(-6f, 0f, -6f));

            // Oak Plinth Rail + Upholstered Base
            AddBox(p, "WoodFrame", new Vector3(0f, 0.19f, 0f), new Vector3(2.04f, 0.06f, 0.84f), m.OakWood);
            AddBox(p, "BaseDeck", new Vector3(0f, 0.27f, 0.02f), new Vector3(2.02f, 0.10f, 0.82f), m.BoucleCream);

            // 3 Seat Cushions
            for (int i = -1; i <= 1; i++)
            {
                AddBox(p, $"SeatCushion_{i + 1}", new Vector3(i * 0.59f, 0.39f, 0.05f), new Vector3(0.57f, 0.14f, 0.72f), m.BoucleCream);
            }

            // Backrest + Armrests
            AddBox(p, "BackFrame", new Vector3(0f, 0.56f, -0.34f), new Vector3(2.06f, 0.52f, 0.16f), m.BoucleCream);
            AddBox(p, "Arm_Left", new Vector3(-0.96f, 0.45f, 0f), new Vector3(0.16f, 0.38f, 0.86f), m.BoucleCream);
            AddBox(p, "Arm_Right", new Vector3(0.96f, 0.45f, 0f), new Vector3(0.16f, 0.38f, 0.86f), m.BoucleCream);

            // 3 Back Cushions + 2 Accent Throw Pillows
            for (int i = -1; i <= 1; i++)
            {
                AddBox(p, $"BackCushion_{i + 1}", new Vector3(i * 0.59f, 0.58f, -0.19f), new Vector3(0.56f, 0.34f, 0.15f), m.BoucleCream, new Vector3(-8f, 0f, 0f));
            }
            AddBox(p, "Pillow_Left", new Vector3(-0.74f, 0.55f, -0.05f), new Vector3(0.28f, 0.28f, 0.11f), m.TerracottaPillow, new Vector3(-12f, 22f, 8f));
            AddBox(p, "Pillow_Right", new Vector3(0.74f, 0.55f, -0.05f), new Vector3(0.28f, 0.28f, 0.11f), m.WarmSageFabric, new Vector3(-12f, -22f, -8f));
        }

        private static void BuildVelvetArmchair(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // Walnut Legs with Brass Tips
            Vector2[] legOffsets = { new(-0.31f, 0.28f), new(0.31f, 0.28f), new(-0.31f, -0.28f), new(0.31f, -0.28f) };
            for (int i = 0; i < legOffsets.Length; i++)
            {
                AddCylinder(p, $"Leg_{i}", new Vector3(legOffsets[i].x, 0.12f, legOffsets[i].y), new Vector3(0.045f, 0.12f, 0.045f), m.WalnutWood);
                AddCylinder(p, $"BrassTip_{i}", new Vector3(legOffsets[i].x, 0.025f, legOffsets[i].y), new Vector3(0.048f, 0.025f, 0.048f), m.BrushedBrass);
            }

            // Velvet Seat, Backrest & Rounded Arms
            AddBox(p, "SeatBase", new Vector3(0f, 0.29f, 0.02f), new Vector3(0.74f, 0.12f, 0.72f), m.EmeraldVelvet);
            AddBox(p, "SeatCushion", new Vector3(0f, 0.41f, 0.04f), new Vector3(0.60f, 0.13f, 0.62f), m.EmeraldVelvet);
            AddBox(p, "Backrest", new Vector3(0f, 0.56f, -0.28f), new Vector3(0.76f, 0.48f, 0.16f), m.EmeraldVelvet, new Vector3(-7f, 0f, 0f));
            AddBox(p, "Arm_L", new Vector3(-0.35f, 0.47f, 0f), new Vector3(0.12f, 0.28f, 0.70f), m.EmeraldVelvet);
            AddBox(p, "Arm_R", new Vector3(0.35f, 0.47f, 0f), new Vector3(0.12f, 0.28f, 0.70f), m.EmeraldVelvet);
            AddBox(p, "LumbarPillow", new Vector3(0f, 0.54f, -0.13f), new Vector3(0.38f, 0.22f, 0.10f), m.BoucleCream, new Vector3(-14f, 0f, 0f));
        }

        private static void BuildOakCoffeeTable(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // Angled Oak Legs
            AddCylinder(p, "Leg_FL", new Vector3(-0.48f, 0.20f,  0.22f), new Vector3(0.045f, 0.20f, 0.045f), m.OakWood, new Vector3(5f, 0f, 5f));
            AddCylinder(p, "Leg_FR", new Vector3( 0.48f, 0.20f,  0.22f), new Vector3(0.045f, 0.20f, 0.045f), m.OakWood, new Vector3(5f, 0f, -5f));
            AddCylinder(p, "Leg_BL", new Vector3(-0.48f, 0.20f, -0.22f), new Vector3(0.045f, 0.20f, 0.045f), m.OakWood, new Vector3(-5f, 0f, 5f));
            AddCylinder(p, "Leg_BR", new Vector3( 0.48f, 0.20f, -0.22f), new Vector3(0.045f, 0.20f, 0.045f), m.OakWood, new Vector3(-5f, 0f, -5f));

            // Lower Shelf & Main Tabletop
            AddBox(p, "LowerShelf", new Vector3(0f, 0.15f, 0f), new Vector3(0.96f, 0.025f, 0.46f), m.OakWood);
            AddBox(p, "TableTop", new Vector3(0f, 0.415f, 0f), new Vector3(1.20f, 0.045f, 0.64f), m.OakWood);

            // Styling Decor on Top (Ceramic Tray + Art Book + Vase)
            AddCylinder(p, "CeramicTray", new Vector3(-0.22f, 0.448f, 0.04f), new Vector3(0.28f, 0.012f, 0.28f), m.MatteCeramic);
            AddCylinder(p, "Vase", new Vector3(-0.22f, 0.515f, 0.04f), new Vector3(0.09f, 0.065f, 0.09f), m.TerracottaPot);
            AddBox(p, "DesignBook", new Vector3(0.25f, 0.455f, -0.04f), new Vector3(0.26f, 0.032f, 0.20f), m.CharcoalLinen, new Vector3(0f, -12f, 0f));
        }

        private static void BuildDiningSet(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // Dining Table
            AddBox(p, "TableTop", new Vector3(0f, 0.74f, 0f), new Vector3(1.50f, 0.045f, 0.90f), m.WalnutWood);
            AddBox(p, "Apron", new Vector3(0f, 0.69f, 0f), new Vector3(1.36f, 0.06f, 0.76f), m.WalnutWood);
            Vector2[] tLegs = { new(-0.65f, 0.35f), new(0.65f, 0.35f), new(-0.65f, -0.35f), new(0.65f, -0.35f) };
            for (int i = 0; i < tLegs.Length; i++)
                AddBox(p, $"TableLeg_{i}", new Vector3(tLegs[i].x, 0.36f, tLegs[i].y), new Vector3(0.055f, 0.72f, 0.055f), m.MatteBlackMetal);

            // 4 Chairs (2 on front side, 2 on back side)
            BuildDiningChair(p, "Chair_1", new Vector3(-0.38f, 0f, -0.44f), 0f, m);
            BuildDiningChair(p, "Chair_2", new Vector3( 0.38f, 0f, -0.44f), 0f, m);
            BuildDiningChair(p, "Chair_3", new Vector3(-0.38f, 0f,  0.44f), 180f, m);
            BuildDiningChair(p, "Chair_4", new Vector3( 0.38f, 0f,  0.44f), 180f, m);
        }

        private static void BuildDiningChair(GameObject parent, string name, Vector3 localPos, float yaw, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            var chair = new GameObject(name);
            chair.transform.SetParent(parent.transform, false);
            chair.transform.localPosition = localPos;
            chair.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Vector2[] cLegs = { new(-0.18f, 0.17f), new(0.18f, 0.17f), new(-0.18f, -0.17f), new(0.18f, -0.17f) };
            for (int i = 0; i < cLegs.Length; i++)
                AddCylinder(chair, $"Leg_{i}", new Vector3(cLegs[i].x, 0.22f, cLegs[i].y), new Vector3(0.032f, 0.22f, 0.032f), m.MatteBlackMetal);

            AddBox(chair, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.05f, 0.40f), m.BoucleCream);
            AddBox(chair, "BackPost_L", new Vector3(-0.17f, 0.62f, -0.18f), new Vector3(0.03f, 0.34f, 0.03f), m.MatteBlackMetal);
            AddBox(chair, "BackPost_R", new Vector3( 0.17f, 0.62f, -0.18f), new Vector3(0.03f, 0.34f, 0.03f), m.MatteBlackMetal);
            AddBox(chair, "BackRest", new Vector3(0f, 0.74f, -0.18f), new Vector3(0.41f, 0.16f, 0.045f), m.BoucleCream);
        }

        private static void BuildPlatformBed(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // Platform Frame & Legs
            AddBox(p, "Leg_FL", new Vector3(-0.74f, 0.08f,  0.94f), new Vector3(0.07f, 0.16f, 0.07f), m.OakWood);
            AddBox(p, "Leg_FR", new Vector3( 0.74f, 0.08f,  0.94f), new Vector3(0.07f, 0.16f, 0.07f), m.OakWood);
            AddBox(p, "Leg_BL", new Vector3(-0.74f, 0.08f, -0.94f), new Vector3(0.07f, 0.16f, 0.07f), m.OakWood);
            AddBox(p, "Leg_BR", new Vector3( 0.74f, 0.08f, -0.94f), new Vector3(0.07f, 0.16f, 0.07f), m.OakWood);
            AddBox(p, "PlatformBase", new Vector3(0f, 0.21f, 0f), new Vector3(1.66f, 0.12f, 2.08f), m.OakWood);

            // Upholstered Headboard
            AddBox(p, "Headboard", new Vector3(0f, 0.64f, -0.98f), new Vector3(1.68f, 0.82f, 0.12f), m.CharcoalLinen);

            // Mattress + Duvet + Throw Blanket
            AddBox(p, "Mattress", new Vector3(0f, 0.38f, 0.04f), new Vector3(1.54f, 0.22f, 1.94f), m.BoucleCream);
            AddBox(p, "Duvet", new Vector3(0f, 0.40f, 0.28f), new Vector3(1.58f, 0.23f, 1.44f), m.WarmSageFabric);
            AddBox(p, "ThrowBlanket", new Vector3(0f, 0.415f, 0.74f), new Vector3(1.60f, 0.24f, 0.42f), m.CharcoalLinen);

            // 2 Sleeping Pillows + Accent Cushion
            AddBox(p, "Pillow_L", new Vector3(-0.39f, 0.54f, -0.68f), new Vector3(0.62f, 0.13f, 0.38f), m.BoucleCream, new Vector3(14f, 0f, 0f));
            AddBox(p, "Pillow_R", new Vector3( 0.39f, 0.54f, -0.68f), new Vector3(0.62f, 0.13f, 0.38f), m.BoucleCream, new Vector3(14f, 0f, 0f));
            AddBox(p, "AccentPillow", new Vector3(0f, 0.56f, -0.50f), new Vector3(0.45f, 0.16f, 0.16f), m.TerracottaPillow, new Vector3(16f, 0f, 0f));
        }

        private static void BuildMinimalWardrobe(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // Plinth Base & Main Cabinet
            AddBox(p, "Plinth", new Vector3(0f, 0.04f, 0f), new Vector3(1.14f, 0.08f, 0.52f), m.WalnutWood);
            AddBox(p, "CabinetBody", new Vector3(0f, 1.05f, 0f), new Vector3(1.18f, 1.94f, 0.54f), m.OakWood);
            AddBox(p, "TopCornice", new Vector3(0f, 2.03f, 0f), new Vector3(1.20f, 0.04f, 0.56f), m.OakWood);

            // Dual Front Doors + Center Seam + Long Brass Handles
            AddBox(p, "Door_Left", new Vector3(-0.292f, 1.05f, 0.275f), new Vector3(0.575f, 1.90f, 0.025f), m.OakWood);
            AddBox(p, "Door_Right", new Vector3(0.292f, 1.05f, 0.275f), new Vector3(0.575f, 1.90f, 0.025f), m.OakWood);
            AddBox(p, "Handle_Left", new Vector3(-0.045f, 1.05f, 0.298f), new Vector3(0.018f, 0.55f, 0.022f), m.BrushedBrass);
            AddBox(p, "Handle_Right", new Vector3(0.045f, 1.05f, 0.298f), new Vector3(0.018f, 0.55f, 0.022f), m.BrushedBrass);
        }

        private static void BuildArcFloorLamp(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // Heavy Marble/Ceramic Base
            AddCylinder(p, "Base", new Vector3(0f, 0.025f, -0.16f), new Vector3(0.32f, 0.025f, 0.32f), m.MatteCeramic);

            // Vertical Stem + Angled Upper Arm + Pendant Drop
            AddCylinder(p, "LowerStem", new Vector3(0f, 0.65f, -0.16f), new Vector3(0.028f, 0.62f, 0.028f), m.BrushedBrass);
            AddCylinder(p, "MidArc", new Vector3(0f, 1.44f, -0.02f), new Vector3(0.024f, 0.24f, 0.024f), m.BrushedBrass, new Vector3(32f, 0f, 0f));
            AddCylinder(p, "TopArm", new Vector3(0f, 1.69f, 0.16f), new Vector3(0.022f, 0.18f, 0.022f), m.BrushedBrass, new Vector3(68f, 0f, 0f));
            AddCylinder(p, "ShadeDrop", new Vector3(0f, 1.62f, 0.28f), new Vector3(0.016f, 0.08f, 0.016f), m.BrushedBrass);

            // Warm Emissive Fabric Drum Shade
            AddCylinder(p, "LampShade", new Vector3(0f, 1.47f, 0.28f), new Vector3(0.36f, 0.14f, 0.36f), m.WarmLampShade);
        }

        private static void BuildMonsteraPlanter(GameObject p, ProceduralTexturesAndMaterials.MaterialSet m)
        {
            // Woven Round Accent Rug under Planter + Planter Pot
            AddCylinder(p, "PlanterPot", new Vector3(0f, 0.17f, 0f), new Vector3(0.34f, 0.17f, 0.34f), m.TerracottaPot);
            AddCylinder(p, "PotRim", new Vector3(0f, 0.33f, 0f), new Vector3(0.36f, 0.022f, 0.36f), m.TerracottaPot);
            AddCylinder(p, "Soil", new Vector3(0f, 0.31f, 0f), new Vector3(0.31f, 0.015f, 0.31f), m.DarkSoil);

            // Lush Arranged Stems & Monstera-inspired Foliage Blades
            float[] yaws = { 0f, 52f, 110f, 168f, 225f, 290f, 330f };
            float[] tilts = { 28f, 40f, 34f, 46f, 32f, 42f, 20f };
            float[] heights = { 0.72f, 0.60f, 0.84f, 0.56f, 0.78f, 0.64f, 0.90f };

            for (int i = 0; i < yaws.Length; i++)
            {
                var stemPivot = new GameObject($"LeafBranch_{i}");
                stemPivot.transform.SetParent(p.transform, false);
                stemPivot.transform.localPosition = new Vector3(0f, 0.31f, 0f);
                stemPivot.transform.localRotation = Quaternion.Euler(tilts[i], yaws[i], 0f);

                float len = heights[i] - 0.30f;
                AddCylinder(stemPivot, "Stem", new Vector3(0f, len * 0.5f, 0f), new Vector3(0.016f, len * 0.5f, 0.016f), m.MonsteraLeaf);
                AddSphere(stemPivot, "LeafBlade", new Vector3(0f, len, 0.08f), new Vector3(0.24f, 0.014f, 0.32f), m.MonsteraLeaf, new Vector3(28f, 0f, 0f));
            }
        }

        private static void AddSphere(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void AddContactShadow(Transform parent, float width, float depth, Material shadowMat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ContactShadow";
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0.002f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(width, depth, 1f);

            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = shadowMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void AddBox(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void AddCylinder(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Sprite RenderStudioThumbnail(GameObject targetRoot, Vector3 dims, string savePath)
        {
            const int res = 256;
            const int previewLayer = 31;

            var previewRoot = UnityEngine.Object.Instantiate(targetRoot);
            previewRoot.transform.position = new Vector3(500f, 500f, 500f);
            previewRoot.transform.rotation = Quaternion.identity;

            // Hide contact shadow in thumbnail render
            var shadow = previewRoot.transform.Find("ContactShadow");
            if (shadow != null) shadow.gameObject.SetActive(false);

            foreach (Transform t in previewRoot.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = previewLayer;
            }

            var camGo = new GameObject("ThumbCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.14f, 0.18f, 0.25f, 1f);
            cam.cullingMask = 1 << previewLayer;
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 30f;

            float maxDim = Mathf.Max(dims.x, Mathf.Max(dims.y, dims.z));
            Vector3 center = previewRoot.transform.position + new Vector3(0f, dims.z * 0.48f, 0f);
            Vector3 camOffset = new Vector3(0.85f, 0.58f, 1.15f).normalized * (maxDim * 2.15f + 0.35f);
            camGo.transform.position = center + camOffset;
            camGo.transform.LookAt(center);

            var lightGo = new GameObject("ThumbLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.4f;
            light.color = new Color(1f, 0.97f, 0.93f);
            light.cullingMask = 1 << previewLayer;
            lightGo.transform.rotation = Quaternion.Euler(42f, -145f, 0f);

            var rt = new RenderTexture(res, res, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.60f, 0.62f, 0.66f);
            cam.Render();
            ShaderUtil.allowAsyncCompilation = prevAsync;

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, res, res), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(savePath, png);

            UnityEngine.Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
            UnityEngine.Object.DestroyImmediate(lightGo);
            UnityEngine.Object.DestroyImmediate(previewRoot);

            AssetDatabase.ImportAsset(savePath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(savePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(savePath);
        }
    }
}
