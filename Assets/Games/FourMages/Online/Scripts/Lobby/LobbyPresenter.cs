using System;
using UnityEngine;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Shows the party in the lobby and passes on what the player wants.</summary>
    public sealed class LobbyPresenter : IDisposable
    {
        private readonly PartyOnline party;
        private readonly ILobbyView view;
        private readonly LetterPickerPresenter letters;
        private readonly LobbyTexts texts;

        public LobbyPresenter(PartyOnline party, ILobbyView view, LetterPickerPresenter letters, LobbyTexts texts)
        {
            this.party = party;
            this.view = view;
            this.letters = letters;
            this.texts = texts;
            party.Changed += OnChanged;
            view.HostRequested += party.Host;
            view.JoinRequested += party.Join;
            view.NameEntered += OnNameEntered;
            view.HeroChosen += OnHeroChosen;
            view.StartRequested += party.BeginRun;
            view.LeaveRequested += party.Leave;
            view.AloneRequested += party.PlayAlone;
            view.BackRequested += ConceptRuntime.BackToHub;
            view.CopyRequested += OnCopyRequested;
            view.LettersRequested += letters.Open;
            letters.Closed += OnLettersClosed;
            view.ShowName(party.PlayerName);
            OnChanged();
        }

        public void Dispose()
        {
            party.Changed -= OnChanged;
            view.HostRequested -= party.Host;
            view.JoinRequested -= party.Join;
            view.NameEntered -= OnNameEntered;
            view.HeroChosen -= OnHeroChosen;
            view.StartRequested -= party.BeginRun;
            view.LeaveRequested -= party.Leave;
            view.AloneRequested -= party.PlayAlone;
            view.BackRequested -= ConceptRuntime.BackToHub;
            view.CopyRequested -= OnCopyRequested;
            view.LettersRequested -= letters.Open;
            letters.Closed -= OnLettersClosed;
        }

        private void OnChanged() => view.Render(LobbyViewModelMapper.Map(party, texts));

        private void OnNameEntered(string name) => party.Choose(name, party.Hero);

        private void OnHeroChosen(HeroClass hero) => party.Choose(party.PlayerName, hero);

        private void OnLettersClosed(LobbyField field, string text, bool isReady)
        {
            view.ShowPicked(field, text);
            if (field == LobbyField.Name)
            {
                OnNameEntered(text);
            }
            else if (isReady)
            {
                party.Join(text);
            }
        }

        private static void OnCopyRequested(string code) => GUIUtility.systemCopyBuffer = code;
    }
}
