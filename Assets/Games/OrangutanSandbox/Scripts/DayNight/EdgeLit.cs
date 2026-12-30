using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// Keeps a figure easy to find in the dark: it gets a soft light from behind, as seen by the camera, that touches nothing else.
    /// It is mixed into the light from all around that its own renderers receive, so it costs no light and no extra drawing. How
    /// strong and which colour is in the Day Look, by day it is off. Put it on the root of the figure.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EdgeLit : MonoBehaviour
    {
        private const float Fill = 0.3f;
        private static readonly List<EdgeLit> all = new List<EdgeLit>();

        private readonly SphericalHarmonicsL2[] light = new SphericalHarmonicsL2[1];
        private MaterialPropertyBlock block;
        private Renderer[] renderers;
        private LightProbeUsage[] usual;
        private bool isOn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetLastGame()
        {
            all.Clear();
        }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            renderers = GetComponentsInChildren<Renderer>(true);
            usual = new LightProbeUsage[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                usual[i] = renderers[i].lightProbeUsage;
            }
        }

        private void OnEnable()
        {
            all.Add(this);
        }

        private void OnDisable()
        {
            all.Remove(this);
            Switch(false);
        }

        /// <param name="behind">From the figure to the light, in the world.</param>
        public static void Show(Color color, float strength, Vector3 behind)
        {
            if (all.Count == 0)
            {
                return;
            }
            bool isWanted = strength > 0.005f;
            SphericalHarmonicsL2 around = RenderSettings.ambientProbe;
            if (isWanted)
            {
                Color bright = color;
                around.AddDirectionalLight(behind, bright, strength);
                around.AddAmbientLight(bright * (strength * Fill));
            }
            for (int i = 0; i < all.Count; i++)
            {
                all[i].Switch(isWanted);
                if (isWanted)
                {
                    all[i].Give(around);
                }
            }
        }

        private void Give(in SphericalHarmonicsL2 around)
        {
            light[0] = around;
            block.CopySHCoefficientArraysFrom(light);
            foreach (var part in renderers)
            {
                if (part != null)
                {
                    part.SetPropertyBlock(block);
                }
            }
        }

        private void Switch(bool wanted)
        {
            if (isOn == wanted)
            {
                return;
            }
            isOn = wanted;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                {
                    continue;
                }
                renderers[i].lightProbeUsage = wanted ? LightProbeUsage.CustomProvided : usual[i];
                if (!wanted)
                {
                    renderers[i].SetPropertyBlock(null);
                }
            }
        }
    }
}
