using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Places where scenery used to come between lens and orangutan: under the bookshop awning, behind the railing of the cafe,
    /// beside the kayak rack and in the leaves of a street tree. Set OSB_SHOTS to a folder to get the numbers of every case and
    /// a picture of its worst moment.
    /// </summary>
    public class TightViewTests
    {
        /// <summary>From the street through the door to the counter, metres in the world.</summary>
        private static readonly (string shop, Vector2[] way)[] Ways =
        {
            ("Cafe", new[] { new Vector2(-33.78f, 7.2f), new Vector2(-33.78f, 11.4f), new Vector2(-36.1f, 12.7f) }),
            ("Books", new[] { new Vector2(-18.65f, 8f), new Vector2(-18.65f, 11.5f), new Vector2(-17f, 12.4f) }),
            ("Outfitter", new[] { new Vector2(1.7f, 7.4f), new Vector2(1.7f, 11f), new Vector2(0.2f, 12.3f) }),
            ("Bakery", new[] { new Vector2(20.85f, 8f), new Vector2(20.85f, 12f), new Vector2(16f, 12.5f) }),
            ("Boathouse", new[] { new Vector2(36.9f, 7.4f), new Vector2(36.9f, 11f), new Vector2(36.1f, 12.2f) }),
        };

        private readonly List<string> log = new List<string>();
        private readonly List<string> wrong = new List<string>();
        private SandboxGame game;
        private PictureMeter meter;

        private IEnumerator Load()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Assert.Ignore("Measures the drawn picture, so it needs a graphics card");
            }
            Time.captureFramerate = 60;
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            SandboxGame.Instance.Ape.ExternalInput = true;
            Attach(SandboxGame.Instance);
            yield return ClimbStage.Wait(0.5f);
        }

        private int level;

        [SetUp]
        public void Clean()
        {
            log.Clear();
            wrong.Clear();
            // the same picture on every computer, whatever level it would start with
            level = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(FirstQuality.High, true);
        }

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            QualitySettings.SetQualityLevel(level, true);
        }

        private void Save(string name)
        {
            Debug.Log("[" + name + "]\n" + string.Join("\n", log));
            if (StyleCapture.Active)
            {
                File.WriteAllLines(Path.Combine(StyleCapture.Folder, name + ".txt"), log);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        private void Look(float yaw, float pitch)
        {
            game.Cam.Yaw = yaw;
            game.Cam.Pitch = pitch;
            game.Cam.Snap();
        }

        /// <summary>Ends a measurement. The limits: the share of the orangutan to be seen on average, seconds in one go with less than half of it, and metres of movement in one frame.</summary>
        private void Note(string what, float seen, float hidden, float jump)
        {
            meter.enabled = false;
            if (meter.SumVisible / Mathf.Max(1, meter.Samples) < seen || meter.LongestHidden > hidden || meter.LargestJump > jump)
            {
                wrong.Add(what + " wants " + seen.ToString("P0") + ", " + hidden + " s, " + jump + " m: " + meter.Sum() + "\n      at worst " + meter.WorstAt);
            }
            log.Add(what + ": " + meter.Sum() + "\n      at the end " + meter.Now() + "\n      at worst " + meter.WorstAt);
        }

        [UnityTest]
        public IEnumerator UnderTheBookshopAwning()
        {
            yield return Load();
            GameObject hold = new GameObject("bar_under_the_awning");       // the edge had such a bar once; hanging lamps and signs are like it
            hold.transform.SetParent(game.Level.transform, false);
            hold.transform.position = new Vector3(-26f, 3f, 6.42f);
            Grip bar = hold.AddComponent<Grip>();
            game.Level.Collect();
            foreach (float yaw in new[] { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f })
            {
                foreach (bool pushes in new[] { false, true })
                {
                    game.Ape.ExternalMove = Vector3.zero;
                    game.Ape.HangFrom(bar);
                    Look(yaw, 9f);
                    yield return ClimbStage.Wait(0.3f);
                    string name = "awning_" + yaw + (pushes ? "_swinging" : "");
                    Begin(name);
                    yield return ClimbStage.Until(() =>
                    {
                        game.Ape.ExternalMove = pushes ? Vector3.ProjectOnPlane(game.Cam.Forward, Vector3.up).normalized : Vector3.zero;
                        return game.Ape.State != ApeState.Swing;
                    }, 3f);
                    Note(name, 0.8f, 0.2f, 0.5f);
                }
            }
            hold.SetActive(false);
            foreach (float yaw in new[] { 0f, 60f, 120f, 180f, 240f, 300f })
            {
                yield return Stand(new Vector3(-21f, 0.3f, 4.4f), 0f);
                game.Ape.ExternalMove = Vector3.forward;
                yield return ClimbStage.Wait(0.12f);
                game.Ape.PressTraverse();
                yield return ClimbStage.Until(() => game.Ape.State == ApeState.Air && game.Ape.Offer == TraverseOffer.Climb, 1.2f);
                game.Ape.PressTraverse();
                yield return ClimbStage.Until(() => game.Ape.State == ApeState.Climb, 0.3f);
                game.Ape.ExternalMove = Vector3.zero;
                yield return ClimbStage.Wait(0.3f);
                Assert.IsTrue(game.Ape.IsHanging, "It does not hang from the cloth: " + game.Ape.State + " " + game.Ape.Centre);
                Look(yaw, 9f);
                string name = "cloth_" + yaw;
                Begin(name);
                yield return ClimbStage.Wait(1.5f);
                game.Ape.ExternalMove = Vector3.right;
                yield return ClimbStage.Wait(1f);
                Note(name, 0.85f, 0.3f, 4f);      // the player turns it from one side of the cloth to the other
            }
            Save("tight_awning");
        }

        /// <summary>Through the door to the counter, round on the spot, along the room and out again. The player never touches the look stick, or turns round with it at the counter.</summary>
        [UnityTest]
        public IEnumerator InTheShops([Values(0, 1, 2, 3, 4)] int which)
        {
            yield return Load();
            (string shop, Vector2[] way) = Ways[which];
            foreach (bool looks in new[] { false, true })
            {
                string name = "shop_" + shop + (looks ? "_looking" : "");
                yield return Stand(new Vector3(way[0].x, 0.25f, way[0].y - 1.5f), 0f);
                Begin(name + "_in");
                foreach (Vector2 next in way)
                {
                    yield return WalkTo(next);
                }
                yield return ClimbStage.Wait(1f);
                Note(name + "_in", 0.75f, 0.7f, 1.5f);

                Begin(name + "_turn");
                if (looks)
                {
                    yield return LookRound();
                }
                foreach (Vector2 step in new[] { new Vector2(-0.6f, -0.5f), new Vector2(0.6f, -0.5f), Vector2.zero })
                {
                    yield return WalkTo(way[2] + step);
                    yield return ClimbStage.Wait(0.8f);
                }
                Note(name + "_turn", 0.55f, 1f, 2.5f);

                Begin(name + "_out");
                foreach (Vector2 back in new[] { way[1], way[0], way[0] + new Vector2(0f, -1.5f) })
                {
                    yield return WalkTo(back);
                }
                yield return ClimbStage.Wait(1f);
                Note(name + "_out", 0.75f, 0.7f, 2.5f);
            }
            Save("tight_shop_" + shop);
        }

        /// <summary>The leaves only thin out for the chase camera: the picture of any other camera is the same as with the thinning off.</summary>
        [UnityTest]
        public IEnumerator OtherCamerasSeeWholeTrees()
        {
            yield return Load();
            game.Ape.HangFrom(game.Level.Grips.First(g => g.Name == "tree_4"));
            Look(0f, 9f);
            yield return ClimbStage.Wait(0.5f);
            Camera other = new GameObject("Other").AddComponent<Camera>();
            other.enabled = false;
            Transform eye = game.Cam.transform;
            other.transform.SetPositionAndRotation(eye.position + eye.right * 0.3f, eye.rotation);
            other.fieldOfView = game.Cam.Cam.fieldOfView;
            int id = Shader.PropertyToID("_ThinEye");
            Vector4 thinned = Shader.GetGlobalVector(id);
            Assert.Greater(thinned.w, 0f, "The camera does not say where it is");
            RenderTexture into = new RenderTexture(320, 180, 24);
            Color32[] on = Picture(other, into), onChase = Picture(game.Cam.Cam, into);
            Shader.SetGlobalVector(id, Vector4.zero);
            Color32[] off = Picture(other, into), offChase = Picture(game.Cam.Cam, into);
            Shader.SetGlobalVector(id, thinned);
            into.Release();
            int others = Different(on, off), own = Different(onChase, offChase);
            Debug.Log("[Leaves] pixels that change: own camera " + own + ", another one " + others);
            Assert.Greater(own, 2000, "The leaves do not thin out");
            Assert.Less(others, 60, "The leaves thin out for another camera as well");
        }

        private static Color32[] Picture(Camera cam, RenderTexture into)
        {
            cam.targetTexture = into;
            cam.Render();
            cam.targetTexture = null;
            Texture2D copy = new Texture2D(into.width, into.height, TextureFormat.RGBA32, false);
            RenderTexture.active = into;
            copy.ReadPixels(new Rect(0, 0, into.width, into.height), 0, 0);
            RenderTexture.active = null;
            Color32[] pixels = copy.GetPixels32();
            Object.Destroy(copy);
            return pixels;
        }

        private static int Different(Color32[] a, Color32[] b) => a.Where((c, i) => Mathf.Abs(c.r - b[i].r) + Mathf.Abs(c.g - b[i].g) + Mathf.Abs(c.b - b[i].b) > 24).Count();

        /// <summary>Behind the counter the camera looks for a better angle all the time.</summary>
        [UnityTest]
        public IEnumerator LookingForABetterAngleMakesNoGarbage()
        {
            yield return Load();
            yield return Stand(new Vector3(36.1f, 0.25f, 12.2f), 180f);
            yield return ClimbStage.Wait(1f);
            System.Action late = (System.Action)System.Delegate.CreateDelegate(typeof(System.Action), game.Cam, "LateUpdate");
            late();
            long bytes = 0;
            for (int i = 0; i < 40; i++)
            {
                yield return null;
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                late();
                bytes += System.GC.GetAllocatedBytesForCurrentThread() - before;
            }
            Assert.AreEqual(0, bytes);
        }

        private void Begin(string name)
        {
            meter.Begin(name);
            meter.enabled = true;
        }

        private IEnumerator Stand(Vector3 at, float yaw)
        {
            game.Ape.ExternalMove = Vector3.zero;
            game.Ape.Teleport(at);
            Look(yaw, 9f);
            yield return ClimbStage.Until(() => game.Ape.State == ApeState.Ground && game.Ape.GroundedTime > 0.2f, 2f);
        }

        private IEnumerator WalkTo(Vector2 place)
        {
            float end = Time.time + 9f;
            while (true)
            {
                Vector3 to = new Vector3(place.x, 0f, place.y) - game.Ape.transform.position;
                to.y = 0f;
                if (to.magnitude < 0.35f)
                {
                    break;
                }
                Assert.Less(Time.time, end, "Stuck at " + game.Ape.transform.position + " on the way to " + place);
                game.Ape.ExternalMove = to.normalized * Mathf.Clamp(to.magnitude, 0.3f, 0.6f);
                yield return null;
            }
            game.Ape.ExternalMove = Vector3.zero;
        }

        [UnityTest]
        public IEnumerator OnTheCafeBalcony()
        {
            yield return Load();
            foreach ((float x, float yaw) in new[] { (-37f, 0f), (-37f, 30f), (-37f, 60f), (-37f, 90f), (-37f, -45f), (-37f, -90f), (-34.6f, 0f), (-34.6f, 60f), (-34.6f, -45f) })
            {
                foreach (float pitch in new[] { -25f, 9f })
                {
                    game.Ape.ExternalMove = Vector3.zero;
                    game.Ape.Teleport(new Vector3(x, 4.05f, x < -35f ? 7.6f : 7.9f));
                    Look(yaw, pitch);
                    yield return ClimbStage.Wait(0.3f);
                    string name = "balcony_" + (x < -35f ? "" : "floor_") + yaw + (pitch < 0f ? "_up" : "");
                    Begin(name);
                    yield return ClimbStage.Wait(4f);
                    Note(name, x > -35f ? 0.6f : Mathf.Abs(yaw) < 45f ? 0.4f : 0.25f, x > -35f ? 0.4f : 4.1f, 0.5f);      // in the flower box it is up to its shoulders in flowers, behind the bars
                }
            }
            foreach (float way in new[] { 1f, -1f })
            {
                game.Ape.ExternalMove = Vector3.zero;
                game.Ape.Teleport(new Vector3(way > 0f ? -37.8f : -30.2f, 4.3f, 8.1f));
                Look(way * 90f, 9f);
                yield return ClimbStage.Wait(0.8f);
                string name = "balcony_walk_" + way;
                Begin(name);
                yield return ClimbStage.Until(() =>
                {
                    game.Ape.ExternalMove = Vector3.right * (way * 0.5f);
                    return Mathf.Abs(game.Ape.Centre.x - (way > 0f ? -30.5f : -37.5f)) < 0.3f;
                }, 6f);
                game.Ape.ExternalMove = Vector3.zero;
                yield return ClimbStage.Wait(1f);
                Note(name, 0.7f, 0.3f, 0.3f);
            }
            Save("tight_balcony");
        }

        [UnityTest]
        public IEnumerator BesideTheKayakRack()
        {
            yield return Load();
            foreach (Vector3 at in new[] { new Vector3(105f, 0.3f, 23.5f), new Vector3(103f, 0.3f, 23.5f), new Vector3(107f, 0.3f, 23.5f) })
            {
                foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                {
                    game.Ape.ExternalMove = Vector3.zero;
                    game.Ape.Teleport(at);
                    Look(yaw, 9f);
                    yield return ClimbStage.Wait(0.3f);
                    string name = "rack_" + at.x + "_" + at.z + "_" + yaw;
                    Begin(name);
                    yield return ClimbStage.Wait(2.5f);
                    Note(name, 0.55f, 0.5f, 0.4f);
                }
            }
            foreach (float way in new[] { 1f, -1f })
            {
                game.Ape.ExternalMove = Vector3.zero;
                game.Ape.Teleport(new Vector3(way > 0f ? 101f : 114f, 0.3f, 24.2f));
                Look(way * 90f, 9f);
                yield return ClimbStage.Wait(0.8f);
                string name = "rack_walk_" + way;
                Begin(name);
                yield return ClimbStage.Until(() =>
                {
                    game.Ape.ExternalMove = Vector3.right * (way * 0.6f);
                    return way > 0f ? game.Ape.Centre.x > 114f : game.Ape.Centre.x < 101f;
                }, 5f);
                Note(name, 0.85f, 0.5f, 0.4f);
            }
            Save("tight_rack");
        }

        [UnityTest]
        public IEnumerator LeapThroughTheStreetTrees()
        {
            OrangutanController ape = null;
            foreach (float speed in new[] { 1f, 0.7f })
            {
                foreach (float from in new[] { -52f, -49f, -47f, -45f })
                {
                    yield return Load();
                    ape = game.Ape;
                    game.Cam.Yaw = 90f;
                    ape.Teleport(game.Cart.SeatPosition + Vector3.up * 1.2f);
                    yield return ClimbStage.Until(() => ape.State == ApeState.Cart, 3f);
                    yield return ClimbStage.Until(() =>
                    {
                        game.Cart.Drive(speed, 0f, false);
                        return game.Cart.transform.position.x > from && ape.Target != null;
                    }, 14f);
                    string name = "leap_" + from + "_" + speed;
                    log.Add(name + " cart " + game.Cart.transform.position + " " + ape.State + " target " + ape.Target?.Name);
                    meter.Every = 1;
                    Begin(name);
                    ape.PressTraverse();
                    yield return ClimbStage.Until(() => ape.State == ApeState.Swing && ape.StateTime > 1f, 4f);
                    Note(name + " > " + ape.Hold?.Name, 0.7f, 0.45f, 0.5f);
                }
            }
            foreach (string tree in new[] { "tree_4", "tree_5", "tree_6" })
            {
                foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                {
                    ape.ExternalMove = Vector3.zero;
                    ape.HangFrom(game.Level.Grips.First(g => g.Name == tree));
                    Look(yaw, 9f);
                    yield return ClimbStage.Wait(0.3f);
                    string name = "hang_" + tree + "_" + yaw;
                    meter.Every = 3;
                    Begin(name);
                    yield return ClimbStage.Wait(2f);
                    Note(name, 0.75f, 0.3f, 0.4f);
                }
            }
            Save("tight_leaves");
        }

        /// <summary>In at both doors and out again, along the aisles, at the till and up on the gallery. Places as in MarketStage.</summary>
        [UnityTest, Timeout(400000)]        // 95 s alone, twice that beside other editors
        public IEnumerator InTheSupermarket()
        {
            yield return Load();
            MarketStage stage = new MarketStage();
            yield return stage.Load(60, true);
            Attach(stage.Game);
            foreach ((string name, float high, Vector2[] way) in new[]
            {
                ("east_in", 0f, new[] { new Vector2(9.9f, -3.4f), new Vector2(9.4f, 3.1f), new Vector2(5f, 5.6f) }), ("east_out", 0f, new[] { new Vector2(5f, 5.6f), new Vector2(9.4f, 3.1f), new Vector2(9.9f, -3.4f) }),
                ("west_in", 0f, new[] { new Vector2(-9.9f, -3.4f), new Vector2(-9.4f, 2.6f), new Vector2(-4f, 2.6f) }), ("west_out", 0f, new[] { new Vector2(-4f, 2.6f), new Vector2(-9.4f, 2.6f), new Vector2(-9.9f, -3.4f) }),
                ("aisle_front", 0f, new[] { new Vector2(7.2f, 5.8f), new Vector2(-6.5f, 5.8f) }), ("aisle_middle", 0f, new[] { new Vector2(7.2f, 9.8f), new Vector2(-5f, 9.8f) }), ("aisle_back", 0f, new[] { new Vector2(-5f, 13.4f), new Vector2(6.4f, 13.4f) }),
                ("gap", 0f, new[] { new Vector2(0.8f, 5.8f), new Vector2(0.8f, 9.8f), new Vector2(5f, 9.8f) }), ("below_the_gallery", 0f, new[] { new Vector2(-7.9f, 2.4f), new Vector2(-7.9f, 12f), new Vector2(-10.4f, 12f) }),
                ("stairs", 0f, new[] { new Vector2(-1.2f, 14.45f), new Vector2(-7f, 14.45f), new Vector2(-9f, 12f) }), ("gallery", 3.8f, new[] { new Vector2(-9f, 12f), new Vector2(-7.4f, 5.5f) }), ("gallery_back", 3.8f, new[] { new Vector2(-7.4f, 5.5f), new Vector2(-9f, 12f) }),
            })
            {
                yield return stage.Stand(way[0].x, high, way[0].y, stage.Way(way[1].x - way[0].x, way[1].y - way[0].y));
                yield return ClimbStage.Wait(0.4f);
                Begin("market_" + name);
                foreach (Vector2 next in way.Skip(1))
                {
                    yield return stage.Go(next.x, next.y, 9f, 0.35f, 0.7f);
                }
                yield return ClimbStage.Wait(1f);
                Note("market_" + name, 0.8f, 0.5f, 1.5f);
            }
            foreach ((string name, float high, Vector2 from, Vector2 at) in new[]
            {
                ("till", 0f, new Vector2(7.2f, 8.8f), new Vector2(9.7f, 9.1f)), ("shelves", 0f, new Vector2(6f, 9.8f), new Vector2(3.4f, 9.8f)), ("railing", 3.8f, new Vector2(-9f, 9f), new Vector2(-7.1f, 9f)),
            })
            {
                foreach (bool looks in new[] { false, true })
                {
                    yield return stage.Stand(from.x, high, from.y, stage.Way(at.x - from.x, at.y - from.y));
                    yield return TurnAt("market_" + name + (looks ? "_looking" : ""), looks, stage.At(at.x, high, at.y), 0.8f);
                }
            }
            Save("tight_market");
        }

        /// <summary>Round the boat in the shed, along the bench, and on the low dock beside and below the decks. Places as in MarinaStage.</summary>
        [UnityTest]
        public IEnumerator InTheMarina()
        {
            yield return Load();
            MarinaStage stage = new MarinaStage(true);
            yield return stage.Load();
            Attach(stage.Game);
            foreach ((string name, float high, Vector2[] way) in new[]
            {
                ("shed_in", MarinaStage.DeckTop, new[] { new Vector2(10.5f, -8.2f), new Vector2(16f, -8f), new Vector2(18.4f, -7f) }), ("shed_round_the_boat", MarinaStage.DeckTop, new[] { new Vector2(18.4f, -7f), new Vector2(19f, -9.4f), new Vector2(18.3f, -11f), new Vector2(13.4f, -11f) }),
                ("shed_out", MarinaStage.DeckTop, new[] { new Vector2(18.4f, -7f), new Vector2(16f, -8f), new Vector2(10.5f, -8.2f) }),
                ("dock_north", MarinaStage.DockTop, new[] { new Vector2(8f, -15.6f), new Vector2(8f, -9.4f) }), ("dock_south", MarinaStage.DockTop, new[] { new Vector2(8f, -9.4f), new Vector2(8f, -15.6f) }), ("dock_west", MarinaStage.DockTop, new[] { new Vector2(7.4f, -15.4f), new Vector2(-5.4f, -15.9f), new Vector2(-5.4f, -9.6f) }),
            })
            {
                yield return stage.Stand(way[0].x, high, way[0].y, new Vector3(way[1].x - way[0].x, 0f, way[1].y - way[0].y).normalized);
                yield return ClimbStage.Wait(0.4f);
                Begin("marina_" + name);
                foreach (Vector2 next in way.Skip(1))
                {
                    yield return stage.Go(next.x, next.y, 9f, 0.4f);
                }
                yield return ClimbStage.Wait(1f);
                Note("marina_" + name, 0.8f, 0.5f, 1.5f);
            }
            foreach ((string name, float high, Vector2 from, Vector2 at) in new[]
            {
                ("bench", MarinaStage.DeckTop, new Vector2(16.6f, -7.4f), new Vector2(15.5f, -5.6f)), ("shelves", MarinaStage.DeckTop, new Vector2(18.4f, -6.6f), new Vector2(19f, -8.6f)), ("below_the_deck", MarinaStage.DockTop, new Vector2(8f, -12f), new Vector2(9f, -9.6f)),
            })
            {
                foreach (bool looks in new[] { false, true })
                {
                    yield return stage.Stand(from.x, high, from.y, new Vector3(at.x - from.x, 0f, at.y - from.y).normalized);
                    yield return TurnAt("marina_" + name + (looks ? "_looking" : ""), looks, stage.At(at.x, high, at.y), 0.8f);
                }
            }
            foreach ((string name, float high, Vector2 at, Vector3 way) in new[]
            {
                ("ladder", MarinaStage.DockTop, new Vector2(8.9f, -11f), Vector3.right), ("pile", MarinaStage.DockTop, new Vector2(9.1f, -8.1f), Vector3.right), ("pier_wall", MarinaStage.DockTop, new Vector2(-5f, -9.6f), Vector3.right),
            })
            {
                yield return stage.Stand(at.x, high, at.y, way);
                Begin("marina_" + name);
                stage.Ape.ExternalMove = way;
                yield return ClimbStage.Until(() => stage.Ape.Offer == TraverseOffer.Climb, 1.5f);
                stage.Ape.PressTraverse();
                yield return ClimbStage.Wait(0.4f);
                yield return ClimbStage.Up(stage.Ape, () => stage.Ape.State == ApeState.Ground, 4f);
                stage.Ape.ExternalMove = Vector3.zero;
                log.Add("marina_" + name + " ends " + stage.Where);
                Note("marina_" + name, 0.8f, 0.5f, 1.5f);
            }
            foreach (Vector2 fall in new[] { new Vector2(15.4f, -8f), new Vector2(12.2f, -10f), new Vector2(5f, -6f), new Vector2(4f, -12f) })
            {
                stage.Ape.ExternalMove = Vector3.zero;
                stage.Ape.Teleport(stage.At(fall.x, -0.2f, fall.y));
                stage.Look(MarinaStage.North);
                string name = "marina_water_" + fall.x + "_" + fall.y;
                Begin(name);
                yield return ClimbStage.Until(() => stage.Ape.State == ApeState.Ground && stage.Ape.StateTime > 1f, 6f);
                log.Add(name + " ends " + stage.Where);
                Note(name, 0.8f, 0.5f, 6f);
            }
            Save("tight_marina");
        }

        private void Attach(SandboxGame loaded)
        {
            game = loaded;
            meter = new GameObject("Meter").AddComponent<PictureMeter>();
            meter.Game = game;
            meter.enabled = false;
        }

        /// <summary>Goes there, and takes a few steps on the spot. The player leaves the look stick alone, or turns right round with it first.</summary>
        private IEnumerator TurnAt(string name, bool looks, Vector3 at, float seen)
        {
            yield return ClimbStage.Wait(0.4f);
            Begin(name);
            yield return WalkTo(new Vector2(at.x, at.z));
            yield return ClimbStage.Wait(1f);
            if (looks)
            {
                yield return LookRound();
            }
            foreach (Vector2 step in new[] { new Vector2(-0.4f, -0.4f), new Vector2(0.4f, -0.4f), Vector2.zero })
            {
                yield return WalkTo(new Vector2(at.x, at.z) + step);
                yield return ClimbStage.Wait(0.8f);
            }
            Note(name, seen, 0.5f, 1.5f);
        }

        private IEnumerator LookRound()
        {
            game.Cam.ExternalLook = new Vector2(180f / 60f, 0f);
            float from = game.Cam.Yaw;
            yield return ClimbStage.Until(() => Mathf.Abs(Mathf.DeltaAngle(from, game.Cam.Yaw)) > 170f, 3f);
            game.Cam.ExternalLook = Vector2.zero;
        }
    }
}
