using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    public enum Sight { None, Clear, BehindBody, Hidden, OffScreen }

    /// <summary>
    /// Watches the picture the player gets. Runs after the camera, HUD and highlight, so what it measures and
    /// photographs is one finished frame.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class CameraProbe : MonoBehaviour
    {
        public SandboxGame Game;
        public string Folder;
        public System.Action<CameraProbe> EachFrame;

        public Sight Sight { get; private set; }
        public Vector3 View { get; private set; }           // where the target is on screen, 0 to 1
        public string Blocker { get; private set; }
        public string TargetName { get; private set; }
        public int Clips { get; private set; }
        public string FirstClip { get; private set; }
        public float Closest { get; private set; } = 99f;
        public int Close { get; private set; }              // frames in which the camera is right on top of the orangutan
        public string FirstClose { get; private set; }
        public float LongestLost { get; private set; }      // seconds in one go
        float lostFor;
        public int BodyLost { get; private set; }           // frames in which scenery hides the whole orangutan
        public string FirstLost { get; private set; }
        public int WrongHighlights { get; private set; }
        public float WorstTurn { get; private set; }        // degrees per second, without mouse
        public float WorstJolt { get; private set; }        // largest step of the camera in one frame, beyond what the orangutan itself moved, m
        public string WorstJoltAt { get; private set; }
        public string WorstJoltWhere { get; private set; }
        public int Jolts { get; private set; }              // frames with such a step over 0.3 m
        public float BodyCover { get; private set; }        // share of the orangutan behind scenery, 0 to 1
        public float Foreground { get; private set; }       // share of the picture taken up by scenery between lens and orangutan
        public float Jolt { get; private set; }             // the same as WorstJolt, for this frame
        Vector3 lastEye, lastBody;
        Quaternion lastRot;
        OrangutanPose pose;

        void LateUpdate()
        {
            var cam = Game.Cam.Cam;
            cam.aspect = 16f / 9f;
            int lostBefore = BodyLost;
            Measure(cam);
            if (InsideScenery(cam)) { Clips++; FirstClip ??= Game.Ape.State + " at " + Game.Ape.Centre + " camera " + cam.transform.position; }
            var eye = cam.transform.position;
            if (new[] { new Vector2(0f, 0f), new Vector2(0f, 0.45f), new Vector2(0f, -0.4f), new Vector2(0.3f, 0.1f), new Vector2(-0.3f, 0.1f) }.All(h => Physics.Linecast(eye, Game.Ape.Centre + cam.transform.rotation * h, Layers.World, QueryTriggerInteraction.Ignore)))
            { BodyLost++; FirstLost ??= Game.Ape.State + " at " + Game.Ape.Centre + " camera " + eye; }
            lostFor = BodyLost > lostBefore ? lostFor + Time.deltaTime : 0f;
            LongestLost = Mathf.Max(LongestLost, lostFor);
            float away = (cam.transform.position - Game.Ape.Centre).magnitude;
            BodyCover = Cover(cam.transform);
            Foreground = InFront(cam, away - 1f);
            Closest = Mathf.Min(Closest, away);
            if (away < 1.5f)
            {
                Close++;
                FirstClose ??= Game.Ape.State + " " + Game.Ape.Hold?.Name + " +" + Game.Ape.StateTime.ToString("0.00") + "s at " + Game.Ape.Centre + " camera " + cam.transform.position + " " + cam.transform.eulerAngles;
            }
            if (Time.deltaTime > 0f) WorstTurn = Mathf.Max(WorstTurn, Quaternion.Angle(lastRot, cam.transform.rotation) / Time.deltaTime);
            lastRot = cam.transform.rotation;
            float jolt = Mathf.Max(0f, (eye - lastEye).magnitude - (Game.Ape.Centre - lastBody).magnitude);
            Jolt = lastEye == default ? 0f : jolt;
            if (lastEye != default && jolt > 0.3f) Jolts++;
            if (lastEye != default && jolt > WorstJolt) { WorstJolt = jolt; WorstJoltWhere = lastEye + " > " + eye + " body " + Game.Ape.Centre; WorstJoltAt = Game.Ape.State + " " + Game.Ape.Hold?.Name + " +" + Game.Ape.StateTime.ToString("0.00") + "s"; }
            lastEye = eye;
            lastBody = Game.Ape.Centre;
            bool mark = Game.Ape.MarksTarget, cart = mark && Game.Ape.CartTargeted;
            if (Game.Highlight.CartShown != cart || Game.Highlight.Shown != (mark && !cart ? Game.Ape.Target : null)) WrongHighlights++;
            EachFrame?.Invoke(this);
        }

        public void ResetTurn() { WorstTurn = WorstJolt = 0f; Jolts = 0; WorstJoltAt = null; lastEye = default; lastRot = Game.Cam.Cam.transform.rotation; }

        /// <summary>Eleven points spread over the body as it is drawn: how many of them are behind something?</summary>
        float Cover(Transform cam)
        {
            if (pose == null) pose = Game.Ape.GetComponent<OrangutanPose>();
            var up = Vector3.ProjectOnPlane(pose.BodyUp, cam.forward).normalized;
            if (up.sqrMagnitude < 0.5f) up = cam.up;
            var across = Vector3.Cross(up, cam.forward);
            int hidden = 0, all = 0;
            for (int y = -2; y <= 2; y++)
                for (int x = -1; x <= 1; x++)
                {
                    if (x != 0 && Mathf.Abs(y) == 2) continue;
                    all++;
                    if (Physics.Linecast(cam.position, Game.Ape.Centre + up * y * 0.26f + across * x * 0.24f, Layers.World, QueryTriggerInteraction.Ignore)) hidden++;
                }
            return hidden / (float)all;
        }

        static float InFront(Camera cam, float range)
        {
            const int Across = 16, High = 9;
            int hits = 0;
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Across; x++)
                {
                    var ray = cam.ViewportPointToRay(new Vector3((x + 0.5f) / Across, (y + 0.5f) / High, 0f));
                    if (Physics.Raycast(ray, range, Layers.World, QueryTriggerInteraction.Ignore)) hits++;
                }
            return hits / (float)(Across * High);
        }

        void Measure(Camera cam)
        {
            var ape = Game.Ape;
            Blocker = TargetName = null;
            Sight = Sight.None;
            View = default;
            if (!ape.CartTargeted && ape.Target == null) return;
            TargetName = ape.CartTargeted ? "cart" : ape.Target.Name;
            var p = ape.CartTargeted ? Game.Cart.SeatPosition + Vector3.up * 0.9f : ape.Target.Position;
            View = cam.WorldToViewportPoint(p);
            if (View.z < 0f || View.x < 0.03f || View.x > 0.97f || View.y < 0.03f || View.y > 0.97f) { Sight = Sight.OffScreen; return; }
            var eye = cam.transform.position;
            // the cart is large: it counts as visible when either end of its roof can be seen
            var spots = ape.CartTargeted
                ? new[] { p, Game.Cart.transform.TransformPoint(0f, 1.65f, 0.8f), Game.Cart.transform.TransformPoint(0f, 1.65f, -0.8f) } : new[] { p };
            // a hold counts as hidden when most of the ring around it is covered
            if (!ape.CartTargeted)
            {
                var ring = Enumerable.Range(0, 8).Select(i => p + cam.transform.rotation * Quaternion.Euler(0f, 0f, i * 45f) * Vector3.up * 0.35f).Append(p);
                if (ring.Count(s => Covered(eye, s)) >= 6) { Sight = Sight.Hidden; return; }
                Blocker = null;
            }
            else if (spots.All(s => Covered(eye, s))) { Sight = Sight.Hidden; return; }
            // up close the orangutan is not drawn, so it covers nothing
            Sight = !Game.Cam.BodyHidden && (NearLine(eye, p, ape.Centre, 0.34f) || NearLine(eye, p, ape.Centre + Vector3.up * 0.45f, 0.24f)) ? Sight.BehindBody : Sight.Clear;
        }

        bool Covered(Vector3 eye, Vector3 p)
        {
            var d = p - eye;
            if (!Physics.Raycast(eye, d.normalized, out var hit, d.magnitude - 0.45f, Layers.World, QueryTriggerInteraction.Ignore)) return false;
            Blocker = hit.collider.name;
            return true;
        }

        static bool NearLine(Vector3 a, Vector3 b, Vector3 p, float r)
        {
            float t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return (a + (b - a) * t - p).magnitude < r;
        }

        /// <summary>The near plane cuts scenery, or the camera sits inside a closed building.</summary>
        bool InsideScenery(Camera cam)
        {
            var eye = cam.transform.position;
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0), new Vector2(1, 1) })
                if (Physics.Linecast(eye, cam.ViewportToWorldPoint(new Vector3(c.x, c.y, cam.nearClipPlane)), Layers.World, QueryTriggerInteraction.Ignore)) return true;
            return ChaseCamera.Enclosed(eye);
        }

        public string Line() => TargetName == null ? "no target"
            : TargetName + " " + Sight + (Blocker != null ? " by " + Blocker : "") + " at (" + View.x.ToString("0.00") + ", " + View.y.ToString("0.00") + ")";

        public void Shot(string name)
        {
            if (string.IsNullOrEmpty(Folder) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var cam = Game.Cam.Cam;
            var rt = new RenderTexture(StyleCapture.Width, StyleCapture.Height, 24);
            cam.targetTexture = rt;
            cam.Render();
            PanelShot.DrawOver(rt);
            RenderTexture.active = rt;
            var t = new Texture2D(StyleCapture.Width, StyleCapture.Height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, StyleCapture.Width, StyleCapture.Height), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
            rt.Release();
        }

        public void Save(string name, IEnumerable<string> lines)
        {
            if (string.IsNullOrEmpty(Folder)) return;
            Directory.CreateDirectory(Folder);
            File.WriteAllLines(Path.Combine(Folder, name), lines);
        }
    }
}
