using System.Collections.Generic;
using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>
    /// Loads the generated textures and sounds from Assets/Resources and builds materials.
    /// Everything is created in code so the prototype needs no hand-made prefabs or materials.
    /// </summary>
    public static class GameAssets
    {
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Font font;

        public static Texture2D Tex(string name)
        {
            if (textures.TryGetValue(name, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("Textures/" + name);
            if (t == null)
            {
                Debug.LogWarning("[CleanTheFlue] Missing texture Resources/Textures/" + name);
                t = Texture2D.whiteTexture;
            }
            textures[name] = t;
            return t;
        }

        public static AudioClip Clip(string name)
        {
            if (clips.TryGetValue(name, out var c) && c != null) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogWarning("[CleanTheFlue] Missing sound Resources/Audio/" + name);
            clips[name] = c;
            return c;
        }

        public static Font Font
        {
            get
            {
                if (font != null) return font;
                // Unity 2022.2+ ships "LegacyRuntime.ttf"; older versions used "Arial.ttf".
                try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { font = null; }
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { font = null; }
                }
                return font;
            }
        }

        /// <summary>Sprite from a texture; a non-zero border makes it 9-sliceable.</summary>
        public static Sprite SpriteOf(string texName, float border = 0f)
        {
            string key = texName + "|" + border;
            if (sprites.TryGetValue(key, out var s) && s != null) return s;
            var tex = Tex(texName);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprites[key] = s;
            return s;
        }

        public static Shader FindShader(params string[] names)
        {
            foreach (var n in names)
            {
                var s = Shader.Find(n);
                if (s != null) return s;
            }
            Debug.LogError("[CleanTheFlue] None of these shaders were found: " + string.Join(", ", names));
            return null;
        }

        /// <summary>Opaque lit material (Built-in Standard shader).</summary>
        public static Material Lit(Color color, string tex = null, float tileX = 1f, float tileY = 1f,
            float gloss = 0.12f, float metallic = 0f)
        {
            var m = new Material(FindShader("Standard", "Legacy Shaders/Diffuse"));
            m.color = color;
            if (tex != null)
            {
                m.mainTexture = Tex(tex);
                m.mainTextureScale = new Vector2(tileX, tileY);
            }
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            m.enableInstancing = true;
            return m;
        }

        public static Material Emissive(Color baseColor, Color emission, string tex = null)
        {
            var m = Lit(baseColor, tex);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            return m;
        }

        public static Material Unlit(string tex)
        {
            var m = new Material(FindShader("Unlit/Texture", "Sprites/Default"));
            m.mainTexture = Tex(tex);
            return m;
        }

        /// <summary>Alpha-blended, unlit (used for particles, the brush cursor and smoke).</summary>
        public static Material Transparent(string tex, Color color)
        {
            var m = new Material(FindShader("Sprites/Default", "Legacy Shaders/Particles/Alpha Blended"));
            m.mainTexture = Tex(tex);
            m.color = color;
            return m;
        }

        /// <summary>Additive glow (fire, sparkles). Falls back to alpha blending if the legacy shader is gone.</summary>
        public static Material Additive(string tex, Color color)
        {
            var m = new Material(FindShader("Legacy Shaders/Particles/Additive", "Particles/Additive",
                "Mobile/Particles/Additive", "Sprites/Default"));
            m.mainTexture = Tex(tex);
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            return m;
        }
    }
}
