using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Hands and feet on their contacts: how exactly they stay there, on moving supports too, and that letting go leaves nothing
    /// behind. OSB_SHOTS saves the stand, the walk and the hang from the side, the front and close by.
    /// </summary>
    public class RigContactTests
    {
        const float AllowedError = 0.01f;       // m
        static readonly Limb[] AllLimbs = { Limb.HandL, Limb.HandR, Limb.FootL, Limb.FootR };

        SandboxGame game;
        OrangutanPose pose;
        GameObject support;

        IEnumerator Load(bool isFrozen = true)
        {
            LogAssert.ignoreFailingMessages = true;       // an empty field is reported as an error, the test is only skipped
            yield return StyleCapture.Load();
            LogAssert.ignoreFailingMessages = false;
            game = SandboxGame.Instance;
            pose = game.Ape.GetComponent<OrangutanPose>();
            if (!pose.HasLimbEnds)
            {
                Assert.Ignore("Hands, feet or MotionConfig are not assigned on Prefabs/Orangutan.prefab yet, see Orangutan_Style_A/CONTRACT_RIG.md");
            }
            if (isFrozen)
            {
                game.Ape.enabled = false;       // only the pose is under test
                game.Ape.Body.isKinematic = true;
            }
            support = new GameObject("Test support");
            support.transform.position = game.Ape.transform.position;
        }

        [TearDown]
        public void Restore()
        {
            Time.captureFramerate = 0;
            if (support != null)
            {
                Object.Destroy(support);
            }
        }

        Quaternion Facing => Quaternion.Euler(0f, game.Ape.Facing, 0f);

        Transform PartNamed(string name) => game.Ape.GetComponentsInChildren<Transform>().First(t => t.name == name);

        void AssertOnContacts(string when, params Limb[] limbs)
        {
            foreach (var limb in limbs)
            {
                var state = pose.Read(limb);
                Assert.IsTrue(state.IsPlanted, limb + " is not planted, " + when);
                Assert.Less(state.Error, AllowedError, limb + " is off its contact, " + when);
            }
        }

        void AssertNoNaN()
        {
            foreach (var t in game.Ape.GetComponentsInChildren<Transform>())
            {
                var m = t.localToWorldMatrix;
                for (int i = 0; i < 16; i++)
                {
                    Assert.IsFalse(float.IsNaN(m[i]) || float.IsInfinity(m[i]), t.name + " is nowhere");
                }
            }
        }

        /// <summary>Longest deviation of the axes of a hand from size 1 and from square to each other.</summary>
        static float Deformation(Transform part)
        {
            Vector3 x = part.TransformVector(Vector3.right), y = part.TransformVector(Vector3.up), z = part.TransformVector(Vector3.forward);
            float unit = x.magnitude;
            return Mathf.Max(Mathf.Abs(y.magnitude / unit - 1f), Mathf.Abs(z.magnitude / unit - 1f), Mathf.Abs(Vector3.Dot(x, y)) / (unit * unit),
                Mathf.Max(Mathf.Abs(Vector3.Dot(y, z)), Mathf.Abs(Vector3.Dot(z, x))) / (unit * unit));
        }

        void Shots(string name, Vector3 middle, float distance)
        {
            if (!StyleCapture.Active)
            {
                return;
            }
            var centre = game.Ape.transform.position + Facing * middle;
            StyleCapture.Frame(centre + Facing * new Vector3(distance, 0.1f, 0f), centre, 30f);
            StyleCapture.Shot(name + "_side", false);
            StyleCapture.Frame(centre + Facing * new Vector3(0f, 0.1f, distance), centre, 30f);
            StyleCapture.Shot(name + "_front", false);
            StyleCapture.Frame(centre + Facing * new Vector3(distance * 0.55f, distance * 0.22f, distance * 0.5f), centre, 30f);
            StyleCapture.Shot(name + "_close", false);
        }

        // ------------------------------------------------------------------ rules without a rig
        [Test]
        public void TwoBonesMeetTheirTargetAndNeverSnapStraight()
        {
            const float first = 0.30f, second = 0.31f, softness = 0.018f, length = first + second;
            float last = 0f;
            for (float wanted = 0.1f; wanted < 1f; wanted += 0.005f)
            {
                LimbIk.Solve(new Vector3(0f, -wanted, 0f), Vector3.back, first, second, softness, false, out var a, out var b);
                var end = a * first + b * second;
                Assert.LessOrEqual(end.magnitude, length + 1e-4f);
                Assert.Greater(end.magnitude, last - 1e-5f, "The limb folds while the target moves away");
                last = end.magnitude;
                if (wanted <= length)
                {
                    Assert.Less((end - new Vector3(0f, -wanted, 0f)).magnitude, 0.007f, "Misses at " + wanted);
                }
                Assert.LessOrEqual((a * first).z, 1e-4f, "The elbow is on the wrong side");
            }
        }

        [Test]
        public void ImpossibleTargetsGiveNoNaN()
        {
            foreach (var target in new[] { Vector3.zero, Vector3.up * 100f, Vector3.back * 0.2f })
            {
                LimbIk.Solve(target, Vector3.back, 0.3f, 0.31f, 0.018f, false, out var a, out var b);
                var turn = LimbIk.Hanging(a, Vector3.back) * LimbIk.Hanging(b, Vector3.zero);
                Assert.AreEqual(1f, a.magnitude, 1e-3f);
                Assert.AreEqual(1f, b.magnitude, 1e-3f);
                Assert.AreEqual(1f, Quaternion.Dot(turn, turn), 1e-2f);
            }
        }

        [Test]
        public void ARecordStaysOnItsSupportAndForgetsIt()
        {
            support = new GameObject("Test support");
            var contact = new LimbContact();
            contact.Plant(new ContactTarget { Support = support.transform, Point = new Vector3(1f, 0f, 0f), Normal = Vector3.up, Direction = Vector3.forward }, 0f);
            support.transform.SetPositionAndRotation(new Vector3(0f, 2f, 0f), Quaternion.Euler(0f, 90f, 0f));
            contact.Resolve(out var point, out var normal, out var direction);
            Assert.Less((point - new Vector3(0f, 2f, -1f)).magnitude, 1e-4f);
            Assert.Less((normal - Vector3.up).magnitude, 1e-4f);
            Assert.Less((direction - Vector3.right).magnitude, 1e-4f);
            contact.Release(0.1f);
            Assert.IsFalse(contact.IsPlanted);
            Assert.IsTrue(contact.Advance(0.05f), "It has to fade");
            Assert.AreEqual(0.5f, contact.Weight, 1e-3f);
            Assert.IsFalse(contact.Advance(0.06f));
            contact.Plant(new ContactTarget { Support = support.transform }, 0f);
            Object.DestroyImmediate(support);
            Assert.IsFalse(contact.Advance(0.01f), "It holds on to something that is gone");
            Assert.IsFalse(contact.IsActive);
        }

        // ------------------------------------------------------------------ on the model
        [UnityTest]
        public IEnumerator StandsOnFourPoints()
        {
            yield return Load();
            pose.Proof = ExternalPose.Stand;
            yield return null;
            yield return null;
            AssertOnContacts("standing", AllLimbs);
            AssertNoNaN();
            float ground = game.Ape.transform.position.y;
            foreach (var limb in AllLimbs)
            {
                Assert.AreEqual(ground, pose.Read(limb).Drawn.y, AllowedError, limb + " is not on the ground");
            }
            float shoulder = PartNamed("UpperArmL").position.y - ground, hip = PartNamed("ThighL").position.y - ground;
            Debug.Log("[Rig] stand: shoulder " + shoulder.ToString("0.000") + " m, hip " + hip.ToString("0.000") + " m, " + string.Join(", ", AllLimbs.Select(l => l + " " + (pose.Read(l).Error * 1000f).ToString("0.0") + " mm at " + pose.Read(l).Extension.ToString("0.00"))));
            Assert.Less(hip, shoulder - 0.1f, "The hips belong under the shoulders");
            float ahead = Vector3.Dot(Facing * Vector3.forward, PartNamed("UpperArmL").position - PartNamed("ThighL").position), slope = Mathf.Atan2(shoulder - hip, ahead) * Mathf.Rad2Deg;
            Debug.Log("[Rig] stand: spine at " + slope.ToString("0") + " degrees, forearms " + string.Join(", ", new[] { "L", "R" }.Select(s => Vector3.Angle(Vector3.up, PartNamed("Forearm" + s).position - PartNamed("Hand" + s).position).ToString("0"))) + " degrees off vertical");
            Assert.That(slope, Is.InRange(25f, 37f), "The back is long and low");
            foreach (string s in new[] { "L", "R" })
            {
                float elbow = Mathf.Abs(Vector3.Dot(Facing * Vector3.right, PartNamed("Forearm" + s).position - game.Ape.transform.position));
                Assert.Less(elbow, 0.34f, "The elbow sticks out");
            }
            Shots("stand", new Vector3(0f, 0.5f, 0.05f), 2.9f);
        }

        /// <summary>The two halves of the torso have to overlap over the whole range of the spine, and no pose may go beyond it.</summary>
        [UnityTest]
        public IEnumerator TheSpineBendsAndGetsLongerWithoutAGap()
        {
            yield return Load();
            pose.Proof = ExternalPose.Stand;
            Transform pelvis = PartNamed("Pelvis"), chest = PartNamed("Chest"), arm = PartNamed("UpperArmL");
            Vector3[] seat = pelvis.GetComponent<MeshFilter>().sharedMesh.vertices, back = chest.GetComponent<MeshFilter>().sharedMesh.vertices;
            float least = 9f, shortest = 9f, longest = 0f;
            foreach (float extra in new[] { 0f, 0.09f, 0.18f, 0.5f })
            {
                foreach (float bend in new[] { -35f, 0f, 35f, 80f })
                {
                    pose.ProofSpine = new Vector2(extra, bend);
                    yield return null;
                    Assert.LessOrEqual(pose.SpineLength, 0.521f, "Longer than the fur covers");
                    Assert.LessOrEqual(pose.SpineBend, 35.1f, "Bent further than the fur covers");
                    Assert.AreEqual(Mathf.Min(Mathf.Abs(bend), 35f), pose.SpineBend, 0.2f, "Bend asked for: " + bend);
                    var along = (arm.position - pelvis.position).normalized;
                    float top = seat.Max(v => Vector3.Dot(pelvis.TransformPoint(v), along)), bottom = back.Min(v => Vector3.Dot(chest.TransformPoint(v), along));
                    least = Mathf.Min(least, top - bottom);
                    if (bend == 0f)
                    {
                        var shoulders = 0.5f * (arm.position + PartNamed("UpperArmR").position);
                        float length = (shoulders - pelvis.position).magnitude;
                        shortest = Mathf.Min(shortest, length);
                        longest = Mathf.Max(longest, length);
                    }
                    AssertNoNaN();
                    if (extra == 0f || extra == 0.18f)
                    {
                        Shots("spine_" + (extra * 100f).ToString("00") + "_" + bend.ToString("0"), new Vector3(0f, 0.5f, 0.05f), 2.9f);
                    }
                }
            }
            pose.ProofSpine = null;
            Debug.Log("[Rig] spine " + shortest.ToString("0.000") + " to " + longest.ToString("0.000") + " m, parts overlap by at least " + least.ToString("0.000") + " m");
            Assert.AreEqual(0.34f, shortest, 0.01f);
            Assert.AreEqual(0.52f, longest, 0.01f);
            Assert.Greater(least, 0.05f, "The waist comes apart");
        }

        /// <summary>A hat takes the place of the crown: the crown goes, the glasses and the side locks stay.</summary>
        [UnityTest]
        public IEnumerator AHatFindsItsPlaceOnTheHead()
        {
            yield return Load();
            var head = PartNamed("Head");
            Assert.IsNotNull(pose.HeadSocket);
            Assert.IsNotNull(pose.HeadCrown);
            Assert.AreSame(head, pose.HeadSocket.parent);
            Assert.AreSame(head, pose.HeadCrown.transform.parent);
            pose.Proof = ExternalPose.Stand;
            yield return null;
            // the head looks ahead and 4 degrees down in this pose, whatever the body does
            var level = Facing * Quaternion.Euler(4f, 0f, 0f);
            Assert.Less(Vector3.Angle(pose.HeadSocket.up, level * Vector3.up), 1f, "Up is out of the crown");
            Assert.Less(Vector3.Angle(pose.HeadSocket.forward, level * Vector3.forward), 1f, "Forward is the face");
            Assert.AreEqual(1f, pose.HeadSocket.lossyScale.y, 0.01f, "A hat would get the wrong size");
            var crown = pose.HeadCrown.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => pose.HeadSocket.InverseTransformPoint(pose.HeadCrown.transform.TransformPoint(v))).ToArray();
            Assert.Greater(crown.Max(v => v.y), 0.12f, "The crown stands up from the head");
            Assert.Less(crown.Max(v => v.z), 0.20f, "The fringe hangs over the glasses");
            Assert.AreSame(head, PartNamed("HeadCrown").parent);
            Assert.AreSame(head, PartNamed("HeadGlasses").parent, "The glasses belong to the head");
            Assert.IsTrue(PartNamed("HeadGlasses").GetComponent<Renderer>().sharedMaterials.Any(m => m.name.Contains("shades")));
            Assert.IsFalse(head.GetComponent<Renderer>().sharedMaterials.Any(m => m.name.Contains("shades")), "The glasses cannot be taken off");
            Assert.IsFalse(pose.HeadCrown.sharedMaterials.Any(m => m.name.Contains("shades")));
        }

        [UnityTest]
        public IEnumerator TheHeroStaysWithinItsBudget()
        {
            yield return Load();
            var meshes = PartNamed("Pelvis").parent.GetComponentsInChildren<MeshFilter>(true);
            long triangles = meshes.Sum(m => Enumerable.Range(0, m.sharedMesh.subMeshCount).Sum(i => (long)m.sharedMesh.GetIndexCount(i)) / 3);
            int materials = meshes.SelectMany(m => m.GetComponent<Renderer>().sharedMaterials).Distinct().Count();
            Debug.Log("[Rig] hero: " + triangles + " triangles, " + materials + " materials, " + meshes.Length + " parts");
            Assert.Less(triangles, 45000);
            Assert.LessOrEqual(materials, 12);
        }

        [UnityTest]
        public IEnumerator WalksOnTheSpot()
        {
            yield return Load();
            pose.Proof = ExternalPose.Walk;
            float worst = 0f;
            for (int step = 0; step < 40; step++)
            {
                pose.ProofPhase = step / 40f;
                yield return null;
                var planted = AllLimbs.Where(l => pose.Read(l).IsPlanted).ToArray();
                Assert.GreaterOrEqual(planted.Length, 2, "Fewer than two supports at " + pose.ProofPhase);
                AssertOnContacts("walking at " + pose.ProofPhase, planted);
                worst = Mathf.Max(worst, planted.Max(l => pose.Read(l).Error));
                if (step == 2 || step == 7 || step == 12 || step == 18)
                {
                    Shots("walk_" + (step * 25 / 10).ToString("00"), new Vector3(0f, 0.5f, 0.05f), 2.9f);
                }
            }
            AssertNoNaN();
            Debug.Log("[Rig] walk: contacts at most " + (worst * 1000f).ToString("0.0") + " mm off");
        }

        [UnityTest]
        public IEnumerator HangsFromACurledHand()
        {
            yield return Load();
            // a bar of its own, so nothing of the street is in the picture
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bar.transform.SetParent(support.transform, false);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            bar.transform.localScale = new Vector3(0.036f, 0.9f, 0.036f);
            support.transform.SetPositionAndRotation(game.Ape.transform.position + Vector3.up * 1.9f, Facing * Quaternion.Euler(0f, 90f, 0f));
            pose.ProofSupport = support.transform;
            pose.Proof = ExternalPose.Hang;
            yield return null;
            yield return null;
            AssertOnContacts("hanging", Limb.HandL);
            AssertNoNaN();
            var hold = pose.Read(Limb.HandL);
            Vector3 wrist = PartNamed("HandL").position, middle = support.transform.position;
            Debug.Log("[Rig] hang: " + (hold.Error * 1000f).ToString("0.0") + " mm off, arm at " + hold.Extension.ToString("0.00") + ", wrist " + (middle - wrist).ToString("F3") + " under the bar");
            Assert.Less(Vector3.Angle(middle - wrist, Vector3.up), 25f, "The wrist is not under the bar");
            Assert.Greater(hold.Extension, 0.93f, "The arm is not straight");
            Assert.IsTrue(PartNamed("HandL").GetComponent<Renderer>().enabled, "The holding hand has to be curled");
            Assert.IsTrue(PartNamed("HandOpenR").GetComponent<Renderer>().enabled, "The free hand has to be open");
            Shots("hang", new Vector3(0f, 1.15f, 0f), 3.4f);
            StyleCapture.Frame(middle + Facing * new Vector3(0.7f, 0.15f, 0.35f), middle + Vector3.down * 0.05f, 30f);
            StyleCapture.Shot("hang_grip", false);
        }

        [UnityTest]
        public IEnumerator ContactsFollowASupportThatMovesAndTurns()
        {
            yield return Load();
            pose.ProofSupport = support.transform;
            pose.Proof = ExternalPose.Stand;
            yield return null;
            var start = pose.Read(Limb.HandL).Target;
            var origin = support.transform.position;
            float moved = 0f;
            for (int i = 1; i <= 60; i++)
            {
                float t = i / 60f * Mathf.PI * 2f;
                support.transform.SetPositionAndRotation(origin + new Vector3(0.05f * Mathf.Sin(t), 0.03f * (1f - Mathf.Cos(t)), 0f), Quaternion.Euler(3f * Mathf.Sin(t), 8f * Mathf.Sin(t), 0f));
                yield return null;
                AssertOnContacts("on a moving support, frame " + i, AllLimbs);
                moved = Mathf.Max(moved, (pose.Read(Limb.HandL).Target - start).magnitude);
            }
            Assert.Greater(moved, 0.04f, "The contact did not move with its support");
            AssertNoNaN();
        }

        [UnityTest]
        public IEnumerator LettingGoLeavesNothingBehind()
        {
            yield return Load();
            pose.ProofSupport = support.transform;
            pose.Proof = ExternalPose.Stand;
            yield return null;
            pose.Proof = ExternalPose.None;
            yield return null;
            Assert.IsFalse(AllLimbs.Any(l => pose.Read(l).IsPlanted), "Leaving a pose has to clear its contacts");

            var point = game.Ape.transform.position + Facing * new Vector3(-0.35f, 0f, 0.3f);
            var target = new ContactTarget { Support = support.transform, Point = point, Normal = Vector3.up, Direction = Facing * Vector3.forward, Use = HandUse.Palm };
            pose.Plant(Limb.HandL, target);
            yield return StyleCapture.Wait(0.2f);
            Assert.AreEqual(1f, pose.Read(Limb.HandL).Weight, 1e-3f);
            pose.Release(Limb.HandL);
            yield return null;
            Assert.IsFalse(pose.Read(Limb.HandL).IsPlanted);
            Assert.Greater(pose.Read(Limb.HandL).Weight, 0f, "It has to fade");
            yield return StyleCapture.Wait(0.2f);
            Assert.AreEqual(0f, pose.Read(Limb.HandL).Weight);

            pose.Plant(Limb.HandL, target, 0f);
            yield return null;
            pose.ClearContacts();
            Assert.AreEqual(0f, pose.Read(Limb.HandL).Weight);

            pose.Plant(Limb.HandL, target, 0f);
            yield return null;
            support.transform.position += Vector3.right * 5f;
            yield return null;
            Assert.IsFalse(pose.Read(Limb.HandL).IsPlanted, "A contact far out of reach has to go");

            support.transform.position -= Vector3.right * 5f;
            pose.Plant(Limb.HandL, target, 0f);
            yield return null;
            Object.Destroy(support);
            yield return null;
            yield return null;
            Assert.IsFalse(pose.Read(Limb.HandL).IsPlanted, "The support is gone");
            AssertNoNaN();
        }

        [UnityTest]
        public IEnumerator AStretchedArmKeepsTheHandItsSize()
        {
            yield return Load();
            var hand = PartNamed("HandL");
            var shoulder = PartNamed("UpperArmL");
            float size = hand.TransformVector(Vector3.right).magnitude, longest = 1f, worst = 0f;
            for (int i = 0; i <= 30; i++)
            {
                support.transform.position = shoulder.position + new Vector3(-0.1f, 0.7f + i * 0.015f, 0.15f);
                pose.Plant(Limb.HandL, new ContactTarget { Support = support.transform, Point = support.transform.position, Normal = Vector3.up, Direction = Facing * Vector3.right, Use = HandUse.Grip, MaxStretch = 1.8f }, 0f);
                yield return null;
                longest = Mathf.Max(longest, pose.Stretch);
                worst = Mathf.Max(worst, Deformation(hand), Mathf.Abs(hand.TransformVector(Vector3.right).magnitude / size - 1f));
                AssertOnContacts("with the arm at " + pose.Stretch, Limb.HandL);
            }
            Debug.Log("[Rig] stretch " + longest.ToString("0.00") + ", hand deformed by " + worst.ToString("0.0000"));
            Assert.Greater(longest, 1.3f, "The arm was meant to stretch");
            Assert.Less(worst, 0.002f, "The hand is pulled out of shape");
        }

        /// <summary>In normal play nothing is planted yet, hands and feet hang on their limbs and keep their shape during a grab.</summary>
        [UnityTest]
        public IEnumerator PlayLeavesTheContactsAlone()
        {
            yield return Load(false);
            var ape = game.Ape;
            ape.Teleport(new Vector3(-37f, 0.4f, 4.6f));
            game.Cam.Yaw = 0f;
            yield return StyleCapture.Wait(0.6f);
            Shots("idle", new Vector3(0f, 0.6f, 0f), 3.4f);
            game.Cam.Yaw = 0f;
            StyleCapture.Release();
            var parts = new[] { "HandL", "HandR", "FootL", "FootR" }.Select(PartNamed).ToArray();
            ape.PressTraverse();
            float worst = 0f, longest = 1f;
            bool isShot = false;
            for (float end = Time.time + 1.4f; Time.time < end;)
            {
                yield return null;
                worst = Mathf.Max(worst, parts.Max(Deformation));
                longest = Mathf.Max(longest, pose.Stretch);
                Assert.IsFalse(AllLimbs.Any(l => pose.Read(l).IsPlanted));
                if (!isShot && ape.State == ApeState.Swing && ape.StateTime > 0.5f)
                {
                    isShot = true;
                    Shots("swing", new Vector3(0f, 0.9f, 0f), 3.4f);
                    StyleCapture.Release();
                }
            }
            Assert.Greater(longest, 1.1f, "The arm was meant to stretch");
            Assert.Less(worst, 0.002f);
            AssertNoNaN();
        }
    }
}
