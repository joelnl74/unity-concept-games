using System.Collections.Generic;
using ConceptGames;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    public enum RoofPhase { Title, Playing, Won }

    /// <summary>
    /// Entry point for Clean The Flue: Rooftops, a first-person spin-off. Lives on the "Game" object in Rooftops.unity
    /// and builds the world in code; the UI and the input are objects of the scene. Loop: sweep flues > haul soot to the hopper > upgrade > take bigger contracts >
    /// automate with rotary machines and a soot line of chutes and downpipes that ship bags to the merchant's cart.
    /// </summary>
    public partial class RooftopsGame : MonoBehaviour, IConceptGame
    {
        public const float SweptGoal = 0.9f;
        [AutoStaticsCleanup] public static RooftopsGame Instance { get; private set; }

        [SerializeField, Tooltip("The UI object below this one.")] RooftopsUI ui;
        [SerializeField, Tooltip("The Input object below this one.")] RooftopsInput input;

        public RoofPhase Phase { get; private set; } = RoofPhase.Title;
        public RoofUpgrades Upgrades { get; private set; }
        public RoofEconomy Economy { get; private set; }
        public RoofWorld World { get; private set; }
        public SootLine Line { get; private set; }
        public FirstPersonController Player { get; private set; }
        public PlayerTool Tool { get; private set; }
        public RooftopsUI UI => ui;
        public RoofFX FX { get; private set; }
        public AudioDirector Audio { get; private set; }

        public int MachinesOwned => Mathf.RoundToInt(Upgrades.Value(RoofUpgrade.Machines));
        public int MachinesInstalled { get { int n = 0; foreach (var c in World.Chimneys) if (c.Machine != null) n++; return n; } }
        public int MachinesFree => MachinesOwned - MachinesInstalled;
        public int FindsCollected { get; private set; }
        public int FindsTotal { get { int n = 0; foreach (var c in World.Chimneys) n += c.Finds.Count > 0 ? c.Finds.Count : 2; return n; } }

        public bool InputBlocked => ConceptRuntime.Paused || UI.ShopOpen || UI.WinOpen || UI.TitleOpen || ConceptServices.Debug.IsOpen;

        List<DebugCommand> debugCommands;
        float playStart, lostToastAt = -99f, fullToastAt = -99f;
        bool firstBagShipped;

        public string Title => "Clean The Flue: Rooftops";

        void Awake()
        {
            Instance = this;
            ConceptRuntime.Register(this);
            BuildGame();
        }

        void OnDestroy()
        {
            ConceptRuntime.Unregister(this);
            if (Instance == this) Instance = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public static void Toast(string text, ToastKind kind = ToastKind.Info, float seconds = 3f) =>
            ConceptServices.Toasts.Show(text, kind, seconds);

        static string Keys(string text) => ConceptServices.Input.Fill(text);

        T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void BuildGame()
        {
            Application.targetFrameRate = 120;
            QualitySettings.shadowDistance = 50f;
            QualitySettings.pixelLightCount = 8;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.27f, 0.4f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.15f, 0.2f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.06f, 0.06f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.018f;
            RenderSettings.fogColor = new Color(0.1f, 0.11f, 0.2f);
            var skyShader = Shader.Find("Skybox/Panoramic");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                sky.SetTexture("_MainTex", GameAssets.Tex("sky"));
                sky.SetFloat("_Exposure", 0.9f);
                RenderSettings.skybox = sky;
            }

            Upgrades = new RoofUpgrades();
            Economy = new RoofEconomy(Upgrades);

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.type = LightType.Directional;
            moon.color = new Color(0.62f, 0.68f, 0.95f);
            moon.intensity = 0.6f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(40f, 35f, 0f);

            World = Child<RoofWorld>("World");
            World.Build(Random.Range(0, 100000));
            foreach (var ch in World.Chimneys) ch.BlockBroken += OnBlockBroken;
            World.Chimneys[0].Unlock(World.TierMats);

            FX = Child<RoofFX>("FX");
            FX.Init();
            Audio = Child<AudioDirector>("Audio");
            Audio.Init();

            Line = Child<SootLine>("SootLine");
            Line.Init(World, Upgrades, Economy);
            Line.Sold += (coins, at) =>
            {
                UI.Popup(at, "+$" + coins, ConceptColours.Gold);
                float dist = Vector3.Distance(Player.transform.position, at);
                Audio.Play("coin", Mathf.Clamp01(0.5f - dist * 0.02f), 0.08f, 1.15f);
                FX.Puff(at + Vector3.up * 0.2f, 0.5f, 0.35f);
                if (!firstBagShipped)
                {
                    firstBagShipped = true;
                    Toast("First bag down the line and into the cart! The merchant pays on delivery.", ToastKind.Reward, 4f);
                }
            };
            Line.Lost += (at, why) =>
            {
                FX.Burst(at);
                UI.Popup(at, "LOST", ConceptColours.Bad);
                if (Time.time - lostToastAt > 6f) { Toast(why, ToastKind.Warning, 4f); lostToastAt = Time.time; }
            };

            Player = Child<FirstPersonController>("Player");
            Player.Init(World.SpawnPoint, World.SpawnYaw, input);
            Player.InputEnabled = false;

            Tool = Child<PlayerTool>("Tool");
            Tool.Init(this, Player.Cam, input);

            UI.Init(this);
            UI.ShowTitle(true);

            ConceptLook.Apply(Player.Cam, transform, new LookSettings
            {
                BloomIntensity = 1.2f, BloomThreshold = 0.95f, BloomScatter = 0.72f,
                BloomTint = new Color(1f, 0.85f, 0.7f),
                Exposure = 0.6f, Contrast = 12f, Saturation = 6f,
                Vignette = 0.28f, VignetteColor = new Color(0.02f, 0.02f, 0.06f),
                ShadowsTint = new Color(0.47f, 0.5f, 0.6f, 1f),
                HighlightsTint = new Color(0.62f, 0.56f, 0.48f, 1f),
            });

            Economy.BecameFull += () =>
            {
                Audio.Play("sack_full", 0.7f);
                if (Time.time - fullToastAt > 20f)
                {
                    Toast("Sack full! Sell it at the hopper on the scaffold.", ToastKind.Warning, 3.5f);
                    fullToastAt = Time.time;
                }
            };
            Upgrades.Bought += OnUpgradeBought;

            debugCommands = new List<DebugCommand>
            {
                new DebugCommand("+100 coins", () => Economy.Grant(100)),
                new DebugCommand("+5000 coins", () => Economy.Grant(5000)),
                new DebugCommand("Fill sack", () => Economy.AddSoot(Economy.Capacity)),
                new DebugCommand("Max all upgrades", () => Upgrades.MaxAll()),
                new DebugCommand("Unlock all chimneys", () => { foreach (var c in World.Chimneys) UnlockChimney(c); }),
                new DebugCommand("Teleport to roof", () => Player.Teleport(new Vector3(RoofGeo.HouseCentre(0) - 1.5f, 10.5f, -1.4f), 90f)),
                new DebugCommand("Install machine here (nearest)", DebugInstallNearest),
                new DebugCommand("Auto-route nearest line", () => Line.DebugAutoRoute(NearestChimney().Index)),
                new DebugCommand("Expose finds (nearest)", () => NearestChimney().ExposeFinds()),
                new DebugCommand("Sweep nearest to 89%", () => NearestChimney().BreakUntil(0.89f)),
                new DebugCommand("Win now", () => { foreach (var c in World.Chimneys) { UnlockChimney(c); c.BreakUntil(1f); } }),
                new DebugCommand("Toggle HUD", () => UI.ToggleHud()),
                new DebugCommand("Restart", ConceptRuntime.ReloadCurrentScene),
            };
        }

        // ------------------------------------------------------------------ flow
        public void StartGame()
        {
            if (Phase != RoofPhase.Title) return;
            Phase = RoofPhase.Playing;
            playStart = Time.time;
            UI.ShowTitle(false);
            Toast("Walk up the roof to No. 1, jump onto the stack and look down the flue.", ToastKind.Info, 6f);
        }

        public void CloseWin() => UI.ShowWin(false);

        void Update()
        {
            if (input.UpgradesPressed)
            {
                UI.SetShop(!UI.ShopOpen);
                if (UI.ShopOpen) Tool.ExitBuild();
            }

            bool play = !InputBlocked;
            input.Allow(play, Tool.BuildMode, Phase != RoofPhase.Title && !ConceptRuntime.Paused && !UI.WinOpen);
            Player.InputEnabled = play;
            Player.SpeedMult = Upgrades.Value(RoofUpgrade.Boots);
            Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !play && !input.IsGamepad;

            if (Player.transform.position.y < 5.5f) Slipped();

            foreach (var ch in World.Chimneys)
            {
                if (!ch.Unlocked || ch.Swept || ch.CleanFraction < SweptGoal) continue;
                ch.Swept = true;
                int bonus = 100 * (ch.Index + 1);
                Economy.Grant(bonus);
                if (ch.Smoke != null) ch.Smoke.gameObject.SetActive(true);
                Audio.Play("victory", 0.6f);
                Toast(ch.Address + " is swept! The fire's lit. Bonus +$" + bonus, ToastKind.Reward, 4.5f);
                CheckWin();
            }
        }

        void CheckWin()
        {
            if (Phase == RoofPhase.Won) return;
            foreach (var ch in World.Chimneys) if (!ch.Swept) return;
            Phase = RoofPhase.Won;
            Tool.ExitBuild();
            int mins = Mathf.FloorToInt((Time.time - playStart) / 60f);
            UI.ShowWin(true,
                "All six chimneys swept in " + mins + " min.\n\n" +
                "Coins earned: $" + Economy.TotalEarned + "\n" +
                "Finds dug up: " + FindsCollected + " / " + FindsTotal + "\n" +
                "Machines: " + MachinesOwned + "   Soot line: " + Line.BagsShipped + " bags shipped, " + Line.BagsLost + " lost\n" +
                "Upgrades bought: " + Upgrades.TotalBought + " / " + Upgrades.TotalLevels);
        }

        void Slipped()
        {
            float lost = Economy.Sack * 0.25f;
            Economy.LoseSoot(0.25f);
            Player.Teleport(World.SpawnPoint, World.SpawnYaw);
            Audio.Play("puff_2", 0.8f);
            Toast(lost > 1f ? "You slipped off the roof and spilled " + Mathf.RoundToInt(lost) + " soot." : "You slipped off the roof! Back to the scaffold.",
                ToastKind.Warning, 3f);
        }

        // ------------------------------------------------------------------ soot
        void OnBlockBroken(RoofSootBlock b, Vector3 pos, Chimney ch, RotaryMachine source)
        {
            if (source != null) source.Add(b.Value);
            else Economy.AddSoot(b.Value);
            var tint = ch.Unlocked ? World.TierMats[b.Tier].color * 0.5f : Color.black;
            tint.a = 1f;
            FX.Soot(pos, source != null ? 2 : 4, tint);
            if (Random.value < (source != null ? 0.1f : 0.35f)) FX.Puff(pos, 0.25f, 0.45f);
            if (source == null && Random.value < 0.3f) Audio.Play(Random.value < 0.5f ? "puff_1" : "puff_3", 0.25f, 0.1f);
        }

        public void SellSack()
        {
            int coins = Economy.SellAll();
            if (coins <= 0) return;
            Audio.Play("coin", 0.8f, 0.05f);
            UI.Popup(World.Hopper.position + Vector3.up * 0.8f, "+$" + coins, ConceptColours.Gold);
            FX.Puff(World.Hopper.position + Vector3.up * 0.6f, 0.5f, 0.5f);
        }

        public void TryBuyUpgrade(RoofUpgrade id)
        {
            if (!Upgrades.TryBuy(id, Economy)) Audio.Play("click", 0.4f, 0f, 0.7f);
        }

        void OnUpgradeBought(RoofUpgrade id)
        {
            Audio.Play("upgrade", 0.8f);
            int lv = Upgrades.Level(id);
            Toast(Upgrades.Def(id).Name + " - level " + lv, ToastKind.Unlock);
            if (id == RoofUpgrade.Machines && lv == 1)
                Toast(Keys("Machine ready: walk to a stack and press {Gameplay/Interact} to bolt it on."), ToastKind.Good, 4.5f);
            if (id == RoofUpgrade.Chute)
            {
                if (lv == 1) Toast(Keys("Soot line licence! Press {Gameplay/Build} to lay chutes from a machine's spout down to the gutter over the cart."), ToastKind.Good, 6f);
                if (lv == 2) Toast("Greased chutes: bags slide twice as fast.", ToastKind.Good, 4f);
                if (lv == 3)
                {
                    World.Carts[1].gameObject.SetActive(true);
                    Line.RefreshPipes();
                    if (Tool.BuildMode) Line.SetOverlay(true);
                    Toast("A second soot merchant parks outside No. 9. Shorter lines for the far chimneys!", ToastKind.Good, 5f);
                }
            }
        }

        public void TryBuyContract(Chimney ch)
        {
            if (ch.Unlocked) return;
            if (!Economy.Spend(ch.ContractCost))
            {
                Toast("The contract for " + ch.Address + " costs $" + ch.ContractCost + ".", ToastKind.Info);
                Audio.Play("click", 0.4f, 0f, 0.7f);
                return;
            }
            UnlockChimney(ch);
            Audio.Play("upgrade", 0.8f);
            Toast("Contract taken: " + ch.Address + ". Two things were lost down this flue...", ToastKind.Unlock, 4f);
        }

        void UnlockChimney(Chimney ch)
        {
            if (ch.Unlocked) return;
            ch.Unlock(World.TierMats);
            FX.Puff(ch.Centre + Vector3.up * 0.2f, 0.9f, 0.6f);
            if (Tool.BuildMode) Line.SetOverlay(true);
        }

        // ------------------------------------------------------------------ machines
        public void TryInstallMachine(Chimney ch)
        {
            if (ch.Machine != null || !ch.Unlocked || MachinesFree <= 0) return;
            var m = new GameObject("RotaryMachine_" + ch.Index).AddComponent<RotaryMachine>();
            m.transform.SetParent(ch.transform, false);
            m.Init(ch, Upgrades, Line);
            ch.Machine = m;
            Audio.Play("upgrade", 0.6f, 0f, 0.8f);
            Toast(Line.Unlocked
                    ? "Machine installed. Lay chutes from its spout (blue plate) down to the gutter over the cart."
                    : Keys("Machine installed. It digs into its bin; empty it with {Gameplay/Interact}, or buy the Soot line to ship bags."),
                ToastKind.Good, 5f);
        }

        public void EmptyMachine(RotaryMachine m)
        {
            float taken = m.Empty(Economy);
            if (taken <= 0f) { Toast("Your sack is full.", ToastKind.Warning); return; }
            Audio.Play("sack_full", 0.4f, 0f, 1.3f);
            UI.Popup(m.Chimney.Centre + Vector3.up * 0.6f, "+" + Mathf.RoundToInt(taken) + " soot", ConceptColours.Cream);
        }

        public void PickUpMachine(RotaryMachine m)
        {
            m.Chimney.Machine = null;
            Destroy(m.gameObject);
            Audio.Play("click", 0.6f, 0f, 0.8f);
            Toast("Machine packed up. Bolt it onto the next dirty stack.", ToastKind.Info);
        }

        public void CollectFind(FindItem f)
        {
            if (f.Collected) return;
            f.Collect(Player.Cam.transform);
            FindsCollected++;
            Economy.Grant(f.Value);
            Audio.Play("treasure", 0.8f);
            FX.Sparkle(f.transform.position, 14);
            Toast("Found: " + f.Title + " (+$" + f.Value + ")", ToastKind.Reward, 4f);
        }

        Chimney NearestChimney()
        {
            Chimney best = World.Chimneys[0];
            float bd = float.MaxValue;
            foreach (var c in World.Chimneys)
            {
                float d = Mathf.Abs(c.Centre.x - Player.transform.position.x);
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        void DebugInstallNearest()
        {
            var ch = NearestChimney();
            UnlockChimney(ch);
            if (MachinesFree <= 0) Upgrades.TryBuy(RoofUpgrade.Machines, Economy);
            if (MachinesFree <= 0) { Economy.Grant(2000); Upgrades.TryBuy(RoofUpgrade.Bristles, Economy); Upgrades.TryBuy(RoofUpgrade.Merchant, Economy); Upgrades.TryBuy(RoofUpgrade.Machines, Economy); }
            TryInstallMachine(ch);
        }

        // ------------------------------------------------------------------ IConceptGame
        public IReadOnlyList<DebugCommand> DebugCommands => debugCommands;

        public string DebugStatus()
        {
            if (World == null) return "";
            var near = NearestChimney();
            return
                "ROOFTOPS   phase: " + Phase + "   pos " + Player.transform.position.ToString("F1") + "\n" +
                "Nearest: " + near.Address + "  " + (near.CleanFraction * 100f).ToString("0.0") + "%  blocks " + near.Remaining + "/" + near.Total +
                (near.Machine != null ? "  machine bin " + Mathf.RoundToInt(near.Machine.Bin) : "") + "\n" +
                "Coins $" + Economy.Coins + "  earned $" + Economy.TotalEarned + "  sack " + Mathf.RoundToInt(Economy.Sack) + "/" + Mathf.RoundToInt(Economy.Capacity) + "\n" +
                "Line: " + Line.Chutes + " chutes " + Line.Pipes + " pipes  in transit " + Line.InTransit + "  shipped " + Line.BagsShipped + "  lost " + Line.BagsLost + "\n" +
                "Machines " + MachinesInstalled + "/" + MachinesOwned + "  finds " + FindsCollected + "/" + FindsTotal;
        }

        public void OnPauseChanged(bool paused) { if (paused) Tool.ExitBuild(); }

        public bool OnBack()
        {
            if (UI.ShopOpen) { UI.SetShop(false); return true; }
            if (Tool.BuildMode) { Tool.ExitBuild(); return true; }
            if (UI.WinOpen) { UI.ShowWin(false); return true; }
            return false;
        }
    }
}
