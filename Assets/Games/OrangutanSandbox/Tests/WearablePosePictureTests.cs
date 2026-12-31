using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Clothes in the livelier poses: sitting, stretching, looking out, leaping, and the last part of a step. Does nothing without OSB_SHOTS.</summary>
    public class WearablePosePictureTests
    {
        private static readonly Vector3 Street = new Vector3(-57f, 0.3f, 2f);
        private static readonly string[][] Outfits =
        {
            new[] { "eyes.sunglasses", "head.straw_hat", "torso.market_apron", "feet.blue_sneakers" },
            new[] { "eyes.swim_goggles", "head.hard_hat", "torso.market_apron", "back.trail_pack", "feet.blue_sneakers" },
            new[] { "eyes.swim_goggles", "torso.striped_scarf", "back.trail_pack" },
            new[] { "head.top_hat", "back.hero_cape" },
        };

        private CosmeticStage stage;

        private OrangutanController Ape => stage.Ape;

        [UnitySetUp]
        public IEnumerator Open()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("OSB_SHOTS is not set");
            }
            stage = new CosmeticStage();
            yield return stage.Open();
            stage.GiveAll();
        }

        [TearDown]
        public void Close() => stage?.Close();

        [UnityTest]
        public IEnumerator Poses([Values(0, 1)] int index)
        {
            foreach (string id in Outfits[index])
            {
                Assert.IsTrue(stage.Cosmetics.Wear(stage.Item(id).Slot, stage.Item(id)), id);
            }
            Ape.GetComponent<HatTip>().Cancel();
            OrangutanPose pose = stage.Wearer.Pose;
            string name = "pose" + index + "_";
            foreach (IdleAct act in new[] { IdleAct.Sit, IdleAct.LookOut, IdleAct.ScratchSide, IdleAct.Stretch, IdleAct.Cheer })
            {
                yield return stage.StandAt(Street, 200f);
                pose.Play(act);
                yield return StyleCapture.Wait(act == IdleAct.Sit ? 2.6f : 1.2f);
                Assert.AreEqual(act, pose.Act);
                Shot(name + act + "_front", new Vector3(0.5f, 0f, 1f), 0.15f);
                Shot(name + act + "_side", new Vector3(1f, 0f, -0.35f), 0.4f);
                StyleCapture.Release();
            }
            foreach (int leap in new[] { 1, 3 })
            {
                yield return stage.StandAt(new Vector3(-58f, 0.4f, 0f), 90f);
                pose.ExternalLeap = leap;
                Ape.ExternalMove = Vector3.right;
                yield return StyleCapture.Wait(0.7f);
                Ape.PressTraverse();
                yield return StyleCapture.Wait(0.35f);
                Shot(name + "leap" + leap, new Vector3(1f, 0f, 0.3f), 0.1f);
                StyleCapture.Release();
                Ape.ExternalMove = Vector3.zero;
                pose.ExternalLeap = -1;
            }
        }

        /// <summary>And in the clips made by hand: waiting, scratching, looking at a can, drinking it and wiping the mouth.</summary>
        [UnityTest]
        public IEnumerator Clips([Values(0, 1, 2, 3)] int index)
        {
            foreach (string id in Outfits[index])
            {
                Assert.IsTrue(stage.Cosmetics.Wear(stage.Item(id).Slot, stage.Item(id)), id);
            }
            Ape.GetComponent<HatTip>().Cancel();
            OrangutanPose pose = stage.Wearer.Pose;
            stage.Game.ClipChoice.Drink = stage.Game.ClipChoice.Idle = true;
            yield return stage.StandAt(Street, 200f);
            Assert.AreEqual(index != 2, (pose.Covered & BodyCover.Crown) != 0, "a hat is on its head");
            Assert.AreEqual(index == 3, (pose.Covered & BodyCover.Seat) != 0, "a cape hangs over its bum");
            foreach (ActClip clip in pose.Clips.IdleMoments.Where(c => (c.NotWhenCovered & pose.Covered) == 0).Prepend(pose.Clips.Idle))
            {
                pose.Play(IdleAct.None);
                pose.WaitNow(clip == pose.Clips.Idle ? null : clip, false, clip == pose.Clips.Idle ? 2f * clip.Seconds : 0.8f);
                yield return InputStage.Until(() => pose.Playing == clip && pose.PlayingAge > 1.2f, 14f);
                Assert.AreSame(clip, pose.Playing);
                Shot("clip" + index + "_" + clip.name + "_front", new Vector3(0.5f, 0f, 1f), 0.15f);
                Shot("clip" + index + "_" + clip.name + "_side", new Vector3(1f, 0f, -0.35f), 0.4f);
                Shot("clip" + index + "_" + clip.name + "_behind", new Vector3(0.45f, 0f, -1f), 0.4f);
                StyleCapture.Release();
            }
            PropItem can = stage.Game.Level.Props.First(p => p.Drink != null && !p.IsShopStock);
            Ape.Receive(can);
            yield return StyleCapture.Wait(1f);
            Assert.IsTrue(pose.Drink());
            foreach (float age in new[] { 0.35f, 1.4f, 2.1f })
            {
                yield return InputStage.Until(() => pose.DrinkAge > age, 4f);
                Assert.IsTrue(pose.IsDrinking);
                Shot("clip" + index + "_drink" + age.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "_front", new Vector3(-0.5f, 0f, 1f), 0.15f);
                Shot("clip" + index + "_drink" + age.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "_side", new Vector3(1f, 0f, 0.3f), 0.2f);
                StyleCapture.Release();
            }
        }

        /// <summary>The shoes from the side, close to the street, through one slow step.</summary>
        [UnityTest]
        public IEnumerator Steps()
        {
            stage.Cosmetics.Wear(CosmeticSlot.Feet, stage.Item("feet.blue_sneakers"));
            yield return stage.StandAt(new Vector3(-58f, 0.4f, 0f), 90f);
            Ape.ExternalMove = Vector3.right * 0.4f;
            yield return StyleCapture.Wait(1f);
            Renderer[] shoes = stage.Wearer.At(CosmeticSlot.Feet).Looks.ToArray();
            float deepest = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                foreach (Renderer shoe in shoes)
                {
                    deepest = Mathf.Max(deepest, Under(shoe));
                }
                if (i % 6 == 0)
                {
                    Vector3 feet = (shoes[0].bounds.center + shoes[1].bounds.center) * 0.5f;
                    StyleCapture.Frame(feet + new Vector3(0f, 0.12f, -1.6f), feet, 36f);
                    StyleCapture.Shot("step_" + i.ToString("00"), 720, 480, false);
                    StyleCapture.Release();
                }
            }
            Debug.Log("[Wear] deepest point of a shoe under the street while walking: " + (deepest * 1000f).ToString("0") + " mm");
        }

        private float Under(Renderer shoe)
        {
            float lowest = shoe.GetComponent<MeshFilter>().sharedMesh.vertices.Min(v => shoe.transform.TransformPoint(v).y);
            Vector3 over = shoe.bounds.center + Vector3.up;
            return Physics.Raycast(over, Vector3.down, out RaycastHit hit, 3f, Layers.World) ? hit.point.y - lowest : 0f;
        }

        private void Shot(string name, Vector3 from, float up)
        {
            Vector3 middle = Ape.Centre + Vector3.up * 0.05f;
            Vector3 way = Quaternion.Euler(0f, Ape.Facing, 0f) * from.normalized;
            StyleCapture.Frame(middle + way * 2.5f + Vector3.up * up, middle, 42f);
            StyleCapture.Shot(name, 720, 720, false);
        }
    }
}
