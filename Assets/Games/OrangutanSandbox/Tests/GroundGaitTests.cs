using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Four limbs in normal play: what stands on the ground stays there, elbows and knees never snap, and the player never waits
    /// for the gait. OSB_SHOTS saves the strides from the side, the front and through the camera of the player.
    /// </summary>
    public class GroundGaitTests
    {
        private const float AllowedSlip = 0.03f;        // m
        private const float AllowedSnap = 56f;          // degrees per frame at 60 frames per second, bounding: a whole stride takes 18 frames
        private const float AllowedSnapWalking = 38f;
        private const float AllowedSnapKerb = 45f;      // walking, but a knee has to fold quickly to get a foot up
        private const float AllowedSnapHard = 62f;      // landing from a jump, 13 cm a frame down, and bounding over a kerb
        private static readonly Limb[] AllLimbs = { Limb.HandL, Limb.HandR, Limb.FootL, Limb.FootR };
        private static readonly Vector3 Far = new Vector3(600f, 20f, 600f);

        private readonly List<GameObject> made = new List<GameObject>();
        private SandboxGame game;
        private OrangutanController ape;
        private OrangutanPose pose;
        private CameraProbe probe;
        private Transform[] upper, lower, end;

        // what the watch saw
        private readonly Vector3[] stoodAt = new Vector3[4];
        private readonly bool[] stood = new bool[4];
        private readonly float[] bend = new float[4];
        private float slip, snap;
        private int fewest, frames;
        private string slipAt, snapAt;
        private System.Action everyFrame;
        private readonly List<string> faults = new List<string>();

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            everyFrame = null;
            foreach (GameObject thing in made.Where(m => m != null))
            {
                Object.Destroy(thing);
            }
            made.Clear();
            string found = string.Join("\n", faults);
            faults.Clear();
            Assert.IsEmpty(found, found);
        }

        // ------------------------------------------------------------------ helpers
        private GameObject Block(string name, Vector3 at, Vector3 size, Quaternion turn)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetPositionAndRotation(at, turn);
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = Object.FindObjectsByType<Renderer>().SelectMany(r => r.sharedMaterials).First(m => m != null && m.name.Contains("paving"));
            made.Add(block);
            return block;
        }

        private IEnumerator Load()
        {
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            game.Level.Area.enabled = false;        // it would fetch the orangutan back
            ape = game.Ape;
            pose = ape.GetComponent<OrangutanPose>();
            Transform Named(string name) => ape.GetComponentsInChildren<Transform>().First(t => t.name == name);
            upper = new[] { "UpperArmL", "UpperArmR", "ThighL", "ThighR" }.Select(Named).ToArray();
            lower = new[] { "ForearmL", "ForearmR", "ShinL", "ShinR" }.Select(Named).ToArray();
            end = new[] { "HandL", "HandR", "FootL", "FootR" }.Select(Named).ToArray();
            probe = new GameObject("Probe").AddComponent<CameraProbe>();
            made.Add(probe.gameObject);
            probe.Game = game;
            probe.Folder = StyleCapture.Folder;
            Block("Floor", Far + Vector3.down * 0.5f, new Vector3(120f, 1f, 120f), Quaternion.identity);
            yield return Stand(Far);
            ResetWatch();
            probe.EachFrame = _ => { Watch(); everyFrame?.Invoke(); };
        }

        private IEnumerator Stand(Vector3 at)
        {
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(at + Vector3.up * 0.05f);
            game.Cam.Yaw = 0f;
            game.Cam.Pitch = 9f;
            game.Cam.Snap();
            yield return StyleCapture.Wait(0.8f);
            Assert.AreEqual(ApeState.Ground, ape.State);
        }

        private void ResetWatch()
        {
            slip = snap = 0f;
            fewest = 4;
            frames = 0;
            slipAt = snapAt = null;
            for (int i = 0; i < 4; i++)
            {
                stood[i] = false;
                bend[i] = float.NaN;
            }
        }

        private void Watch()
        {
            frames++;
            fewest = Mathf.Min(fewest, pose.Supports);
            for (int i = 0; i < 4; i++)
            {
                Assert.IsFalse(float.IsNaN(end[i].position.x) || float.IsNaN(lower[i].position.x) || float.IsNaN(end[i].rotation.w), AllLimbs[i] + " is nowhere");
                bool stands = pose.Read(AllLimbs[i]).IsPlanted;
                Vector3 spot = pose.Standing(AllLimbs[i]);
                if (stands && !stood[i])
                {
                    stoodAt[i] = spot;
                }
                stood[i] = stands;
                if (stands && (spot - stoodAt[i]).magnitude > slip)
                {
                    slip = (spot - stoodAt[i]).magnitude;
                    slipAt = AllLimbs[i] + " at phase " + pose.StridePhase.ToString("0.00") + ", " + Vector3.ProjectOnPlane(ape.Velocity, Vector3.up).magnitude.ToString("0.0") + " m/s, limb at " + pose.Read(AllLimbs[i]).Extension.ToString("0.00") + ", " + (pose.Read(AllLimbs[i]).Error * 1000f).ToString("0") + " mm off, " + ape.State + ", frame " + frames;
                }
                float now = Vector3.Angle(upper[i].position - lower[i].position, end[i].position - lower[i].position);
                if (!float.IsNaN(bend[i]) && Mathf.Abs(now - bend[i]) > snap)
                {
                    snap = Mathf.Abs(now - bend[i]);
                    snapAt = AllLimbs[i] + " " + bend[i].ToString("0") + " > " + now.ToString("0") + " at phase " + pose.StridePhase.ToString("0.00") + (stands ? " planted" : " in the air") + " frame " + frames;
                }
                bend[i] = now;
            }
        }

        private void Check(string what, float allowedSnap = AllowedSnap)
        {
            Debug.Log("[Gait] " + string.Format(CultureInfo.InvariantCulture, "{0}: slip {1:0.0} mm ({2}), joints at most {3:0.0} degrees a frame ({4}), never fewer than {5} supports, {6} frames",
                what, slip * 1000f, slipAt, snap, snapAt, fewest, frames));
            // collected, so that one run tells everything
            if (slip > AllowedSlip)
            {
                faults.Add(what + ": " + slipAt + " slides " + slip.ToString("0.000") + " m");
            }
            if (snap > allowedSnap)
            {
                faults.Add(what + ": a joint snaps " + snap.ToString("0") + " degrees, " + snapAt);
            }
        }

        private static IEnumerator Wait(float seconds) => StyleCapture.Wait(seconds);

        /// <summary>From here on the next stride is photographed at evenly spaced moments, from three sides.</summary>
        private void Film(string name, int pictures)
        {
            if (!StyleCapture.Active)
            {
                return;
            }
            int taken = 0;
            float last = pose.StridePhase;
            everyFrame = () =>
            {
                float now = pose.StridePhase, goal = taken / (float)pictures;
                bool isPast = Mathf.Repeat(now - goal, 1f) < 0.5f && Mathf.Repeat(last - goal, 1f) >= 0.5f;
                last = now;
                if (!isPast)
                {
                    return;
                }
                Picture(name + "_" + taken.ToString("00"));
                if (++taken >= pictures)
                {
                    everyFrame = null;
                }
            };
        }

        /// <summary>Photographs these frames, counted from now.</summary>
        private void Series(string name, params int[] when)
        {
            int frame = 0;
            everyFrame = () =>
            {
                if (System.Array.IndexOf(when, frame) >= 0)
                {
                    Picture(name + "_" + frame.ToString("000"));
                }
                frame++;
            };
        }

        private void Picture(string name, bool withPlayer = true)
        {
            if (!StyleCapture.Active)
            {
                return;
            }
            Camera cam = game.Cam.Cam;
            Vector3 eye = cam.transform.position;
            Quaternion turn = cam.transform.rotation;
            float view = cam.fieldOfView;
            if (withPlayer)
            {
                StyleCapture.Shot(name + "_player", false);
            }
            Quaternion facing = Quaternion.Euler(0f, ape.Facing, 0f);
            Vector3 middle = ape.transform.position + Vector3.up * 0.55f;
            cam.fieldOfView = 30f;
            cam.transform.position = middle + facing * new Vector3(3.6f, 0.15f, 0f);
            cam.transform.LookAt(middle);
            StyleCapture.Shot(name + "_side", false);
            cam.transform.position = middle + facing * new Vector3(1.6f, 0.5f, 3.2f);
            cam.transform.LookAt(middle);
            StyleCapture.Shot(name + "_front", false);
            cam.fieldOfView = view;
            cam.transform.SetPositionAndRotation(eye, turn);
        }

        // ------------------------------------------------------------------ strides
        [UnityTest]
        public IEnumerator WalksOnFourLimbs()
        {
            yield return Load();
            Picture("rest");
            ape.ExternalMove = Vector3.forward * 0.2f;       // 1.3 m/s
            yield return Wait(1.2f);
            Assert.IsFalse(pose.IsBounding);
            ResetWatch();
            Film("walk", 8);
            yield return Wait(2f);
            Check("walk", AllowedSnapWalking);
            Assert.GreaterOrEqual(fewest, 2, "A walk always has two supports");
        }

        [UnityTest]
        public IEnumerator BoundsAtFullSpeed()
        {
            yield return Load();
            ape.ExternalMove = Vector3.forward;
            yield return Wait(1.2f);
            Assert.IsTrue(pose.IsBounding);
            ResetWatch();
            Film("bound", 9);
            yield return Wait(2f);
            Check("bound");
            Assert.AreEqual(0, fewest, "A bound has a moment in the air");
        }

        [UnityTest]
        public IEnumerator StartsBrakesAndTurnsRound()
        {
            yield return Load();
            Series("start", 1, 3, 5, 7, 10, 14);
            ape.ExternalMove = Vector3.forward;
            yield return Wait(1f);
            Check("start");
            ResetWatch();
            Series("stop", 1, 4, 7, 10, 14, 20, 40);
            ape.ExternalMove = Vector3.zero;
            yield return Wait(0.8f);
            Check("stop");
            Assert.AreEqual(4, pose.Supports, "It comes to rest on four limbs");
            ResetWatch();
            Series("turn", 2, 5, 8, 11, 15, 20);
            ape.ExternalMove = Vector3.back;
            yield return Wait(0.8f);
            Check("turn from standing");
            ResetWatch();
            Series("reverse", 2, 5, 8, 11, 15, 20);
            ape.ExternalMove = Vector3.forward;
            yield return Wait(0.8f);
            Check("reversal");
            ResetWatch();
            Series("corner", 2, 5, 8, 11, 15, 20);
            ape.ExternalMove = Vector3.right;
            yield return Wait(0.6f);
            Check("corner");
            ResetWatch();
            for (int i = 0; i < 90; i++)
            {
                ape.ExternalMove = Quaternion.Euler(0f, 90f + i * 3f, 0f) * Vector3.forward;        // a circle, 180 degrees per second
                yield return null;
            }
            Check("circle");
        }

        [UnityTest]
        public IEnumerator ChangesBetweenWalkAndBoundWithoutAPop()
        {
            yield return Load();
            foreach (float push in new[] { 0.2f, 0.6f, 0.25f, 1f, 0.3f, 0.15f })
            {
                ape.ExternalMove = Vector3.forward * push;
                yield return Wait(0.7f);
            }
            Check("speeds");
        }

        [UnityTest]
        public IEnumerator FollowsSlopesAndKerbs()
        {
            yield return Load();
            var turn = Quaternion.Euler(-20f, 0f, 0f);
            Vector3 foot = Far + Vector3.forward * 6f, top = foot + turn * Vector3.forward * 12f;
            Block("Slope", (foot + top) * 0.5f - turn * Vector3.up * 0.5f, new Vector3(6f, 1f, 12f), turn);
            Block("Top", new Vector3(top.x, top.y - 0.5f, top.z + 6f), new Vector3(6f, 1f, 12f), Quaternion.identity);
            foreach (float push in new[] { 1f, 0.2f })
            {
                string gait = push > 0.5f ? "bound" : "walk";
                yield return Stand(foot + Vector3.back * (push * 3f));
                ape.ExternalMove = Vector3.forward * push;
                yield return Wait(1.1f);
                ResetWatch();
                Film("slope_" + gait, 6);
                yield return Wait(0.8f);
                Assert.Greater(ape.transform.position.y, Far.y + 0.2f, "It is not on the slope");
                Check("uphill, " + gait, push > 0.5f ? AllowedSnap : AllowedSnapWalking);
            }
            yield return Stand(foot + turn * Vector3.forward * 10f + Vector3.up * 0.1f);
            ResetWatch();
            ape.ExternalMove = Vector3.back;
            yield return Wait(0.3f);
            ResetWatch();
            Film("slope_down", 6);
            yield return Wait(0.8f);
            Check("downhill");

            for (int i = 0; i < 4; i++)
            {
                Block("Kerb", Far + new Vector3(20f, 0.07f, 4f + i * 4f), new Vector3(6f, 0.14f, 2f), Quaternion.identity);
            }
            foreach (float push in new[] { 1f, 0.2f })
            {
                yield return Stand(Far + new Vector3(20f, 0f, push > 0.5f ? 0f : 2.2f));
                ResetWatch();
                everyFrame = null;
                Series("kerb_" + (push > 0.5f ? "bound" : "walk"), push > 0.5f ? new[] { 24, 27, 30, 33, 36, 39, 42, 45 } : new[] { 20, 35, 50, 65, 80, 95, 110, 125 });
                ape.ExternalMove = Vector3.forward * push;
                yield return Wait(push > 0.5f ? 2.5f : 3f);
                Assert.Greater(ape.transform.position.z, Far.z + 4.5f, "It is stuck at the kerb");
                Check("kerbs " + push, push > 0.5f ? AllowedSnapHard : AllowedSnapKerb);
            }
        }

        [UnityTest]
        public IEnumerator CarriesASmallThingOnThreeLimbs()
        {
            yield return Load();
            PropItem prop = game.Level.Props.Where(p => !p.IsBlower && !p.IsShopStock && p.Belonging == null && p.Body.mass < 5f).OrderBy(p => p.Body.mass).Skip(2).First();
            prop.transform.position = ape.Centre + Vector3.forward * 0.7f;
            yield return Wait(0.1f);
            ape.PressInteract();
            yield return Wait(0.6f);
            Assert.IsNotNull(ape.Carried);
            Debug.Log("[Gait] carries " + ape.Carried.name + ", " + ape.Carried.Body.mass + " kg");
            Picture("carry_rest");
            foreach (float push in new[] { 0.2f, 1f })
            {
                ape.ExternalMove = Vector3.forward * push;
                yield return Wait(1f);
                ResetWatch();
                Film(push > 0.5f ? "carry_bound" : "carry_walk", 6);
                float lowest = 9f;
                for (float end = Time.time + 1.4f; Time.time < end;)
                {
                    yield return null;
                    lowest = Mathf.Min(lowest, ape.Carried.transform.position.y - ape.transform.position.y);
                    Assert.IsFalse(pose.Read(Limb.HandR).IsPlanted, "It walks on the hand that carries");
                }
                Check("carrying at " + push, push > 0.5f ? AllowedSnap : AllowedSnapWalking);
                Assert.Greater(lowest, 0.3f, "The thing drags over the ground");
            }
        }

        /// <summary>The real thing: over the kerb between road and pavement in front of the cafe, seen by the player.</summary>
        [UnityTest]
        public IEnumerator CrossesTheRealKerb([Values(0.2f, 1f)] float push)
        {
            yield return Load();
            yield return Stand(new Vector3(-39f, 0.1f, 0f));
            ResetWatch();
            float lowest = ape.transform.position.y;
            string gait = push > 0.5f ? "bound" : "walk";
            Series("street_" + gait, push > 0.5f ? new[] { 10, 16, 22, 28, 34, 40 } : new[] { 60, 90, 120, 150, 180, 210 });
            ape.ExternalMove = Vector3.forward * push;
            for (float end = Time.time + 4.5f / (6.6f * push); Time.time < end;)
            {
                yield return null;
            }
            Debug.Log("[Gait] street at " + push + ": from height " + lowest.ToString("0.00") + " to " + ape.transform.position.ToString("F2"));
            Assert.Greater(ape.transform.position.z, 3.5f, "It does not get over the kerb");
            Check("street " + gait, push > 0.5f ? AllowedSnapHard : AllowedSnapKerb);
        }

        // ------------------------------------------------------------------ resting, jumping and landing
        [UnityTest]
        public IEnumerator ScratchesNowAndThenAndStopsAtOnce()
        {
            yield return Load();
            Assert.Less(pose.Upright, 0.01f, "It rests on all fours");
            Assert.AreEqual(4, pose.Supports);
            pose.ScratchNow();
            Series("scratch", 6, 14, 22, 30, 60, 100);
            yield return Wait(1.5f);
            Assert.IsTrue(pose.IsScratching);
            Assert.Greater(pose.Upright, 0.99f);
            Check("rising", AllowedSnapWalking);
            ResetWatch();
            Series("interrupt", 1, 3, 5, 7, 9, 12);
            float from = Time.time, stopped = -1f, moved = -1f, down = -1f, hand = -1f;
            ape.ExternalMove = Vector3.forward;
            Vector3 at = ape.transform.position;
            for (float end = Time.time + 0.6f; Time.time < end;)
            {
                yield return null;       // what the last frame drew
                float now = Time.time - from;
                stopped = stopped < 0f && !pose.IsScratching ? now : stopped;
                moved = moved < 0f && ape.Velocity.magnitude > 1f ? now : moved;
                down = down < 0f && pose.Upright < 0.05f ? now : down;
                hand = hand < 0f && pose.Read(Limb.HandR).IsPlanted ? now : hand;
            }
            Debug.Log("[Gait] " + string.Format(CultureInfo.InvariantCulture, "scratch interrupted: over after {0:0.000} s, moving after {1:0.000} s, back down after {2:0.000} s, that hand on the ground after {3:0.000} s", stopped, moved, down, hand));
            Assert.That(stopped, Is.InRange(0f, 0.1f));
            Assert.That(moved, Is.InRange(0f, 0.1f));
            Assert.That(down, Is.InRange(0f, 0.2f));
            Check("interruption");
        }

        [UnityTest]
        public IEnumerator JumpsAndLandsBackIntoItsStride()
        {
            yield return Load();
            ape.ExternalMove = Vector3.forward;
            yield return Wait(1f);
            Series("jump", 1, 3, 6, 10, 20, 34, 44, 50, 52, 54, 56, 58, 60, 63, 66, 70);
            ape.PressTraverse();
            Assert.AreEqual(ApeState.Air, ape.State);
            yield return Wait(0.3f);
            while (ape.State != ApeState.Ground)
            {
                yield return null;
            }
            float from = Time.time, planted = -1f;
            float slowest = 99f, lowest = 9f;
            for (float end = Time.time + 0.6f; Time.time < end;)
            {
                yield return null;       // what the last frame drew
                planted = planted < 0f && pose.Supports > 0 ? Time.time - from : planted;
                slowest = Mathf.Min(slowest, ape.Velocity.magnitude);
                lowest = Mathf.Min(lowest, pose.Visual.position.y - ape.transform.position.y);
            }
            Debug.Log("[Gait] " + string.Format(CultureInfo.InvariantCulture, "landing: first limb down after {0:0.000} s, never slower than {1:0.0} m/s, body never below {2:0.00} m", planted, slowest, lowest));
            Assert.IsTrue(pose.IsBounding);
            Assert.That(planted, Is.InRange(0f, 0.1f));
            Assert.Greater(slowest, 5.5f);
            Check("jump and landing", AllowedSnapHard);
        }

        [UnityTest]
        public IEnumerator DropsOnAllFours([Values(1f, 4.5f)] float height)
        {
            yield return Load();
            ape.Teleport(Far + Vector3.up * height);
            yield return null;
            ResetWatch();
            while (ape.State != ApeState.Ground)
            {
                yield return null;
            }
            Series("drop_" + height.ToString("0"), 0, 2, 4, 7, 11, 16, 24, 40);
            float from = Time.time, calm = -1f;
            for (float end = Time.time + 1.2f; Time.time < end;)      // the slapping hands go back to their knuckles in this time
            {
                yield return null;
                float high = pose.Visual.position.y - ape.transform.position.y;
                calm = high < 0.42f ? -1f : calm < 0f ? Time.time - from : calm;
            }
            Debug.Log("[Gait] drop of " + height + " m: up again after " + calm.ToString("0.00") + " s, " + pose.Supports + " supports");
            Assert.AreEqual(4, pose.Supports);
            Assert.That(calm, Is.InRange(0f, 0.4f), "It stays in its crouch");
            Check("drop");
        }

        [UnityTest]
        public IEnumerator RisesForHeavyThingsAndAimsTheBlower()
        {
            yield return Load();
            PropItem heavy = game.Level.Props.Where(p => !p.IsBlower && !p.IsShopStock && p.Belonging == null && p.Body.mass > 5f).OrderBy(p => p.Body.mass).First();
            PropItem blower = game.Level.Props.First(p => p.IsBlower);
            foreach (PropItem prop in new[] { heavy, blower })
            {
                ape.ExternalMove = Vector3.zero;
                yield return Wait(0.5f);
                prop.transform.position = ape.Centre + Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.forward * 0.8f;
                yield return Wait(0.1f);
                ape.PressInteract();
                yield return Wait(0.8f);
                Assert.AreSame(prop, ape.Carried);
                Assert.AreEqual(prop == heavy ? 1f : 0f, pose.Upright, 0.01f);
                string name = prop == heavy ? "heavy" : "blower";
                Picture(name + "_rest");
                ResetWatch();
                ape.ExternalMove = Vector3.forward;
                yield return Wait(0.6f);
                Film(name, 4);
                yield return Wait(0.7f);
                Check(name);
                ape.PressInteract();
                yield return Wait(0.5f);
                Assert.IsNull(ape.Carried);
            }
        }

        [UnityTest]
        public IEnumerator StopsAtEdgesAndWalls()
        {
            yield return Load();
            Block("Roof", Far + new Vector3(-20f, 2f, 0f), new Vector3(6f, 1f, 6f), Quaternion.identity);
            Block("Wall", Far + new Vector3(20f, 1f, 3f), new Vector3(6f, 2f, 1f), Quaternion.identity);
            yield return Stand(Far + new Vector3(-20f, 2.5f, 2.75f));
            yield return Wait(0.5f);
            Picture("edge");
            foreach (Limb limb in AllLimbs)
            {
                if (pose.Read(limb).IsPlanted)
                {
                    Assert.AreEqual(Far.y + 2.5f, pose.Standing(limb).y, 0.02f, limb + " stands on nothing");
                }
            }
            yield return Stand(Far + new Vector3(20f, 0f, 1.5f));
            ape.ExternalMove = Vector3.forward;
            yield return Wait(0.5f);
            ResetWatch();
            yield return Wait(0.8f);
            Picture("wall");
            Check("pushing a wall");
            foreach (Limb limb in AllLimbs)
            {
                Assert.Less(pose.Standing(limb).z, Far.z + 2.5f, limb + " is in the wall");
            }
        }

        [UnityTest]
        public IEnumerator MakesNoGarbage()
        {
            yield return Load();
            ape.ExternalMove = Vector3.forward;
            yield return Wait(1f);
            probe.EachFrame = null;
            var late = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), pose, typeof(OrangutanPose).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            late();
            Assert.That(() => late(), new NotConstraint(new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint()));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 2000; i++)
            {
                late();
            }
            Debug.Log("[Gait] LateUpdate of the pose costs " + (watch.Elapsed.TotalMilliseconds / 2000.0).ToString("0.0000", CultureInfo.InvariantCulture) + " ms in the editor");
        }
    }
}
