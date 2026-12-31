using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// Changes the glow of a material that many things share, and puts it back. Shared on purpose: a copy per lamp would cost a
    /// draw call each. Outside Play mode the asset therefore always looks as it was made.
    /// </summary>
    public sealed class GlowMaterial
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        // ambient occlusion is laid over everything solid once that is drawn, and would turn a lit lamp grey: draw it just after
        private const int AfterOcclusion = (int)RenderQueue.GeometryLast + 1;

        private readonly Material material;
        private readonly int ownQueue;
        private readonly bool solid;
        private bool lit;
        private Color shown;
#if UNITY_EDITOR
        private readonly bool hadChanges;
#endif

        public GlowMaterial(Material material)
        {
            this.material = material;
            Own = shown = material.GetColor(Emission);
            ownQueue = material.rawRenderQueue;
            solid = material.renderQueue <= (int)RenderQueue.GeometryLast;
#if UNITY_EDITOR
            hadChanges = UnityEditor.EditorUtility.IsDirty(material);
#endif
        }

        /// <summary>The glow it was made with, which is what it shows by day.</summary>
        public Color Own { get; }

        public void Show(Color glow)
        {
            if (glow == shown)
            {
                return;
            }
            shown = glow;
            material.SetColor(Emission, glow);
            KeepClean();
        }

        /// <summary>A lit lamp is not darkened by ambient occlusion.</summary>
        public void Light(bool on)
        {
            if (on == lit || !solid)
            {
                return;
            }
            lit = on;
            material.renderQueue = on ? AfterOcclusion : ownQueue;
            KeepClean();
        }

        private void KeepClean()
        {
#if UNITY_EDITOR
            // saving the project while it is night in the game must not write the night glow into the asset
            if (!hadChanges)
            {
                UnityEditor.EditorUtility.ClearDirty(material);
            }
#endif
        }

        public void PutBack()
        {
            if (material != null)
            {
                Show(Own);
                Light(false);
            }
        }
    }
}
