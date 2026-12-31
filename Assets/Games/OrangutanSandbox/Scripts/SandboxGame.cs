using System.Collections.Generic;
using System.Globalization;
using ConceptGames;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Entry point for Orangutan Sandbox. Lives on the "Game" object in OrangutanSandbox.unity. Everything it needs is in
    /// that scene and set in the Inspector; this gets the parts ready in the right order, and recognises the signature
    /// stunt: leap from the moving cart, swing over the roofs, drop back into the cart.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public partial class SandboxGame : MonoBehaviour, IConceptGame, IDebugToggles, IOwnMenus
    {
        const float LandedInCartVolume = 0.8f, JobDoneVolume = 0.7f;

        [AutoStaticsCleanup] public static SandboxGame Instance { get; private set; }

        [Tooltip("The job, the stunt and their texts.")]
        [SerializeField] SandboxRules rules;

        [Header("Parts of the scene")]
        [SerializeField] SandboxLevel level;
        [SerializeField] OrangutanController ape;
        [SerializeField] GolfCart cart;
        [SerializeField] ChaseCamera cam;
        [SerializeField] SandboxAudio sound;
        [SerializeField] SandboxFx fx;
        [SerializeField] SandboxHud hud;
        [SerializeField] SandboxMenus menus;
        [SerializeField] TargetHighlight highlight;
        [SerializeField] SandboxFeedback feedback;
        [SerializeField] SandboxLife life;
        [Tooltip("The person at this machine: keys, controller, menus.")]
        [OptionalReference("The comparison scene has no player of its own; the HUD then shows the fixed keyboard names.")]
        [SerializeField] LocalPlayerInput localPlayer;
        [SerializeField, OptionalReference("the baseline scene keeps its one sunny hour")] DayClock day;

        public SandboxRules Rules => rules;
        public SandboxLevel Level => level;
        public OrangutanController Ape => ape;
        public GolfCart Cart => cart;
        public ChaseCamera Cam => cam;
        public SandboxAudio Audio => sound;
        public SandboxFx Fx => fx;
        public SandboxHud Hud => hud;
        public SandboxMenus Menus => menus;
        public SandboxOptions Options { get; private set; }
        public TargetHighlight Highlight => highlight;
        public SandboxFeedback Feedback => feedback;
        public SandboxLife Life => life;
        public LocalPlayerInput LocalPlayer => localPlayer;
        /// <summary>The hour of the day. Missions hold it with Day.Hold(18.5f) and let go with Day.Release().</summary>
        public DayClock Day => day;

        public bool InputBlocked => ConceptRuntime.Paused || menus.IsOpen || IsHomeOpen || menus.IsDebugOpen || IsWaiting;
        public bool ShakeAllowed => ConceptSettings.ScreenShake && !Options.ReduceMotion;
        public int HoldsThisStunt { get; private set; }
        public int StuntsDone { get; private set; }
        public int BestHolds => StuntBests.Holds;
        public float BestSeconds => StuntBests.Seconds;
        /// <summary>The last stunt that was completed.</summary>
        public int LastHolds { get; private set; }
        public float LastSeconds { get; private set; }
        /// <summary>From a leap that goes for a hold until the orangutan is back in the cart or down on the street.</summary>
        public bool AttemptLive { get; private set; }
        /// <summary>R starts the stunt again instead of calling the cart.</summary>
        public bool CanRetry => AttemptLive || Time.time < retryUntil;
        public int Knocked { get; private set; }
        public bool MissionActive { get; private set; } = true;
        public bool MissionDone { get; private set; }
        public Vector3 GoalPosition => level.Parking;

        bool stuntLive;
        float stuntStart, parkedFor, retryUntil;
        List<DebugCommand> debug;

        void Awake()
        {
            Instance = this;
            WorldClock.Reset();
            Time.timeScale = 1f;
            Options = new SandboxOptions();
            ConceptRuntime.Register(this);
            Audio.Init();
            Cart.Init(this);
            Ape.Init(this, Cart);
            StartAlone();
            Feedback.Init(this);
            Cam.Init(this);
            Highlight.Init(this);
            if (localPlayer != null) Hud.Labels = localPlayer.Labels;
            Hud.Init(this);
            Menus.Init(this);
            if (localPlayer != null)
            {
                localPlayer.PageTurned += Menus.TurnPage;
                localPlayer.BackpackAsked += ToggleBackpack;
            }
            Level.Init(this);
            Life.Init(this);
            Physics.SyncTransforms();
        }

        void Start()
        {
            Hud.PhotographMap();
            Hud.Objective(rules.JobTitle, rules.JobText);
            Hud.Teach();
        }

        void OnDestroy()
        {
            ConceptRuntime.Unregister(this);
            if (localPlayer != null)
            {
                localPlayer.PageTurned -= Menus.TurnPage;
                localPlayer.BackpackAsked -= ToggleBackpack;
            }
            if (Instance == this) Instance = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Toast(string text, ToastKind kind = ToastKind.Info, float seconds = 3f) => Hud.Toast(text, kind, seconds);

        void Update()
        {
            bool play = !InputBlocked && !Ape.ExternalInput;        // with outside input the mouse belongs to someone else
            Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !play;
            CheckMission();
        }

        // ------------------------------------------------------------------ the signature stunt
        public void OnLeapFromCart(float speed)
        {
            stuntLive = speed > rules.StuntMinSpeed;
            // jumping out with nothing to grab is just getting out
            AttemptLive = stuntLive && Ape.Target != null;
            if (AttemptLive) Hud.HideHint(rules.RetryHint);
            stuntStart = Time.time;
            HoldsThisStunt = 0;
        }

        public void OnGrab(Grip g, Vector3 velocity)
        {
            HoldsThisStunt++;
            Feedback.Grab(Ape.HoldPoint, velocity, g.Kind == GripKind.Branch);
        }

        /// <summary>Whether this is the end of the stunt: enough holds, and close to the landing. Here the cart comes before the next hold.</summary>
        public bool AtFinish(Vector3 p, int holds)
        {
            var d = p - Level.Landing;
            d.y = 0f;
            return holds >= rules.StuntMinHolds && d.magnitude < rules.FinishRadius;
        }

        public void OnApeLanded(float impact)
        {
            Feedback.Touchdown(impact);
            // a short touch on a roof keeps the stunt and its count alive; the street ends it
            float y = Ape.transform.position.y;
            if (y < rules.StreetHeight)
            {
                stuntLive = false;
                HoldsThisStunt = 0;
                if (AttemptLive) EndAttempt(y < Cart.Config.SinkHeight ? rules.FailedInBayText : rules.FailedOnStreetText);
            }
            if (impact > rules.QuietLanding) Noise(Ape.transform.position, Mathf.Min(rules.LandingNoiseMax, impact * rules.LandingNoise));
            if (impact <= rules.ScaryLanding) return;
            ScareAround(Ape.transform.position);
        }

        /// <summary>The stunt was just landed, here.</summary>
        public event System.Action<Vector3> StuntLanded;

        /// <summary>Returns true when this completes the signature stunt.</summary>
        public bool OnEnterCart(bool airborne)
        {
            int holds = HoldsThisStunt;
            HoldsThisStunt = 0;
            bool stunt = airborne && stuntLive && holds >= rules.StuntMinHolds;
            if (stunt)
            {
                StuntsDone++;
                LastHolds = holds;
                LastSeconds = StuntBests.Rounded(Time.time - stuntStart);
                if (IsShared) TellStunt(holds, LastSeconds);
                else Celebrate(Result(holds, LastSeconds));
                EndAttempt(null);
                StuntLanded?.Invoke(Cart.transform.position);
            }
            else if (AttemptLive) EndAttempt(airborne ? string.Format(rules.FailedTooFewText, holds, rules.StuntMinHolds) : rules.FailedOnStreetText);
            else if (airborne && holds >= 1 && !TellDropIn(holds)) Toast(rules.SmoothLandingText, ToastKind.Good, 2f);
            stuntLive = false;
            return stunt;
        }

        void Celebrate(string result)
        {
            Hud.Banner(rules.StuntBanner, result);
            Audio.Play("fanfare", LandedInCartVolume, 0f);
            Audio.Play("hoot", LandedInCartVolume);
        }

        /// <summary>This run next to the best one, and which best it beat. Keeps the new best.</summary>
        string Result(int holds, float seconds)
        {
            bool first = !StuntBests.Any;
            int bestHolds = StuntBests.Holds;
            float bestSeconds = StuntBests.Seconds;
            StuntBests.Add(holds, seconds, out bool faster, out bool moreHolds);
            string versus = first ? rules.FirstResultText : faster && moreHolds ? rules.BestBothText : faster ? rules.BestTimeText : moreHolds ? rules.BestHoldsText : rules.NoBestText;
            return string.Format(CultureInfo.InvariantCulture, rules.ResultText + versus, holds, seconds, bestHolds, bestSeconds);
        }

        /// <summary>Says why it failed, if it did, and that R starts it again.</summary>
        void EndAttempt(string failure)
        {
            AttemptLive = false;
            retryUntil = Time.time + rules.RetryTime;
            if (failure != null) Toast(failure, ToastKind.Warning, rules.FailedTextTime);
            if (Cart.OtherSeat == CartSeat.None) Hud.Hint(rules.RetryHint, rules.RetryTime, HudAction.CallCart);
        }

        /// <summary>Straight back to the start of the stunt: in the driver's seat of the cart where it stood when the game began.</summary>
        void Retry()
        {
            if (AttemptLive) retryUntil = Time.time + rules.RetryTime;
            AttemptLive = stuntLive = false;
            HoldsThisStunt = 0;
            Hud.HideHint(rules.RetryHint);
            Cart.ReturnToStart();
            Ape.SitInCart();
            Cam.Yaw = Cart.transform.eulerAngles.y;
            Cam.Pitch = rules.RetryPitch;
            Cam.Snap();
        }

        /// <summary>Something audible happened here. It carries this many metres.</summary>
        public void Noise(Vector3 at, float reach)
        {
            if (!DecidesWorld) return;
            foreach (var p in Level.People) p.Hear(at, reach);
        }

        public void OnPersonKnocked()
        {
            if (!DecidesWorld) return;
            Knocked++;
            if (Knocked == rules.CouncilAfter) Toast(rules.CouncilText, ToastKind.Warning);
        }

        // ------------------------------------------------------------------ optional mission
        void CheckMission()
        {
            if (!MissionActive || !DecidesWorld) return;
            var d = Cart.transform.position - GoalPosition;
            d.y = 0f;
            bool parked = d.magnitude < rules.ParkingRadius && Mathf.Abs(Cart.Speed) < rules.ParkedSpeed;
            parkedFor = parked ? parkedFor + Time.deltaTime : 0f;
            if (parkedFor < rules.ParkedTime) return;
            FinishJob();
        }

        void FinishJob()
        {
            MissionActive = false;
            MissionDone = true;
            Hud.Objective(rules.FreePlayTitle, rules.FreePlayText);
            Hud.Banner(rules.JobDoneBanner, rules.JobDoneText);
            Audio.Play("fanfare", JobDoneVolume, 0f);
            JobFinished?.Invoke();
        }

        /// <summary>The R key: another try at the stunt during one and shortly after it, otherwise the cart comes to the orangutan.</summary>
        public void CallCart()
        {
            if (IsShared) AskForCart();
            else if (CanRetry) Retry();
            else BringCart();
        }

        void BringCart()
        {
            if (Ape.State == ApeState.Cart) { Cart.ResetNear(Cart.transform.position); return; }
            Cart.ResetNear(Ape.transform.position, rules.CallCartBehind);
            Audio.PlayAt("cart_sit", Cart.transform.position, 1f);
            Toast(rules.CartDeliveredText, ToastKind.Info, 2f);
        }

        // ------------------------------------------------------------------ shared menus
        public string Title => "Orangutan Sandbox";
        public void OnPauseChanged(bool paused) { }
        public bool OnBack() => false;
        public void ToggleMenu()
        {
            if (PutCameraAway()) return;
            if (Home == null || !Home.Page.TakeBack())
            {
                Menus.Back();
            }
        }
        public void ToggleDebug() => Menus.ToggleDebug();

        void ToggleBackpack()
        {
            Ape.LowerCamera();
            if (!IsHomeOpen && !IsWaiting && !Menus.IsDebugOpen) Menus.ToggleBackpack();
        }

        public IReadOnlyList<DebugCommand> DebugCommands => debug ??= MakeDebugCommands();

        List<DebugCommand> MakeDebugCommands()
        {
            var list = new List<DebugCommand>
            {
                new DebugCommand("Go to the cart", () => { BringCart(); Ape.Teleport(Cart.transform.position + new Vector3(0f, 1f, 2.5f)); Cam.Snap(); }),
                new DebugCommand("Go to the roofs", () => { Ape.Teleport(Level.Roofs); Cam.Snap(); }),
                new DebugCommand("Go to the treehouse", () => { Ape.Teleport(Level.Treehouse + Vector3.up); Cam.Snap(); }),
                new DebugCommand("Go to the marina yard", () => { Ape.Teleport(GoalPosition + new Vector3(-4f, 1f, 0f)); Cam.Snap(); }),
                new DebugCommand("Go to the next townsperson", VisitNext),
                new DebugCommand("Restart the valet job", () => { MissionActive = true; parkedFor = 0f; Hud.Objective(rules.JobTitle, rules.JobText); }),
                new DebugCommand("Playtest log on / off", PlaytestLog.Toggle),
            };
            foreach (var c in Level.Chains) list.Add(new DebugCommand("Reset " + c.Name + " chain", () => c.PutBack(this)));
            if (Day != null) DayDebug.Add(list, Day);
            if (Cosmetics != null) CosmeticDebug.Add(list, this);
            return list;
        }

        public string DebugTogglesTitle => "FEEDBACK   (click a name for the whole row)";
        public IReadOnlyList<DebugToggleRow> DebugToggles
        {
            get
            {
                var rows = new List<DebugToggleRow>(Feedback.Rows);
                if (Ape.TryGetComponent(out OrangutanPose pose) && pose.Clips != null) rows.Add(ClipChoice.Row(pose.Clips));
                return rows;
            }
        }

        /// <summary>Clip or calculated, for every orangutan in this window.</summary>
        public ClipChoice ClipChoice { get; } = new ClipChoice();

        string GrabStatus()
        {
            if (Ape.GrabCount == 0) return "\nGrab speed: none yet";
            var g = Ape.LastGrab;
            return "\nGrab speed " + g.Before.ToString("0.0") + " > " + g.After.ToString("0.0") + "   kept " + (g.Kept * 100f).ToString("0") + "%   on " + g.Hold +
                "\n  given back " + g.Returned.ToString("0.0") + "   arm gave " + (g.Stretch * 100f).ToString("0") + " cm   average " + (Ape.AverageKept * 100f).ToString("0") + "% of " + Ape.GrabCount;
        }


        public string DebugStatus() =>
            "State " + Ape.State + (Ape.Hold != null ? " on " + Ape.Hold.Name : "") + "\nTarget " + (Ape.CartTargeted ? "cart" : Ape.Target != null ? Ape.Target.Name : "none") +
            GrabStatus() + "\nSpeed " + Ape.Velocity.magnitude.ToString("0.0") + "   Cart " + Cart.Speed.ToString("0.0") + (Cart.Cruising ? " (rolling by itself)" : "") + "   Wheels down " + Cart.WheelsDown +
            "\nStunts " + StuntsDone + "   Best " + BestHolds + " holds, " + BestSeconds.ToString("0.0") + " s   Knocked over " + Knocked + "\nNearest person " + (Nearest(Ape.transform.position) is Townsperson near ? near.Describe() : "none, all indoors") + (Day != null ? DayDebug.Status(Day) : "");

        public Townsperson Nearest(Vector3 p)
        {
            Townsperson best = null;
            foreach (var t in Level.People)
                if (!t.IsAway && (best == null || (t.transform.position - p).sqrMagnitude < (best.transform.position - p).sqrMagnitude)) best = t;
            return best;
        }

        int visited = -1;
        void VisitNext()
        {
            int all = Level.People.Count;
            for (int i = 0; i < all; i++)
            {
                visited = (visited + 1) % all;
                if (!Level.People[visited].IsAway) break;
            }
            Ape.Teleport(Level.People[visited].transform.position + new Vector3(-7f, 0.4f, 0f));
            Cam.Yaw = 80f;
            Cam.Snap();
        }
    }
}
