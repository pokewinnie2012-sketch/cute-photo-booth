using UnityEngine;

namespace Digitia.Lab
{
    /// <summary>
    /// Runtime material helpers that work with URP (preferred) and fall back to the built-in
    /// pipeline shaders, so tests and fresh projects never render magenta.
    /// </summary>
    public static class LabMaterials
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
        static readonly int MetallicId = Shader.PropertyToID("_Metallic");

        public static Shader FindLitShader()
        {
            var s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            return s;
        }

        public static Shader FindLineShader()
        {
            var s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            return s;
        }

        /// <summary>Create a lit material. Uses <paramref name="template"/> when given (keeps the shader referenced in builds).</summary>
        public static Material CreateLit(Material template, string name, Color color, float smoothness = 0.3f, float metallic = 0f)
        {
            Material m = template != null ? new Material(template) : new Material(FindLitShader());
            m.name = name;
            SetColor(m, color);
            if (m.HasProperty(SmoothnessId)) m.SetFloat(SmoothnessId, smoothness);
            if (m.HasProperty(GlossinessId)) m.SetFloat(GlossinessId, smoothness);
            if (m.HasProperty(MetallicId)) m.SetFloat(MetallicId, metallic);
            return m;
        }

        public static Material CreateLine(Material template, string name, Color color)
        {
            Material m = template != null ? new Material(template) : new Material(FindLineShader());
            m.name = name;
            SetColor(m, color);
            return m;
        }

        public static void SetColor(Material m, Color color)
        {
            if (m == null) return;
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, color);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, color);
        }

        /// <summary>Sets the colour on the renderer's own material instance.</summary>
        public static void SetColor(Renderer r, Color color)
        {
            if (r == null) return;
            SetColor(Application.isPlaying ? r.material : r.sharedMaterial, color);
        }

        /// <summary>Procedural floor grid: fine lines every 1/<paramref name="cells"/> of the tile, accent border.</summary>
        public static Texture2D CreateGridTexture(int size = 512, int cells = 5)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "LabGrid", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var bg = new Color(0.17f, 0.19f, 0.22f);
            var minor = new Color(0.27f, 0.30f, 0.34f);
            var major = new Color(0.22f, 0.62f, 0.75f);
            var pixels = new Color[size * size];
            int cell = size / cells;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool majorLine = x < 3 || y < 3;
                bool minorLine = (x % cell) < 2 || (y % cell) < 2;
                pixels[y * size + x] = majorLine ? major : minorLine ? minor : bg;
            }
            tex.SetPixels(pixels);
            tex.Apply(true);
            return tex;
        }
    }
}
