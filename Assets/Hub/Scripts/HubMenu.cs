using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames.Hub
{
    /// <summary>
    /// The main menu: a launcher for every concept game in <see cref="ConceptCatalog"/>.
    /// Pick a card on the left, read about it on the right, press Play. Layout: Hub/UI/Hub.uxml.
    /// </summary>
    public class HubMenu : MonoBehaviour
    {
        private const string SelectedClass = "hub-card--selected";

        [SerializeField] private UIDocument document;
        [SerializeField, Tooltip("One game in the list.")] private VisualTreeAsset cardTemplate;

        private readonly List<VisualElement> cards = new();
        private MenuFocus menu;
        private ConceptInput input;
        private ConceptInfo selected;
        private Label detailTitle, detailStatus, detailBody, detailControls;
        private VisualElement detailAccent;
        private Button play, settings, quit;

        private void Awake()
        {
            ConceptServices.Ensure();
            input = ConceptServices.Input;
            Time.timeScale = 1f;

            var camGo = new GameObject("HubCamera");
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);
            camGo.AddComponent<AudioListener>();

            var root = document.rootVisualElement;
            detailTitle = root.Q<Label>("detailTitle");
            detailStatus = root.Q<Label>("detailStatus");
            detailBody = root.Q<Label>("detailBody");
            detailControls = root.Q<Label>("detailControls");
            detailAccent = root.Q("detailAccent");
            play = root.Q<Button>("play");
            settings = root.Q<Button>("openSettings");
            quit = root.Q<Button>("quit");
            play.clicked += Play;
            settings.clicked += () => ConceptServices.Settings.Open(null);
            quit.clicked += ConceptRuntime.Quit;
            FillList(root.Q("cards"));

            menu = new MenuFocus(root.Q("hub"), () => { }, Next);
            menu.Moved += OnMoved;
            input.Dress(root);
            input.DeviceChanged += ShowControls;
            Select(ConceptCatalog.Games[0]);
            menu.Open(cards[0]);
        }

        private void OnDestroy()
        {
            input.DeviceChanged -= ShowControls;
        }

        private void FillList(VisualElement list)
        {
            foreach (var info in ConceptCatalog.Games)
            {
                var card = cardTemplate.Instantiate().Q("card");
                card.name = "Card_" + info.Id;
                card.userData = info;
                card.Q("accent").style.backgroundColor = info.Accent;
                card.Q<Label>("title").text = info.Title;
                card.Q<Label>("pitch").text = info.Pitch;
                var status = card.Q<Label>("status");
                status.text = info.Status;
                status.style.color = info.Accent;
                card.RegisterCallback<ClickEvent>(_ => Select(info));
                card.RegisterCallback<NavigationSubmitEvent>(_ =>
                {
                    Select(info);
                    Play();
                });
                list.Add(card);
                cards.Add(card);
            }
        }

        private void Play() => ConceptRuntime.LoadGame(selected);

        private void OnMoved(VisualElement item)
        {
            if (item.userData is ConceptInfo info)
            {
                Select(info);
            }
        }

        private void Select(ConceptInfo info)
        {
            selected = info;
            detailTitle.text = info.Title;
            detailStatus.text = info.Status.ToUpperInvariant();
            detailStatus.style.color = info.Accent;
            detailAccent.style.backgroundColor = info.Accent;
            detailBody.text = info.Description;
            ShowControls();
            foreach (var card in cards)
            {
                card.EnableInClassList(SelectedClass, card.userData == info);
            }
        }

        private void ShowControls() => detailControls.text = input.IsGamepad ? selected.PadControls : selected.Controls;

        /// <summary>Two columns and a row of buttons below them. Null is the plain order.</summary>
        private VisualElement Next(VisualElement from, NavigationMoveEvent.Direction direction)
        {
            int card = cards.IndexOf(from);
            var selectedCard = cards[ConceptCatalog.Games.IndexOf(selected)];
            switch (direction)
            {
                case NavigationMoveEvent.Direction.Up when card >= 0:
                    return card > 0 ? cards[card - 1] : settings;
                case NavigationMoveEvent.Direction.Down when card >= 0:
                    return card < cards.Count - 1 ? cards[card + 1] : settings;
                case NavigationMoveEvent.Direction.Up:
                    return from == play ? quit : from == quit ? play : cards[cards.Count - 1];
                case NavigationMoveEvent.Direction.Down:
                    return from == play ? quit : from == quit ? play : cards[0];
                case NavigationMoveEvent.Direction.Left or NavigationMoveEvent.Direction.Right:
                    return card >= 0 ? play : from == play ? selectedCard : from == settings ? quit : settings;
                default:
                    return null;
            }
        }
    }
}
