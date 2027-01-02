using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages
{
    /// <summary>The only MonoBehaviour of the HUD. It holds the references, and makes and clears the rest.</summary>
    public sealed class BattleHudViewController : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private HudTexts texts;
        [SerializeField] private WarriorTexts warriorTexts;

        private Battle battle;
        private SpellBook spells;
        private LookConfig look;
        private int ownSlot;
        private string[] names;
        private FoundSpells found;
        private BattleHudView view;
        private string[] buttonNames;
        private BattleHudPresenter presenter;
        private ProgressView progressView;
        private ProgressPresenter progress;
        private SpellsPageView spellsPage;

        public event Action RestartRequested;

        public event Action SpellsClosed;

        /// <summary>Null for a warrior, who has no spells to find.</summary>
        public string SpellsTitle => battle.Mages[ownSlot].Class == HeroClass.Warrior ? null : texts.SpellsTitle;

        /// <summary>Called once by the component that puts the game together.</summary>
        /// <param name="isTest">Then nothing that the player finds is kept.</param>
        public void Bind(Battle shownBattle, SpellBook spellBook, LookConfig lookConfig, int slot, string[] playerNames = null, bool isTest = false)
        {
            battle = shownBattle;
            spells = spellBook;
            look = lookConfig;
            ownSlot = slot;
            names = playerNames;
            found = new FoundSpells(!isTest);
            if (isActiveAndEnabled)
            {
                Open();
            }
        }

        /// <summary>The names on the controller, in the order of PadButtons. Null for mouse and keyboard.</summary>
        public void ShowButtons(string[] names)
        {
            buttonNames = names;
            view?.ShowButtons(names);
            spellsPage?.ShowBackButton(names?[PadButtons.Back]);
        }

        /// <summary>So that you can see what lies under the keys.</summary>
        public void FadeKeys(bool isFaded) => view?.FadeKeys(isFaded);

        /// <summary>The same for the list of the party.</summary>
        public void FadeParty(bool isFaded) => view?.FadeParty(isFaded);

        /// <param name="playerNames">One per slot, only online. Null in it: the computer plays that mage.</param>
        public void ShowNames(string[] playerNames)
        {
            names = playerNames;
            view?.ShowNames(names);
        }

        /// <summary>After a run: your level and what you can learn.</summary>
        public void ShowProgress(ProgressConfig config, ProgressSave save, HeroClass hero, int gained)
        {
            if (view == null)
            {
                return;
            }
            CloseProgress();
            progressView = new ProgressView(document.rootVisualElement);
            progress = new ProgressPresenter(progressView, config, save, hero, gained);
        }

        /// <summary>A button instead of a click on a card.</summary>
        public void ChooseTalent(int path) => progressView?.Choose(path);

        /// <summary>The page with what this player has found. Nothing on it changes while it is open.</summary>
        public void ShowSpells()
        {
            view?.CoverWithPage(true);
            spellsPage?.Render(SpellsPageViewModelMapper.Map(found));
        }

        public void HideSpells()
        {
            view?.CoverWithPage(false);
            spellsPage?.Hide();
        }

        private void CloseProgress()
        {
            progress?.Dispose();
            progressView?.Dispose();
            progress = null;
            progressView = null;
        }

        // UIDocument makes a new tree every time it is enabled, so the view is made anew as well
        private void OnEnable() => Open();

        private void OnDisable() => Close();

        private void Open()
        {
            Close();
            if (battle == null)
            {
                return;
            }
            view = new BattleHudView(
                document.rootVisualElement, texts, warriorTexts, spells, look, Array.ConvertAll(battle.Mages, mage => mage.Class), ownSlot,
                names == null, found);
            view.ShowButtons(buttonNames);
            view.ShowNames(names);
            presenter = new BattleHudPresenter(battle, view, ownSlot, found);
            presenter.RestartRequested += OnRestartRequested;
            spellsPage = new SpellsPageView(document.rootVisualElement, texts, spells, look);
            spellsPage.ShowBackButton(buttonNames?[PadButtons.Back]);
            spellsPage.BackRequested += OnSpellsBackRequested;
        }

        private void Close()
        {
            CloseProgress();
            if (presenter == null)
            {
                return;
            }
            presenter.RestartRequested -= OnRestartRequested;
            presenter.Dispose();
            view.Dispose();
            spellsPage.BackRequested -= OnSpellsBackRequested;
            spellsPage.Dispose();
            spellsPage = null;
            presenter = null;
            view = null;
        }

        private void OnRestartRequested() => RestartRequested?.Invoke();

        private void OnSpellsBackRequested() => SpellsClosed?.Invoke();
    }
}
