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
        private BattleHudView view;
        private string[] buttonNames;
        private BattleHudPresenter presenter;

        public event Action RestartRequested;

        /// <summary>Called once by the component that puts the game together.</summary>
        public void Bind(Battle shownBattle, SpellBook spellBook, LookConfig lookConfig, int slot)
        {
            battle = shownBattle;
            spells = spellBook;
            look = lookConfig;
            ownSlot = slot;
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
                document.rootVisualElement, texts, warriorTexts, spells, look, Array.ConvertAll(battle.Mages, mage => mage.Class), ownSlot);
            view.ShowButtons(buttonNames);
            presenter = new BattleHudPresenter(battle, view, ownSlot);
            presenter.RestartRequested += OnRestartRequested;
        }

        private void Close()
        {
            if (presenter == null)
            {
                return;
            }
            presenter.RestartRequested -= OnRestartRequested;
            presenter.Dispose();
            view.Dispose();
            presenter = null;
            view = null;
        }

        private void OnRestartRequested() => RestartRequested?.Invoke();
    }
}
