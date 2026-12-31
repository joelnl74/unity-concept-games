using System.Collections;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Takes pictures of the running game at the size of the Style A targets, with or without the HUD, and measures what a
    /// view costs. Set OSB_SHOTS to a folder to get the files; without it nothing is written.
    /// </summary>
    public static class StyleCapture
    {
        public const int Width = 1672, Height = 941;

        public static string Folder => System.Environment.GetEnvironmentVariable("OSB_SHOTS");
        public static bool Active => !string.IsNullOrEmpty(Folder) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        /// <summary>Loads the block with a fixed clock and seed, so two builds are photographed at the same moment.</summary>
        public static IEnumerator Load(int fps = 60)
        {
            Random.InitState(7);
            Time.captureFramerate = fps;
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            SandboxGame.Instance.Ape.ExternalInput = true;
            yield return Wait(0.5f);
        }

        public static IEnumerator Wait(float seconds) { for (float end = Time.time + seconds; Time.time < end;) yield return null; }

        /// <summary>Puts the game's own camera somewhere. Its chase behaviour stays off until Release.</summary>
        public static Camera Frame(Vector3 eye, Vector3 lookAt, float fov)
        {
            var game = SandboxGame.Instance;
            game.Cam.enabled = false;
            var cam = game.Cam.Cam;
            cam.fieldOfView = fov;
            cam.transform.position = eye;
            cam.transform.LookAt(lookAt);
            return cam;
        }

        /// <summary>The same, from a saved view in the scene: Game > Views. Move those cameras to change the comparison.</summary>
        public static Camera Frame(string view)
        {
            var from = SandboxGame.Instance.transform.Find("Views/" + view).GetComponent<Camera>();
            var ahead = from.transform.position + from.transform.forward;
            return Frame(from.transform.position, ahead, from.fieldOfView);
        }

        public static void Release() => SandboxGame.Instance.Cam.enabled = true;

        /// <summary>What the player sees now. The caller destroys it.</summary>
        public static Texture2D Read(int width, int height, bool hud = true)
        {
            var cam = SandboxGame.Instance.Cam.Cam;
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            float usual = cam.aspect;
            cam.aspect = (float)width / height;     // without a window it stays 16 to 9, and any other picture is squeezed
            if (SandboxGame.Instance.LooseCoins != null)
            {
                SandboxGame.Instance.LooseCoins.SendMessage("LateUpdate");      // drawn anew every frame, and this is before its turn
            }
            cam.Render();
            cam.aspect = usual;     // PanelShot.Stay may have set it
            if (hud) PanelShot.DrawOver(rt);
            RenderTexture.active = rt;
            var t = new Texture2D(width, height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();
            return t;
        }

        public static void Shot(string name, bool hud = true) => Shot(name, Width, Height, hud);

        public static void Shot(string name, int width, int height, bool hud = true)
        {
            if (!Active) return;
            var t = Read(width, height, hud);
            string file = Path.Combine(Folder, name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, t.EncodeToPNG());
            Object.Destroy(t);
        }

        /// <summary>Draws the current view many times and writes milliseconds, draw calls, triangles and memory to cost.txt.</summary>
        public static void Cost(string name, int frames = 120)
        {
            if (!Active) return;
            var cam = SandboxGame.Instance.Cam.Cam;
            var rt = new RenderTexture(Width, Height, 24);
            var probe = new Texture2D(1, 1, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            long draws, passes, tris;
            using (var d = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            using (var p = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
            using (var v = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
            {
                cam.Render();
                draws = d.CurrentValue; passes = p.CurrentValue; tris = v.CurrentValue;
            }
            var ms = new float[frames];
            var watch = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < frames; i++)
            {
                watch.Restart();
                cam.Render();
                RenderTexture.active = rt;
                probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);       // waits for the graphics card
                RenderTexture.active = null;
                ms[i] = (float)watch.Elapsed.TotalMilliseconds;
            }
            cam.targetTexture = null;
            rt.Release();
            System.Array.Sort(ms);
            var meshes = Object.FindObjectsByType<MeshFilter>().Where(m => m.sharedMesh != null).ToArray();
            long triangles = meshes.Sum(m => { long n = 0; for (int s = 0; s < m.sharedMesh.subMeshCount; s++) n += m.sharedMesh.GetIndexCount(s) / 3; return n; });
            int materials = Object.FindObjectsByType<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().Count();
            string line = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}: median {1:0.00} ms, 95% {2:0.00} ms, draws {3}, setpass {4}, tris drawn {5}, scene tris {6}, renderers {7}, materials {8}, memory {9} MB | {10}, {11}, {12}x{13}, editor batch mode",
                name, ms[frames / 2], ms[frames * 95 / 100], draws, passes, tris, triangles, meshes.Length, materials,
                UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576, SystemInfo.graphicsDeviceName, SystemInfo.processorType, Width, Height);
            Directory.CreateDirectory(Folder);
            File.AppendAllText(Path.Combine(Folder, "cost.txt"), line + "\n");
            Debug.Log("[Style] " + line);
        }
    }
}
