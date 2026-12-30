using System.Collections.Generic;
using ConceptGames;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OrangutanSandbox
{
    /// <summary>
    /// Entry point for Orangutan Sandbox. Lives on the "Game" object in OrangutanSandbox.unity. The block itself is
    /// modelled in Blender (Art/OrangutanSandbox); this wires it to the orangutan, the cart, the town and the HUD,
    /// and recognises the signature stunt: leap from the moving cart, swing over the roofs, drop back into the cart.
    /// </summary>
    public class SandboxGame : MonoBehaviour, IConceptGame
    {
        public static SandboxGame Instance { get; private set; }

        public SandboxLevel Level { get; private set; }
        public OrangutanController Ape { get; private set; }
        public GolfCart Cart { get; private set; }
        public ChaseCamera Cam { get; private set; }
        public SandboxAudio Audio { get; private set; }
        public SandboxFx Fx { get; private set; }
        public SandboxHud Hud { get; private set; }

        public bool InputBlocked => ConceptRuntime.Paused || ConceptServices.Debug.IsOpen;
        public int HoldsThisStunt { get; private set; }
        public int StuntsDone { get; private set; }
        public int BestHolds { get; private set; }
        public int Knocked { get; private set; }
        public bool MissionActive { get; private set; } = true;
        public bool MissionDone { get; private set; }
        public Vector3 GoalPosition => Level.Mark("parking");

        bool stuntLive;
        float stuntStart, parkedFor;
        float oldShadowDistance;
        int oldCascades;
        Material sky;
        List<DebugCommand> debug;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            ConceptRuntime.Register(this);
            SetupLight();

            Audio = Child<SandboxAudio>("Audio");
            Audio.Init();
            Level = Child<SandboxLevel>("World");
            Level.Build();
            Fx = Child<SandboxFx>("Fx");
            Fx.Init(Level.PuffMaterial);

            var cart = Instantiate(SandboxLevel.LoadModel("GolfCart"), transform);
            cart.name = "GolfCart";
            cart.transform.SetPositionAndRotation(Level.Mark("spawn_cart"), Quaternion.Euler(0f, 90f, 0f));
            Cart = cart.AddComponent<GolfCart>();
            Cart.Init(this);

            // the camera exists before the orangutan because aiming is relative to it
            Cam = Child<ChaseCamera>("Camera");
            Ape = Child<OrangutanController>("Orangutan");
            Ape.Init(this, Cart, Level.Mark("spawn_player"));
            Cam.Init(this);
            ConceptLook.Apply(Cam.Cam, transform, new LookSettings
            {
                BloomIntensity = 0.35f, BloomThreshold = 1.05f, BloomScatter = 0.6f, AcesTonemapping = false, Exposure = 0f,
                Contrast = 6f, Saturation = 8f, Temperature = 6f, Vignette = 0.16f,
                ShadowsTint = new Color(0.47f, 0.48f, 0.56f, 1f), HighlightsTint = new Color(0.52f, 0.505f, 0.48f, 1f)
            });
            Hud = Child<SandboxHud>("Hud");
            Hud.Init(this);
            Level.Populate(this);
            Physics.SyncTransforms();
        }

        T Child<T>(string n) where T : Component
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void Start()
        {
            Hud.PhotographMap();
            Hud.Objective("Valet Service", "Return the golf cart");
            Hud.Hint("WASD move     Mouse look     Space jump / grab / swing     E drive / pick up     LMB throw / blow     R call cart", 16f);
        }

        void SetupLight()
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(47f, -38f, 0f);
            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.80f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.86f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.72f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.62f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.38f, 0.36f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.70f, 0.85f, 0.97f);
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 760f;
            var shader = Shader.Find("Skybox/Panoramic");
            var tex = Resources.Load<Texture2D>("OrangutanSandbox/Models/Textures/osb_sky");
            if (shader != null && tex != null)
            {
                sky = new Material(shader);
                sky.SetTexture("_MainTex", tex);
                RenderSettings.skybox = sky;
            }
            // the shared pipeline asset is tuned for small scenes; stretch its shadows while this one is open
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                oldShadowDistance = urp.shadowDistance;
                oldCascades = urp.shadowCascadeCount;
                urp.shadowDistance = 95f;
                urp.shadowCascadeCount = 4;
            }
        }

        void OnDestroy()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && oldShadowDistance > 0f)
            {
                urp.shadowDistance = oldShadowDistance;
                urp.shadowCascadeCount = oldCascades;
            }
            if (sky != null) Destroy(sky);
            ConceptRuntime.Unregister(this);
            if (Instance == this) Instance = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Toast(string text, ToastKind kind = ToastKind.Info, float seconds = 3f) => ConceptServices.Toasts.Show(text, kind, seconds);

        void Update()
        {
            bool play = !InputBlocked;
            Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !play;
            CheckMission();
        }

        // ------------------------------------------------------------------ the signature stunt
        public void OnLeapFromCart(float speed)
        {
            stuntLive = speed > 2f;
            stuntStart = Time.time;
            HoldsThisStunt = 0;
        }

        public void OnGrab(Grip g)
        {
            HoldsThisStunt++;
            bool branch = g.Name.StartsWith("tree") || g.Name.StartsWith("cedar");
            Audio.Play(branch ? "grab_leaf" : "grab_metal", 0.6f, 0.1f);
            if (branch) Fx.Leaves(g.Position);
            else Fx.Puff(g.Position, 2, 0.09f);
        }

        public void OnApeLanded(float impact)
        {
            // a short touch on a roof keeps the stunt and its count alive; the street ends it
            if (Ape.transform.position.y < 3f) { stuntLive = false; HoldsThisStunt = 0; }
            foreach (var p in Level.People)
                if (impact > 7f && (p.transform.position - Ape.transform.position).magnitude < 3.5f) p.Scare(Ape.transform.position);
        }

        public void OnEnterCart(bool airborne)
        {
            int holds = HoldsThisStunt;
            HoldsThisStunt = 0;
            if (airborne && stuntLive && holds >= 2)
            {
                StuntsDone++;
                bool best = holds > BestHolds;
                BestHolds = Mathf.Max(best ? holds : 0, BestHolds);
                Hud.Banner("CART > ROOFTOP > CART!", holds + " holds in " + (Time.time - stuntStart).ToString("0.0") + " s" + (best && StuntsDone > 1 ? "   New best!" : ""));
                Audio.Play("fanfare", 0.8f, 0f);
                Audio.Play("hoot", 0.8f);
                Fx.Puff(Cart.transform.position, 12, 0.3f);
            }
            else if (airborne && holds >= 1) Toast("Smooth landing.", ToastKind.Good, 2f);
            stuntLive = false;
        }

        public void OnPersonKnocked()
        {
            Knocked++;
            if (Knocked == 3) Toast("The town council would like a word.", ToastKind.Warning);
        }

        // ------------------------------------------------------------------ optional mission
        void CheckMission()
        {
            if (!MissionActive) return;
            var d = Cart.transform.position - GoalPosition;
            d.y = 0f;
            bool parked = d.magnitude < 2.2f && Mathf.Abs(Cart.Speed) < 0.6f;
            parkedFor = parked ? parkedFor + Time.deltaTime : 0f;
            if (parkedFor < 0.8f) return;
            MissionActive = false;
            MissionDone = true;
            Hud.Objective("Main Street Mayhem", "Cause chaos downtown");
            Hud.Banner("VALET SERVICE", "Cart returned. Mostly in one piece.");
            Audio.Play("fanfare", 0.7f, 0f);
        }

        public void CallCart()
        {
            if (Ape.State == ApeState.Cart) { Cart.ResetNear(Cart.transform.position); return; }
            Cart.ResetNear(Ape.transform.position, 5f);
            Audio.PlayAt("cart_sit", Cart.transform.position, 1f);
            Toast("Cart delivered to the nearest bit of road.", ToastKind.Info, 2f);
        }

        // ------------------------------------------------------------------ shared menus
        public string Title => "Orangutan Sandbox";
        public void OnPauseChanged(bool paused) { }
        public bool OnBack() => false;

        public IReadOnlyList<DebugCommand> DebugCommands => debug ??= new List<DebugCommand>
        {
            new DebugCommand("Go to the cart", () => { CallCart(); Ape.Teleport(Cart.transform.position + new Vector3(0f, 1f, 2.5f)); Cam.Snap(); }),
            new DebugCommand("Go to the roofs", () => { Ape.Teleport(new Vector3(-20f, 9.5f, 14f)); Cam.Snap(); }),
            new DebugCommand("Go to the treehouse", () => { Ape.Teleport(Level.Mark("treehouse") + Vector3.up); Cam.Snap(); }),
            new DebugCommand("Go to the marina yard", () => { Ape.Teleport(GoalPosition + new Vector3(-4f, 1f, 0f)); Cam.Snap(); }),
            new DebugCommand("Restart the valet job", () => { MissionActive = true; parkedFor = 0f; Hud.Objective("Valet Service", "Return the golf cart"); }),
        };

        public string DebugStatus() =>
            "State " + Ape.State + (Ape.Hold != null ? " on " + Ape.Hold.Name : "") + "\nTarget " + (Ape.CartTargeted ? "cart" : Ape.Target != null ? Ape.Target.Name : "none") +
            "\nSpeed " + Ape.Velocity.magnitude.ToString("0.0") + "   Cart " + Cart.Speed.ToString("0.0") + (Cart.Cruising ? " (rolling by itself)" : "") + "   Wheels down " + Cart.WheelsDown +
            "\nStunts " + StuntsDone + "   Best " + BestHolds + " holds   Knocked over " + Knocked;
    }
}
