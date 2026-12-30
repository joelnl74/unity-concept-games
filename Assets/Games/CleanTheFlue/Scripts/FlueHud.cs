using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace CleanTheFlue
{
    /// <summary>What is on the screen while sweeping: money, sack, the job, the shop and the draught gauge.</summary>
    public sealed class FlueHud
    {
        private const float TextInterval = 0.1f, PunchSpeed = 4f, PunchSize = 0.18f, BlinkSpeed = 3f;
        private const string FullClass = "hud__sack--full";
        private static readonly Color GaugeCold = new Color(0.4f, 0.6f, 0.4f), GaugeHot = new Color(1f, 0.6f, 0.2f);

        private readonly GameBootstrap game;
        private readonly Label coins, sackText, sellText, progressText, sweepGoal, ringGoal, gaugeText;
        private readonly VisualElement sackFill, progressFill, gaugeFill, help, sellKey;
        private readonly Button sell;
        private readonly ShopCard[] cards;
        private float untilText, coinPunch;
        private int shownCoins;

        public FlueHud(VisualElement root, GameBootstrap game)
        {
            this.game = game;
            coins = root.Q<Label>("coins");
            sackText = root.Q<Label>("sackText");
            sellText = root.Q<Label>("sellText");
            progressText = root.Q<Label>("progressText");
            sweepGoal = root.Q<Label>("sweepGoal");
            ringGoal = root.Q<Label>("ringGoal");
            gaugeText = root.Q<Label>("gaugeText");
            sackFill = root.Q("sackFill");
            progressFill = root.Q("progressFill");
            gaugeFill = root.Q("gaugeFill");
            sellKey = root.Q("sellKey");
            help = root.Q("help");
            help.style.display = DisplayStyle.None;
            sell = root.Q<Button>("sell");
            sell.clicked += game.SellSoot;
            root.Q<Button>("openTalents").clicked += () => game.Talents.Toggle();
            cards = new ShopCard[game.Upgrades.Defs.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = new ShopCard(root.Q("card" + i), game, (UpgradeId)i);
            }
        }

        public void ToggleHelp() =>
            help.style.display = help.style.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;

        public void PunchCoins() => coinPunch = 1f;

        public void Tick()
        {
            var economy = game.Economy;
            CountCoins(economy.Coins);
            float gauge = game.Brush.GaugeReading;
            SetBar(sackFill, economy.SackAmount / economy.Capacity);
            SetBar(progressFill, game.Column.CleanFraction);
            SetBar(gaugeFill, gauge);
            gaugeFill.style.backgroundColor = Color.Lerp(GaugeCold, GaugeHot, gauge);
            sackFill.EnableInClassList(FullClass, economy.SackFull);
            sackFill.style.opacity = economy.SackFull ? 0.6f + 0.4f * Mathf.PingPong(Time.time * BlinkSpeed, 1f) : 1f;

            // texts make garbage, so not every frame
            untilText -= Time.unscaledDeltaTime;
            if (untilText <= 0f)
            {
                untilText = TextInterval;
                RefreshTexts(economy, gauge);
            }
        }

        private void CountCoins(int real)
        {
            if (shownCoins != real)
            {
                int step = Mathf.Max(1, Mathf.Abs(real - shownCoins) / 8);
                shownCoins += Mathf.Clamp(real - shownCoins, -step, step);
                coins.text = shownCoins.ToString("N0");
            }
            coinPunch = Mathf.MoveTowards(coinPunch, 0f, Time.deltaTime * PunchSpeed);
            coins.style.scale = Vector2.one * (1f + Mathf.Sin(coinPunch * Mathf.PI) * PunchSize);
        }

        private void RefreshTexts(Economy economy, float gauge)
        {
            sackText.text = Mathf.FloorToInt(economy.SackAmount) + " / " + Mathf.RoundToInt(economy.Capacity) + (economy.SackFull ? "  FULL" : "");
            sackText.EnableInClassList("cg-bad", economy.SackFull);
            bool canSell = economy.SackWorth > 0;
            sell.SetEnabled(canSell);
            sellText.text = canSell ? "Sell soot  +$" + economy.SackWorth : "Sack is empty";
            sellKey.visible = canSell;
            sellKey.style.position = canSell ? Position.Relative : Position.Absolute;

            float clean = game.Column.CleanFraction;
            progressText.text = "Flue " + Mathf.FloorToInt(clean * 100f) + "% clean";
            bool isSwept = clean >= GameBootstrap.CleanGoal;
            sweepGoal.text = (isSwept ? "[x] " : "[  ] ") + "Sweep the flue to " + Mathf.RoundToInt(GameBootstrap.CleanGoal * 100f) + "%";
            sweepGoal.EnableInClassList("cg-good", isSwept);

            bool isFound = game.Ring.Collected, isSeen = !isFound && game.Ring.Revealed;
            ringGoal.text = isFound ? "[x] Grandma's ring recovered" : isSeen ? "[  ] Something glints! Grab it" : "[  ] Find what's stuck in the flue";
            ringGoal.EnableInClassList("cg-good", isFound);
            ringGoal.EnableInClassList("cg-gold", isSeen);
            gaugeText.text = isFound ? "Draught gauge  -  flue is clear of obstructions"
                : gauge > 0.6f ? "Draught gauge  -  it's right here!"
                : gauge > 0.25f ? "Draught gauge  -  something's blocking nearby"
                : "Draught gauge  -  move the brush to search";

            foreach (var card in cards)
            {
                card.Refresh();
            }
        }

        private static void SetBar(VisualElement fill, float share) => fill.style.width = Length.Percent(Mathf.Clamp01(share) * 100f);
    }
}
