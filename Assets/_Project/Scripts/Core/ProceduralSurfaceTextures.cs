using System.Collections.Generic;
using UnityEngine;

namespace WaterParty.Core
{
    public static class ProceduralSurfaceTextures
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material GetCarWashTile() => GetOrCreate("CarWashTile", () =>
            BuildLitMat(MakePitchFloorTex(new Color(0.20f, 0.62f, 0.86f), new Color(0.28f, 0.70f, 0.92f), new Color(1f, 0.55f, 0.22f), new Color(0.22f, 0.85f, 1f)), 0.84f, 0.05f, 1f));

        public static Material GetCarWashWall() => GetOrCreate("CarWashWall", () =>
            BuildLitMat(MakeTileTex(new Color(0.88f, 0.95f, 1f), new Color(0.20f, 0.72f, 0.95f), 2), 0.72f, 0.05f, 6f));

        public static Material GetKitchenTile() => GetOrCreate("KitchenTile", () =>
            BuildLitMat(MakePitchFloorTex(new Color(0.95f, 0.89f, 0.78f), new Color(0.86f, 0.77f, 0.64f), new Color(1f, 0.52f, 0.20f), new Color(0.22f, 0.76f, 0.98f)), 0.70f, 0.02f, 1f));

        public static Material GetKitchenWall() => GetOrCreate("KitchenWall", () =>
            BuildLitMat(MakeTileTex(new Color(0.98f, 0.93f, 0.84f), new Color(0.90f, 0.58f, 0.30f), 4), 0.60f, 0.02f, 6f));

        public static Material GetBrushedSteel() => GetOrCreate("BrushedSteel", () =>
            BuildLitMat(MakeBrushedMetalTex(new Color(0.82f, 0.85f, 0.89f)), 0.88f, 0.82f, 2f));

        public static Material GetBoilingSoup() => GetOrCreate("BoilingSoup", () =>
            BuildLitMat(MakeBubbleTex(new Color(0.92f, 0.26f, 0.12f), new Color(1f, 0.64f, 0.22f)), 0.78f, 0.0f, 2f));

        public static Material GetSpongeYellow() => GetOrCreate("SpongeYellow", () =>
            BuildLitMat(MakePorousTex(new Color(1f, 0.84f, 0.14f), new Color(0.80f, 0.58f, 0.05f)), 0.20f, 0.0f, 3f));

        public static Material GetSpongeGreen() => GetOrCreate("SpongeGreen", () =>
            BuildLitMat(MakePorousTex(new Color(0.16f, 0.56f, 0.24f), new Color(0.08f, 0.32f, 0.12f)), 0.15f, 0.0f, 4f));

        public static Material GetCrackedIce() => GetOrCreate("CrackedIce", () =>
            BuildLitMat(MakeIceTex(new Color(0.64f, 0.92f, 1f), new Color(0.94f, 0.99f, 1f)), 0.95f, 0.10f, 7f));

        public static Material GetShipWood() => GetOrCreate("ShipWood", () =>
            BuildLitMat(MakeWoodTex(new Color(0.52f, 0.32f, 0.16f), new Color(0.34f, 0.20f, 0.09f)), 0.42f, 0.0f, 5f));

        public static Material GetOceanWater() => GetOrCreate("OceanWater", () =>
            BuildLitMat(MakeWaveTex(new Color(0.05f, 0.42f, 0.72f), new Color(0.28f, 0.76f, 0.96f)), 0.92f, 0.05f, 22f));

        public static Material GetAsphalt() => GetOrCreate("Asphalt", () =>
            BuildLitMat(MakePorousTex(new Color(0.24f, 0.27f, 0.32f), new Color(0.18f, 0.20f, 0.24f)), 0.25f, 0.0f, 12f));

        public static Material GetGrass() => GetOrCreate("Grass", () =>
            BuildLitMat(MakePorousTex(new Color(0.30f, 0.76f, 0.26f), new Color(0.22f, 0.62f, 0.20f)), 0.18f, 0.0f, 14f));

        public static Material GetGlassPane() => GetOrCreate("GlassPane", () =>
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            m.color = new Color(0.78f, 0.95f, 1f, 0.18f);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.96f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            return m;
        });

        public static Material GetGlow(string key, Color col) =>
            GetOrCreate("Glow_" + key, () =>
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(s);
                m.color = col;
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.9f);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", col * 1.45f);
                }
                return m;
            });

        public static Material GetSolid(string key, Color col, float smooth = 0.55f, float metal = 0f) =>
            GetOrCreate("Solid_" + key, () =>
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(s);
                m.color = col;
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                return m;
            });

        private static Material GetOrCreate(string key, System.Func<Material> factory)
        {
            if (Cache.TryGetValue(key, out Material m) && m != null) return m;
            m = factory();
            Cache[key] = m;
            return m;
        }

        private static Material BuildLitMat(Texture2D tex, float smooth, float metal, float tiling)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(s);
            m.mainTexture = tex;
            m.mainTextureScale = new Vector2(tiling, tiling);
            m.color = Color.white;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        }

        private static Texture2D MakePitchFloorTex(Color c1, Color c2, Color orangeZone, Color blueZone)
        {
            int w = 256, h = 160;
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            Vector2 center = new Vector2(w * 0.5f, h * 0.5f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool checker = ((x / 16) + (y / 16)) % 2 == 0;
                    Color col = checker ? c1 : c2;
                    if (x < 34) col = Color.Lerp(col, orangeZone, 0.28f);
                    else if (x > w - 34) col = Color.Lerp(col, blueZone, 0.28f);

                    float distCenter = Vector2.Distance(new Vector2(x, y), center);
                    bool centerLine = Mathf.Abs(x - w * 0.5f) < 2.2f;
                    bool centerRing = Mathf.Abs(distCenter - 26f) < 2.2f;
                    bool borderLine = x < 5 || x >= w - 5 || y < 5 || y >= h - 5;
                    bool leftBox = (x < 36 && Mathf.Abs(y - h * 0.5f) < 38f) && (x > 33 || Mathf.Abs(Mathf.Abs(y - h * 0.5f) - 38f) < 2.2f);
                    bool rightBox = (x > w - 36 && Mathf.Abs(y - h * 0.5f) < 38f) && (x < w - 33 || Mathf.Abs(Mathf.Abs(y - h * 0.5f) - 38f) < 2.2f);

                    if (centerLine || centerRing || borderLine || leftBox || rightBox)
                        col = new Color(0.98f, 0.99f, 1f, 1f);

                    t.SetPixel(x, y, col);
                }
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeTileTex(Color baseCol, Color groutCol, int grid)
        {
            int sz = 128; Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            int step = sz / grid;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    bool edge = (x % step < 3) || (y % step < 3);
                    float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.06f;
                    t.SetPixel(x, y, edge ? groutCol : baseCol + new Color(n, n, n, 0f));
                }
            t.Apply(); return t;
        }

        private static Texture2D MakeBrushedMetalTex(Color baseCol)
        {
            int sz = 128; Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            for (int y = 0; y < sz; y++)
            {
                float streak = (Mathf.PerlinNoise(0.5f, y * 0.45f) - 0.5f) * 0.14f;
                for (int x = 0; x < sz; x++)
                    t.SetPixel(x, y, baseCol + new Color(streak, streak, streak, 0f));
            }
            t.Apply(); return t;
        }

        private static Texture2D MakeBubbleTex(Color soupCol, Color bubbleCol)
        {
            int sz = 128; Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float p = Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                    t.SetPixel(x, y, p > 0.68f ? bubbleCol : soupCol);
                }
            t.Apply(); return t;
        }

        private static Texture2D MakePorousTex(Color baseCol, Color poreCol)
        {
            int sz = 128; Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float p = Mathf.PerlinNoise(x * 0.28f, y * 0.28f);
                    t.SetPixel(x, y, p < 0.34f ? poreCol : baseCol);
                }
            t.Apply(); return t;
        }

        private static Texture2D MakeIceTex(Color iceCol, Color crackCol)
        {
            int sz = 128; Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float v = Mathf.Abs(Mathf.PerlinNoise(x * 0.09f, y * 0.09f) - 0.5f);
                    t.SetPixel(x, y, v < 0.035f ? crackCol : iceCol);
                }
            t.Apply(); return t;
        }

        private static Texture2D MakeWoodTex(Color woodCol, Color grainCol)
        {
            int sz = 128; Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    bool plank = (y % 32) < 2;
                    float g = Mathf.PerlinNoise(x * 0.05f, y * 0.35f);
                    t.SetPixel(x, y, plank ? grainCol : Color.Lerp(grainCol, woodCol, g));
                }
            t.Apply(); return t;
        }

        private static Texture2D MakeWaveTex(Color deepCol, Color crestCol)
        {
            int sz = 128; Texture2D t = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float w = Mathf.Sin(x * 0.15f + Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 4f) * 0.5f + 0.5f;
                    t.SetPixel(x, y, Color.Lerp(deepCol, crestCol, w * 0.65f));
                }
            t.Apply(); return t;
        }
    }
}