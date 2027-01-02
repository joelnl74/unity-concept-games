using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages
{
    /// <summary>Knows the UXML and nothing about the fight: it shows view models and reports the button.</summary>
    public sealed class BattleHudView : IBattleHudView, IDisposable
    {
        private const string HiddenClass = "is-hidden";
        private const string AsideClass = "top--side";
        private const string LowClass = "top--low";
        private const string MiddleClass = "top--middle";
        private const string UnderBossClass = "top--under-boss";
        private const string OverClass = "hud--over";
        private const string PageClass = "hud--page";
        private const string DownClass = "mage--down";
        private const string ClosedClass = "key--closed";
        private const string FadedClass = "combo--faded";
        private const string DarkClass = "fade--dark";
        private const string SharedClass = "casting--shared";
        private const string SeeThroughClass = "casting--faded";
        private const string PartyFadedClass = "party--faded";
        private const string LowerComboClass = "combo--lower";
        private const string FilledClass = "slot--on";
        private const string PressedClass = "key--on";
        private const string ReadyClass = "teamup--ready";
        private const int PointOutButton = 7;
        private const long ComboMilliseconds = 1100;
        private const int ElementCount = 4;

        private readonly HudTexts texts;
        private readonly WarriorTexts warriorTexts;
        private readonly WarriorLook warriorLook;
        private readonly HeroClass[] classes;
        private readonly bool canChangeClass;
        private readonly SpellBook spells;
        private readonly LookConfig look;
        private readonly FoundSpells found;
        private readonly int ownSlot;
        private readonly VisualElement[] rows = new VisualElement[Battle.PartySize];
        private readonly VisualElement[] fills = new VisualElement[Battle.PartySize];
        private readonly Label[] names = new Label[Battle.PartySize];
        private readonly string[] shownNames = new string[Battle.PartySize];
        private bool isOnline;
        private string startButton;
        private readonly Label[] states = new Label[Battle.PartySize];
        private readonly VisualElement hud;
        private readonly VisualElement fade;
        private readonly VisualElement boss;
        private readonly VisualElement bossFill;
        private readonly Label title;
        private readonly Label subtitle;
        private readonly Label controls;
        private readonly VisualElement top;
        private readonly VisualElement casting;
        private readonly VisualElement party;
        private readonly VisualElement teamUp;
        private readonly VisualElement teamUpFill;
        private readonly Label teamUpText;
        private string teamUpButton;
        private TeamUpViewModel shownTeamUp;
        private readonly VisualElement boons;
        private readonly VisualElement boonsCards;
        private readonly Label boonsTitle;
        private readonly Label boonsSwap;
        private readonly Label[] boonKeys = new Label[BoonOffer.Choices];
        private readonly Label[] talentKeys = new Label[BoonOffer.Choices];
        private readonly Label[] boonTitles = new Label[BoonOffer.Choices];
        private readonly Label[] boonTexts = new Label[BoonOffer.Choices];
        private readonly VisualElement[] runes = new VisualElement[RecipeRules.LongestRecipe];
        private readonly VisualElement[] attuned = new VisualElement[Battle.PartySize];
        private readonly Label[] nextSpells = new Label[ElementCount];
        private readonly Label[] keys = new Label[ElementCount];
        private readonly Label spellName;
        private readonly VisualElement combo;
        private readonly Label comboTitle;
        private readonly Label comboCredits;
        private readonly VisualElement results;
        private readonly Label resultsTitle;
        private readonly Label resultsText;
        private readonly Button restart;
        private readonly IVisualElementScheduledItem comboFade;
        private string practiceHint;
        private string[] padNames;
        private bool hasClosedElements;
        private bool isNameComing;

        /// <param name="classes">One per slot.</param>
        public BattleHudView(
            VisualElement root, HudTexts texts, WarriorTexts warriorTexts, SpellBook spells, LookConfig look, HeroClass[] classes, int ownSlot, bool canChangeClass,
            FoundSpells found)
        {
            this.warriorTexts = warriorTexts;
            this.classes = classes;
            this.canChangeClass = canChangeClass;
            warriorLook = look.Warrior;
            this.texts = texts;
            this.spells = spells;
            this.look = look;
            this.found = found;
            this.ownSlot = ownSlot;
            hud = root.Q("hud");
            fade = root.Q("fade");
            boss = root.Q("boss");
            bossFill = root.Q("bossFill");
            root.Q<Label>("bossName").text = texts.BossName;
            title = root.Q<Label>("title");
            subtitle = root.Q<Label>("subtitle");
            controls = root.Q<Label>("controls");
            top = root.Q("top");
            casting = root.Q("casting");
            party = root.Q("party");
            boons = root.Q("boons");
            teamUp = root.Q("teamup");
            teamUpFill = root.Q("teamupFill");
            teamUpText = root.Q<Label>("teamupText");
            boonsCards = boons.Q(className: "boons__row");
            boonsTitle = root.Q<Label>("boonsTitle");
            boonsSwap = root.Q<Label>("boonsSwap");
            for (int i = 0; i < boonKeys.Length; i++)
            {
                VisualElement card = root.Q($"boon{i}");
                boonKeys[i] = card.Q<Label>("key");
                talentKeys[i] = root.Q($"talent{i}").Q<Label>("key");
                boonTitles[i] = card.Q<Label>("title");
                boonTexts[i] = card.Q<Label>("text");
            }
            for (int i = 0; i < runes.Length; i++)
            {
                runes[i] = root.Q($"rune{i}");
            }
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
            ShowButtons(null);
        }

        public event Action RestartRequested;

        public bool IsAnnouncing => isNameComing || !combo.ClassListContains(FadedClass);

        private bool IsWarrior => classes[ownSlot] == HeroClass.Warrior;

        public void Render(in BattleHudViewModel viewModel)
        {
            RenderTitle(viewModel);
            for (int i = 0; i < rows.Length; i++)
            {
                RenderRow(i, viewModel.Party[i]);
            }
            if (viewModel.Weapons.IsWarrior)
            {
                RenderWeapons(viewModel.Weapons);
            }
            else
            {
                RenderCasting(viewModel.Runes);
            }
            bool isFirstRun = !viewModel.Weapons.IsWarrior && viewModel.Runes.ClosedCount > 0;
            if (hasClosedElements != isFirstRun)
            {
                hasClosedElements = isFirstRun;
                ShowControls();
            }
            RenderBoons(viewModel.Boons);
            shownTeamUp = viewModel.TeamUp;
            RenderTeamUp();
        }

        /// <param name="names">In the order of PadButtons. Null for mouse and keyboard.</param>
        public void ShowButtons(string[] names)
        {
            bool isPad = names != null;
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i].text = isPad ? names[i] : texts.KeyOf((Element)i);
            }
            for (int i = 0; i < boonKeys.Length; i++)
            {
                boonKeys[i].text = keys[i].text;
                talentKeys[i].text = keys[i].text;
            }
            boonsSwap.text = string.Format(texts.BoonsSwap, keys[BoonOffer.Choices].text);
            string start = isPad ? names[names.Length - 1] : texts.RestartKey;
            padNames = names;
            ShowControls();
            startButton = start;
            teamUpButton = isPad ? names[PointOutButton] : texts.TeamUpKey;
            RenderTeamUp();
            ShowRestart();
            string oldHint = practiceHint;
            practiceHint = isPad ? string.Format(texts.PadPracticeHint, start) : texts.PracticeHint;
            if (subtitle.text == oldHint)
            {
                subtitle.text = practiceHint;
            }
        }

        private void ShowControls()
        {
            bool isPad = padNames != null;
            string plain = IsWarrior ? warriorTexts.Controls : hasClosedElements ? texts.FirstControls : texts.Controls;
            string pad = IsWarrior ? warriorTexts.PadControls : hasClosedElements ? texts.PadFirstControls : texts.PadControls;
            controls.text = (isPad ? string.Format(pad, padNames) : plain) +
                (canChangeClass ? "\n" + warriorTexts.ChangeOf(IsWarrior, isPad) : string.Empty);
        }

        /// <param name="playerNames">One per slot. Null alone; null in it for a mage that the computer plays.</param>
        public void ShowNames(string[] playerNames)
        {
            isOnline = playerNames != null;
            for (int i = 0; i < names.Length; i++)
            {
                shownNames[i] = i == ownSlot ? texts.OwnName : playerNames?[i] ?? texts.NameOf(i);
                names[i].text = shownNames[i];
            }
            ShowRestart();
        }

        public void Announce(in ComboViewModel announced)
        {
            comboTitle.text = string.Format(texts.ComboTitle, spells.NameOf(announced.Spell));
            comboCredits.text = string.Format(
                announced.Marks > 1 ? texts.ComboCreditsWithMarks : texts.ComboCredits,
                ColouredName(announced.SetterSlot), ColouredName(announced.FinisherSlot), announced.Marks);
            combo.RemoveFromClassList(FadedClass);
            comboFade.ExecuteLater(ComboMilliseconds);
        }

        public void AnnounceTeamUp(SpellKind spell)
        {
            comboTitle.text = string.Format(texts.ComboTitle, spells.NameOf(spell));
            comboCredits.text = texts.TeamUpCredits;
            // First you see the spell come down, then its name
            combo.AddToClassList(FadedClass);
            isNameComing = true;
            combo.schedule.Execute(() =>
            {
                isNameComing = false;
                combo.RemoveFromClassList(FadedClass);
            }).ExecuteLater(ComboMilliseconds / 2);
            comboFade.ExecuteLater(ComboMilliseconds * 2);
        }

        public void AnnounceElement(Element opened)
        {
            comboTitle.text = spells.NameOf(RecipeRules.Single(opened));
            comboCredits.text = string.Format(texts.ElementOpened, keys[(int)opened].text);
            combo.RemoveFromClassList(FadedClass);
            comboFade.ExecuteLater(ComboMilliseconds * 3);
        }

        public void AnnounceFound(SpellKind secret, int foundCount)
        {
            comboTitle.text = string.Format(texts.ComboTitle, spells.NameOf(secret));
            comboCredits.text = string.Format(HiddenRecipes.IsSecret(secret) ? texts.FoundSpell : texts.NewSpell, foundCount, FoundSpells.Total);
            combo.RemoveFromClassList(FadedClass);
            comboFade.ExecuteLater(ComboMilliseconds * 2);
        }

        public void ShowResults(bool isWon, in ResultsViewModel shown)
        {
            resultsTitle.text = isWon ? texts.WonTitle : texts.LostTitle;
            resultsText.text = string.Format(
                texts.Results, shown.FinishedByPlayer, shown.SetUpByPlayer, shown.BetweenAiMages, shown.Alone,
                shown.MissedMarks, shown.Casts, shown.Miscasts, shown.Seconds, shown.MostMarks);
            results.RemoveFromClassList(HiddenClass);
            hud.AddToClassList(OverClass);
        }

        /// <summary>A page over the whole screen is open: the panels of the fight would show beside it.</summary>
        public void CoverWithPage(bool isCovered) => hud.EnableInClassList(PageClass, isCovered);

        public void Dispose() => restart.clicked -= OnRestartClicked;

        private void RenderTeamUp()
        {
            teamUp.EnableInClassList(HiddenClass, !shownTeamUp.Exists);
            teamUp.EnableInClassList(ReadyClass, shownTeamUp.IsFull);
            teamUpFill.style.width = Length.Percent(shownTeamUp.FilledPercent);
            teamUpText.text = shownTeamUp.HasJoined ? texts.TeamUpJoined
                : shownTeamUp.IsOpen ? texts.TeamUpJoin
                : shownTeamUp.IsFull ? string.Format(texts.TeamUpReady, teamUpButton) : texts.TeamUpTitle;
        }

        private void ShowRestart() => restart.text = string.Format(isOnline ? texts.ToLobby : texts.Restart, startButton);

        private void PrepareParty(VisualElement root)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = root.Q($"mage{i}");
                fills[i] = rows[i].Q("fill");
                states[i] = rows[i].Q<Label>("state");
                attuned[i] = rows[i].Q("attuned");
                fills[i].style.unityBackgroundImageTintColor = look.OfPlayer(i);
                rows[i].Q("portrait").style.backgroundImage = new StyleBackground(
                    classes[i] == HeroClass.Warrior ? warriorLook.PortraitOf(i) : look.PortraitOf(i));
                names[i] = rows[i].Q<Label>("name");
                names[i].style.color = look.OfPlayer(i);
            }
        }

        private void PrepareElements(VisualElement root)
        {
            for (int i = 0; i < ElementCount; i++)
            {
                VisualElement key = root.Q($"key{i}");
                Show(key.Q("shape"), IsWarrior ? warriorLook.ShapeOf((WeaponKind)i) : look.ShapeOf((Element)i));
                nextSpells[i] = key.Q<Label>("next");
                keys[i] = key.Q<Label>("key");
            }
        }

        private void RenderRow(int slot, in MageRowViewModel mage)
        {
            fills[slot].style.width = Length.Percent(mage.IsDown ? mage.RevivedPercent : mage.HealthPercent);
            rows[slot].EnableInClassList(DownClass, mage.IsDown);
            states[slot].text = !mage.IsDown ? string.Empty : slot == ownSlot ? texts.OwnDownText : texts.FriendDownText;
            RenderRune(attuned[slot], mage.IsDown ? null : mage.Attuned);
        }

        private void RenderCasting(in RunesViewModel typed)
        {
            for (int i = 0; i < runes.Length; i++)
            {
                RenderRune(runes[i], i < typed.Count ? typed[i] : (Element?)null);
            }
            for (int i = 0; i < nextSpells.Length; i++)
            {
                bool isClosed = i >= FloorRun.ElementCount - typed.ClosedCount;
                nextSpells[i].parent.EnableInClassList(ClosedClass, isClosed);
                nextSpells[i].text = isClosed ? string.Empty : ShortNameOf(typed.After((Element)i));
            }
            LightUp(typed.Count, typed[0], typed[1], typed[2]);
            casting.EnableInClassList(SharedClass, typed.HasFriend);
            if (typed.HasFriend)
            {
                spellName.text = string.Format(texts.Foreseen, NameOf(typed.Foreseen), ColouredName(typed.FriendSlot));
                return;
            }
            spellName.text = typed.Count > 0 ? NameOf(typed.Spell) : string.Empty;
        }

        /// <summary>Two places for the weapons. The third one shows the magic that is in them.</summary>
        private void RenderWeapons(in WeaponsViewModel typed)
        {
            Show(runes[0], typed.Count > 0 ? warriorLook.ShapeOf(typed.First) : null);
            Show(runes[1], typed.Count > 1 ? warriorLook.ShapeOf(typed.Second) : null);
            RenderRune(runes[2], typed.Charge);
            for (int i = 0; i < nextSpells.Length; i++)
            {
                nextSpells[i].text = warriorTexts.NameOf((WeaponKind)i, typed.BeforeNext);
            }
            LightUp(typed.Count, (Element)(int)typed.First, (Element)(int)typed.Second, default);
            runes[runes.Length - 1].parent.EnableInClassList(FilledClass, typed.Charge.HasValue);
            spellName.text = typed.Count > 0 ? warriorTexts.NameOf(typed.Last, typed.Count > 1 ? typed.First : (WeaponKind?)null)
                : typed.Charge.HasValue ? warriorTexts.ChargeOf(typed.Charge.Value, typed.HitsLeft)
                : typed.HasLight ? warriorTexts.LightOf(typed.HitsLeft) : string.Empty;
        }

        /// <summary>Above a key there is less room.</summary>
        private string ShortNameOf(in SpellRecipe typed)
        {
            return NameOf(typed, texts.ChargedKey);
        }

        private string NameOf(in SpellRecipe typed) => NameOf(typed, texts.ChargedSpell);

        /// <summary>
        /// A spell has no name until you have made it once. A secret one does not even show that there is something
        /// to find: it looks like the strong spell of its two elements.
        /// </summary>
        private string NameOf(in SpellRecipe typed, string charged)
        {
            SpellRecipe recipe = HiddenRecipes.IsHidden(typed.Spell) && !found.Has(typed.Spell) ? HiddenRecipes.PlainOf(typed.Spell) : typed;
            if (!found.Has(recipe.Spell))
            {
                return texts.UnknownSpell;
            }
            string plain = spells.NameOf(recipe.Spell);
            return recipe.IsCharged ? string.Format(charged, plain) : plain;
        }

        public void FadeKeys(bool isFaded) => casting.EnableInClassList(SeeThroughClass, isFaded);

        public void FadeParty(bool isFaded) => party.EnableInClassList(PartyFadedClass, isFaded);

        private void RenderBoons(in BoonsViewModel viewModel)
        {
            bool isShown = viewModel.IsOpen || viewModel.IsWaiting;
            boons.EnableInClassList(HiddenClass, !isShown);
            boonsCards.EnableInClassList(HiddenClass, !viewModel.IsOpen);
            boonsSwap.EnableInClassList(HiddenClass, !viewModel.CanSwap);
            boonsTitle.text = !viewModel.IsWaiting
                ? texts.BoonsTitle
                : string.Format(viewModel.IsOpen ? texts.BoonsHurry : texts.BoonsWaiting, viewModel.SecondsLeft);
            if (isShown)
            {
                // It lies in the same place. The same keys choose now, and no fight begins before everybody has chosen
                casting.AddToClassList(HiddenClass);
            }
            if (!viewModel.IsOpen)
            {
                return;
            }
            for (int i = 0; i < boonTitles.Length; i++)
            {
                boonTitles[i].text = viewModel[i].title;
                boonTexts[i].text = viewModel[i].text;
            }
        }

        private void RenderTitle(in BattleHudViewModel viewModel)
        {
            bool isLearning = viewModel.Phase == BattlePhase.Practice || viewModel.Level.ShowsControls;
            controls.EnableInClassList(HiddenClass, !isLearning);
            bool isOnTheWay = viewModel.Phase == BattlePhase.Leaving || viewModel.Phase == BattlePhase.Travelling;
            bool isGathering = viewModel.Phase == BattlePhase.Exploring && viewModel.Level.AtStair > 0;
            bool isAwaited = viewModel.Phase == BattlePhase.Fighting && viewModel.Level.IsAwaitedInside;
            top.EnableInClassList(AsideClass, !isLearning && !isOnTheWay && !isGathering && !isAwaited);
            top.EnableInClassList(LowClass, isOnTheWay);
            top.EnableInClassList(MiddleClass, !isOnTheWay && (isLearning || isGathering || isAwaited));
            top.EnableInClassList(UnderBossClass, isAwaited);
            // The title hangs in the middle then
            combo.EnableInClassList(LowerComboClass, isLearning || isGathering || isAwaited);
            casting.EnableInClassList(HiddenClass, isOnTheWay);
            fade.EnableInClassList(DarkClass, viewModel.Phase == BattlePhase.Travelling);
            bool hasBoss = viewModel.Level.BossPercent > 0;
            boss.EnableInClassList(HiddenClass, !hasBoss);
            bossFill.style.width = Length.Percent(viewModel.Level.BossPercent);
            switch (viewModel.Phase)
            {
                case BattlePhase.Practice:
                    title.text = texts.PracticeTitle;
                    subtitle.text = practiceHint;
                    break;
                case BattlePhase.Exploring when isGathering:
                    title.text = texts.GatherTitle;
                    subtitle.text = string.Format(texts.GatherHint, viewModel.Level.AtStair, viewModel.Level.People, viewModel.Level.SecondsToGather);
                    break;
                case BattlePhase.Exploring:
                    title.text = viewModel.Level.Title;
                    subtitle.text = viewModel.Level.IsStairOpen ? texts.StairOpenHint : texts.ExploreHint;
                    break;
                case BattlePhase.Fighting when viewModel.Level.PeopleForDoors > 0:
                    title.text = texts.DoorsShuttingTitle;
                    subtitle.text = string.Format(
                        texts.DoorsShuttingHint, viewModel.Level.Inside, viewModel.Level.PeopleForDoors, viewModel.Level.SecondsToShut);
                    break;
                case BattlePhase.Fighting when viewModel.Level.Waves == 0 && !hasBoss:
                    title.text = viewModel.Level.Title;
                    subtitle.text = string.Format(texts.EnemiesLeft, viewModel.EnemiesLeft);
                    break;
                case BattlePhase.Travelling when viewModel.Level.Waves == 0:
                case BattlePhase.Won when viewModel.Level.Waves == 0:
                case BattlePhase.Lost when viewModel.Level.Waves == 0:
                    title.text = viewModel.Level.Title;
                    subtitle.text = string.Empty;
                    break;
                case BattlePhase.Resting:
                    title.text = viewModel.Level.Title;
                    subtitle.text = string.Format(texts.WaveTitle, viewModel.Wave + 1, viewModel.Level.Waves);
                    break;
                case BattlePhase.Leaving:
                case BattlePhase.Travelling:
                    bool isChoice = viewModel.Level.Exits > 1;
                    title.text = isChoice ? texts.ChooseTitle : texts.LeaveTitle;
                    subtitle.text = isChoice ? texts.ChooseHint : texts.LeaveHint;
                    break;
                case BattlePhase.Fighting when hasBoss:
                    title.text = viewModel.Level.IsInDanger ? texts.BossHint
                        : viewModel.Level.AreDoorsShut ? texts.DoorsShutTitle : viewModel.Level.Title;
                    subtitle.text = string.Format(texts.EnemiesLeft, viewModel.EnemiesLeft - 1);
                    break;
                default:
                    title.text = string.Format(texts.WaveTitle, viewModel.Wave, viewModel.Level.Waves);
                    subtitle.text = string.Format(texts.EnemiesLeft, viewModel.EnemiesLeft);
                    break;
            }
        }

        private void RenderRune(VisualElement rune, Element? element)
        {
            Show(rune, element.HasValue ? look.ShapeOf(element.Value) : null);
        }

        /// <summary>The frames of what you have typed light up.</summary>
        private void LightUp(int count, Element first, Element second, Element third)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var own = (Element)i;
                bool isTyped = (count > 0 && first == own) || (count > 1 && second == own) || (count > 2 && third == own);
                keys[i].parent.EnableInClassList(PressedClass, isTyped);
            }
            for (int i = 0; i < runes.Length; i++)
            {
                runes[i].parent.EnableInClassList(FilledClass, i < count);
            }
        }

        private static void Show(VisualElement place, Sprite picture)
        {
            place.style.backgroundImage = picture != null ? new StyleBackground(picture) : new StyleBackground(StyleKeyword.None);
        }

        private string ColouredName(int slot)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGB(look.OfPlayer(slot))}>{shownNames[slot]}</color>";
        }

        private void OnRestartClicked() => RestartRequested?.Invoke();
    }
}
