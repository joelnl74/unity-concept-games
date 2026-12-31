using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>What the importer promises about plants: only leaves marked loose in Blender move, never something to climb on.</summary>
    public class PlantShaderTests
    {
        const string Plant = "OrangutanSandbox/Foliage";

        static MeshRenderer[] Models() => Resources.LoadAll<GameObject>("OrangutanSandbox/Models")
            .SelectMany(m => m.GetComponentsInChildren<MeshRenderer>(true)).ToArray();

        [Test]
        public void PlantsHaveThePlantShader() =>
            Assert.IsTrue(Models().SelectMany(r => r.sharedMaterials).Any(m => m != null && m.shader.name == Plant), "no plant uses the plant shader");

        [Test]
        public void PlantMeshesSayWhatMoves()
        {
            var silent = Models().Where(r => r.sharedMaterials.Any(m => m != null && m.shader.name == Plant))
                .Where(r => r.GetComponent<MeshFilter>().sharedMesh is Mesh mesh && !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                .Select(r => r.name).ToArray();
            Assert.IsEmpty(silent, "these would sway as a whole");
        }

        [Test]
        public void MossAndGreenPaintStayStill()
        {
            foreach (var m in Models().SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct())
            {
                if (m.name == "OS_leaf" || m.name == "OS_leaf_deep") Assert.AreNotEqual(Plant, m.shader.name, m.name);
                if (m.name.StartsWith("OS_moss")) Assert.Zero(m.GetFloat("_Sway") + m.GetFloat("_Flutter"), m.name);
            }
        }
    }
}
