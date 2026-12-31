using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace OrangutanSandbox.EditorTools
{
    /// <summary>
    /// Says while the models are imported what may thin out in front of the lens of the chase camera: trunks, people and small
    /// things by their material, and in the models of shops and streets every small or bar-shaped piece, such as a lamp, a book on
    /// a counter or a railing. Walls, floors and big furniture in the same mesh are marked as solid, by a colour without alpha. The
    /// marks are in the mesh and the shader in the material, so prefabs and scenes need no setting. See ThinOut.hlsl.
    /// </summary>
    public class ThinOutImport : AssetPostprocessor
    {
        private const string Folder = "Assets/Games/OrangutanSandbox/";
        private const string ShaderPath = Folder + "Materials/ThinOut.shader";
        private const string Plants = "OrangutanSandbox/Foliage";       // these have the test in their own shader
        private const float Small = 1.3f;       // a piece shorter than this is a small thing, m
        private const float SmallModel = 1.7f;      // and so is a whole model shorter than this
        private const float Slim = 0.36f;       // width of the widest bar or post, m
        private const float Flat = 3.5f;        // a bar that is this many times wider than thick is a board of a floor or a wall
        private const float Panel = 0.05f;      // a wide piece thinner than this is glued to something, m

        /// <summary>Share of the distance to the lens in which it thins out beside the view as well: a crown, and goods on a shelf.</summary>
        private const byte AllRound = 255, InTheWay = 115;

        /// <summary>Materials that thin out in every model, by the start of their name.</summary>
        private static readonly string[] Soft = { "OS_leaf", "OS_bark", "OS_people" };
        /// <summary>Models in which everything thins out: they are things to pick up or to knock over.</summary>
        private static readonly string[] Things = { "Props", "Book", "BookStack", "Bread", "LifeRing" };
        /// <summary>Models in which pieces are looked at one by one. Those with holds are not among them: the next hold has to stay in view.</summary>
        private static readonly string[] Mixed = { "Cafe", "Shops", "Street" };
        private const string MixedFolder = Folder + "Art/Models/Supermarket/";
        /// <summary>These share materials that thin out, so every one of them is marked, but only the loose things have pieces that do. The rest is for climbing.</summary>
        private const string MarinaFolder = Folder + "Art/Models/Marina/";
        private static readonly string[] MarinaLoose = { "MarinaShed", "MarinaCoolBox", "MarinaFender", "MarinaMooring" };
        /// <summary>Parts of those that thin out altogether, except for their masonry.</summary>
        private static readonly string[] Open = { "Door", "Balcony", "Rail", "Lamp", "Blade", "Rack" };
        /// <summary>Floors, walls and roofs are never thinned out, however small the piece.</summary>
        private static readonly string[] Masonry = { "OS_deck", "OS_paving", "OS_brick", "OS_roof", "OS_warm_wall", "OS_concrete", "OS_curb", "MarketFloor" };
        /// <summary>Boards of these cover walls and floors, so only bars and posts count.</summary>
        private static readonly string[] Boards = { "OS_cedar", "OS_timber", "MarketWood" };
        /// <summary>Seen through already, or glowing signs that are looked for.</summary>
        private static readonly string[] Clear = { "OS_glass", "OS_shop_window_glow", "MarketGlass" };

        public override uint GetVersion() => 7;

        public override int GetPostprocessOrder() => 1200;     // after the colours and the plants are set

        private string Model => Path.GetFileNameWithoutExtension(assetPath);

        private void OnPreprocessMaterialDescription(MaterialDescription description, Material material, AnimationClip[] clips)
        {
            if (!assetPath.StartsWith(Folder))
            {
                return;
            }
            bool isMixed = IsMixed();
            bool isSoft = Starts(material.name, Soft) || System.Array.IndexOf(Things, Model) >= 0;
            if (!isSoft && !isMixed || material.shader.name == Plants || Starts(material.name, Masonry) || Starts(material.name, Clear))
            {
                return;
            }
            context.DependsOnArtifact(ShaderPath);      // on a first import the shader may come later; then this model is done again
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader != null)
            {
                material.shader = shader;
            }
        }

        private void OnPostprocessModel(GameObject root)
        {
            bool isMarina = assetPath.StartsWith(MarinaFolder);
            if (!IsMixed() && !isMarina)
            {
                return;
            }
            bool isSolid = isMarina && System.Array.IndexOf(MarinaLoose, Model) < 0;
            foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>(true))
            {
                MeshRenderer drawn = part.GetComponent<MeshRenderer>();
                if (part.sharedMesh != null && drawn != null && !part.name.StartsWith("COL_"))
                {
                    Mark(part.sharedMesh, root.transform.worldToLocalMatrix * part.transform.localToWorldMatrix, drawn.sharedMaterials, isSolid, System.Array.Exists(Open, part.name.Contains));
                }
            }
        }

        private bool IsMixed() => System.Array.IndexOf(Mixed, Model) >= 0 || assetPath.StartsWith(MixedFolder);

        private static bool Starts(string name, string[] with) => System.Array.Exists(with, name.StartsWith);

        /// <summary>Writes into the corner colours how much may thin out: alpha 0 is nothing. The shade that plants keep in the colour stays.</summary>
        private static void Mark(Mesh mesh, Matrix4x4 place, Material[] materials, bool isSolid, bool isOpen)
        {
            Vector3[] corners = mesh.vertices;
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = place.MultiplyPoint3x4(corners[i]);
            }
            int[] pieces = Pieces(mesh, corners);
            Dictionary<int, Bounds> sizes = new Dictionary<int, Bounds>();
            for (int i = 0; i < corners.Length; i++)
            {
                Bounds size = sizes.TryGetValue(pieces[i], out Bounds known) ? known : new Bounds(corners[i], Vector3.zero);
                size.Encapsulate(corners[i]);
                sizes[pieces[i]] = size;
            }
            Vector3 whole = Vector3.Scale(mesh.bounds.size, place.lossyScale);
            isOpen |= Mathf.Max(Mathf.Abs(whole.x), Mathf.Abs(whole.y), Mathf.Abs(whole.z)) < SmallModel;

            Color32[] colours = mesh.colors32;
            if (colours.Length == 0)
            {
                colours = new Color32[corners.Length];
                System.Array.Fill(colours, new Color32(255, 255, 255, 255));
            }
            for (int i = 0; i < colours.Length; i++)
            {
                colours[i].a = 0;
            }
            for (int s = 0; !isSolid && s < mesh.subMeshCount && s < materials.Length; s++)
            {
                string material = materials[s] != null ? materials[s].name : "";
                if (Starts(material, Masonry))
                {
                    continue;
                }
                bool isPlant = Starts(material, Soft) || materials[s] != null && materials[s].shader.name == Plants;
                bool isAlways = isOpen || isPlant;
                bool hasBoards = Starts(material, Boards);
                byte near = isPlant ? AllRound : InTheWay;
                foreach (int corner in mesh.GetIndices(s))
                {
                    if (isAlways || IsThing(sizes[pieces[corner]].size, hasBoards))
                    {
                        colours[corner].a = System.Math.Max(colours[corner].a, near);
                    }
                }
            }
            mesh.colors32 = colours;
        }

        private static bool IsThing(Vector3 size, bool onlyBars)
        {
            float longest = Mathf.Max(size.x, size.y, size.z), shortest = Mathf.Min(size.x, size.y, size.z);
            float middle = size.x + size.y + size.z - longest - shortest;
            bool isPanel = middle > Slim && shortest < Panel;       // on the front of a counter or a cupboard, which is solid
            return !onlyBars && longest < Small && !isPanel || middle < Slim && middle < shortest * Flat;
        }

        /// <summary>For every corner the number of the piece it belongs to. Corners at the same place belong together.</summary>
        private static int[] Pieces(Mesh mesh, Vector3[] corners)
        {
            int[] parent = new int[corners.Length];
            Dictionary<Vector3Int, int> places = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3Int key = Vector3Int.RoundToInt(corners[i] * 1000f);
                parent[i] = places.TryGetValue(key, out int first) ? first : i;
                places.TryAdd(key, i);
            }
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] corner = mesh.GetTriangles(s);
                for (int i = 0; i < corner.Length; i += 3)
                {
                    parent[Root(parent, corner[i + 1])] = Root(parent, corner[i]);
                    parent[Root(parent, corner[i + 2])] = Root(parent, corner[i]);
                }
            }
            for (int i = 0; i < parent.Length; i++)
            {
                parent[i] = Root(parent, i);
            }
            return parent;
        }

        private static int Root(int[] parent, int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }
            return i;
        }
    }
}
