using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages
{
    /// <summary>Knows the UXML and nothing about the fight: it shows view models and reports the button.</summary>
    public sealed class BattleHudView : IBattleHudView, IDisposable
    {
        private const string HiddenClass = "is-hidden";
        private const string DownClass = "mage--down";
        private const string FadedClass = "combo--faded";
        private const long ComboMilliseconds = 1600;

        private readonly HudTexts texts;
        private readonly SpellBook spells;
        private readonly LookConfig look;
        private readonly int waveCount;
        private readonly VisualElement[] rows = new VisualElement[Battle.PartySize];
        private readonly VisualElement[] fills = new VisualElement[Battle.PartySize];
        private readonly Label[] states = new Label[Battle.PartySize];
        private readonly Label title;
        private readonly Label subtitle;
        private readonly Label controls;
        private readonly VisualElement firstRune;
        private readonly VisualElement secondRune;
        private readonly Label spellName;
        private readonly VisualElement combo;
        private readonly Label comboTitle;
        private readonly Label comboCredits;
        private readonly VisualElement results;
        private readonly Label resultsTitle;
        private readonly Label resultsText;
        private readonly Button restart;
        private readonly IVisualElementScheduledItem comboFade;

        public BattleHudView(VisualElement root, HudTexts texts, SpellBook spells, LookConfig look, int waveCount)
        {
            this.texts = texts;
            this.spells = spells;
            this.look = look;
            this.waveCount = waveCount;
            title = root.Q<Label>("title");
            subtitle = root.Q<Label>("subtitle");
            controls = root.Q<Label>("controls");
            controls.text = texts.Controls;
            firstRune = root.Q("firstRune");
            secondRune = root.Q("secondRune");
            spellName = root.Q<Label>("spellName");
            combo = root.Q("combo");
            comboTitle = root.Q<Label>("comboTitle");
            comboCredits = root.Q<Label>("comboCredits");
            results = root.Q("results");
            resultsTitle = root.Q<Label>("resultsTitle");
            resultsText = root.Q<Label>("resultsText");
            restart = root.Q<Button>("restart");
            restart.clicked += OnRestartClicked;
            comboFade = combo.schedule.Execute(() => combo.AddToClassList(FadedClass));
            comboFade.Pause();
            PrepareParty(root);
            PrepareElements(root);
        }

        public event Action RestartRequested;

        public void Render(in BattleHudViewModel viewModel)
        {
            RenderTitle(viewModel);
            for (int i = 0; i < rows.Length; i++)
            {
                MageRowViewModel mage = viewModel.Party[i];
                fills[i].style.width = Length.Percent(mage.HealthPercent);
                rows[i].EnableInClassList(DownClass, mage.IsDown);
                states[i].text = mage.IsDown ? texts.DownText : string.Empty;
            }
            RenderRune(firstRune, viewModel.Runes.Count > 0, viewModel.Runes.First);
            RenderRune(secondRune, viewModel.Runes.Count > 1, viewModel.Runes.Second);
            spellName.text = viewModel.Runes.Count > 0 ? spells.NameOf(viewModel.Runes.Spell) : string.Empty;
        }

        public void Announce(in ComboViewModel announced)
        {
            comboTitle.text = string.Format(texts.ComboTitle, spells.NameOf(announced.Spell));
            comboCredits.text = string.Format(
                texts.ComboCredits, ColouredName(announced.SetterSlot), ColouredName(announced.FinisherSlot));
            combo.RemoveFromClassList(FadedClass);
            comboFade.ExecuteLater(ComboMilliseconds);
        }

        public void ShowResults(bool isWon, in ResultsViewModel shown)
        {
            resultsTitle.text = isWon ? texts.WonTitle : texts.LostTitle;
            resultsText.text = string.Format(
                texts.Results, shown.FinishedByPlayer, shown.SetUpByPlayer, shown.BetweenAiMages, shown.Alone,
                shown.MissedMarks, shown.Casts, shown.Miscasts, shown.Seconds);
            results.RemoveFromClassList(HiddenClass);
        }

        public void Dispose() => restart.clicked -= OnRestartClicked;

        private void PrepareParty(VisualElement root)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = root.Q($"mage{i}");
                fills[i] = rows[i].Q("fill");
                states[i] = rows[i].Q<Label>("state");
                fills[i].style.unityBackgroundImageTintColor = look.OfPlayer(i);
                rows[i].Q("portrait").style.backgroundImage = new StyleBackground(look.PortraitOf(i));
                Label mageName = rows[i].Q<Label>("name");
                mageName.text = texts.NameOf(i);
                mageName.style.color = look.OfPlayer(i);
            }
        }

        private void PrepareElements(VisualElement root)
        {
            for (int i = 0; i < 4; i++)
            {
                VisualElement key = root.Q($"key{i}").Q("shape");
                RenderRune(key, true, (Element)i);
            }
            foreach (VisualElement recipe in root.Query(className: "recipe").ToList())
            {
                // The name of a recipe in the UXML is the name of its spell
                var spell = (SpellKind)Enum.Parse(typeof(SpellKind), recipe.name);
                (Element first, Element second) = RecipeRules.Parts(spell);
                RenderRune(recipe.Q("first"), true, first);
                RenderRune(recipe.Q("second"), true, second);
                recipe.Q<Label>("label").text = spells.NameOf(spell);
            }
        }

        private void RenderTitle(in BattleHudViewModel viewModel)
        {
            controls.EnableInClassList(HiddenClass, viewModel.Phase != BattlePhase.Practice);
            switch (viewModel.Phase)
            {
                case BattlePhase.Practice:
                    title.text = texts.PracticeTitle;
                    subtitle.text = texts.PracticeHint;
                    break;
                case BattlePhase.Resting:
                    title.text = texts.RestTitle;
                    subtitle.text = string.Format(texts.WaveTitle, viewModel.Wave + 1, waveCount);
                    break;
                default:
                    title.text = string.Format(texts.WaveTitle, viewModel.Wave, waveCount);
                    subtitle.text = string.Format(texts.EnemiesLeft, viewModel.EnemiesLeft);
                    break;
            }
        }

        private void RenderRune(VisualElement rune, bool isTyped, Element element)
        {
            rune.style.backgroundImage = isTyped ? new StyleBackground(look.ShapeOf(element)) : new StyleBackground(StyleKeyword.None);
        }

        private string ColouredName(int slot)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGB(look.OfPlayer(slot))}>{texts.NameOf(slot)}</color>";
        }

        private void OnRestartClicked() => RestartRequested?.Invoke();
    }
}
