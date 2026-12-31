using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrangutanSandbox
{
    /// <summary>
    /// Sharpens the shared pipeline settings while this scene is open. That is the quality level High, whose pipeline asset the
    /// other games use too; Medium and Low have assets with their own final numbers and stay as they are. The look itself is in Config/DayLook, which holds
    /// sun, sky, haze and ambient light for every hour (DayNightLook turns and colours the light on this object), and in the PostProcessing volume,
    /// which is the colour grading by day.
    /// </summary>
    public class SandboxLight : MonoBehaviour
    {
        [Header("Shadows at quality High, while this scene is open")]
        [Tooltip("The shared pipeline asset is tuned for small scenes. How far shadows are drawn here, m.")]
        [SerializeField, Min(1f)] float shadowDistance = 80f;
        [SerializeField, Range(1, 4)] int shadowCascades = 4;
        [SerializeField] int shadowResolution = 4096;
        [Tooltip("Anti-aliasing samples: 1, 2, 4 or 8.")]
        [SerializeField] int msaa = 4;

        [Header("Shadows of small things, measured from the camera")]
        [Tooltip("Loose things and what people carry, m. Further off nobody can see that they have none, and every one of them is drawn up to four times more.")]
        [SerializeField, Min(1f)] float propShadows = 40f;
        [Tooltip("People, m.")]
        [SerializeField, Min(1f)] float personShadows = 45f;
        [Tooltip("Gulls, planters, benches and other small scenery, m.")]
        [SerializeField, Min(1f)] float detailShadows = 45f;
        [Tooltip("Everything else, m. A low sun or moon would otherwise draw shadows of trees far behind the last shadow that is seen.")]
        [SerializeField, Min(1f)] float sceneryShadows = 100f;

        UniversalRenderPipelineAsset urp;
        float oldDistance;
        int oldCascades, oldResolution, oldMsaa;

        void Awake()
        {
            ShortenSmallShadows();
            DynamicGI.UpdateEnvironment();      // windows and water reflect this sky
            Sharpen();
            QualitySettings.activeQualityLevelChanged += OnLevelChanged;
        }

        void OnDestroy()
        {
            QualitySettings.activeQualityLevelChanged -= OnLevelChanged;
            PutBack();
        }

        void OnLevelChanged(int before, int now)
        {
            PutBack();
            Sharpen();
        }

        void Sharpen()
        {
            if (GraphicsSettings.currentRenderPipeline != GraphicsSettings.defaultRenderPipeline) return;
            urp = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            oldDistance = urp.shadowDistance;
            oldCascades = urp.shadowCascadeCount;
            oldResolution = urp.mainLightShadowmapResolution;
            oldMsaa = urp.msaaSampleCount;
            urp.shadowDistance = shadowDistance;
            urp.shadowCascadeCount = shadowCascades;
            urp.mainLightShadowmapResolution = shadowResolution;
            urp.msaaSampleCount = msaa;
        }

        void ShortenSmallShadows()
        {
            var distances = new float[32];      // one for each layer
            System.Array.Fill(distances, sceneryShadows);
            distances[Layers.Prop] = propShadows;
            distances[Layers.Person] = personShadows;
            distances[Layers.Detail] = detailShadows;
            GetComponent<Light>().layerShadowCullDistances = distances;
        }

        void PutBack()
        {
            if (urp == null) return;
            urp.shadowDistance = oldDistance;
            urp.shadowCascadeCount = oldCascades;
            urp.mainLightShadowmapResolution = oldResolution;
            urp.msaaSampleCount = oldMsaa;
            urp = null;
        }
    }
}
