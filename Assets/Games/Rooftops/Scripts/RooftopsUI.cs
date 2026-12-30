using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace CleanTheFlue.Rooftops
{
    /// <summary>All screens of Rooftops: HUD, upgrades, title and the end. Layout: Rooftops/UI/Rooftops.uxml.</summary>
    public class RooftopsUI : MonoBehaviour
    {
        private const int MostPopups = 24;
        private const float PopupSize = 30f;

        [SerializeField] private UIDocument document;
        [SerializeField, Tooltip("One upgrade in the shop.")] private VisualTreeAsset upgradeRow;
        [SerializeField, Tooltip("A text that rises from a place on the roofs.")] private VisualTreeAsset floatingText;

        private RooftopsGame game;
        private RoofHud hud;
        private RoofShop shop;
        private FloatingTexts popups;
        private MenuFocus title, win;
        private VisualElement hudRoot;
        private Label winStats;

        public bool ShopOpen => shop.IsOpen;
        public bool WinOpen => win.IsOpen;
        public bool TitleOpen => title.IsOpen;

        public void Init(RooftopsGame game)
        {
            this.game = game;
            var root = document.rootVisualElement;
            var back = ConceptServices.Ensure();
            hudRoot = root.Q("hud");
            hud = new RoofHud(hudRoot, game);
            shop = new RoofShop(root.Q("shop"), upgradeRow, game);
            popups = new FloatingTexts(root.Q("floats"), floatingText, MostPopups)
            {
                Life = 1.6f,
                Fade = 1f,
                RiseMetres = 0.6f,
                Farthest = 45f
            };

            title = new MenuFocus(root.Q("title"), back.PressBack);
            root.Q<Button>("start").clicked += game.StartGame;
            root.Q<Button>("titleHub").clicked += ConceptRuntime.BackToHub;

            win = new MenuFocus(root.Q("win"), back.PressBack);
            winStats = root.Q<Label>("winStats");
            root.Q<Button>("keep").clicked += game.CloseWin;
            root.Q<Button>("winHub").clicked += ConceptRuntime.BackToHub;
            ConceptServices.Input.Dress(root);
        }

        public void ToggleHud() => hudRoot.visible = !hudRoot.visible;

        public void SetShop(bool isOpen)
        {
            if (isOpen)
            {
                shop.Open();
            }
            else
            {
                shop.Close();
            }
        }

        public void ShowTitle(bool isShown)
        {
            hudRoot.style.display = isShown ? DisplayStyle.None : DisplayStyle.Flex;
            if (isShown)
            {
                title.Open();
            }
            else
            {
                title.Close();
            }
        }

        public void ShowWin(bool isShown, string stats = "")
        {
            if (isShown)
            {
                winStats.text = stats;
                win.Open();
            }
            else
            {
                win.Close();
            }
        }

        public void Popup(Vector3 world, string text, Color colour) => popups.Show(world, text, colour, PopupSize);

        private void Update()
        {
            hud.Tick();
            shop.Tick();
            popups.Tick(game.Player.Cam, Time.deltaTime);
        }
    }
}
