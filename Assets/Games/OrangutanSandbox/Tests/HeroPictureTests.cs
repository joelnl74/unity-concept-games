using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Portraits of the orangutan in front of a plain wall, posed as on the Style A sheets 02_Hero, 01_Walk_and_Bound and
    /// 02_Climb_and_Swing. Clock, seed, input and cameras are the same every run, so pictures from before and after a change can
    /// be laid next to each other. Only for looking: set OSB_SHOTS to a folder to get them.
    /// </summary>
    public class HeroPictureTests
    {
        private static readonly System.Reflection.MethodInfo facing = typeof(OrangutanController).GetProperty("Facing").GetSetMethod(true);
        private const int Width = 960, Height = 720;
        private static readonly Vector3 Far = new Vector3(600f, 20f, 600f);

        private readonly List<Object> made = new List<Object>();
        private SandboxGame game;
        private OrangutanController ape;
        private OrangutanPose pose;
        private Transform wall;
        private Shutter shutter;

        /// <summary>Takes the pictures after everything has moved and been posed in a frame, which is what a player sees.</summary>
        [DefaultExecutionOrder(30000)]
        private sealed class Shutter : MonoBehaviour
        {
            public System.Action Due;

            private void LateUpdate()
            {
                System.Action due = Due;
                Due = null;
                due?.Invoke();
            }
        }

        [TearDown]
        public void CleanUp()
        {
            Time.captureFramerate = 0;
            foreach (Object thing in made.Where(m => m != null))
            {
                Object.Destroy(thing);
            }
            made.Clear();
        }

        private Material Paint(string shader, Color colour)
        {
            var paint = new Material(Shader.Find(shader)) { color = colour };
            paint.SetFloat("_Smoothness", 0f);
            made.Add(paint);
            return paint;
        }

        private GameObject Block(string name, PrimitiveType type, Vector3 at, Vector3 size, Material paint)
        {
            GameObject block = GameObject.CreatePrimitive(type);
            block.name = name;
            block.transform.position = at;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = paint;
            made.Add(block);
            return block;
        }

        private IEnumerator Load()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("Set OSB_SHOTS to a folder to get the pictures");
            }
            yield return StyleCapture.Load();
            game = SandboxGame.Instance;
            game.Level.Area.enabled = false;        // it would fetch the orangutan back
            ape = game.Ape;
            pose = ape.GetComponent<OrangutanPose>();
            var grey = new Color(0.80f, 0.77f, 0.75f);
            Block("Floor", PrimitiveType.Cube, Far + Vector3.down * 0.5f, new Vector3(160f, 1f, 160f), Paint("Universal Render Pipeline/Lit", grey));
            GameObject sheet = Block("Wall", PrimitiveType.Quad, Far, new Vector3(60f, 40f, 1f), Paint("Universal Render Pipeline/Unlit", new Color(0.90f, 0.87f, 0.85f)));
            Object.Destroy(sheet.GetComponent<Collider>());
            wall = sheet.transform;
            shutter = sheet.AddComponent<Shutter>();
            yield return Stand(Far);
        }

        private IEnumerator Stand(Vector3 at)
        {
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(at + Vector3.up * 0.05f);
            game.Cam.Yaw = 180f;
            game.Cam.Pitch = 9f;
            game.Cam.Snap();
            for (float end = Time.time + 0.8f; Time.time < end;)
            {
                facing.Invoke(ape, new object[] { 180f });
                yield return null;
            }
        }

        /// <summary>One picture with the light on the side that is seen. The game's camera is put back afterwards.</summary>
        private void Picture(string name, Vector3 middle, Vector3 from, float view) => shutter.Due += () => Take(name, middle, from, view);

        private void Take(string name, Vector3 middle, Vector3 from, float view)
        {
            Camera cam = game.Cam.Cam;
            Vector3 eye = cam.transform.position;
            Quaternion turn = cam.transform.rotation;
            float usual = cam.fieldOfView;
            Vector3 centre = ape.transform.position + middle;
            cam.fieldOfView = view;
            cam.transform.position = centre + Quaternion.Euler(0f, ape.Facing, 0f) * from;
            cam.transform.LookAt(centre);
            foreach (UnityEngine.VFX.VFXRenderer dust in Object.FindObjectsByType<UnityEngine.VFX.VFXRenderer>())
            {
                dust.enabled = false;       // it hides hands and feet
            }
            wall.SetPositionAndRotation(cam.transform.position + cam.transform.forward * 16f, cam.transform.rotation);
            StyleCapture.Shot(name, Width, Height, false);
            cam.fieldOfView = usual;
            cam.transform.SetPositionAndRotation(eye, turn);
        }

        private void Side(string name, float height = 0.5f, float view = 17f) => Picture(name, Vector3.up * height, new Vector3(4.6f, 0.45f, 0.5f), view);

        private void Front(string name, float height = 0.5f, float view = 17f) => Picture(name, Vector3.up * height, new Vector3(2.6f, 0.7f, 3.7f), view);

        private void Back(string name, float height = 0.5f, float view = 17f) => Picture(name, Vector3.up * height, new Vector3(3.0f, 1.3f, -3.3f), view);

        private IEnumerator Stride(string name, int pictures)
        {
            float last = pose.StridePhase;
            for (int taken = 0; taken < pictures;)
            {
                yield return null;
                float now = pose.StridePhase, goal = taken / (float)pictures;
                if (Mathf.Repeat(now - goal, 1f) < 0.5f && Mathf.Repeat(last - goal, 1f) >= 0.5f)
                {
                    Side(name + "_" + taken);
                    if (taken == pictures / 2)
                    {
                        Front(name + "_front");
                    }
                    taken++;
                }
                last = now;
            }
            yield return null;       // the last picture is taken at the end of this frame
        }

        [UnityTest]
        public IEnumerator RestWalkAndBound()
        {
            yield return Load();
            yield return null;
            Side("rest_side");
            Front("rest_front");
            Back("rest_back");
            Picture("rest_face", new Vector3(0f, 0.85f, 0f) + Quaternion.Euler(0f, ape.Facing, 0f) * Vector3.forward * 0.3f, new Vector3(1.5f, 0.25f, 2.6f), 15f);
            pose.ScratchNow();
            yield return StyleCapture.Wait(1.3f);
            Side("scratch_side", 0.62f, 18f);
            Front("scratch_front", 0.62f, 18f);
            yield return null;
            yield return Stand(Far);
            ape.ExternalMove = Vector3.back * 0.2f;       // 1.3 m/s
            yield return StyleCapture.Wait(1.2f);
            yield return Stride("walk", 8);
            ape.ExternalMove = Vector3.back;
            yield return StyleCapture.Wait(1.2f);
            yield return Stride("bound", 10);
        }

        [UnityTest]
        public IEnumerator LeapSwingAndLand()
        {
            yield return Load();
            Material paint = Paint("Universal Render Pipeline/Lit", new Color(0.12f, 0.22f, 0.24f));
            Vector3 bar = Far + new Vector3(0f, 2.75f, -9.5f);
            GameObject rod = Block("Bar", PrimitiveType.Cylinder, bar, new Vector3(0.05f, 1.1f, 0.05f), paint);
            rod.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Object.Destroy(rod.GetComponent<Collider>());
            var hold = new GameObject("Studio bar");
            hold.transform.position = bar;
            made.Add(hold);
            Grip grip = hold.AddComponent<Grip>();
            game.Level.Collect();
            pose.ExternalStyle = 0;
            ape.ExternalMove = Vector3.back;
            while (ape.transform.position.z > Far.z - 5.4f)
            {
                yield return null;
            }
            ape.PressTraverse();
            for (int i = 0; i < 90 && ape.State != ApeState.Swing; i++)
            {
                yield return null;
                if (i == 7 || i == 12)
                {
                    Side("jump_" + i.ToString("00"), 0.6f, 21f);
                }
                if (ape.State == ApeState.Air && i > 12 && ape.Target != null)
                {
                    ape.PressTraverse();
                }
                if (ape.State == ApeState.Reach && i % 4 == 0)
                {
                    Side("reach_" + i.ToString("00"), 0.75f, 24f);
                }
            }
            if (ape.State != ApeState.Swing)
            {
                ape.HangFrom(grip);
            }
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                if (i == 3 || i == 10 || i == 17 || i == 24 || i == 40 || i == 60 || i == 80)
                {
                    Side("swing_" + i.ToString("00"), 0.75f, 25f);
                }
            }
            Front("swing_front", 0.75f, 25f);
            yield return null;
            ape.PressTraverse();
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (i == 6 || i == 14 || ape.State == ApeState.Air && i % 8 == 0)
                {
                    Side("release_" + i.ToString("00"), 0.6f, 23f);
                }
                if (ape.State == ApeState.Ground)
                {
                    break;
                }
            }
            for (int i = 0; i < 16; i++)
            {
                if (i % 3 == 0)
                {
                    Side("land_" + i.ToString("00"));
                }
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator IdleMoves()
        {
            yield return Load();
            var gull = new GameObject("Gull spot").transform;       // something to bat at
            made.Add(gull.gameObject);
            gull.position = Far + new Vector3(-1.2f, 2.2f, -1.6f);
            foreach (IdleAct act in new[] { IdleAct.LookOut, IdleAct.Stretch, IdleAct.Sit, IdleAct.Shake, IdleAct.ScratchSide, IdleAct.Sniff, IdleAct.Wave, IdleAct.Cheer, IdleAct.Swat })
            {
                yield return Stand(Far);
                pose.Play(act);
                foreach (float at in act == IdleAct.Shake ? new[] { 0.35f, 0.42f } : act == IdleAct.Sit ? new[] { 1.6f, 4.0f } : new[] { 1.0f, 1.45f })
                {
                    while (pose.Act == act && Time.time - started(act) < at)
                    {
                        yield return null;
                    }
                    Front("idle_" + act + "_" + (int)(at * 100f), 0.68f, 23f);
                    yield return null;
                    Side("idle_" + act + "_" + (int)(at * 100f) + "_side", 0.68f, 23f);
                    yield return null;
                }
            }
        }

        private IdleAct timed;
        private float timedFrom;
        private float started(IdleAct act)
        {
            if (timed != act)
            {
                timed = act;
                timedFrom = Time.time;
            }
            return timedFrom;
        }

        [UnityTest]
        public IEnumerator PlayfulLeapsAndNibbling()
        {
            yield return Load();
            for (int style = 0; style < 4; style++)
            {
                yield return Stand(Far);
                pose.ExternalLeap = style;
                ape.ExternalMove = Vector3.back;
                yield return StyleCapture.Wait(0.7f);
                ape.PressTraverse();
                for (int i = 0; i < 40; i++)
                {
                    yield return null;
                    if (i % 8 == 6)
                    {
                        Side("leap" + style + "_" + i.ToString("00"), 0.6f, 21f);
                    }
                }
            }
            pose.ExternalLeap = -1;
            PropItem fruit = game.Level.Props.First(p => p.Definition.Food && !p.Held);
            yield return Stand(Far);
            fruit.transform.position = ape.transform.position + Vector3.up * 0.5f + Vector3.back * 0.6f;
            fruit.Body.position = fruit.transform.position;
            Physics.SyncTransforms();
            for (float end = Time.time + 1f; ape.NearProp == null && Time.time < end;)
            {
                yield return null;
            }
            ape.PressInteract();
            yield return StyleCapture.Wait(2.6f);
            Front("nibble", 0.5f, 17f);
            yield return null;
            Side("nibble_side");
            yield return null;
            yield return null;
        }

        private void InTown(string name, Vector3 from, float height, float view)
        {
            shutter.Due += () =>
            {
                Vector3 centre = ape.transform.position + Vector3.up * height;
                StyleCapture.Frame(centre + Quaternion.Euler(0f, ape.Facing, 0f) * from, centre, view);
                StyleCapture.Shot(name, 1200, 800, false);
                StyleCapture.Release();
            };
        }

        /// <summary>In the real town: greets somebody, laughs when they fall, sits down, hangs about and somersaults off a hold.</summary>
        [UnityTest]
        public IEnumerator AwakeInTown()
        {
            yield return Load();
            Townsperson person = game.Nearest(new Vector3(-50f, 0f, 2f));
            Vector3 ahead = Vector3.ProjectOnPlane(person.transform.forward, Vector3.up).normalized;
            float towards = Quaternion.LookRotation(-ahead).eulerAngles.y;
            ape.Teleport(person.transform.position + ahead * 2.6f + Vector3.up * 0.1f);
            game.Cam.Yaw = towards;
            game.Cam.Snap();
            for (float end = Time.time + 9f; Time.time < end && pose.Act != IdleAct.Wave;)
            {
                facing.Invoke(ape, new object[] { towards });
                yield return null;
            }
            yield return StyleCapture.Wait(0.95f);
            InTown("town_1_wave", new Vector3(-4.0f, 0.9f, 3.4f), 0.7f, 42f);
            for (float end = Time.time + 5f; Time.time < end && pose.Act != IdleAct.None;)
            {
                yield return null;
            }
            person.KnockOver(ahead * -4f + Vector3.up * 2f);
            for (float end = Time.time + 4f; Time.time < end && pose.Act != IdleAct.Cheer;)
            {
                yield return null;
            }
            yield return StyleCapture.Wait(0.8f);
            InTown("town_2_laugh", new Vector3(-4.0f, 0.9f, 3.4f), 0.7f, 42f);
            yield return StyleCapture.Wait(3f);
            pose.Play(IdleAct.Sit);
            yield return StyleCapture.Wait(1.7f);
            InTown("town_3_sit", new Vector3(1.8f, 0.6f, 2.8f), 0.5f, 36f);
            yield return null;
            Grip hold = game.Level.Grips.First(g => g.Name == "roof_bakery_0");
            pose.ExternalStyle = 0;
            ape.HangFrom(hold);
            yield return StyleCapture.Wait(7f);
            InTown("town_4_dangle", new Vector3(2.4f, 0.3f, 3.2f), 0.7f, 42f);
            yield return null;
            pose.ExternalLeap = 3;
            for (float end = Time.time + 9f; Time.time < end && !(ape.Velocity.y > 4f && Mathf.Abs(ape.Velocity.x) > 3f);)
            {
                ape.ExternalMove = ape.Velocity.x < -0.1f ? Vector3.left : Vector3.right;
                yield return null;
            }
            ape.PressTraverse();
            for (int n = 0; n < 40; n++)
            {
                yield return null;
                if (n % 8 == 4)
                {
                    InTown("town_5_flip_" + n.ToString("00"), new Vector3(5.5f, 0.6f, 1.2f), 0.6f, 38f);
                }
            }
            yield return null;
        }
    }
}
