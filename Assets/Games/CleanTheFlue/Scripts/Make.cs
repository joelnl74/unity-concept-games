using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>Small helpers for building the scene out of primitives.</summary>
    public static class Make
    {
        /// <summary>Point-light multiplier for the active pipeline.</summary>
        public static float LightScale => ConceptGames.ConceptLook.IsUrp ? 3.2f : 1f;

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 position,
            Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            return go;
        }

        /// <summary>Axis-aligned box from its min and max corners.</summary>
        public static GameObject BoxMinMax(string name, Transform parent, Vector3 min, Vector3 max, Material mat,
            bool keepCollider = false)
        {
            return Prim(PrimitiveType.Cube, name, parent, (min + max) * 0.5f, max - min, mat, keepCollider);
        }

        /// <summary>Material copy with texture tiling matched to a box face size (in metres).</summary>
        public static Material Tiled(Material source, float width, float height, float metresPerTile = 1f)
        {
            var m = new Material(source);
            m.mainTextureScale = new Vector2(Mathf.Max(0.1f, width / metresPerTile), Mathf.Max(0.1f, height / metresPerTile));
            return m;
        }

        public static Light PointLight(string name, Transform parent, Vector3 pos, Color color, float intensity,
            float range, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            // URP's inverse-square falloff is much steeper than Built-in's, so practical lights need more punch
            l.intensity = intensity * LightScale;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        /// <summary>Flat triangle prism (for the attic gable wall).</summary>
        public static GameObject Gable(string name, Transform parent, float halfWidth, float baseY, float peakY,
            float zFront, float zBack, Material mat)
        {
            var mesh = new Mesh { name = name };
            Vector3 a = new Vector3(-halfWidth, baseY, zFront), b = new Vector3(halfWidth, baseY, zFront),
                c = new Vector3(0, peakY, zFront);
            Vector3 a2 = new Vector3(-halfWidth, baseY, zBack), b2 = new Vector3(halfWidth, baseY, zBack),
                c2 = new Vector3(0, peakY, zBack);
            mesh.vertices = new[] { a, c, b, a2, b2, c2 };
            mesh.uv = new[]
            {
                new Vector2(a.x, a.y), new Vector2(c.x, c.y), new Vector2(b.x, b.y),
                new Vector2(a2.x, a2.y), new Vector2(b2.x, b2.y), new Vector2(c2.x, c2.y)
            };
            mesh.triangles = new[] { 0, 1, 2, 3, 4, 5 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Torus mesh lying in the XY plane (used for the lost ring).</summary>
        public static Mesh Torus(float radius, float tube, int segments = 32, int sides = 12)
        {
            var verts = new Vector3[(segments + 1) * (sides + 1)];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            int i = 0;
            for (int s = 0; s <= segments; s++)
            {
                float u = s / (float)segments * Mathf.PI * 2f;
                var centre = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f) * radius;
                for (int k = 0; k <= sides; k++)
                {
                    float v = k / (float)sides * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(u) * Mathf.Cos(v), Mathf.Sin(u) * Mathf.Cos(v), Mathf.Sin(v));
                    verts[i] = centre + dir * tube;
                    normals[i] = dir;
                    uvs[i] = new Vector2(s / (float)segments, k / (float)sides);
                    i++;
                }
            }
            var tris = new int[segments * sides * 6];
            int t = 0;
            for (int s = 0; s < segments; s++)
            {
                for (int k = 0; k < sides; k++)
                {
                    int a = s * (sides + 1) + k, b = (s + 1) * (sides + 1) + k;
                    tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                    tris[t++] = b; tris[t++] = b + 1; tris[t++] = a + 1;
                }
            }
            var mesh = new Mesh { name = "Torus", vertices = verts, normals = normals, uv = uvs, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Creates a particle system with a valid material, configured while inactive so
        /// settings like duration can be changed safely.
        /// </summary>
        public static ParticleSystem Particles(string name, Transform parent, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            var main = ps.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2000;
            var shape = ps.shape;
            shape.enabled = false;
            return ps;
        }
    }
}
