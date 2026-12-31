using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Small and far things are left out of the picture and out of the shadows: what three wide views cost, whether that can be
    /// seen on a walk along the street, and whether what matters in the game is still there at the distance where it matters.
    /// Costs and pictures need a graphics card and OSB_SHOTS.
    /// </summary>
    public class DetailLevelTests
    {
        private static readonly Vector3 BranchEye = new Vector3(-13.3f, -0.35f, 0.9f), BranchLook = new Vector3(-9.4f, -0.55f, -3.9f);
        private static readonly Vector3 AboveEye = new Vector3(-100f, 45f, -60f), AboveLook = new Vector3(-30f, 0f, 5f);

        /// <summary>The LOD bias of the lowest quality levels: things vanish twice as near as at the highest.</summary>
        private const float LowestBias = 1f;

        /// <summary>About a quarter more than measured on 2026-12-31. Before the detail levels it was 7000 to 8400.</summary>
        private const int MostDraws = 5200;

        private readonly TreehouseStage stage = new TreehouseStage();

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator WideViewsStayAffordable([Values(false, true)] bool night)
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Needs OSB_SHOTS and a graphics card");
            }
            var most = new List<string>();
            foreach (string view in new[] { "street", "above", "branch" })
            {
                yield return Go(view, night);
                string name = view + (night ? "_20" : "_day");
                StyleCapture.Shot("detail/" + name, StyleCapture.Width, StyleCapture.Height, false);
                yield return null;
                long draws = 0;
                for (int round = 1; round <= 3; round++)
                {
                    yield return ViewCost.Measure(name + " " + round, n => draws = n);
                }
                if (draws > MostDraws)
                {
                    most.Add(name + ": " + draws);
                }
            }
            Assert.IsEmpty(most, "More than " + MostDraws + " draws: " + string.Join(", ", most));
        }

        /// <summary>
        /// Along the whole street at eye height, every metre once as it is and once with nothing left out. What differs may only be
        /// specks, otherwise it is seen to appear on the way.
        /// </summary>
        [UnityTest]
        public IEnumerator NothingAppearsOnAWalkAlongTheStreet([Values(false, true)] bool night)
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Needs OSB_SHOTS and a graphics card");
            }
            yield return Go("street", night);
            LODGroup[] groups = Object.FindObjectsByType<LODGroup>().Where(g => g.fadeMode == LODFadeMode.CrossFade).ToArray();
            Light sun = RenderSettings.sun;
            float[] distances = sun.layerShadowCullDistances;
            var lines = new List<string>();
            float worst = 0f;
            for (int i = 0; i <= 90; i++)
            {
                var eye = new Vector3(-58f + i, 2.2f, -1.5f);
                StyleCapture.Frame(eye, eye + new Vector3(10f, -0.6f, 0f), 60f);
                yield return StyleCapture.Wait(0.25f);
                Texture2D now = StyleCapture.Read(StyleCapture.Width, StyleCapture.Height, false);
                foreach (LODGroup g in groups) g.enabled = false;
                sun.layerShadowCullDistances = new float[32];
                Texture2D full = StyleCapture.Read(StyleCapture.Width, StyleCapture.Height, false);
                foreach (LODGroup g in groups) g.enabled = true;
                sun.layerShadowCullDistances = distances;
                float patch = PictureDifference.LargestPatch(now, full, out float share, out Vector2Int at);
                worst = Mathf.Max(worst, patch);
                lines.Add(string.Format(CultureInfo.InvariantCulture, "{0}\t{1:0.0000}\t{2:0.0}\t{3}\t{4}", i, share, patch, at.x, at.y));
                if (i % 10 == 0 || patch > 12f)
                {
                    Save(now, "walk/" + (night ? "20_" : "day_") + i.ToString("00") + "_now");
                    Save(full, "walk/" + (night ? "20_" : "day_") + i.ToString("00") + "_full");
                }
                Object.Destroy(now);
                Object.Destroy(full);
            }
            File.WriteAllLines(Path.Combine(StyleCapture.Folder, "walk_" + (night ? "20" : "day") + ".tsv"), lines);
            Debug.Log("[Detail] largest patch that differs on the walk: " + worst.ToString("0.0") + " pixels across");
            Assert.Less(worst, 40f);
        }

        /// <summary>Also at the lowest quality level.</summary>
        [UnityTest]
        public IEnumerator WhatMattersIsSeenFromFarEnough()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanSandbox");
            var level = SandboxGame.Instance.Level;
            var near = new List<string>();
            Far(near, Object.FindObjectsByType<Gull>(), 120f);
            Far(near, Object.FindObjectsByType<Townsperson>(), 120f);
            Far(near, level.Props, 20f);
            Far(near, Object.FindObjectsByType<Belonging>(), 20f);         // also in the beak of a gull
            foreach (LODGroup g in Object.FindObjectsByType<LODGroup>())
            {
                if (g.GetLODs().Any(l => l.renderers.Any(r => r == null)))
                {
                    near.Add(PathOf(g) + " has an empty place in its LODGroup");
                }
            }
            foreach (Transform t in Object.FindObjectsByType<Transform>().Where(t => t.gameObject.layer == Layers.Detail))
            {
                if (t.GetComponent<Collider>() != null)
                {
                    near.Add(PathOf(t) + " has a collider on the Detail layer: move the collider to an object of its own");
                }
            }
            Assert.IsEmpty(near, string.Join("\n", near));
        }

        private static void Far(List<string> near, IEnumerable<Component> things, float least)
        {
            foreach (Component thing in things)
            {
                foreach (LODGroup g in thing.GetComponentsInChildren<LODGroup>(true).Where(g => g.gameObject == thing.gameObject))
                {
                    LOD last = g.GetLODs().Last();
                    float gone = g.size * g.transform.lossyScale.y * LowestBias / (2f * Mathf.Tan(30f * Mathf.Deg2Rad) * last.screenRelativeTransitionHeight);
                    if (gone < least)
                    {
                        near.Add(PathOf(g) + " is gone from " + gone.ToString("0") + " m, but has to be seen from " + least + " m");
                    }
                }
            }
        }

        private static string PathOf(Component c)
        {
            string path = c.name;
            for (Transform t = c.transform.parent; t != null; t = t.parent)
            {
                path = t.name + "/" + path;
            }
            return path;
        }

        private IEnumerator Go(string view, bool night)
        {
            if (view == "street")
            {
                yield return StyleCapture.Load();
            }
            else if (view == "branch")
            {
                yield return stage.Load();
            }
            if (view != "above")
            {
                DayClock day = SandboxGame.Instance.Day;
                day.Hold(night ? 20f : day.Config.StartHour);
                yield return ClimbStage.Wait(1f);
            }
            switch (view)
            {
                case "street": StyleCapture.Frame("View_Street"); break;
                case "branch": StyleCapture.Frame(stage.At(BranchEye), stage.At(BranchLook), 58f); break;
                default: StyleCapture.Frame(AboveEye, AboveLook, 50f); break;
            }
            yield return StyleCapture.Wait(1f);         // whatever fades out has done so
        }

        private static void Save(Texture2D picture, string name)
        {
            string file = Path.Combine(StyleCapture.Folder, name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, picture.EncodeToPNG());
        }
    }
}
