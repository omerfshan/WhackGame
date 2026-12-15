using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WhackAMole
{
    // Builds the garden out of primitives, with materials taken from the Palette.
    public static class WorldBuilder
    {
        static readonly Dictionary<Color, Material> cache = new();
        static Shader litShader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cache.Clear();
            litShader = null;
        }

        public static Material Mat(Color color)
        {
            if (cache.TryGetValue(color, out var cached) && cached != null) return cached;

            if (litShader == null)
            {
                var rp = GraphicsSettings.currentRenderPipeline;
                if (rp != null && rp.defaultMaterial != null) litShader = rp.defaultMaterial.shader;
                if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
                if (litShader == null) litShader = Shader.Find("Standard");
            }

            var m = new Material(litShader) { name = "Palette_" + ColorUtility.ToHtmlStringRGB(color) };
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
            cache[color] = m;
            return m;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
            Color color, Vector3 euler = default, bool keepCollider = false, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat(color);
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static void SetupLighting()
        {
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional) { sun = l; break; }
            }
            if (sun == null)
            {
                sun = new GameObject("Directional Light").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.useColorTemperature = false;
            sun.color = Palette.Sun;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.Sky;
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.Sky, Palette.Grass, 0.5f);
            RenderSettings.ambientGroundColor = Palette.Shadow;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Palette.Sky;
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 60f;
            DynamicGI.UpdateEnvironment();
        }

        public static void BuildEnvironment(Transform parent)
        {
            var env = new GameObject("Bahce").transform;
            env.SetParent(parent, false);

            Prim(PrimitiveType.Cube, "Zemin", env, new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f),
                Palette.Grass, keepCollider: true, shadows: false);

            // Mowed stripes on the play plot.
            const int stripes = 9;
            const float plotW = 10.8f;
            float w = plotW / stripes;
            for (int i = 0; i < stripes; i++)
            {
                Prim(PrimitiveType.Cube, "Serit", env, new Vector3(-plotW * 0.5f + w * (i + 0.5f), 0f, 0.2f),
                    new Vector3(w, 0.1f, 8.8f), i % 2 == 0 ? Palette.GrassLight : Palette.GrassDark,
                    keepCollider: true, shadows: false);
            }

            BuildFence(env);

            Tree(env, new Vector3(-7.5f, 0f, 7f), 1.1f);
            Tree(env, new Vector3(6.8f, 0f, 8f), 1.3f);
            Tree(env, new Vector3(-2.5f, 0f, 10f), 1.0f);
            Tree(env, new Vector3(3f, 0f, 11f), 1.2f);
            Tree(env, new Vector3(10f, 0f, 4f), 1.1f);
            Tree(env, new Vector3(-10.5f, 0f, 3.5f), 1.25f);
            Tree(env, new Vector3(0.5f, 0f, 14f), 1.4f);

            Bush(env, new Vector3(-6.6f, 0f, -2.2f), 1.0f);
            Bush(env, new Vector3(6.7f, 0f, -1.2f), 1.1f);
            Bush(env, new Vector3(-6.9f, 0f, 1.8f), 0.9f);
            Bush(env, new Vector3(7.0f, 0f, 2.9f), 1.0f);
            Bush(env, new Vector3(-4.6f, 0f, 5.6f), 0.8f);
            Bush(env, new Vector3(4.2f, 0f, 5.8f), 0.9f);

            var rng = new System.Random(42);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Color[] blooms = { Palette.Flower, Palette.Accent, Palette.UiLight };
            for (int i = 0; i < 90; i++)
            {
                float x = R(-14f, 14f), z = R(-7f, 12f);
                if (Mathf.Abs(x) < 5.9f && z > -4.4f && z < 4.9f) continue;
                var f = new GameObject("Cicek").transform;
                f.SetParent(env, false);
                f.localPosition = new Vector3(x, 0f, z);
                Prim(PrimitiveType.Cylinder, "Sap", f, new Vector3(0f, 0.15f, 0f), new Vector3(0.04f, 0.15f, 0.04f), Palette.Leaf, shadows: false);
                Prim(PrimitiveType.Sphere, "Tac", f, new Vector3(0f, 0.32f, 0f), Vector3.one * 0.17f, blooms[rng.Next(blooms.Length)], shadows: false);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = R(-12f, 12f), z = R(-6f, 10f);
                if (Mathf.Abs(x) < 5.9f && z > -4.4f && z < 4.9f) continue;
                float s = R(0.4f, 0.9f);
                Prim(PrimitiveType.Sphere, "Tas", env, new Vector3(x, s * 0.15f, z), new Vector3(s, s * 0.55f, s * 0.8f),
                    Palette.Rock, new Vector3(0f, R(0f, 360f), 0f));
            }
        }

        static void BuildFence(Transform env)
        {
            const float half = 5.4f, back = 4.4f, front = -3.7f, step = 1.35f;
            for (float x = -half; x <= half + 0.01f; x += step) Post(env, new Vector3(x, 0f, back));
            for (float z = front; z < back - 0.01f; z += step)
            {
                Post(env, new Vector3(-half, 0f, z));
                Post(env, new Vector3(half, 0f, z));
            }
            float sideLen = back - front, sideMid = (back + front) * 0.5f;
            foreach (float y in new[] { 0.38f, 0.72f })
            {
                Prim(PrimitiveType.Cube, "Ray", env, new Vector3(0f, y, back), new Vector3(half * 2f, 0.1f, 0.07f), Palette.Wood);
                Prim(PrimitiveType.Cube, "Ray", env, new Vector3(-half, y, sideMid), new Vector3(0.07f, 0.1f, sideLen), Palette.Wood);
                Prim(PrimitiveType.Cube, "Ray", env, new Vector3(half, y, sideMid), new Vector3(0.07f, 0.1f, sideLen), Palette.Wood);
            }
        }

        static void Post(Transform env, Vector3 p)
        {
            Prim(PrimitiveType.Cube, "Direk", env, p + Vector3.up * 0.45f, new Vector3(0.16f, 0.9f, 0.16f), Palette.Wood);
            Prim(PrimitiveType.Cube, "Baslik", env, p + Vector3.up * 0.92f, new Vector3(0.12f, 0.12f, 0.12f), Palette.Wood, new Vector3(45f, 0f, 45f));
        }

        static void Tree(Transform env, Vector3 pos, float s)
        {
            var t = new GameObject("Agac").transform;
            t.SetParent(env, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * s;
            Prim(PrimitiveType.Cylinder, "Govde", t, new Vector3(0f, 0.9f, 0f), new Vector3(0.4f, 0.9f, 0.4f), Palette.Bark);
            Prim(PrimitiveType.Sphere, "Yaprak", t, new Vector3(0f, 2.5f, 0f), new Vector3(2.2f, 2.0f, 2.2f), Palette.Leaf);
            Prim(PrimitiveType.Sphere, "Yaprak", t, new Vector3(0.6f, 2.0f, -0.3f), new Vector3(1.4f, 1.3f, 1.4f), Palette.GrassDark);
            Prim(PrimitiveType.Sphere, "Yaprak", t, new Vector3(-0.55f, 2.1f, 0.25f), new Vector3(1.3f, 1.2f, 1.3f), Palette.Leaf);
        }

        static void Bush(Transform env, Vector3 pos, float s)
        {
            var b = new GameObject("Cali").transform;
            b.SetParent(env, false);
            b.localPosition = pos;
            b.localScale = Vector3.one * s;
            Prim(PrimitiveType.Sphere, "Top", b, new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 1.0f, 1.4f), Palette.Leaf);
            Prim(PrimitiveType.Sphere, "Top", b, new Vector3(0.55f, 0.3f, -0.2f), new Vector3(0.9f, 0.7f, 0.9f), Palette.GrassDark);
        }

        public static void BuildHole(Transform parent, Vector3 p)
        {
            var h = new GameObject("Delik").transform;
            h.SetParent(parent, false);
            h.localPosition = p;
            Prim(PrimitiveType.Cylinder, "Taban", h, new Vector3(0f, 0.05f, 0f), new Vector3(1.8f, 0.05f, 1.8f), Palette.SoilDark, shadows: false);
            Prim(PrimitiveType.Cylinder, "Hoyuk", h, new Vector3(0f, 0.15f, 0f), new Vector3(1.5f, 0.15f, 1.5f), Palette.Soil);
            Prim(PrimitiveType.Cylinder, "Agiz", h, new Vector3(0f, 0.302f, 0f), new Vector3(1.0f, 0.012f, 1.0f), Palette.HoleDark, shadows: false);
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72f + 20f) * Mathf.Deg2Rad;
                Prim(PrimitiveType.Sphere, "Topak", h, new Vector3(Mathf.Cos(a) * 0.78f, 0.27f, Mathf.Sin(a) * 0.78f),
                    new Vector3(0.28f, 0.16f, 0.24f), Palette.Soil, new Vector3(0f, i * 40f, 0f));
            }
        }
    }
}
