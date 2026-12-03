using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARInteriorDesigner.Editor
{
    public static class ProceduralTexturesAndMaterials
    {
        public class MaterialSet
        {
            public Material OakWood;
            public Material WalnutWood;
            public Material BoucleCream;
            public Material CharcoalLinen;
            public Material EmeraldVelvet;
            public Material WarmSageFabric;
            public Material TerracottaPillow;
            public Material BrushedBrass;
            public Material MatteBlackMetal;
            public Material MatteCeramic;
            public Material WarmLampShade;
            public Material TerracottaPot;
            public Material MonsteraLeaf;
            public Material DarkSoil;
            public Material RugWoven;
            public Material SoftShadow;
            public Material FloorPlaneGrid;
            public Material ReticleCenter;
            public Material LineCyan;
            public Material LineEmerald;
        }

        public static Sprite RoundedCardSprite { get; private set; }
        public static Sprite CircleSprite { get; private set; }

        public static MaterialSet GenerateAll()
        {
            EnsureFolder("Assets/Textures");
            EnsureFolder("Assets/Textures/Thumbnails");
            EnsureFolder("Assets/Materials");

            Texture2D shadowTex = CreateSoftShadowTexture("Assets/Textures/SoftContactShadow.png", 256);
            Texture2D gridTex = CreateFloorDotGridTexture("Assets/Textures/FloorDotGrid.png", 256);
            Texture2D reticleTex = CreateReticleTexture("Assets/Textures/ReticleCenter.png", 256);
            Texture2D oakTex = CreateWoodGrainTexture("Assets/Textures/OakWoodGrain.png", 256,
                new Color(0.76f, 0.58f, 0.40f), new Color(0.62f, 0.44f, 0.28f));
            Texture2D walnutTex = CreateWoodGrainTexture("Assets/Textures/WalnutWoodGrain.png", 256,
                new Color(0.36f, 0.23f, 0.15f), new Color(0.24f, 0.14f, 0.09f));
            Texture2D fabricTex = CreateFabricWeaveTexture("Assets/Textures/FabricWeave.png", 128);

            RoundedCardSprite = CreateRoundedRectSprite("Assets/Textures/UI_RoundedCard.png", 128, 22);
            CircleSprite = CreateCircleSprite("Assets/Textures/UI_Circle.png", 64);

            var set = new MaterialSet
            {
                OakWood = CreateLitMaterial("Assets/Materials/OakWood.mat", Color.white, oakTex, 0.0f, 0.36f),
                WalnutWood = CreateLitMaterial("Assets/Materials/WalnutWood.mat", Color.white, walnutTex, 0.0f, 0.40f),
                BoucleCream = CreateLitMaterial("Assets/Materials/BoucleCream.mat", new Color(0.93f, 0.90f, 0.85f), fabricTex, 0.0f, 0.12f),
                CharcoalLinen = CreateLitMaterial("Assets/Materials/CharcoalLinen.mat", new Color(0.26f, 0.28f, 0.31f), fabricTex, 0.0f, 0.14f),
                EmeraldVelvet = CreateLitMaterial("Assets/Materials/EmeraldVelvet.mat", new Color(0.11f, 0.37f, 0.30f), fabricTex, 0.05f, 0.28f),
                WarmSageFabric = CreateLitMaterial("Assets/Materials/WarmSageFabric.mat", new Color(0.55f, 0.63f, 0.56f), fabricTex, 0.0f, 0.16f),
                TerracottaPillow = CreateLitMaterial("Assets/Materials/TerracottaPillow.mat", new Color(0.76f, 0.40f, 0.29f), fabricTex, 0.0f, 0.18f),
                BrushedBrass = CreateLitMaterial("Assets/Materials/BrushedBrass.mat", new Color(0.83f, 0.68f, 0.36f), null, 0.88f, 0.62f),
                MatteBlackMetal = CreateLitMaterial("Assets/Materials/MatteBlackMetal.mat", new Color(0.12f, 0.13f, 0.15f), null, 0.72f, 0.42f),
                MatteCeramic = CreateLitMaterial("Assets/Materials/MatteCeramic.mat", new Color(0.94f, 0.93f, 0.90f), null, 0.0f, 0.58f),
                WarmLampShade = CreateEmissiveLitMaterial("Assets/Materials/WarmLampShade.mat", new Color(0.97f, 0.93f, 0.84f), new Color(1.0f, 0.84f, 0.55f) * 0.45f, 0.18f),
                TerracottaPot = CreateLitMaterial("Assets/Materials/TerracottaPot.mat", new Color(0.73f, 0.42f, 0.30f), null, 0.0f, 0.28f),
                MonsteraLeaf = CreateLitMaterial("Assets/Materials/MonsteraLeaf.mat", new Color(0.15f, 0.43f, 0.22f), null, 0.0f, 0.38f),
                DarkSoil = CreateLitMaterial("Assets/Materials/DarkSoil.mat", new Color(0.20f, 0.14f, 0.10f), null, 0.0f, 0.08f),
                RugWoven = CreateLitMaterial("Assets/Materials/RugWoven.mat", new Color(0.84f, 0.80f, 0.74f), fabricTex, 0.0f, 0.08f),

                SoftShadow = CreateTransparentUnlitMaterial("Assets/Materials/SoftShadow.mat", new Color(0f, 0f, 0f, 0.52f), shadowTex),
                FloorPlaneGrid = CreateTransparentUnlitMaterial("Assets/Materials/FloorPlaneGrid.mat", new Color(0.22f, 0.74f, 0.97f, 0.26f), gridTex, new Vector2(1.4f, 1.4f)),
                ReticleCenter = CreateTransparentUnlitMaterial("Assets/Materials/ReticleCenter.mat", new Color(0.06f, 0.73f, 0.51f, 0.95f), reticleTex),
                LineCyan = CreateTransparentUnlitMaterial("Assets/Materials/LineCyan.mat", new Color(0.22f, 0.74f, 0.97f, 0.92f), null),
                LineEmerald = CreateTransparentUnlitMaterial("Assets/Materials/LineEmerald.mat", new Color(0.06f, 0.73f, 0.51f, 0.92f), null)
            };

            AssetDatabase.SaveAssets();
            return set;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static Material CreateLitMaterial(string assetPath, Color color, Texture2D mainTex, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveLitMaterial(string assetPath, Color baseColor, Color emissionColor, float smoothness)
        {
            Material mat = CreateLitMaterial(assetPath, baseColor, null, 0f, smoothness);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTransparentUnlitMaterial(string assetPath, Color color, Texture2D mainTex, Vector2? tiling = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            // Configure URP Transparent surface mode
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetFloat("_Cull", 0f); // Render double-sided for floor quads & lines
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetColor("_BaseColor", color);

            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
                if (tiling.HasValue)
                    mat.SetTextureScale("_BaseMap", tiling.Value);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D CreateSoftShadowTexture(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    // Superellipse falloff matches rectangular furniture bases better than pure circle
                    float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(dx), 2.4f) + Mathf.Pow(Mathf.Abs(dy), 2.4f), 1f / 2.4f);
                    float alpha = Mathf.Clamp01(1f - Mathf.SmoothStep(0.28f, 0.98f, r));
                    alpha *= alpha;
                    tex.SetPixel(x, y, new Color(0.02f, 0.02f, 0.03f, alpha));
                }
            }
            tex.Apply();
            return SaveAndImportTexture(tex, path, false, TextureWrapMode.Clamp);
        }

        private static Texture2D CreateFloorDotGridTexture(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;

                    // Subtle grid lines + crisp dots at intersections
                    float gx = Mathf.Abs(((u * 4f) % 1f) - 0.5f);
                    float gy = Mathf.Abs(((v * 4f) % 1f) - 0.5f);

                    float lineAlpha = (gx > 0.482f || gy > 0.482f) ? 0.14f : 0.03f;

                    float dx = (u * 4f - Mathf.Round(u * 4f));
                    float dy = (v * 4f - Mathf.Round(v * 4f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float dotAlpha = dist < 0.09f ? Mathf.SmoothStep(0.09f, 0.03f, dist) * 0.65f : 0f;

                    float a = Mathf.Max(lineAlpha, dotAlpha);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return SaveAndImportTexture(tex, path, false, TextureWrapMode.Repeat);
        }

        private static Texture2D CreateReticleTexture(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);

                    float outerRing = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.84f) * 18f);
                    float innerDot = dist < 0.14f ? Mathf.SmoothStep(0.14f, 0.08f, dist) : 0f;
                    float ticks = 0f;
                    if (dist > 0.58f && dist < 0.94f && (Mathf.Abs(nx) < 0.04f || Mathf.Abs(ny) < 0.04f))
                        ticks = 0.85f;

                    float alpha = Mathf.Max(outerRing, Mathf.Max(innerDot, ticks));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return SaveAndImportTexture(tex, path, false, TextureWrapMode.Clamp);
        }

        private static Texture2D CreateWoodGrainTexture(string path, int size, Color lightWood, Color darkWood)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float wave = Mathf.PerlinNoise(u * 3.5f, v * 18f) * 0.65f +
                                 Mathf.Sin((u * 26f + Mathf.PerlinNoise(u * 4f, v * 4f) * 3f)) * 0.18f + 0.25f;
                    Color c = Color.Lerp(darkWood, lightWood, Mathf.Clamp01(wave));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return SaveAndImportTexture(tex, path, false, TextureWrapMode.Repeat);
        }

        private static Texture2D CreateFabricWeaveTexture(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float threadA = ((x % 4) < 2) ? 0.96f : 0.88f;
                    float threadB = ((y % 4) < 2) ? 0.96f : 0.88f;
                    float grain = Mathf.PerlinNoise(x * 0.22f, y * 0.22f) * 0.08f;
                    float v = Mathf.Clamp01((threadA + threadB) * 0.5f - 0.04f + grain);
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            return SaveAndImportTexture(tex, path, false, TextureWrapMode.Repeat);
        }

        private static Sprite CreateRoundedRectSprite(string path, int size, int cornerRadius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = 0f;
                    float dy = 0f;
                    if (x < cornerRadius) dx = cornerRadius - x;
                    else if (x >= size - cornerRadius) dx = x - (size - cornerRadius - 1);

                    if (y < cornerRadius) dy = cornerRadius - y;
                    else if (y >= size - cornerRadius) dy = y - (size - cornerRadius - 1);

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(cornerRadius + 0.5f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteBorder = new Vector4(cornerRadius, cornerRadius, cornerRadius, cornerRadius);
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite CreateCircleSprite(string path, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(center - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Texture2D SaveAndImportTexture(Texture2D tex, string path, bool isSprite, TextureWrapMode wrapMode)
        {
            byte[] bytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.wrapMode = wrapMode;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
