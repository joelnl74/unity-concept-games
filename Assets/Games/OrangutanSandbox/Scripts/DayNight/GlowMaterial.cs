using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Changes the glow of a material that many things share, and puts it back. Shared on purpose: a copy per lamp would cost a
    /// draw call each. Outside Play mode the asset therefore always looks as it was made.
    /// </summary>
    public sealed class GlowMaterial
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        private readonly Material material;
        private Color shown;

        public GlowMaterial(Material material)
        {
            this.material = material;
            Own = shown = material.GetColor(Emission);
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
        }

        public void PutBack()
        {
            if (material != null)
            {
                Show(Own);
            }
        }
    }
}
