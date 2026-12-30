using System.Collections.Generic;
using ConceptGames;
using UnityEngine;

namespace CleanTheFlue
{
    public enum GamePhase { Title, Playing, Won }

    /// <summary>
    /// Entry point for Clean The Flue. Lives on the "Game" object in CleanTheFlue.unity and builds the world in
    /// code: house, soot, camera, lights and audio. The UI and the input are objects of the scene. Plugs into the hub's shared pause menu,
    /// settings, toasts and debug panel through <see cref="IConceptGame"/>.
    /// </summary>
    public class GameBootstrap : MonoBehaviour, IConceptGame
    {
        public const float CleanGoal = 0.95f;

        [SerializeField, Tooltip("The UI object below this one.")] GameUI ui;
        [SerializeField, Tooltip("The Input object below this one.")] FlueInput input;

        public GamePhase Phase { get; private set; } = GamePhase.Title;
        public Upgrades Upgrades { get; private set; }
        public Economy Economy { get; private set; }
        public SootColumn Column { get; private set; }
        public LostRing Ring { get; private set; }
        public BrushController Brush { get; private set; }
        public CameraRig Rig { get; private set; }
        public AudioDirector Audio { get; private set; }
        public GameUI UI => ui;
        public FireplaceFX FX { get; private set; }
        public AutoBrush Rotary { get; private set; }
        public SootSack Sack { get; private set; }
        public PlaytestLog Log { get; private set; }
        public TalentScreen Talents => ui.Talents;

        /// <summary>True when the player can't interact with the world (paused or a full-screen menu is up).</summary>
        public bool InputBlocked => ConceptRuntime.Paused || Talents.IsOpen || UI.WinOpen;

        Material[] tierMats;
        float puffCooldown;
        int puffCounter;
        bool warnedFull;
        float sweptAt = -1f;
        float playStart;
        int milestone;
        List<DebugCommand> debugCommands;

        public string Title => "Clean The Flue";

        void Awake()
        {
            ConceptRuntime.Register(this);
            BuildGame();
        }

        void OnDestroy()
        {
            ConceptRuntime.Unregister(this);
        }

        static void Toast(string text, ToastKind kind = ToastKind.Info, float seconds = 3f)
        {
            ConceptServices.Toasts.Show(text, kind, seconds);
        }

        static string Keys(string text) => ConceptServices.Input.Fill(text);

        void BuildGame()
        {
            Application.targetFrameRate = 120;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.pixelLightCount = 8; // fire, candle, lantern, lamps all per-pixel

            // night mood: cool ambient and fog, warm practical lights inside
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.27f, 0.27f, 0.34f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.fogColor = new Color(0.12f, 0.12f, 0.22f);
            RenderSettings.skybox = null;

            Log = new PlaytestLog();
            Upgrades = new Upgrades();
            Economy = new Economy(Upgrades);

            Rig = Child<CameraRig>("CameraRig");
            Rig.Init(input);
            Rig.InputEnabled = false;

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.68f, 0.95f);
            moon.intensity = 0.55f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.7f;
            moon.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            // soft key light from the viewer's side so black soot still reads
            Make.PointLight("WorkLight", transform, new Vector3(0.5f, 6.5f, -1.5f), new Color(1f, 0.93f, 0.82f), 1.6f, 13f);
            Make.PointLight("WorkLightLow", transform, new Vector3(-0.6f, 2.8f, -1.2f), new Color(1f, 0.88f, 0.75f), 1.1f, 9f);

            var layout = HouseBuilder.Build(transform);

            tierMats = new[]
            {
                // four hardness tiers that read apart at a glance: ash grey, charcoal, brown cake, glossy tar
                GameAssets.Lit(new Color(0.44f, 0.43f, 0.42f), "soot", 1, 1, 0.04f),
                GameAssets.Lit(new Color(0.27f, 0.26f, 0.26f), "soot", 1, 1, 0.08f),
                GameAssets.Lit(new Color(0.31f, 0.2f, 0.12f), "soot", 1, 1, 0.3f),
                GameAssets.Lit(new Color(0.1f, 0.07f, 0.05f), "soot", 1, 1, 0.85f),
            };
            Column = Child<SootColumn>("SootColumn");
            Column.Build(layout.FlueMin, layout.FlueCols, layout.FlueRows, layout.FlueDepth, layout.Cell, tierMats,
                Random.Range(0, 100000));
            Column.BlockBroken += OnBlockBroken;

            Audio = Child<AudioDirector>("Audio");
            Audio.Init();

            FX = Child<FireplaceFX>("FireplaceFX");
            FX.Init(layout);

            Sack = Child<SootSack>("SootSack");
            Sack.Init(layout.SackPos);

            Ring = Child<LostRing>("LostRing");
            Ring.Init(Column, FX);
            Ring.OnRevealed += () =>
            {
                Toast(Keys("Something glints in the soot... {Gameplay/Brush} to grab it!"), ToastKind.Reward, 4f);
                Audio.Play("tick", 0.8f, 0f, 2f);
                Log.Event("ring_revealed", Pct());
            };

            Rotary = Child<AutoBrush>("AutoBrush");
            Rotary.Init(Column, Upgrades, layout.ChimneyTop);

            Brush = Child<BrushController>("Brush");
            Brush.Init(this, Rig.Cam, input);

            UI.Init(this, input);

            // night look: cool shadows, warm highlights, glow on lamps, windows and the fire
            ConceptLook.Apply(Rig.Cam, transform, new LookSettings
            {
                BloomIntensity = 1.3f, BloomThreshold = 0.95f, BloomScatter = 0.72f,
                BloomTint = new Color(1f, 0.85f, 0.7f),
                Exposure = 0.55f, Contrast = 12f, Saturation = 6f,
                Vignette = 0.3f, VignetteColor = new Color(0.02f, 0.02f, 0.06f),
                ShadowsTint = new Color(0.47f, 0.5f, 0.58f, 1f),
                HighlightsTint = new Color(0.62f, 0.56f, 0.48f, 1f),
            });
            // the camera keeps the highest remaining soot in view unless the player moves it
            Rig.FollowHeight = () => Column.TopSootHeight();

            Economy.BecameFull += () =>
            {
                Sack.IsFull = true;
                if (!warnedFull)
                {
                    Toast(Keys("Your sack is full! {Shortcuts/Sell} to sell it."), ToastKind.Warning, 3.5f);
                    warnedFull = true;
                }
                Audio.Play("sack_full", 0.7f);
                Log.Event("sack_full", Mathf.RoundToInt(Economy.Capacity).ToString());
            };
            Upgrades.Bought += id =>
            {
                Audio.Play("upgrade", 0.8f);
                Toast(Upgrades.Def(id).Name + " - level " + Upgrades.Level(id), ToastKind.Unlock);
                Log.Event("upgrade", id + " L" + Upgrades.Level(id) + " at " + Pct());
                if (id == UpgradeId.Rotary && Upgrades.Level(id) == 1)
                {
                    Rotary.Enable();
                    Toast("The rotary brush drops in from the chimney top!", ToastKind.Good, 3.5f);
                }
                if (id == UpgradeId.Sack) Sack.IsFull = Economy.SackFull;
            };

            debugCommands = new List<DebugCommand>
            {
                new DebugCommand("+100 coins", () => Economy.Grant(100)),
                new DebugCommand("+1000 coins", () => Economy.Grant(1000)),
                new DebugCommand("Fill sack", () => Economy.AddSoot(Economy.Capacity)),
                new DebugCommand("Sell sack", SellSoot),
                new DebugCommand("Max all upgrades", () => Upgrades.MaxAll()),
                new DebugCommand("Reveal ring", () => Column.ClearInFrontOf(Column.HiddenSlot)),
                new DebugCommand("Clean 25% more", () => Column.BreakRandom(Mathf.RoundToInt(Column.Total * 0.25f))),
                new DebugCommand("Clean to 94%", () => Column.BreakUntil(0.94f)),
                new DebugCommand("Win now", () => { Column.BreakUntil(CleanGoal); if (!Ring.Collected) { Column.ClearInFrontOf(Column.HiddenSlot); } }),
                new DebugCommand("Toggle HUD", () => UI.ToggleHud()),
                new DebugCommand("Skip intro", StartGame),
                new DebugCommand("Restart", ConceptRuntime.ReloadCurrentScene),
            };

            Log.Event("session_start", Application.version);
        }

        T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        string Pct() => Mathf.FloorToInt(Column.CleanFraction * 100f) + "% clean";

        // ------------------------------------------------------------------ IConceptGame
        public IReadOnlyList<DebugCommand> DebugCommands => debugCommands;

        public string DebugStatus()
        {
            if (Column == null) return "";
            float secs = Phase == GamePhase.Title ? 0f : Time.time - playStart;
            return
                "CLEAN THE FLUE   phase: " + Phase + "\n" +
                "Clean: " + (Column.CleanFraction * 100f).ToString("0.0") + "%   blocks left: " + Column.Remaining + "/" + Column.Total + "\n" +
                "Coins: " + Economy.Coins + "   earned: " + Economy.TotalEarned + "\n" +
                "Sack: " + Mathf.FloorToInt(Economy.SackAmount) + "/" + Mathf.RoundToInt(Economy.Capacity) +
                "   spilled: " + Mathf.RoundToInt(Economy.SpilledSoot) + "\n" +
                "Upgrades: brush " + Upgrades.Level(UpgradeId.Brush) + "  bristles " + Upgrades.Level(UpgradeId.Bristles) +
                "  sack " + Upgrades.Level(UpgradeId.Sack) + "  merchant " + Upgrades.Level(UpgradeId.Merchant) +
                "  rotary " + Upgrades.Level(UpgradeId.Rotary) + "\n" +
                "Ring: " + (Ring.Collected ? "found" : Ring.Revealed ? "revealed" : "hidden") +
                "   gauge " + (Brush != null ? Brush.GaugeReading.ToString("0.00") : "-") + "\n" +
                "Time on job: " + Mathf.FloorToInt(secs) + "s";
        }

        public void OnPauseChanged(bool paused)
        {
            if (paused) Audio.SetBrush(0f, 1f);
        }

        public bool OnBack()
        {
            if (Talents.IsOpen)
            {
                Talents.Close();
                return true;
            }
            if (UI.WinOpen)
            {
                UI.HideWin();
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ flow
        public void StartGame()
        {
            if (Phase != GamePhase.Title) return;
            Phase = GamePhase.Playing;
            playStart = Time.time;
            UI.ShowTitle(false);
            Rig.InputEnabled = true;
            Rig.FrameTo(Column.TopSootHeight() - 1.0f, 6.5f); // dolly in on the top of the soot
            Audio.Play("click", 0.6f);
            Toast(Keys("Hold {Gameplay/Brush} on the soot to scrub it loose."), ToastKind.Info, 4.5f);
            Log.Event("start");
        }

        public void Restart()
        {
            Log.Event("restart", Pct());
            ConceptRuntime.ReloadCurrentScene();
        }

        public void SellSoot()
        {
            if (Phase == GamePhase.Title) return;
            int coins = Economy.SellAll();
            if (coins <= 0)
            {
                Toast("The sack is empty. Brush some soot first!", ToastKind.Info, 2f);
                return;
            }
            Sack.IsFull = false;
            Sack.Punch();
            warnedFull = false;
            Audio.Play("coin", 0.8f, 0.05f);
            UI.Float(Sack.transform.position + Vector3.up * 1.2f, "+$" + coins, ConceptColours.Gold, 40);
            UI.PunchCoins();
            Log.Event("sell", coins + " coins");
        }

        public void BuyUpgrade(UpgradeId id)
        {
            if (Phase == GamePhase.Title) return;
            if (Upgrades.TryBuy(id, Economy)) return;
            if (Upgrades.IsMaxed(id)) Toast(Upgrades.Def(id).Name + " is maxed out.", ToastKind.Info, 1.6f);
            else if (Upgrades.IsLocked(id)) Toast(Upgrades.MissingText(id, Upgrades.Level(id) + 1) + ".", ToastKind.Warning, 2.2f);
            else Toast("Not enough coins - sell more soot.", ToastKind.Warning, 1.6f);
            Audio.Play("click", 0.4f, 0f, 0.7f);
        }

        public void CollectRing()
        {
            if (Ring == null || Ring.Collected || !Ring.Revealed) return;
            Ring.Collect(Rig.Cam.transform);
            Economy.Grant(LostRing.Reward);
            Audio.Play("treasure", 0.9f);
            UI.Float(Ring.WorldPos + Vector3.up * 0.3f, "Grandma's ring!  +$" + LostRing.Reward, ConceptColours.Gold, 38);
            Toast("You found Grandma's lost ring!  +$" + LostRing.Reward, ToastKind.Reward, 4f);
            UI.PunchCoins();
            Rig.Shake(0.6f);
            Log.Event("ring_found", Pct());
        }

        void OnBlockBroken(SootBlock block, Vector3 pos)
        {
            bool kept = Economy.AddSoot(block.Value);
            var tint = tierMats[(int)block.Tier].color;
            FX.EmitSoot(pos, kept ? 5 : 3, tint * 0.8f);

            // rate-limited puff sounds so mass-breaking stays pleasant
            puffCounter++;
            if (puffCooldown <= 0f)
            {
                Audio.Play("puff_" + Random.Range(1, 4), Mathf.Clamp(0.25f + puffCounter * 0.05f, 0.25f, 0.6f), 0.15f,
                    block.Tier == SootTier.Tar ? 0.75f : 1f);
                puffCooldown = 0.07f;
                puffCounter = 0;
            }
            if (!kept && Random.value < 0.15f) UI.Float(pos, "spilled!", ConceptColours.Bad, 24);
        }

        // ------------------------------------------------------------------ per frame
        void Update()
        {
            puffCooldown -= Time.deltaTime;
            if (Column == null) return;

            float clean = Column.CleanFraction;
            FX.SetClean(clean);
            float fill = Economy.Capacity > 0 ? Economy.SackAmount / Economy.Capacity : 0f;
            FX.SetPile(fill);
            Sack.SetFill(fill);

            // milestones every 25%
            int m = Mathf.FloorToInt(clean * 4f);
            if (m > milestone && Phase == GamePhase.Playing)
            {
                milestone = m;
                if (m < 4)
                {
                    Toast("Flue " + m * 25 + "% clean - the fire draws better!", ToastKind.Good);
                    Log.Event("milestone", m * 25 + "%");
                }
            }

            if (Phase == GamePhase.Playing && clean >= CleanGoal && sweptAt < 0f)
            {
                sweptAt = Time.time;
                if (!Ring.Collected) Toast("Nearly clean - but the gauge says something is still stuck in there.", ToastKind.Reward, 4f);
            }
            if (Phase == GamePhase.Playing && clean >= CleanGoal && Ring.Collected) Win();

            HandleKeys();
        }

        void HandleKeys()
        {
            bool started = Phase != GamePhase.Title;
            input.Allow(started && !InputBlocked, started && !ConceptRuntime.Paused && !UI.WinOpen);
            if (input.TalentsPressed) Talents.Toggle();
            if (input.SellPressed) SellSoot();
            int buy = input.BuyPressed;
            if (buy >= 0) BuyUpgrade((UpgradeId)buy);
            if (input.MusicPressed) Audio.ToggleMusic();
            if (input.HelpPressed) UI.ToggleHelp();
        }

        void Win()
        {
            Phase = GamePhase.Won;
            Talents.Close();
            float secs = Time.time - playStart;
            Audio.Play("victory", 0.8f);
            Log.Event("win", Mathf.RoundToInt(secs) + "s, earned " + Economy.TotalEarned);
            string stats =
                "Time on the job:   " + Mathf.FloorToInt(secs / 60f) + "m " + Mathf.FloorToInt(secs % 60f) + "s\n" +
                "Coins earned:   $" + Economy.TotalEarned + "\n" +
                "Upgrades bought:   " + Upgrades.TotalBought + " of 15\n" +
                "Soot spilled from a full sack:   " + Mathf.RoundToInt(Economy.SpilledSoot) + "\n" +
                "Grandma's ring:   returned";
            UI.ShowWin(stats, "Playtest log saved to:\n" + Log.FilePath);
        }
    }
}
