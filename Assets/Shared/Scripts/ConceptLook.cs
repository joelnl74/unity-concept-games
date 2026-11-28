using UnityEngine;
using UnityEngine.Rendering;
#if CONCEPT_URP
using UnityEngine.Rendering.Universal;
#endif

namespace ConceptGames
{
    /// <summary>Post-processing values a game can pass to <see cref="ConceptLook.Apply"/>.</summary>
    public class LookSettings
    {
        public float BloomIntensity = 1.0f;
        public float BloomThreshold = 0.9f;
        public float BloomScatter = 0.7f;
        public Color BloomTint = Color.white;
        public float Exposure = 0f;
        public float Contrast = 10f;
        public float Saturation = 5f;
        public Color ColorFilter = Color.white;
        public float Temperature = 0f;
        public float Vignette = 0.3f;
        public Color VignetteColor = Color.black;
        public bool AcesTonemapping = true;
        public Color ShadowsTint = new Color(1f, 1f, 1f, 0f);  // split toning: shadows toward this colour
        public Color HighlightsTint = new Color(1f, 1f, 1f, 0f);
    }

    /// <summary>
    /// Shared "look" helpers so every concept gets decent rendering for free: URP post-processing when the
    /// project runs URP (bloom, tonemapping, colour grading, vignette), and the right lit shader either way.
    /// </summary>
    public static class ConceptLook
    {
        public static bool IsUrp => GraphicsSettings.currentRenderPipeline != null;

        /// <summary>The lit shader for the active render pipeline.</summary>
        public static Shader LitShader()
        {
            Shader s = null;
            if (IsUrp) s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Legacy Shaders/Diffuse");
            return s;
        }

        /// <summary>Sets smoothness and metallic with the property names of whichever lit shader is in use.</summary>
        public static void SetSurface(Material m, float smoothness, float metallic)
        {
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        }

        /// <summary>Adds a global post-processing volume and turns post-processing on for the camera (URP only).</summary>
        public static void Apply(Camera cam, Transform parent, LookSettings look)
        {
            if (cam == null) return;
            cam.allowHDR = true;
#if CONCEPT_URP
            if (!IsUrp) return;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            var go = new GameObject("PostProcessing");
            go.transform.SetParent(parent, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "RuntimeLook";

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(look.BloomIntensity);
            bloom.threshold.Override(look.BloomThreshold);
            bloom.scatter.Override(look.BloomScatter);
            bloom.tint.Override(look.BloomTint);
            bloom.highQualityFiltering.Override(true);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(look.AcesTonemapping ? TonemappingMode.ACES : TonemappingMode.Neutral);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(look.Exposure);
            color.contrast.Override(look.Contrast);
            color.saturation.Override(look.Saturation);
            color.colorFilter.Override(look.ColorFilter);

            if (Mathf.Abs(look.Temperature) > 0.01f)
            {
                var wb = profile.Add<WhiteBalance>(true);
                wb.temperature.Override(look.Temperature);
            }

            if (look.ShadowsTint.a > 0f || look.HighlightsTint.a > 0f)
            {
                var split = profile.Add<SplitToning>(true);
                split.shadows.Override(look.ShadowsTint);
                split.highlights.Override(look.HighlightsTint);
                split.balance.Override(0f);
            }

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(look.Vignette);
            vig.smoothness.Override(0.45f);
            vig.color.Override(look.VignetteColor);

            volume.sharedProfile = profile;
#endif
        }
    }
}
