using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages.Online
{
    /// <summary>Puts the lobby together. Takes the party that is there already, when it comes back from the dungeon.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class LobbyViewController : MonoBehaviour
    {
        [SerializeField] private LobbyTexts texts;
        [SerializeField] private PartyOnline partyPrefab;

        private LobbyView view;
        private LobbyPresenter presenter;
        private LetterPickerView lettersView;
        private LetterPickerPresenter letters;

        private void OnEnable()
        {
            PartyOnline party = PartyOnline.Current != null ? PartyOnline.Current : Instantiate(partyPrefab);
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            view = new LobbyView(root, texts, PadButtons.IsSteamDeck);
            lettersView = new LetterPickerView(root, texts);
            letters = new LetterPickerPresenter(lettersView, texts);
            presenter = new LobbyPresenter(party, view, letters, texts);
        }

        // The shared menus made their event system by now
        private void Start() => PadMenu.Prepare();

        private void Update()
        {
            if (Gamepad.current != null)
            {
                view.KeepFocus();
            }
        }

        private void OnDisable()
        {
            presenter.Dispose();
            letters.Dispose();
            lettersView.Dispose();
            view.Dispose();
        }
    }
}
