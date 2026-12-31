using ConceptGames;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The HUD of one player: job, round map, one prompt pinned to the hold or thing it is about, speech, banner, hint and
    /// toasts. Layout is in UI/Hud.uxml, look in UI/Hud.uss and UI/Theme/StyleA.uss. Everything it shows comes from the
    /// orangutan and camera it is told to follow, so a second player can have a second one.
    /// </summary>
    [DefaultExecutionOrder(100)]     // after the camera, so markers do not trail behind the picture
    public class SandboxHud : MonoBehaviour
    {
        const int MapPixels = 2048;
        const float FadeRate = 7f;                  // per second: about 0.15 s
        const float PromptGap = 24f;                // panel pixels between the pinned point and its card
        const float MovingSpeed = 0.6f;

        [SerializeField] UIDocument document;
        [SerializeField] ActionLabels keys;

        [Header("Messages, seconds")]
        [Tooltip("How long a remark stays.")]
        [SerializeField, Min(0f)] float speechTime = 2.6f;
        [Tooltip("How long the banner after a stunt stays.")]
        [SerializeField, Min(0.7f)] float bannerTime = 3.6f;
        [Tooltip("How long the job stays on screen after it changes or is asked for.")]
        [SerializeField, Min(1f)] float jobTime = 12f;

        [Tooltip("How long the coins stay on screen after they change.")]
        [SerializeField, Min(1f)] float purseTime = 5f;

        [Header("First steps")]
        [Tooltip("Shown one at a time. Each goes away once the player has done it.")]
        [SerializeField] HudHint[] firstSteps =
        {
            new HudHint(HudAction.Move, "Move"),
            new HudHint(HudAction.Traverse, "Jump and grab a hold"),
            new HudHint(HudAction.Interact, "Drive the cart, pick things up"),
        };
        [Tooltip("The same at the wheel, the first time the player drives.")]
        [SerializeField] HudHint[] firstDrive =
        {
            new HudHint(HudAction.Throttle, "Accelerate"),
            new HudHint(HudAction.Steer, "Steer"),
            new HudHint(HudAction.Brake, "Brake, drive backwards"),
        };
        [Tooltip("Seconds until a hint nobody follows makes room for the next one.")]
        [SerializeField, Min(1f)] float hintPatience = 18f;

        [Header("Map")]
        [Tooltip("Looks straight down and takes one picture of the block when the game starts. Its size decides how much of the world the map covers.")]
        [SerializeField] Camera mapCamera;
        [Tooltip("Metres of the world visible in the round window.")]
        [SerializeField, Min(5f)] float mapView = 62f;
        [Tooltip("The map fades after this many seconds of standing still.")]
        [SerializeField, Min(1f)] float mapStillTime = 8f;

        readonly ToastStack toasts = new();
        SandboxGame game;
        OrangutanController ape;
        Camera view;
        IActionLabels labels;

        VisualElement root, layer, safe, mapWindow, promptCard, speechCard;
        HudPart job, map, mapPicture, apeArrow, cartDot, goalDot, partnerDot, prompt, diamond, speech, banner, hint, purse;
        Label jobTitle, jobText, promptText, speechText, bannerTitle, bannerText, hintText;
        CoinPurse coins;
        KeyChip promptKey, hintKey;
        int coinsShown = -1;
        float purseUntil;

        Texture2D mapTexture;
        Vector2 mapCentre;
        float mapWorld, mapScale, mapUntil;
        Townsperson speaker;
        HudAction promptAction;
        readonly ParkingGuide parking = new();
        readonly NamedText take = new("Take "), takeFrom = new("Take the "), takeDown = new("Take the "), hangUp = new("Hang up the ");
        TeachingHints teaching, driving;        // the first steps and the first drive; each waits while the other one fits
        bool hasDriven, isTeaching, wasInCart;
        readonly EdgeHint edgeHint = new EdgeHint();
        readonly SwingOnHint swingOnHint = new SwingOnHint();
        string title = "", task = "", promptVerb;
        Vector2 speechPoint;
        Rect speechRoom;
        float speechUntil, bannerAt = -10f, hintUntil, jobUntil;

        public ToastStack Toasts => toasts;

        /// <summary>Where the prompts get their keys from. Swap it at any time.</summary>
        public IActionLabels Labels
        {
            get => labels;
            set
            {
                if (labels != null) labels.Changed -= RefreshKeys;
                labels = value;
                labels.Changed += RefreshKeys;
                RefreshKeys();
            }
        }

        // what is on screen right now, for the tests; null when it is not showing
        public string PromptShown => prompt != null && prompt.Visible ? promptKey.Text + " " + promptText.text : null;
        /// <summary>Where the prompt and the hint are, in shares of the screen from the top left. Empty when there is none. Markers keep clear of them.</summary>
        public Rect PromptArea => prompt != null && prompt.Visible ? Share(promptCard.layout, prompt.Position) : default;
        public Rect HintArea => hint != null && hint.Visible ? Share(hint.Element.worldBound, -layer.worldBound.position) : default;
        public string HintShown => hint != null && Time.time < hintUntil ? hintText.text : null;
        public string BannerShown => Time.time - bannerAt < bannerTime ? bannerText.text : null;

        public void Init(SandboxGame g)
        {
            game = g;
            Follow(g.Ape, g.Cam.Cam);
            Labels ??= keys;
            game.Options.Changed += ApplyOptions;
            if (game.HasShops) game.Wallet.Changed += OnCoins;
            mapWorld = mapCamera.orthographicSize * 2f;
            mapCentre = new Vector2(mapCamera.transform.position.x, mapCamera.transform.position.z);
            mapCamera.enabled = false;
            mapTexture = new Texture2D(MapPixels, MapPixels, TextureFormat.RGB24, true) { name = "SandboxMap" };
            mapUntil = Time.time + mapStillTime;
        }

        /// <summary>Whose HUD this is, and the camera that player looks through.</summary>
        public void Follow(OrangutanController who, Camera through)
        {
            ape = who;
            view = through;
        }

        // ------------------------------------------------------------------ the visual tree
        /// <summary>UIDocument makes its tree when it is enabled and again when the UXML changes, so look before each use.</summary>
        bool Bind()
        {
            var now = document.rootVisualElement;
            if (now == root) return root != null;
            root = now;
            if (root == null) return false;
            root.Query().ForEach(e => e.pickingMode = PickingMode.Ignore);      // clicks belong to the menus
            layer = Find<VisualElement>("hud");
            safe = Find<VisualElement>("safe");
            job = new HudPart(Find<VisualElement>("job"));
            jobTitle = Find<Label>("jobTitle");
            jobText = Find<Label>("jobText");
            map = new HudPart(Find<VisualElement>("map"));
            mapWindow = Find<VisualElement>("mapWindow");
            mapPicture = Shown("mapPicture");
            mapPicture.Element.style.backgroundImage = Background.FromTexture2D(mapTexture);
            mapWindow.RegisterCallback<GeometryChangedEvent>(_ => SizeMap());
            apeArrow = Shown("mapApe");
            cartDot = new HudPart(Find<VisualElement>("mapCart"));
            goalDot = new HudPart(Find<VisualElement>("mapGoal"));
            partnerDot = new HudPart(Find<VisualElement>("mapPartner"));
            prompt = new HudPart(Find<VisualElement>("prompt"));
            diamond = Shown("promptPoint");
            promptCard = Find<VisualElement>("promptCard");
            promptKey = Find<KeyChip>("promptKey");
            promptText = Find<Label>("promptText");
            speech = new HudPart(Find<VisualElement>("speech"));
            speechCard = Find<VisualElement>("speechCard");
            speechCard.RegisterCallback<GeometryChangedEvent>(_ => PlaceSpeech());
            speechText = Find<Label>("speechText");
            banner = new HudPart(Find<VisualElement>("banner"));
            bannerTitle = Find<Label>("bannerTitle");
            bannerText = Find<Label>("bannerText");
            hint = new HudPart(Find<VisualElement>("hint"));
            hintKey = Find<KeyChip>("hintKey");
            hintText = Find<Label>("hintText");
            coins = Find<CoinPurse>("purse");
            purse = new HudPart(coins);
            coinsShown = -1;
            toasts.Bind(Find<VisualElement>("toasts"));
            promptVerb = null;
            jobTitle.text = title;
            jobText.text = task;
            ApplyOptions();
            RefreshKeys();
            return true;
        }

        HudPart Shown(string name)
        {
            var part = new HudPart(Find<VisualElement>(name));
            part.Show(true);
            return part;
        }

        T Find<T>(string name) where T : VisualElement =>
            root.Q<T>(name) ?? throw new MissingReferenceException("Hud.uxml needs a " + typeof(T).Name + " named \"" + name + "\" (UIDocument on " + this.name + ").");

        void ApplyOptions()
        {
            if (root == null) return;
            game.Options.ApplyTo(root, safe);
            root.Q(className: "corner").EnableInClassList("corner--plain", game.Options.Map == HudShow.Off);        // then the coins are alone there
        }

        void RefreshKeys()
        {
            if (root == null) return;
            promptKey.Refresh(labels);
            hintKey.Refresh(labels);
        }

        // ------------------------------------------------------------------ map
        /// <summary>Takes the one picture the map uses, without haze.</summary>
        public void PhotographMap()
        {
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            game.Level.Water.Plain(true);
            game.Life.ShowTravellers(false);
            var rt = RenderTexture.GetTemporary(MapPixels, MapPixels, 24, RenderTextureFormat.ARGB32);
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(mapCamera, request)) RenderPipeline.SubmitRenderRequest(mapCamera, request);
            else { mapCamera.targetTexture = rt; mapCamera.Render(); mapCamera.targetTexture = null; }
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            mapTexture.ReadPixels(new Rect(0, 0, MapPixels, MapPixels), 0, 0);
            mapTexture.Compress(false);     // a sixth of the memory, and nobody sees it in so small a window
            mapTexture.Apply(true, true);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            RenderSettings.fog = fog;
            game.Level.Water.Plain(false);
            game.Life.ShowTravellers(true);
        }

        /// <summary>The whole picture is a square behind the round window. Moving it is all the map does later.</summary>
        void SizeMap()
        {
            mapScale = mapWindow.layout.width / mapView;
            mapPicture.Element.style.width = mapPicture.Element.style.height = mapScale * mapWorld;
        }

        /// <summary>From the middle of the picture, in panel pixels, y down.</summary>
        Vector2 OnMap(Vector3 p) => new Vector2(p.x - mapCentre.x, mapCentre.y - p.z) * mapScale;

        void UpdateMap()
        {
            var show = game.Options.Map;
            if (ape.Velocity.sqrMagnitude > MovingSpeed * MovingSpeed) mapUntil = Time.time + mapStillTime;
            bool wanted = show == HudShow.Always || show == HudShow.WhenNeeded && Time.time < mapUntil;
            map.Fade(wanted && HasCorners, HasCorners ? 2f : FadeRate, Time.unscaledDeltaTime);       // a card stops the clock
            if (!map.Visible || mapScale <= 0f) return;
            var c = OnMap(ape.transform.position);
            mapPicture.Move(-c);
            apeArrow.Turn(ape.Facing);
            Pin(cartDot, game.Cart.transform.position, c, ape.State != ApeState.Cart);
            Pin(goalDot, game.GoalPosition, c, game.MissionActive);
            bool isShared = game.Everyone.Count > 1;
            if (isShared) partnerDot.Element.EnableInClassList("map__partner--one", !game.DecidesWorld);      // Player 1 is yellow everywhere
            Pin(partnerDot, isShared ? game.Everyone[1].transform.position : c, c, isShared);
        }

        void Pin(HudPart dot, Vector3 p, Vector2 centre, bool show)
        {
            dot.Show(show);
            if (show) dot.Move(Vector2.ClampMagnitude(OnMap(p) - centre, mapView * mapScale * 0.45f));
        }

        // ------------------------------------------------------------------ messages
        public void Objective(string title, string text)
        {
            this.title = title;
            task = text;
            ShowJob();
            if (!Bind()) return;
            jobTitle.text = title;
            jobText.text = text;
        }

        /// <summary>Brings the job back for a while. For a button that asks "what was I doing?".</summary>
        public void ShowJob() => jobUntil = Time.time + jobTime;

        /// <summary>One line at the bottom. With an action it also shows the key or button for it.</summary>
        public void Hint(string text, float seconds, HudAction action = HudAction.None)
        {
            if (!Bind()) return;
            teaching = driving = null;
            isTeaching = false;
            SetHint(action, text);
            hintUntil = Time.time + seconds;
        }

        /// <summary>Starts the first steps.</summary>
        public void Teach() => teaching = new TeachingHints(firstSteps, hintPatience);

        void SetHint(HudAction action, string text)
        {
            hintText.text = text;
            hintKey.style.display = action == HudAction.None ? DisplayStyle.None : DisplayStyle.Flex;
            hintKey.Action = action;
            hintKey.Refresh(labels);
        }

        /// <summary>Takes a hint away early, but only if it is still this one.</summary>
        public void HideHint(string text) { if (HintShown == text) hintUntil = Time.time; }

        public void Banner(string big, string small)
        {
            if (!Bind()) return;
            bannerTitle.text = big;
            bannerText.text = small;
            bannerText.style.display = string.IsNullOrEmpty(small) ? DisplayStyle.None : DisplayStyle.Flex;
            bannerAt = Time.time;
        }

        public void Speech(Townsperson who, string text)
        {
            if (!Bind()) return;
            speaker = who;
            speechText.text = text;
            speechUntil = Time.time + speechTime;
        }

        public void Toast(string text, ToastKind kind, float seconds)
        {
            Bind();
            toasts.Show(text, kind, seconds);
        }

        // ------------------------------------------------------------------ per frame
        bool ToPanel(Vector3 world, Vector2 size, out Vector2 p)
        {
            var s = view.WorldToViewportPoint(world);
            p = new Vector2(s.x * size.x, (1f - s.y) * size.y);
            return s.z > 0.3f;
        }

        void LateUpdate()
        {
            if (ape == null || view == null || !Bind()) return;
            var screen = layer.layout.size;
            if (!(screen.x > 0f)) return;           // no layout yet
            float dt = Time.deltaTime;
            var inside = safe.layout;
            UpdateMap();
            UpdatePrompt(screen, inside);
            UpdateBanner();
            UpdateSpeech(screen, inside);
            UpdateHint(dt);
            UpdatePurse();
            UpdateJob();
            var show = game.Options.Job;
            bool wanted = show == HudShow.Always || show == HudShow.WhenNeeded && (Time.time < jobUntil || game.Menus.Screen == MenuScreen.Pause);     // the pause menu reminds of it
            job.Fade(wanted && HasCorners && !PromptCovers(job.Element.layout, inside), FadeRate, Time.unscaledDeltaTime);
            toasts.IsCovered = !game.IsHomeOpen && game.Menus.Screen is MenuScreen.Pause or MenuScreen.Settings or MenuScreen.Log;     // the cards in the middle
            toasts.Tick(Time.unscaledDeltaTime);
        }

        /// <summary>The one rule for job, map and coins: a wide card needs their corners. The small pause card leaves them alone.</summary>
        bool HasCorners => !game.IsHomeOpen && !ape.IsPhotographing && game.Menus.Screen is (MenuScreen.None or MenuScreen.Pause);

        /// <summary>The job comes back for whoever sits down in the cart, and near the end of it says how far there is to go.</summary>
        void UpdateJob()
        {
            bool isInCart = ape.State == ApeState.Cart;
            if (isInCart && !wasInCart && game.MissionActive) ShowJob();
            wasInCart = isInCart;
            string help = parking.Say(game, ape);
            if (help != null) jobUntil = Mathf.Max(jobUntil, Time.time + 1f);
            string line = help ?? task;
            if (jobText.text != line) jobText.text = line;
        }

        Rect Share(Rect card, Vector2 from)
        {
            var all = layer.layout.size;
            if (!(all.x > 1f) || !(card.width > 1f)) return default;        // not laid out yet
            return new Rect((card.position + from) / all, card.size / all);
        }

        /// <summary>The coins: for a while after they change, and at a counter. The shop has them on its own card.</summary>
        void UpdatePurse()
        {
            if (!game.HasShops) return;
            CountCoins(null);
            bool wanted = Time.unscaledTime < purseUntil || game.Menus.Screen == MenuScreen.Pause || game.CounterInReach != null || game.HomeOffer.Use == HomeUse.Plan;
            purse.Fade(wanted && HasCorners, FadeRate, Time.unscaledDeltaTime);
        }

        void OnCoins()
        {
            if (Bind()) CountCoins(game.Wallet.Reason);
        }

        void CountCoins(string why)
        {
            int now = game.Wallet.Coins;
            if (now == coinsShown) return;
            if (coinsShown >= 0) purseUntil = Time.unscaledTime + purseTime;
            coinsShown = now;
            coins.Show(now, why);
        }

        /// <summary>The prompt stays with its hold, so the job gives way when a hold is in that corner.</summary>
        bool PromptCovers(Rect plate, Rect inside)
        {
            if (!prompt.Visible) return false;
            var card = promptCard.layout;
            var p = prompt.Position;
            plate.position += inside.position;
            return plate.Overlaps(new Rect(p.x, p.y + card.yMin, card.xMax, -card.yMin));
        }

        void UpdateSpeech(Vector2 screen, Rect inside)
        {
            bool isAhead = speaker != null && ToPanel(speaker.transform.position + Vector3.up * 2f, screen, out speechPoint);
            bool talk = isAhead && Time.time < speechUntil;
            speech.Fade(talk, FadeRate, Time.unscaledDeltaTime);      // also in a pause, or it stays half faded over the menu
            if (isAhead && speech.Visible)      // while it fades too: the window or the text can get another size meanwhile
            {
                speechRoom = inside;
                PlaceSpeech();
            }
        }

        /// <summary>
        /// The balloon is centred above the speaker and must stay on screen. Its size is known only after the layout, so this
        /// runs again when that changes, before the balloon is drawn.
        /// </summary>
        void PlaceSpeech()
        {
            var card = speechCard.layout.size;
            var p = speechPoint;
            if (card.x > 0f)
            {
                float half = card.x * 0.5f;
                p.x = Mathf.Clamp(p.x, speechRoom.xMin + half, Mathf.Max(speechRoom.xMin + half, speechRoom.xMax - half));
                p.y = Mathf.Clamp(p.y, TopFor(p.x - half, p.x + half, speechRoom) + card.y + PromptGap, speechRoom.yMax);
            }
            speech.Move(p);
        }

        /// <summary>The highest a balloon may reach: below the banner while the two would cover each other.</summary>
        float TopFor(float left, float right, Rect inside)
        {
            var plate = banner.Element.layout;
            var row = banner.Element.parent.layout;
            bool clash = banner.Visible && plate.width > 0f && left < inside.x + row.x + plate.xMax && right > inside.x + row.x + plate.xMin;
            return clash ? inside.y + row.y + plate.yMax : inside.yMin;
        }

        void UpdateBanner()
        {
            float age = Time.time - bannerAt;
            banner.Show(Mathf.Min(age / 0.12f + 0.01f, (bannerTime - age) / 0.4f));
            if (!banner.Visible) return;
            float left = game.Options.ReduceMotion ? 0f : 1f - Mathf.Clamp01(age / 0.18f);
            banner.Size(1f - 0.12f * left * left);
        }

        /// <summary>The lesson that fits what the player is doing now, or null when a hint would only be in the way.</summary>
        TeachingHints Lesson()
        {
            if (ape.State == ApeState.Cart) return ape.RidesAlong ? null : driving;
            if (teaching == null || !teaching.IsRunning || ape.Carried != null) return null;        // what is in the hand has its own sign
            bool canInteract = ape.OnFeet || ape.State == ApeState.Air;
            return teaching.Current.Action != HudAction.Interact || canInteract ? teaching : null;
        }

        void Teach(TeachingHints lesson, bool isShown, float dt) => lesson.Tick(ape, game.Cart, view.transform.eulerAngles.y, dt, isShown);

        void UpdateHint(float dt)
        {
            if (!hasDriven && ape.State == ApeState.Cart && !ape.RidesAlong)
            {
                hasDriven = true;
                driving = new TeachingHints(firstDrive, hintPatience);
            }
            var lesson = Lesson();
            if (teaching != null) Teach(teaching, lesson == teaching, dt);
            if (driving != null && lesson == driving) Teach(driving, true, dt);
            if (teaching != null && !teaching.IsRunning) teaching = null;
            if (driving != null && !driving.IsRunning) driving = null;
            lesson = Lesson();
            if (lesson != null)
            {
                var now = lesson.Current;
                if (hintKey.Action != now.Action || hintText.text != now.Text) SetHint(now.Action, now.Text);
                hintUntil = Time.time + 0.1f;
            }
            else if (isTeaching)
            {
                hintUntil = 0f;
            }
            isTeaching = lesson != null;
            edgeHint.Tick(ape, this, game.Rules, lesson != null || HintShown != null, dt);
            swingOnHint.Tick(ape, this, game.Rules, lesson != null || HintShown != null, dt);
            if (game.InputBlocked || ape.IsPhotographing) hint.Show(false);        // the menu has its own line of keys in this place
            else hint.Fade(Time.time < hintUntil, FadeRate, dt);
        }

        string HomeVerb(in HomeOffer home) => home.Use switch
        {
            HomeUse.Plan => "Plan your home",
            HomeUse.HangUp => hangUp.For(home.Hook.Gear.DisplayName),
            HomeUse.TakeDown => takeDown.For(home.Hook.Gear.DisplayName),
            _ => "Look at the board"
        };

        string SwingVerb => !ape.CanKeepMoving ? "Swing" : ape.TogglesKeepMoving ? "Swing on" : "Hold to swing on";

        static string VerbFor(TraverseOffer offer) => offer == TraverseOffer.Climb ? "Climb" : offer == TraverseOffer.Vault ? "Vault" : "Climb up";

        void UpdatePrompt(Vector2 screen, Rect inside)
        {
            var action = HudAction.None;
            string verb = null;
            Vector3 at = default;
            bool isGrab = false;
            if (!game.InputBlocked && !ape.IsPhotographing)
            {
                bool mark = ape.MarksTarget && (!ape.SwingsOn || ape.WaitsAboveCart);      // nothing to press while it swings on by itself
                if (mark && ape.CartTargeted) { action = HudAction.Traverse; verb = ape.WaitsAboveCart && !ape.TogglesKeepMoving ? "Let go to drop in" : "Drop in"; at = game.Cart.SeatPosition + Vector3.up * 1.4f; isGrab = true; }
                else if (mark && ape.Offer != TraverseOffer.None) { action = HudAction.Traverse; verb = VerbFor(ape.Offer); at = ape.OfferPoint; isGrab = true; }
                else if (mark && ape.Target != null) { action = HudAction.Traverse; verb = ape.State == ApeState.Swing ? SwingVerb : ape.State == ApeState.Cart ? "Leap" : "Grab"; at = ape.TargetPoint; isGrab = true; }
                // the key asks the same question, so the prompt cannot name anything else
                var use = ape.Interaction;
                if (ape.OnFeet && use == Interaction.EnterCart) { action = HudAction.Interact; verb = game.Cart.FreeSeat == CartSeat.Passenger ? "Ride along" : "Drive"; at = game.Cart.SeatPosition + Vector3.up * 1.0f; isGrab = false; }
                else if (use == Interaction.Snatch) { action = HudAction.Interact; verb = takeFrom.For(ape.NearPerson.Things.Loot.Definition.Label); at = ape.NearPerson.transform.position + Vector3.up * 1.9f; isGrab = false; }
                else if (use == Interaction.GiveBack) { action = HudAction.Interact; verb = "Give it back"; at = ape.NearPerson.transform.position + Vector3.up * 1.9f; isGrab = false; }
                else if (use == Interaction.PickUp && ape.OnFeet) { action = HudAction.Interact; verb = ape.NearProp.IsBlower ? "Leaf blower" : "Pick up"; at = ape.NearProp.Centre + Vector3.up * 0.25f; isGrab = false; }
                else if (use == Interaction.Drink && verb == null) { action = HudAction.Interact; verb = ape.Carried.Drink.Config.Verb; at = ape.Centre + Vector3.up * 1.15f; }
                if (game.PickupInReach is { } find) { action = HudAction.Interact; verb = take.For(find.Item.DisplayName); at = find.Point + Vector3.up * 0.25f; isGrab = false; }
                else if (game.CounterInReach is { } counter) { action = HudAction.Interact; verb = ape.Carried != null && counter.Shop.WishFor(ape.Carried) != null ? "Sell or shop" : "Shop"; at = counter.SignPoint; isGrab = false; }
                else if (game.HomeOffer is { Use: not HomeUse.None } home) { action = HudAction.Interact; verb = HomeVerb(home); at = home.Point; isGrab = false; }
                if (verb == null && ape.CanClimbDown) { action = HudAction.Drop; verb = "Climb down"; at = ape.DownPoint; isGrab = false; }
                if (verb == null && ape.Carried != null && use != Interaction.None) { action = HudAction.Use; verb = ape.Carried.IsBlower ? "Blow" : ape.HoldsCamera ? "Take photos" : "Throw"; at = ape.Centre + Vector3.up * 1.15f; }
            }
            Vector2 p = default;
            bool ahead = verb != null && ToPanel(at, screen, out p);
            bool show = verb != null && (ahead || isGrab);
            prompt.Show(show);
            if (!show) return;
            if (action != promptAction || verb != promptVerb)
            {
                promptAction = action;
                promptVerb = verb;
                promptText.text = verb;
                promptKey.Action = action;
                promptKey.Refresh(labels);
            }
            if (!ahead)     // behind the camera: point to the side it is on
            {
                bool right = view.transform.InverseTransformPoint(at).x > 0f;
                p = new Vector2(right ? screen.x : 0f, screen.y * 0.5f);
            }
            var card = promptCard.layout;       // relative to the pinned point: right of it and above
            p.x = Mathf.Clamp(p.x, inside.xMin, Mathf.Max(inside.xMin, inside.xMax - Mathf.Max(card.xMax, PromptGap)));
            p.y = Mathf.Clamp(p.y, inside.yMin - Mathf.Min(card.yMin, 0f), inside.yMax);
            prompt.Move(p);
            diamond.Size(game.Options.ReduceMotion ? 1f : 1f + 0.12f * Mathf.Sin(Time.time * 6f));
        }

        void OnDestroy()
        {
            if (labels != null) labels.Changed -= RefreshKeys;
            if (game != null && game.Options != null) game.Options.Changed -= ApplyOptions;
            if (game != null && game.Wallet != null) game.Wallet.Changed -= OnCoins;
            Destroy(mapTexture);
        }
    }
}
