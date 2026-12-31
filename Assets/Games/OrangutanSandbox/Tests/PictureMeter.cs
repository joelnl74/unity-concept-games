using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Measures the drawn picture itself, so leaves and other things without collision count as well: how much of the orangutan is
    /// inside the picture, how much of it can be seen, and how much of the picture is taken up by what stands in front of it.
    /// Runs after the camera. It draws small extra pictures and leaves everything as it was.
    /// </summary>
    [DefaultExecutionOrder(1010)]
    public sealed class PictureMeter : MonoBehaviour
    {
        private const int Width = 320;
        private const int Height = 180;
        private const int OnlyLayer = 31;
        private const float FrontGap = 0.9f;        // what is this much nearer than the orangutan is in front of it, m

        private static readonly Color32 Mark = new Color32(255, 0, 255, 255);

        private readonly List<Renderer> parts = new List<Renderer>();
        private readonly List<Material[]> looks = new List<Material[]>();
        private readonly List<int> layers = new List<int>();
        private RenderTexture small;
        private RenderTexture wide;
        private Texture2D pixels;
        private Material flat;
        private Vector3 lastEye;
        private Vector3 lastBody;
        private Quaternion lastTurn;
        private float hiddenFor;
        private float worst = -1f;

        public SandboxGame Game { get; set; }

        /// <summary>Every how many frames the picture is measured. The camera's own movement is followed every frame.</summary>
        public int Every { get; set; } = 3;

        /// <summary>Name of the picture that is kept of the worst moment, or null.</summary>
        public string WorstName { get; set; }

        /// <summary>Which moments count. Always when null.</summary>
        public System.Func<bool> When { get; set; }

        public int Samples { get; private set; }
        public float Inside { get; private set; }           // share of the orangutan inside the picture, now
        public float Visible { get; private set; }          // share of it that can be seen, now
        public float Front { get; private set; }            // share of the picture in front of it, now
        public Vector2 Place { get; private set; }          // its middle in the picture, 0 to 1
        public float LeastInside { get; private set; } = 1f;
        public float LeastVisible { get; private set; } = 1f;
        public float MostFront { get; private set; }
        public float SumVisible { get; private set; }
        public float SumFront { get; private set; }
        public float LongestHidden { get; private set; }    // seconds in one go with less than half of it to be seen
        public float TotalHidden { get; private set; }
        public float FrontFor { get; private set; }         // seconds with a quarter of the picture or more in front of it
        public float LargestJump { get; private set; }      // movement of the camera in one frame beyond that of the orangutan, m
        public float FastestTurn { get; private set; }      // degrees per second
        public string JumpAt { get; private set; }
        public string WorstAt { get; private set; }

        private float Aspect => (float)Width / Height;

        private void Awake()
        {
            small = new RenderTexture(Width, Height, 24);
            wide = new RenderTexture(Width * 2, Height * 2, 24);
            pixels = new Texture2D(Width * 2, Height * 2, TextureFormat.RGBA32, false);
            flat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            flat.SetColor("_BaseColor", Mark);
        }

        private void OnDestroy()
        {
            small.Release();
            wide.Release();
            Destroy(pixels);
            Destroy(flat);
        }

        public void Begin(string worstName)
        {
            Samples = 0;
            LeastInside = LeastVisible = 1f;
            MostFront = SumVisible = SumFront = LongestHidden = TotalHidden = FrontFor = LargestJump = FastestTurn = hiddenFor = 0f;
            JumpAt = null;
            worst = -1f;
            lastEye = default;
            WorstName = worstName;
        }

        private void LateUpdate()
        {
            Transform eye = Game.Cam.transform;
            Vector3 body = Game.Ape.Centre;
            bool counts = When == null || When();
            if (counts && lastEye != default)
            {
                float jump = Mathf.Max(0f, (eye.position - lastEye).magnitude - (body - lastBody).magnitude);
                if (jump > LargestJump)
                {
                    LargestJump = jump;
                    JumpAt = Game.Ape.State + " +" + Game.Ape.StateTime.ToString("0.00") + "s at " + body.ToString("F1") + " camera from " + lastEye.ToString("F1") + " to " + eye.position.ToString("F1") + " yaw " + Game.Cam.Yaw.ToString("0") + " pitch " + Game.Cam.Pitch.ToString("0");
                }
                FastestTurn = Mathf.Max(FastestTurn, Quaternion.Angle(lastTurn, eye.rotation) / Mathf.Max(Time.deltaTime, 0.0001f));
            }
            lastEye = eye.position;
            lastBody = body;
            lastTurn = eye.rotation;
            if (!counts || Time.frameCount % Every != 0)
            {
                return;
            }
            Measure();
            float dt = Time.deltaTime * Every;
            Samples++;
            SumVisible += Visible;
            SumFront += Front;
            LeastInside = Mathf.Min(LeastInside, Inside);
            LeastVisible = Mathf.Min(LeastVisible, Visible);
            MostFront = Mathf.Max(MostFront, Front);
            FrontFor += Front >= 0.25f ? dt : 0f;
            hiddenFor = Visible < 0.5f ? hiddenFor + dt : 0f;
            TotalHidden += Visible < 0.5f ? dt : 0f;
            LongestHidden = Mathf.Max(LongestHidden, hiddenFor);
            float bad = 1f - Visible + Front;
            if (WorstName != null && bad > worst + 0.03f)
            {
                worst = bad;
                WorstAt = "+" + Game.Ape.StateTime.ToString("0.00") + "s " + Now() + (StyleCapture.Active ? "\n      before it " + Names() : "");
                Shot(WorstName);
            }
        }

        private void Measure()
        {
            Camera cam = Game.Cam.Cam;
            UniversalAdditionalCameraData extra = cam.GetUniversalAdditionalCameraData();
            bool post = extra.renderPostProcessing;
            bool fog = RenderSettings.fog;
            int mask = cam.cullingMask;
            float fov = cam.fieldOfView;
            float far = cam.farClipPlane;
            float aspect = cam.aspect;
            CameraClearFlags clear = cam.clearFlags;
            Color back = cam.backgroundColor;
            extra.renderPostProcessing = false;
            RenderSettings.fog = false;
            cam.aspect = Aspect;

            // what stands in front: everything nearer than the orangutan, on a background no thing has
            float away = Vector3.Dot(Game.Ape.Centre - cam.transform.position, cam.transform.forward);
            Paint(true);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Mark;
            cam.farClipPlane = Mathf.Max(away - FrontGap, cam.nearClipPlane + 0.01f);
            cam.cullingMask = mask & ~(1 << OnlyLayer);
            Front = away - FrontGap > cam.nearClipPlane ? 1f - Count(cam, small, 0, out _) / (float)(Width * Height) : 0f;
            cam.farClipPlane = far;

            // how much of it is drawn, with everything else there
            cam.backgroundColor = Color.black;
            cam.cullingMask = mask | (1 << OnlyLayer);
            int seen = Count(cam, small, 0, out _);

            // and all of it, alone, with room around the picture
            cam.cullingMask = 1 << OnlyLayer;
            cam.fieldOfView = 2f * Mathf.Atan(2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
            int all = Count(cam, wide, Width / 2, out int inside);
            Paint(false);

            cam.fieldOfView = fov;
            cam.cullingMask = mask;
            cam.clearFlags = clear;
            cam.backgroundColor = back;
            cam.aspect = aspect;
            extra.renderPostProcessing = post;
            RenderSettings.fog = fog;
            Inside = all > 0 ? inside / (float)all : 0f;
            Visible = all > 0 ? Mathf.Min(1f, seen / (float)all) : 0f;
            Place = cam.WorldToViewportPoint(Game.Ape.Centre);
        }

        /// <summary>What stands in front of the orangutan now: thing, material and share of the picture, the largest first. Things that thin out before the lens are drawn whole here.</summary>
        public string Names()
        {
            Camera cam = Game.Cam.Cam;
            float away = Vector3.Dot(Game.Ape.Centre - cam.transform.position, cam.transform.forward) - FrontGap;
            if (away <= cam.nearClipPlane)
            {
                return "nothing, it is too close";
            }
            List<string> names = new List<string>();
            List<Material> paints = new List<Material>();
            List<(Renderer, Material[])> painted = new List<(Renderer, Material[])>();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled || r.bounds.SqrDistance(cam.transform.position) > away * away * 2f || r.transform.IsChildOf(Game.Ape.transform))
                {
                    continue;
                }
                Material[] own = r.sharedMaterials;
                Material[] flats = new Material[own.Length];
                for (int i = 0; i < own.Length; i++)
                {
                    int id = names.Count + 1;
                    flats[i] = new Material(flat);
                    flats[i].SetColor("_BaseColor", new Color32((byte)(id % 64 * 4 + 2), (byte)(id / 64 * 4 + 2), 130, 255));
                    paints.Add(flats[i]);
                    string shader = own[i] != null ? own[i].shader.name : "none";
                    names.Add((r.transform.parent != null ? r.transform.parent.name + "/" : "") + r.name + ":" + (own[i] != null ? own[i].name : "none") + " (" + shader.Substring(shader.LastIndexOf('/') + 1) + ")");
                }
                painted.Add((r, own));
                r.sharedMaterials = flats;
            }
            UniversalAdditionalCameraData extra = cam.GetUniversalAdditionalCameraData();
            (bool post, bool fog, float far, float aspect, CameraClearFlags clear, Color back) = (extra.renderPostProcessing, RenderSettings.fog, cam.farClipPlane, cam.aspect, cam.clearFlags, cam.backgroundColor);
            extra.renderPostProcessing = false;
            RenderSettings.fog = false;
            cam.farClipPlane = away;
            cam.aspect = Aspect;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            Count(cam, small, 0, out _);
            extra.renderPostProcessing = post;
            RenderSettings.fog = fog;
            cam.farClipPlane = far;
            cam.aspect = aspect;
            cam.clearFlags = clear;
            cam.backgroundColor = back;
            foreach ((Renderer r, Material[] own) in painted)
            {
                r.sharedMaterials = own;
            }
            foreach (Material m in paints)
            {
                Destroy(m);
            }
            int[] shares = new int[names.Count];
            Unity.Collections.NativeArray<Color32> data = pixels.GetPixelData<Color32>(0);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    Color32 c = data[y * pixels.width + x];
                    int id = c.r / 4 + c.g / 4 * 64 - 1;
                    if (c.b > 120 && c.b < 140 && id >= 0 && id < shares.Length)
                    {
                        shares[id]++;
                    }
                }
            }
            return string.Join(", ", Enumerable.Range(0, shares.Length).Where(i => shares[i] > Width * Height / 100).OrderByDescending(i => shares[i]).Take(5)
                .Select(i => names[i] + " " + (shares[i] / (float)(Width * Height)).ToString("P0")));
        }

        private void Paint(bool on)
        {
            if (on)
            {
                parts.Clear();
                looks.Clear();
                layers.Clear();
                foreach (Renderer r in Game.Ape.Visual.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r is ParticleSystemRenderer)
                    {
                        continue;
                    }
                    parts.Add(r);
                    looks.Add(r.sharedMaterials);
                    layers.Add(r.gameObject.layer);
                    Material[] flats = new Material[r.sharedMaterials.Length];
                    System.Array.Fill(flats, flat);
                    r.sharedMaterials = flats;
                    r.gameObject.layer = OnlyLayer;
                }
                return;
            }
            for (int i = 0; i < parts.Count; i++)
            {
                parts[i].sharedMaterials = looks[i];
                parts[i].gameObject.layer = layers[i];
            }
        }

        /// <summary>Marked pixels of a picture, and how many of them are inside a border.</summary>
        private int Count(Camera cam, RenderTexture into, int border, out int inside)
        {
            cam.targetTexture = into;
            cam.Render();
            RenderTexture.active = into;
            pixels.ReadPixels(new Rect(0, 0, into.width, into.height), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = null;
            Unity.Collections.NativeArray<Color32> data = pixels.GetPixelData<Color32>(0);
            int all = 0;
            inside = 0;
            int high = border * Height / Width;
            for (int y = 0; y < into.height; y++)
            {
                for (int x = 0; x < into.width; x++)
                {
                    Color32 c = data[y * pixels.width + x];
                    // by its hue, because the shading of corners is laid over the picture and darkens the mark as well
                    int least = Mathf.Min(c.r, c.b);
                    if (least < 60 || c.g * 3 > least)
                    {
                        continue;
                    }
                    all++;
                    if (x >= border && x < into.width - border && y >= high && y < into.height - high)
                    {
                        inside++;
                    }
                }
            }
            return all;
        }

        /// <summary>The picture as the player sees it, without the HUD.</summary>
        public void Shot(string name)
        {
            if (!StyleCapture.Active)
            {
                return;
            }
            StyleCapture.Shot(name, 1280, 720, false);
        }

        public string Now() => "inside " + Inside.ToString("P0") + ", seen " + Visible.ToString("P0") + ", front " + Front.ToString("P0") + ", place " + Place.ToString("F2")
            + ", yaw " + Game.Cam.Yaw.ToString("0") + " pitch " + Game.Cam.Pitch.ToString("0") + ", camera " + Game.Cam.transform.position.ToString("F1") + " body " + Game.Ape.Centre.ToString("F1")
            + " " + Game.Ape.State + " away " + (Game.Cam.transform.position - Game.Ape.Centre).magnitude.ToString("0.0");

        public string Sum() => "least inside " + LeastInside.ToString("P0") + ", least seen " + LeastVisible.ToString("P0") + ", seen on average " + (SumVisible / Mathf.Max(1, Samples)).ToString("P0")
            + ", under half seen " + TotalHidden.ToString("0.00") + " s (longest " + LongestHidden.ToString("0.00") + "), front at most " + MostFront.ToString("P0") + " average " + (SumFront / Mathf.Max(1, Samples)).ToString("P0")
            + " over a quarter for " + FrontFor.ToString("0.00") + " s, largest jump " + LargestJump.ToString("0.00") + " m (" + JumpAt + "), fastest turn " + FastestTurn.ToString("0") + "/s";
    }
}
