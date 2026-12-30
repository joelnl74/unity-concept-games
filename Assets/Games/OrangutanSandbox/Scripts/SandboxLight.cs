using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrangutanSandbox
{
    /// <summary>
    /// Sharpens the shared pipeline settings while this scene is open. The look itself is in the scene: the sun on this
    /// object, sky, haze and ambient light in Window > Rendering > Lighting > Environment, colour grading in the PostProcessing volume.
    /// The painted sky (make_sky in Art/OrangutanSandbox/osb_core.py) has its glow where this sun stands: change both together.
    /// </summary>
    public class SandboxLight : MonoBehaviour
    {
        [Header("Shadows, while this scene is open")]
        [Tooltip("The shared pipeline asset is tuned for small scenes. How far shadows are drawn here, m.")]
        [SerializeField, Min(1f)] float shadowDistance = 80f;
        [SerializeField, Range(1, 4)] int shadowCascades = 4;
        [SerializeField] int shadowResolution = 4096;
        [Tooltip("Anti-aliasing samples: 1, 2, 4 or 8.")]
        [SerializeField] int msaa = 4;

        UniversalRenderPipelineAsset urp;
        float oldDistance;
        int oldCascades, oldResolution, oldMsaa;

        void Awake()
        {
            DynamicGI.UpdateEnvironment();      // windows and water reflect this sky
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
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

        void OnDestroy()
        {
            if (urp == null) return;
            urp.shadowDistance = oldDistance;
            urp.shadowCascadeCount = oldCascades;
            urp.mainLightShadowmapResolution = oldResolution;
            urp.msaaSampleCount = oldMsaa;
        }
    }
}
