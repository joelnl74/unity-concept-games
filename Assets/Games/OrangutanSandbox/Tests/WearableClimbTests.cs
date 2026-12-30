using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Clothes while walking, sitting on the ground, climbing up a wall, hanging from an edge, pulling up over it and vaulting: how far they go into walls, and
    /// how far the pack and the apron go into the hat. Arms against the hat are only written down:
    /// PoseClearanceTests keeps them out of the bare head, and a bill may dip into the fur of an arm. Pictures with OSB_SHOTS set.
    /// </summary>
    public class WearableClimbTests
    {
        private const float InHat = 0.02f, InHatForAMoment = 0.045f, InWall = 0.02f, OverAnEdge = 0.06f;      // metres

        private static readonly string[][] Outfits =
        {
            new[] { "eyes.sunglasses", "head.straw_hat", "torso.market_apron", "feet.blue_sneakers" },
            new[] { "eyes.swim_goggles", "head.hard_hat", "torso.market_apron", "back.trail_pack", "feet.blue_sneakers" },
            new[] { "feet.blue_sneakers" },          // bareheaded, to compare with
            new[] { "eyes.reading_glasses", "head.harbor_cap", "torso.market_apron", "back.trail_pack", "feet.blue_sneakers" },
            new[] { "eyes.sunglasses", "head.fairway_visor", "torso.market_apron", "back.trail_pack" },
        };

        private readonly Dictionary<string, (float depth, string when)> deepest = new Dictionary<string, (float, string)>();
        private readonly Dictionary<Mesh, Vector3[]> points = new Dictionary<Mesh, Vector3[]>();
        private readonly List<BoxCollider> solids = new List<BoxCollider>();
        private ClimbStage stage;
        private CosmeticWearer wearer;
        private string doing, picture;
        private MeshCollider hatShape;
        private SphereCollider dot;
        private Renderer[] arms, trunk;
        private Renderer onHead;

        private OrangutanController Ape => stage.Ape;

        [SetUp]
        public void SetUp()
        {
            stage = new ClimbStage();
            deepest.Clear();
            solids.Clear();
        }

        [TearDown]
        public void CleanUp() => stage.CleanUp();

        [UnityTest]
        public IEnumerator ClothesOnTheWall([Values(0, 1, 2, 3, 4)] int index)
        {
            yield return Dress(index);
            string name = "climb" + index + "_";
            Solid("House", new Vector3(-10f, 2f, 2f), new Vector3(8f, 4f, 4f));
            Solid("Bench", new Vector3(0f, 0.3f, 12f), new Vector3(2f, 0.6f, 0.5f));
            Solid("Canopy", new Vector3(20f, 2.9f, 3f), new Vector3(6f, 0.1f, 3f)).gameObject.AddComponent<NotClimbable>();
            stage.Game.Level.Collect();
            ShapeOfTheHat();
            picture = name;
            yield return null;

            yield return stage.Stand(new Vector3(30f, 0f, 0f), 0f);
            doing = "standing";
            yield return Watch(() => false, 1f);
            doing = "walking";
            Ape.ExternalMove = Vector3.forward * 0.5f;
            yield return Watch(() => false, 1.2f);
            Under(name + "walk");
            doing = "running";
            Ape.ExternalMove = Vector3.forward;
            yield return Watch(() => false, 1.2f);

            yield return stage.Stand(new Vector3(-10f, 0f, -0.8f), 0f);
            doing = "taking hold";
            Ape.ExternalMove = Vector3.forward;
            yield return Watch(() => Ape.Offer == TraverseOffer.Climb, 1f);
            Ape.PressTraverse();
            yield return Watch(() => Ape.State == ApeState.Climb && Ape.StateTime > 0.6f, 1.5f);
            Assert.AreEqual(ApeState.Climb, Ape.State);
            doing = "climbing up";
            for (int i = 0; i < 4; i++)
            {
                Both(name + "up" + i);
                yield return Watch(() => false, 0.11f);
            }
            doing = "resting on the wall";
            Ape.ExternalMove = Vector3.zero;
            yield return Watch(() => false, 0.8f);
            Both(name + "rest");
            doing = "climbing sideways";
            Ape.ExternalMove = Vector3.right;
            yield return Watch(() => false, 0.7f);
            Both(name + "across");
            doing = "climbing sideways to the left";
            Ape.ExternalMove = Vector3.left;
            yield return Watch(() => false, 1.1f);
            Both(name + "across_left");
            Ape.ExternalMove = Vector3.forward;
            doing = "climbing up";
            yield return Watch(() => Ape.State == ApeState.Mantle, 3f);
            yield return OverTheTop(name + "roof", "pulling up over the roof");

            yield return stage.Stand(new Vector3(20f, 0f, -0.6f), 0f);
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Wait(0.1f);
            Ape.PressTraverse();
            yield return ClimbStage.Until(() => Ape.State == ApeState.Air && Ape.Offer == TraverseOffer.Climb, 1f);
            doing = "reaching for the awning";
            Ape.PressTraverse();
            yield return Watch(() => Ape.State == ApeState.Climb, 0.2f);
            Ape.ExternalMove = Vector3.zero;
            yield return Watch(() => false, 0.8f);
            Assert.IsTrue(Ape.IsHanging);
            Both(name + "hang");
            doing = "hanging along the awning";
            Ape.ExternalMove = Vector3.right;
            yield return Watch(() => false, 0.5f);
            Both(name + "hang_along");
            Ape.ExternalMove = Vector3.forward;
            yield return Watch(() => Ape.State == ApeState.Mantle, 2f);
            yield return OverTheTop(name + "awning", "pulling up over the awning");

            yield return stage.Stand(new Vector3(0f, 0f, 4f), 0f);
            doing = "vaulting";
            Ape.ExternalMove = Vector3.forward;
            yield return ClimbStage.Until(() => Ape.Offer == TraverseOffer.Vault, 3f);
            Assert.AreEqual(TraverseOffer.Vault, Ape.Offer);
            Ape.PressTraverse();
            yield return Watch(() => Ape.State == ApeState.Vault, 0.3f);
            for (int i = 1; i <= 3; i++)
            {
                float share = i / 4f;
                yield return Watch(() => Ape.State != ApeState.Vault || Ape.MoveShare >= share, 1f);
                Both(name + "vault" + i);
            }
            yield return Watch(() => Ape.State != ApeState.Vault, 1f);
            Judge(index);
        }

        /// <summary>Down on its seat with its legs out: the pack behind it, the skirt over its lap.</summary>
        [UnityTest]
        public IEnumerator ClothesOnTheGround([Values(0, 1, 2, 3, 4)] int index)
        {
            yield return Dress(index);
            ShapeOfTheHat();
            picture = "sit" + index + "_";
            yield return stage.Stand(new Vector3(30f, 0f, 0f), 0f);
            Solid("Ground", new Vector3(30f, -0.6f, 0f), new Vector3(8f, 1.2f, 8f)).GetComponent<Renderer>().enabled = false;
            doing = "sitting down";
            OrangutanPose pose = wearer.Pose;
            pose.Play(IdleAct.Sit);
            yield return Watch(() => pose.Seated >= 1f, 4f);
            Assert.AreEqual(1f, pose.Seated, "It did not sit down");
            doing = "sitting";
            for (int i = 0; i < 3; i++)
            {
                yield return Watch(() => false, 0.7f);
                foreach ((string view, Vector3 from) in new[] { ("front", new Vector3(-1.1f, 0.6f, -2.2f)), ("side", new Vector3(2.6f, 0.2f, 0f)), ("back", new Vector3(1.1f, 0.5f, 2.2f)), ("above", new Vector3(0.3f, 2.2f, -1.4f)) })
                {
                    stage.Picture(picture + i + "_" + view, from, 34f);
                }
            }
            doing = "getting up";
            Ape.ExternalMove = Vector3.forward;
            yield return Watch(() => false, 0.8f);
            Judge(index);
        }

        private IEnumerator Dress(int index)
        {
            yield return stage.Load();
            wearer = Ape.GetComponent<CosmeticWearer>();
            foreach (CosmeticDefinition item in Outfits[index].Select(id => stage.Game.Cosmetics.Catalog.Find(id)))
            {
                wearer.Show(item.Slot, item);
            }
        }

        private void Judge(int index)
        {
            foreach (string line in deepest.OrderBy(d => d.Key).Select(d => d.Key + ": " + (d.Value.depth * 1000f).ToString("0") + " mm at " + d.Value.when))
            {
                Debug.Log("[WearClimb] " + index + " " + line);
            }
            List<string> wrong = new List<string>();
            foreach (KeyValuePair<string, (float depth, string when)> found in deepest)
            {
                bool isHat = found.Key.StartsWith("HAT x TrailPack") || found.Key.StartsWith("HAT x ApronBib");
                bool isWall = found.Key.StartsWith("head.") || found.Key.StartsWith("torso.") || found.Key.StartsWith("back.") || found.Key.StartsWith("eyes.");
                bool isShort = found.Key.Contains("pulling up") || found.Key.EndsWith("getting up") || found.Key.EndsWith("vaulting");
                float most = isHat ? isShort ? InHatForAMoment : InHat : isWall ? isShort ? OverAnEdge : InWall : float.MaxValue;
                if (found.Value.depth > most)
                {
                    wrong.Add(found.Key + ": " + (found.Value.depth * 1000f).ToString("0") + " mm at " + found.Value.when);
                }
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private IEnumerator OverTheTop(string name, string what)
        {
            doing = what;
            Assert.AreEqual(ApeState.Mantle, Ape.State);
            for (int i = 1; i <= 4; i++)
            {
                float share = i / 5f;
                yield return Watch(() => Ape.State != ApeState.Mantle || Ape.MoveShare >= share, 1f);
                Both(name + i);
            }
            yield return Watch(() => Ape.State != ApeState.Mantle, 1f);
        }

        private BoxCollider Solid(string name, Vector3 at, Vector3 size)
        {
            BoxCollider box = stage.Box(name, at, size).GetComponent<BoxCollider>();
            solids.Add(box);
            return box;
        }

        /// <summary>From behind, as the game shows it, where one looks in under a hat that is pushed up.</summary>
        private void Under(string name)
        {
            if (!StyleCapture.Active)
            {
                return;
            }
            Vector3 middle = onHead.bounds.center;
            foreach ((string view, Vector3 from) in new[] { ("back", new Vector3(0.1f, 0.15f, -1.6f)), ("low", new Vector3(0.7f, -0.25f, -1.3f)), ("side", new Vector3(1.6f, 0.1f, 0f)) })
            {
                StyleCapture.Frame(middle + Quaternion.Euler(0f, Ape.Facing, 0f) * from, middle, 28f);
                StyleCapture.Shot(name + "_" + view, 640, 640, false);
            }
            StyleCapture.Release();
        }

        private void Both(string name)
        {
            stage.Picture(name + "_behind", new Vector3(0.8f, 0.3f, 3f));
            stage.Picture(name + "_side", new Vector3(3f, 0.25f, 0.2f));
        }

        /// <summary>Like Until, and measures every frame.</summary>
        private IEnumerator Watch(System.Func<bool> isDone, float seconds)
        {
            for (float end = Time.time + seconds; !isDone() && Time.time < end;)
            {
                yield return null;
                Measure();
            }
        }

        /// <summary>The hat as one closed shape. Convex, so for a wide brim it is somewhat more than there really is.</summary>
        private void ShapeOfTheHat()
        {
            GameObject probe = stage.Thing("Probe", Vector3.down * 200f);
            hatShape = probe.AddComponent<MeshCollider>();
            hatShape.convex = true;
            hatShape.isTrigger = true;
            WornCosmetic hat = wearer.At(CosmeticSlot.Head);
            onHead = hat != null ? hat.Looks[0] : wearer.Pose.HeadCrown;
            hatShape.sharedMesh = onHead.GetComponent<MeshFilter>().sharedMesh;
            dot = stage.Thing("Dot", Vector3.down * 210f).AddComponent<SphereCollider>();
            dot.radius = 0.001f;
            dot.isTrigger = true;
            trunk = Ape.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Chest" || t.name == "Pelvis").Select(t => t.GetComponent<Renderer>()).Where(l => l != null && l.TryGetComponent(out MeshFilter _)).ToArray();
            arms = Ape.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("UpperArm") || t.name.StartsWith("Forearm") || t.name.StartsWith("Hand"))
                .Select(t => t.GetComponent<Renderer>()).Where(l => l != null && l.enabled && l.TryGetComponent(out MeshFilter _)).ToArray();
        }

        private void Note(string key, float depth)
        {
            if (depth > 0.0005f && (!deepest.TryGetValue(key, out var before) || depth > before.depth))
            {
                deepest[key] = (depth, Ape.State + " " + Ape.MoveShare.ToString("0.00"));
            }
        }

        private void MeasureHat()
        {
            Renderer hat = onHead;
            IEnumerable<Renderer> others = new[] { CosmeticSlot.Torso, CosmeticSlot.Back }.Select(wearer.At).Where(w => w != null).SelectMany(w => w.Looks).Concat(arms);
            foreach (Renderer other in others)
            {
                if (!other.bounds.Intersects(hat.bounds))
                {
                    continue;
                }
                Vector3[] at = PointsOf(other.GetComponent<MeshFilter>().sharedMesh);
                Matrix4x4 toWorld = other.transform.localToWorldMatrix;
                Bounds near = hat.bounds;
                float depth = 0f;
                foreach (Vector3 point in at)
                {
                    Vector3 spot = toWorld.MultiplyPoint3x4(point);
                    if (near.Contains(spot) && Physics.ComputePenetration(dot, spot, Quaternion.identity, hatShape, hat.transform.position, hat.transform.rotation, out _, out float into))
                    {
                        depth = Mathf.Max(depth, into);
                    }
                }
                string key = "HAT x " + other.name.Replace("(Clone)", "") + " " + doing;
                float before = deepest.TryGetValue(key, out var old) ? old.depth : 0f;
                if (depth > before)
                {
                    deepest[key] = (depth, Ape.State + " " + Ape.MoveShare.ToString("0.00"));
                    if (StyleCapture.Active && depth > before + 0.006f && depth > 0.01f)
                    {
                        Vector3 middle = hat.bounds.center;
                        Quaternion turn = Quaternion.Euler(0f, Ape.Facing, 0f);
                        StyleCapture.Frame(middle + turn * new Vector3(other.name.EndsWith("L") ? -0.9f : 0.9f, 0.45f, -0.9f), middle, 34f);
                        StyleCapture.Shot(picture + "hat_" + other.name.Replace("(Clone)", "") + "_" + doing.Replace(' ', '_'), 640, 640, false);
                        StyleCapture.Release();
                    }
                }
            }
        }

        private Vector3[] PointsOf(Mesh mesh)
        {
            if (!points.TryGetValue(mesh, out Vector3[] at))
            {
                points[mesh] = at = mesh.vertices;
            }
            return at;
        }

        private void Measure()
        {
            MeasureHat();
            Note("head tipped back, degrees x1000 " + doing, wearer.HeadTippedBack * 0.001f);
            foreach (Renderer fur in trunk)
            {
                Note("fur (" + fur.name + ") " + doing, Inside(fur, fur.GetComponent<MeshFilter>().sharedMesh));
            }
            foreach (CosmeticSlot slot in System.Enum.GetValues(typeof(CosmeticSlot)))
            {
                WornCosmetic worn = wearer.At(slot);
                if (worn == null)
                {
                    continue;
                }
                foreach (Renderer look in worn.Looks)
                {
                    if (!look.gameObject.activeInHierarchy || !look.TryGetComponent(out MeshFilter filter))
                    {
                        continue;
                    }
                    Note(worn.Item.Id + " (" + look.name + ") " + doing, Inside(look, filter.sharedMesh));
                }
            }
        }

        /// <summary>How far the deepest point is from the nearest face of a wall it is inside of.</summary>
        private float Inside(Renderer look, Mesh mesh)
        {
            float most = 0f;
            foreach (BoxCollider solid in solids)
            {
                Bounds box = solid.bounds;
                if (!box.Intersects(look.bounds))
                {
                    continue;
                }
                Matrix4x4 toWorld = look.transform.localToWorldMatrix;
                foreach (Vector3 point in PointsOf(mesh))
                {
                    Vector3 off = toWorld.MultiplyPoint3x4(point) - box.center;
                    Vector3 room = box.extents - new Vector3(Mathf.Abs(off.x), Mathf.Abs(off.y), Mathf.Abs(off.z));
                    most = Mathf.Max(most, Mathf.Min(room.x, Mathf.Min(room.y, room.z)));
                }
            }
            return most;
        }
    }
}
