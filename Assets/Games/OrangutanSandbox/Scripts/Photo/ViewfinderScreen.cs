using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>The frame, the line of keys, the flash and the picture that lands in the corner. Viewfinder says when.</summary>
    internal sealed class ViewfinderScreen
    {
        private const float Shape = 1.5f;      // width of a picture by its height

        private readonly SandboxGame game;
        private readonly PhotoConfig config;
        private readonly VisualElement root, safe, row, frame, card, turnText, still;
        private readonly HudPart finder, flash, keys;
        private readonly KeyChip takeKey, turnKey, awayKey;
        private readonly Label turnLabel, caption;
        private IActionLabels labels;
        private float cardUntil;
        private bool isCardOut, isDriver, isSelfie;

        public ViewfinderScreen(VisualElement tree, SandboxGame game, PhotoConfig config, RenderTexture picture)
        {
            this.game = game;
            this.config = config;
            root = tree;
            root.pickingMode = PickingMode.Ignore;
            root.Query().ForEach(e => e.pickingMode = PickingMode.Ignore);
            safe = Find<VisualElement>("safe");
            frame = Find<VisualElement>("frame");
            still = Find<VisualElement>("still");
            row = frame.parent;
            finder = new HudPart(Find<VisualElement>("finder"));
            flash = new HudPart(Find<VisualElement>("flash"));
            keys = new HudPart(Find<VisualElement>("keys"));
            takeKey = Find<KeyChip>("takeKey");
            turnKey = Find<KeyChip>("turnKey");
            awayKey = Find<KeyChip>("awayKey");
            turnLabel = Find<Label>("turnText");
            turnText = turnLabel;
            card = Find<VisualElement>("card");
            caption = Find<Label>("caption");
            Find<VisualElement>("picture").style.backgroundImage = Background.FromRenderTexture(picture);
            root.RegisterCallback<GeometryChangedEvent>(_ => SizeFrame());
            game.Options.Changed += ApplyOptions;
            ApplyOptions();
            SizeFrame();
            Find<VisualElement>("root").style.display = DisplayStyle.Flex;
        }

        public bool IsShowing => finder.Visible || flash.Visible || isCardOut;
        public float Whiteness => flash.Opacity;
        public string CardShown => isCardOut && Time.unscaledTime < cardUntil ? caption.text : null;

        public void Dispose()
        {
            game.Options.Changed -= ApplyOptions;
            if (labels != null)
            {
                labels.Changed -= RefreshKeys;
            }
        }

        /// <summary>Which keys the line names.</summary>
        public void Name(bool isDriver, bool isSelfie)
        {
            if (labels != game.Hud.Labels)
            {
                if (labels != null)
                {
                    labels.Changed -= RefreshKeys;
                }
                labels = game.Hud.Labels;
                labels.Changed += RefreshKeys;
            }
            else if (isDriver == this.isDriver && isSelfie == this.isSelfie)
            {
                return;
            }
            this.isDriver = isDriver;
            this.isSelfie = isSelfie;
            turnLabel.text = isSelfie ? "Turn back" : "Selfie";
            turnKey.style.display = turnText.style.display = isDriver ? DisplayStyle.None : DisplayStyle.Flex;
            awayKey.Action = isDriver ? HudAction.Drop : HudAction.Aim;
            RefreshKeys();
        }

        /// <summary>0 is the ordinary view, 1 the one through the camera.</summary>
        public void Show(float share)
        {
            finder.Show(share);
            keys.Show(share);
        }

        /// <summary>Shows this in place of the view, for the one frame that the lens draws into it. Null ends it.</summary>
        public void Hold(RenderTexture view)
        {
            still.style.display = view != null ? DisplayStyle.Flex : DisplayStyle.None;
            still.style.backgroundImage = view != null ? Background.FromRenderTexture(view) : new StyleBackground(StyleKeyword.None);
        }

        public void Flash()
        {
            if (!game.Options.ReduceFlashes)
            {
                flash.Show(config.Whiteness);
            }
        }

        public void ShowCard(string text)
        {
            caption.text = text;
            cardUntil = Time.unscaledTime + config.CardSeconds;
            isCardOut = true;
            card.RemoveFromClassList("card--gone");
            card.RemoveFromClassList("card--on");
            card.schedule.Execute(Land);        // the next frame, so that it starts from where it fell out
        }

        public void Tick(float seconds)
        {
            flash.Fade(false, config.Whiteness / config.WhiteSeconds, seconds);
            if (isCardOut && Time.unscaledTime >= cardUntil)
            {
                isCardOut = false;
                card.AddToClassList("card--gone");
                card.RemoveFromClassList("card--on");
            }
        }

        private void Land()
        {
            if (isCardOut)
            {
                card.AddToClassList("card--on");
            }
        }

        private void SizeFrame()
        {
            float height = root.layout.height * config.FrameShare;
            if (height > 0f)
            {
                row.style.height = height;
                frame.style.width = height * Shape;
            }
        }

        private void RefreshKeys()
        {
            takeKey.Refresh(labels);
            turnKey.Refresh(labels);
            awayKey.Refresh(labels);
        }

        private void ApplyOptions() => game.Options.ApplyTo(root, safe);

        private T Find<T>(string name) where T : VisualElement =>
            root.Q<T>(name) ?? throw new MissingReferenceException("Viewfinder.uxml needs a " + typeof(T).Name + " named \"" + name + "\".");
    }
}
