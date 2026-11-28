using UnityEngine;

namespace CleanTheFlue
{
    public enum GamePhase { Title, Playing, Won }

    /// <summary>
    /// Entry point. Builds the whole game in code: house, soot, camera, lights, audio and UI.
    /// Lives on the "Game" object in Assets/Scenes/Main.unity; if you press Play in any other scene,
    /// it creates itself so the prototype always runs.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public const float CleanGoal = 0.95f;
        public static GameBootstrap Instance { get; private set; }

        public GamePhase Phase { get; private set; } = GamePhase.Title;
        public Upgrades Upgrades { get; private set; }
        public Economy Economy { get; private set; }
        public SootColumn Column { get; private set; }
        public LostRing Ring { get; private set; }
        public BrushController Brush { get; private set; }
        public CameraRig Rig { get; private set; }
        public AudioDirector Audio { get; private set; }
        public GameUI UI { get; private set; }
        public FireplaceFX FX { get; private set; }
        public AutoBrush Rotary { get; private set; }
        public SootSack Sack { get; private set; }
        public PlaytestLog Log { get; private set; }

        Material[] tierMats;
        float puffCooldown;
        int puffCounter;
        bool warnedFull;
        float sweptAt = -1f;
        float playStart;
        int milestone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Instance == null) new GameObject("Game").AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildGame();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildGame()
        {
            Application.targetFrameRate = 120;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.pixelLightCount = 8; // fire, candle, lantern, lamps all per-pixel

            // night mood: cool ambient and fog, warm practical lights inside
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.2f, 0.21f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.fogColor = new Color(0.12f, 0.12f, 0.22f);
            RenderSettings.skybox = null;

            Log = new PlaytestLog();
            Upgrades = new Upgrades();
            Economy = new Economy(Upgrades);

            Rig = Child<CameraRig>("CameraRig");
            Rig.Init();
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
            Make.PointLight("WorkLight", transform, new Vector3(0.5f, 6.5f, -1.5f), new Color(1f, 0.93f, 0.82f), 1.1f, 11f);

            var layout = HouseBuilder.Build(transform);

            tierMats = new[]
            {
                GameAssets.Lit(new Color(0.42f, 0.4f, 0.39f), "soot", 1, 1, 0.05f),
                GameAssets.Lit(new Color(0.26f, 0.25f, 0.25f), "soot", 1, 1, 0.08f),
                GameAssets.Lit(new Color(0.2f, 0.16f, 0.12f), "soot", 1, 1, 0.2f),
                GameAssets.Lit(new Color(0.1f, 0.07f, 0.05f), "soot", 1, 1, 0.65f),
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
                UI.Toast("Something glints in the soot... click it!", GameUI.GoldColour, 3.5f);
                Audio.Play("tick", 0.8f, 0f, 2f);
                Log.Event("ring_revealed", Pct());
            };

            Rotary = Child<AutoBrush>("AutoBrush");
            Rotary.Init(Column, Upgrades, layout.ChimneyTop);

            Brush = Child<BrushController>("Brush");
            Brush.Init(this, Rig.Cam);

            UI = Child<GameUI>("UI");
            UI.Init(this);

            Economy.BecameFull += () =>
            {
                Sack.IsFull = true;
                if (!warnedFull)
                {
                    UI.Toast("Your sack is full! Click it (or press E) to sell.", GameUI.BadColour, 3.5f);
                    warnedFull = true;
                }
                Audio.Play("sack_full", 0.7f);
                Log.Event("sack_full", Mathf.RoundToInt(Economy.Capacity).ToString());
            };
            Upgrades.Bought += id =>
            {
                Audio.Play("upgrade", 0.8f);
                UI.Toast(Upgrades.Def(id).Name + " - level " + Upgrades.Level(id) + "!", GameUI.GoodColour);
                Log.Event("upgrade", id + " L" + Upgrades.Level(id) + " at " + Pct());
                if (id == UpgradeId.Rotary && Upgrades.Level(id) == 1)
                {
                    Rotary.Enable();
                    UI.Toast("The rotary brush drops in from the chimney top!", GameUI.GoodColour, 3.5f);
                }
                if (id == UpgradeId.Sack) Sack.IsFull = Economy.SackFull;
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

        // ------------------------------------------------------------------ flow
        public void StartGame()
        {
            if (Phase != GamePhase.Title) return;
            Phase = GamePhase.Playing;
            playStart = Time.time;
            UI.ShowTitle(false);
            Rig.InputEnabled = true;
            Rig.FrameTo(5.0f, 9.5f); // dolly in on the chimney
            Audio.Play("click", 0.6f);
            UI.Toast("Hold the left mouse button on the soot to scrub it loose.", GameUI.GoldColour, 4.5f);
            Log.Event("start");
        }

        public void Restart()
        {
            Log.Event("restart", Pct());
            var fresh = new GameObject("Game");
            Instance = null;
            Destroy(gameObject);
            fresh.AddComponent<GameBootstrap>();
        }

        public void SellSoot()
        {
            if (Phase == GamePhase.Title) return;
            int coins = Economy.SellAll();
            if (coins <= 0)
            {
                UI.Toast("The sack is empty. Brush some soot first!");
                return;
            }
            Sack.IsFull = false;
            Sack.Punch();
            warnedFull = false;
            Audio.Play("coin", 0.8f, 0.05f);
            UI.Float(Sack.transform.position + Vector3.up * 1.2f, "+$" + coins, GameUI.GoldColour, 40);
            UI.PunchCoins();
            Log.Event("sell", coins + " coins");
        }

        public void BuyUpgrade(UpgradeId id)
        {
            if (Phase == GamePhase.Title) return;
            if (!Upgrades.TryBuy(id, Economy))
            {
                if (!Upgrades.IsMaxed(id)) UI.Toast("Not enough coins - sell more soot.", GameUI.BadColour, 1.6f);
                Audio.Play("click", 0.4f, 0f, 0.7f);
            }
        }

        public void CollectRing()
        {
            if (Ring == null || Ring.Collected || !Ring.Revealed) return;
            Ring.Collect(Rig.Cam.transform);
            Economy.Grant(LostRing.Reward);
            Audio.Play("treasure", 0.9f);
            UI.Float(Ring.WorldPos + Vector3.up * 0.3f, "Grandma's ring!  +$" + LostRing.Reward, GameUI.GoldColour, 38);
            UI.Toast("You found Grandma's lost ring!", GameUI.GoldColour, 4f);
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
            if (!kept && Random.value < 0.15f) UI.Float(pos, "spilled!", GameUI.BadColour, 24);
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
                    UI.Toast("Flue " + m * 25 + "% clean - the fire draws better!", GameUI.GoodColour);
                    Log.Event("milestone", m * 25 + "%");
                }
            }

            if (Phase == GamePhase.Playing && clean >= CleanGoal && sweptAt < 0f)
            {
                sweptAt = Time.time;
                if (!Ring.Collected) UI.Toast("Nearly clean - but the gauge says something is still stuck in there.", GameUI.GoldColour, 4f);
            }
            if (Phase == GamePhase.Playing && clean >= CleanGoal && Ring.Collected) Win();

            HandleKeys();
        }

        void HandleKeys()
        {
            if (Phase == GamePhase.Title && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))) StartGame();
            if (Phase == GamePhase.Title) return;
            if (Input.GetKeyDown(KeyCode.E)) SellSoot();
            for (int i = 0; i < 5; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) BuyUpgrade((UpgradeId)i);
            if (Input.GetKeyDown(KeyCode.M)) Audio.ToggleMusic();
            if (Input.GetKeyDown(KeyCode.F1)) UI.ToggleHelp();
            if (Input.GetKeyDown(KeyCode.R)) Restart();
            if (Input.GetKeyDown(KeyCode.F9))
            {
                Economy.Grant(500);
                UI.Toast("Playtest cheat: +500 coins", GameUI.GoldColour, 1.5f);
                Log.Event("cheat_coins");
            }
        }

        void Win()
        {
            Phase = GamePhase.Won;
            float secs = Time.time - playStart;
            Audio.Play("victory", 0.8f);
            Log.Event("win", Mathf.RoundToInt(secs) + "s, earned " + Economy.TotalEarned);
            string stats =
                "Time on the job:   " + Mathf.FloorToInt(secs / 60f) + "m " + Mathf.FloorToInt(secs % 60f) + "s\n" +
                "Coins earned:   $" + Economy.TotalEarned + "\n" +
                "Upgrades bought:   " + Upgrades.TotalBought + " of 15\n" +
                "Soot spilled from a full sack:   " + Mathf.RoundToInt(Economy.SpilledSoot) + "\n" +
                "Grandma's ring:   returned\n\n" +
                "Playtest log saved to:\n" + Log.FilePath;
            UI.ShowWin(true, stats);
        }
    }
}
