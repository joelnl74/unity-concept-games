using UnityEngine;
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

        private void OnEnable()
        {
            PartyOnline party = PartyOnline.Current != null ? PartyOnline.Current : Instantiate(partyPrefab);
            view = new LobbyView(GetComponent<UIDocument>().rootVisualElement, texts);
            presenter = new LobbyPresenter(party, view, texts);
        }

        private void OnDisable()
        {
            presenter.Dispose();
            view.Dispose();
        }
    }
}
