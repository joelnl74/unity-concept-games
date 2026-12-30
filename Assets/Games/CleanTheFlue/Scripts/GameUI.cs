using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;

namespace CleanTheFlue
{
    /// <summary>All screens of the game: HUD, talents, title and the end. Layout: CleanTheFlue/UI/Flue.uxml.</summary>
    public class GameUI : MonoBehaviour
    {
        private const int MostFloats = 24;
        private const float FloatRise = 90f;

        [SerializeField] private UIDocument document;
        [SerializeField, Tooltip("A text that rises from a place in the house.")] private VisualTreeAsset floatingText;

        private GameBootstrap game;
        private FlueInput input;
        private FlueHud hud;
        private FloatingTexts floats;
        private MenuFocus title, win;
        private VisualElement hudRoot, pointer;
        private Label winStats, winLog;

        public TalentScreen Talents { get; private set; }
        public bool WinOpen => win.IsOpen;

        public void Init(GameBootstrap game, FlueInput input)
        {
            this.game = game;
            this.input = input;
            var root = document.rootVisualElement;
            hudRoot = root.Q("hud");
            hud = new FlueHud(hudRoot, game);
            pointer = root.Q("pointer");
            floats = new FloatingTexts(root.Q("floats"), floatingText, MostFloats) { RisePixels = FloatRise };
            Talents = new TalentScreen(root.Q("talents"), game);

            var back = ConceptServices.Ensure();
            title = new MenuFocus(root.Q("title"), back.PressBack);
            root.Q<Button>("start").clicked += game.StartGame;
            root.Q<Button>("titleHub").clicked += ConceptRuntime.BackToHub;

            win = new MenuFocus(root.Q("win"), back.PressBack);
            winStats = root.Q<Label>("winStats");
            winLog = root.Q<Label>("winLog");
            root.Q<Button>("again").clicked += game.Restart;
            root.Q<Button>("winHub").clicked += ConceptRuntime.BackToHub;
            root.Q<Button>("keep").clicked += HideWin;

            ConceptServices.Input.Dress(root);
            ShowTitle(true);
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

        public void ShowWin(string stats, string log)
        {
            winStats.text = stats;
            winLog.text = log;
            win.Open();
        }

        public void HideWin() => win.Close();

        public void ToggleHelp() => hud.ToggleHelp();

        public void ToggleHud() => hudRoot.visible = !hudRoot.visible;

        public void PunchCoins() => hud.PunchCoins();

        /// <summary>Text that rises from a world position and fades out.</summary>
        public void Float(Vector3 world, string text, Color colour, int size = 34) => floats.Show(world, text, colour, size);

        /// <summary>True where a click is meant for a panel and not for the soot behind it.</summary>
        public bool IsOnPanel(Vector2 screen) =>
            ConceptServices.IsOnPanel(document, screen) || ConceptServices.Ensure().IsOnSharedUi(screen);

        private void Update()
        {
            hud.Tick();
            Talents.Tick();
            floats.Tick(game.Rig.Cam, Time.deltaTime);
            bool isAiming = input.IsGamepad && game.Phase == GamePhase.Playing && !game.InputBlocked;
            pointer.style.display = isAiming ? DisplayStyle.Flex : DisplayStyle.None;
            if (isAiming && pointer.panel != null)
            {
                var at = input.BrushPoint;
                at = RuntimePanelUtils.ScreenToPanel(pointer.panel, new Vector2(at.x, Screen.height - at.y));
                pointer.style.left = at.x;
                pointer.style.top = at.y;
            }
        }
    }
}
