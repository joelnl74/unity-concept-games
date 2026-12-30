using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace CleanTheFlue.Rooftops
{
    /// <summary>What is on the screen while walking the roofs: money, chimneys, what the crosshair is on, gauge, soot line, build bar.</summary>
    public sealed class RoofHud
    {
        private const float TextInterval = 0.1f;
        private const string PieceOn = "build__piece--on";

        private sealed class ChimneyLine
        {
            public VisualElement Root;
            public Label Name, Finds, State, Machine;
        }

        private readonly RooftopsGame game;
        private readonly Label coins, sackText, tools, counts, subPrompt, lineEarned, lineBags, lineTrouble, lineParts;
        private readonly VisualElement sackFill, gaugeFill, gauge, line, crosshair, promptPlate, buildBar, buildHelp, keys, chute, downpipe;
        private readonly KeyHint prompt, rotate;
        private readonly ChimneyLine[] chimneys;
        private float untilText;

        public RoofHud(VisualElement root, RooftopsGame game)
        {
            this.game = game;
            coins = root.Q<Label>("coins");
            sackText = root.Q<Label>("sackText");
            sackFill = root.Q("sackFill");
            tools = root.Q<Label>("tools");
            counts = root.Q<Label>("counts");
            crosshair = root.Q("crosshair");
            promptPlate = root.Q("promptPlate");
            prompt = root.Q<KeyHint>("prompt");
            subPrompt = root.Q<Label>("subPrompt");
            gauge = root.Q("gauge");
            gaugeFill = root.Q("gaugeFill");
            line = root.Q("line");
            lineEarned = root.Q<Label>("lineEarned");
            lineBags = root.Q<Label>("lineBags");
            lineTrouble = root.Q<Label>("lineTrouble");
            lineParts = root.Q<Label>("lineParts");
            buildBar = root.Q("buildBar");
            buildHelp = root.Q("buildHelp");
            keys = root.Q("keys");
            chute = root.Q("chute");
            downpipe = root.Q("downpipe");
            rotate = root.Q<KeyHint>("rotateText");
            root.Q<Label>("chuteName").text = "Chute $" + SootLine.ChuteCost;
            root.Q<Label>("downpipeName").text = "Downpipe $" + SootLine.PipeCost;
            chimneys = new ChimneyLine[RoofGeo.Houses];
            for (int i = 0; i < chimneys.Length; i++)
            {
                var e = root.Q("chimney" + i).Q(className: "chimney");
                chimneys[i] = new ChimneyLine
                {
                    Root = e,
                    Name = e.Q<Label>("name"),
                    Finds = e.Q<Label>("finds"),
                    State = e.Q<Label>("state"),
                    Machine = e.Q<Label>("machine")
                };
            }
        }

        public void Tick()
        {
            var tool = game.Tool;
            var economy = game.Economy;
            SetBar(sackFill, economy.Sack / economy.Capacity);
            SetBar(gaugeFill, tool.GaugeLevel);

            bool hasPrompt = tool.Prompt != "" || tool.SubPrompt != "";
            Show(promptPlate, hasPrompt);
            if (hasPrompt)
            {
                prompt.Set(tool.PromptAction, tool.Prompt, ConceptServices.Input);
                subPrompt.text = tool.SubPrompt;
                Show(subPrompt, tool.SubPrompt != "");
                promptPlate.EnableInClassList("prompt--on", tool.Highlight);
            }
            crosshair.EnableInClassList("crosshair--on", tool.Highlight);

            Show(buildBar, tool.BuildMode);
            Show(buildHelp, tool.BuildMode);
            Show(keys, !tool.BuildMode);
            if (tool.BuildMode)
            {
                chute.EnableInClassList(PieceOn, tool.Selected == PieceKind.Chute);
                downpipe.EnableInClassList(PieceOn, tool.Selected == PieceKind.Downpipe);
                rotate.Text = tool.Dir == Flow.Down ? "Down-slope" : tool.Dir == Flow.Right ? "To the right" : "To the left";
            }

            // texts make garbage, so not every frame
            untilText -= Time.unscaledDeltaTime;
            if (untilText <= 0f)
            {
                untilText = TextInterval;
                RefreshTexts();
            }
        }

        private void RefreshTexts()
        {
            var economy = game.Economy;
            var upgrades = game.Upgrades;
            coins.text = "$" + economy.Coins;
            sackText.text = "Sack " + Mathf.FloorToInt(economy.Sack) + " / " + Mathf.RoundToInt(economy.Capacity) + "   ($" + economy.SackWorth + ")";
            sackText.EnableInClassList("cg-bad", economy.SackFull);
            sackFill.EnableInClassList("hud__sack--full", economy.SackFull);
            tools.text = "Rods " + upgrades.Value(RoofUpgrade.Rods).ToString("0.0") + " m   Brush " +
                         Mathf.RoundToInt(upgrades.Value(RoofUpgrade.Brush) * 100f) + " cm   x" + upgrades.Value(RoofUpgrade.Bristles).ToString("0.#");
            counts.text = "Machines " + game.MachinesInstalled + "/" + game.MachinesOwned + "   Finds " + game.FindsCollected + "/" + game.FindsTotal;
            Show(gauge, upgrades.Value(RoofUpgrade.Gauge) > 0f);
            for (int i = 0; i < chimneys.Length; i++)
            {
                RefreshChimney(chimneys[i], game.World.Chimneys[i]);
            }

            var soot = game.Line;
            Show(line, soot.Unlocked);
            if (soot.Unlocked)
            {
                lineEarned.text = "$" + soot.Earned;
                lineBags.text = soot.BagsShipped + " shipped, " + soot.InTransit + " on the way";
                bool hasTrouble = soot.BagsLost > 0 || soot.Jammed > 0;
                Show(lineTrouble, hasTrouble);
                lineTrouble.text = soot.BagsLost + " lost, " + soot.Jammed + " jammed";
                lineParts.text = soot.Chutes + " chutes, " + soot.Pipes + " pipes";
            }
        }

        private static void RefreshChimney(ChimneyLine shown, Chimney chimney)
        {
            shown.Name.text = chimney.Address;
            shown.Root.EnableInClassList("chimney--locked", !chimney.Unlocked);
            shown.Root.EnableInClassList("chimney--swept", chimney.Swept);
            shown.State.text = chimney.Unlocked ? Mathf.FloorToInt(chimney.CleanFraction * 100f) + "%" : "$" + chimney.ContractCost;
            shown.Finds.text = chimney.Unlocked ? chimney.Finds.Count - chimney.FindsLeft + "/" + chimney.Finds.Count : "locked";
            var machine = chimney.Machine;
            Show(shown.Machine, machine != null);
            if (machine != null)
            {
                shown.Machine.text = machine.Stalled ? "M full" : machine.Connected ? "M > line" : "M";
                shown.Machine.EnableInClassList("chimney__machine--full", machine.Stalled);
            }
        }

        private static void Show(VisualElement e, bool isShown) => e.style.display = isShown ? DisplayStyle.Flex : DisplayStyle.None;

        private static void SetBar(VisualElement fill, float share) => fill.style.width = Length.Percent(Mathf.Clamp01(share) * 100f);
    }
}
