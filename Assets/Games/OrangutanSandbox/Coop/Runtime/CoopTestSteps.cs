using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ConceptGames;
using Unity.Netcode;
using Unity.Profiling;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Steps for the two-window test, given on the command line and run by LocalTestScript: they drive the own orangutan through the
    /// same calls the keyboard makes. Angles are degrees, places metres, parts of a value are separated by a colon.
    ///   both, alone                  wait until this window shows two orangutans, or only its own
    ///   start=file                   both windows are here: agree on a moment through this file; at=ms waits for so long after it
    ///   go=x:y:z:yaw                 stand there
    ///   walk=yaw:seconds, jump       walk that way, press the traversal button (also lets go of a hold)
    ///   hang=cafe_awning_bar         hang from that hold; pump=seconds swings on it
    ///   ground                       wait until it stands
    ///   climb=yaw:seconds            walk that way to a wall, take hold of it and climb up for so long; it stays there
    ///   look=yaw:pitch               turn the camera
    ///   stage=x:y:z:tx:ty:tz:fov     put the camera there; look gives it back
    ///   log=file.csv*3, logoff        write where everything is, every frame, with the wall clock; townsperson 3
    ///   uncap, measure=5             no frame limit; frame times over so many seconds
    ///   pause, resume                the pause menu
    ///   exit                         the way out in the pause menu
    ///   sit, out, leap               into the free seat, beside the cart, up and out of it while it rolls
    ///   drive=gas:steer:seconds      with the pedals and the wheel
    ///   round=speed:seconds          drive along the road at that speed, m/s
    ///   dropin                       from a hold or the air into the cart, when the game offers it
    ///   stunt=x                      from the rolling cart at that x, east over the roofs and back into the cart
    ///   escort=seconds               drive along the road below the other player
    ///   call                         the key that calls the cart, or starts the stunt again
    ///   cart=x:y:z:yaw               put the cart there; only in the window that moves it
    ///   take=type:n                  go to the n-th prop of that type and pick it up
    ///   throw=yaw:pitch, putdown, blow=yaw:pitch:seconds
    ///   watch=type:n                 the log follows that prop
    ///   visit=n:gap                  stand beside a townsperson; push=n:x:y:z knocks them over here
    ///   places=file.csv              write where every prop lies and who has it, and what the people and gulls do
    ///   snatch=n, giveback=n         take something from a townsperson, bring it back to them
    ///   hour=20, hourspeed=20        only the host: stop the clock of the town there, let it run this fast
    ///   coins=50                     that many coins more in this window
    ///   sell=Bakery                  go to that counter and sell what it carries; buy=Bakery:1 buys the n-th thing on the list
    ///   quiet                        wait until no prop is on the move
    ///   here                         wait until this window was told everything about the town, and write down when that was
    ///   wear=id, bare=slot           own that item and put it on; take off what is worn there
    ///   sees=id                      wait until the other player is shown with that item on, and write down when that was
    ///   collect=n                    stand at the n-th thing to find and take it
    ///   mine                         wait until the town is one for a single player, after the host went
    ///   kill                         end this window at once, as a crash does
    ///   and those about the night, the connection and what they do by themselves, see CoopNightSteps, CoopNetSteps, CoopActSteps and CoopShopSteps
    /// </summary>
    public static partial class CoopTestSteps
    {
        private static readonly string[] Verbs =
        {
            "both", "alone", "start", "at", "go", "walk", "jump", "hang", "pump", "climb", "ground", "look", "stage", "log", "logoff", "uncap", "measure", "pause", "resume", "exit",
            "sit", "out", "leap", "drive", "round", "dropin", "call", "cart", "take", "throw", "putdown", "blow", "watch", "visit", "push", "quiet", "stunt", "escort", "places", "snatch", "giveback", "hour", "hourspeed",
            "here", "wear", "bare", "sees", "collect", "mine", "kill", "coins", "sell", "buy"
        };
        private const string TestBests = "concept.orangutan-sandbox.window-test.";
        private const float LookAhead = 4f;     // m along the road
        private const long StartDelay = 3000;   // ms

        [AutoStaticsCleanup] private static CoopTestLog log;
        [AutoStaticsCleanup] private static long startedAt;

        /// <summary>What the log follows.</summary>
        [AutoStaticsCleanup]
        public static PropItem Watched { get; private set; }

        public static bool Knows(string verb) => Array.IndexOf(Verbs, verb) >= 0 || CoopNightSteps.Knows(verb) || CoopNetSteps.Knows(verb) || CoopActSteps.Knows(verb) || CoopShopSteps.Knows(verb);

        /// <summary>A scripted run never touches the bests, the finds and the hat of whoever plays on this computer. Before a town is loaded.
        /// With a name for them, a later run finds what this one saved.</summary>
        public static void KeepSavesApart(string saves)
        {
            StuntBests.Prefix = TestBests;
            ProfileStore.Folder = System.IO.Path.Combine(Application.temporaryCachePath, "WindowTest", string.IsNullOrEmpty(saves) ? System.Diagnostics.Process.GetCurrentProcess().Id.ToString(CultureInfo.InvariantCulture) : saves);
        }

        /// <summary>Runs until the step is done. The caller watches the time.</summary>
        public static IEnumerator Run(string verb, string value)
        {
            while (SandboxGame.Instance == null || SandboxGame.Instance.IsWaiting)
            {
                yield return null;
            }
            var game = SandboxGame.Instance;
            var ape = game.Ape;
            ape.ExternalInput = true;
            if (CoopNightSteps.Knows(verb)) { yield return CoopNightSteps.Run(verb, value); }
            if (CoopNetSteps.Knows(verb)) { yield return CoopNetSteps.Run(value); }
            if (CoopActSteps.Knows(verb)) { yield return CoopActSteps.Run(verb, value); }
            if (CoopShopSteps.Knows(verb)) { yield return CoopShopSteps.Run(verb, value); }
            var parts = value.Split(':');
            float Number(int i) => float.Parse(parts[i], CultureInfo.InvariantCulture);
            switch (verb)
            {
                case "both":
                    while (game.Everyone.Count < 2 || !(game.Everyone[1] is RemoteOrangutan other) || !other.Track.HasAny)
                    {
                        if (game == null)
                        {
                            Mark("the town was loaded a second time");
                            yield return new WaitForSecondsRealtime(float.MaxValue);       // the step runs out of time: FAILED
                        }
                        yield return null;
                    }
                    break;
                case "alone":
                    while (game.Everyone.Count != 1)
                    {
                        yield return null;
                    }
                    break;
                case "start":
                    if (game.DecidesWorld)
                    {
                        System.IO.File.WriteAllText(value, (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + StartDelay).ToString(CultureInfo.InvariantCulture));
                    }
                    while (!System.IO.File.Exists(value))
                    {
                        yield return null;
                    }
                    yield return new WaitForSecondsRealtime(0.2f);      // the other window may still be writing
                    startedAt = long.Parse(System.IO.File.ReadAllText(value), CultureInfo.InvariantCulture);
                    break;
                case "at":
                    long at = startedAt + long.Parse(value, CultureInfo.InvariantCulture);
                    while (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() < at)
                    {
                        yield return null;
                    }
                    break;
                case "go":
                    ape.ExternalMove = Vector3.zero;
                    ape.Teleport(new Vector3(Number(0), Number(1), Number(2)));
                    // only walking turns it, so a few very small steps that way
                    var way = Quaternion.Euler(0f, Number(3), 0f) * Vector3.forward * 0.15f;
                    for (float end = Time.time + 3f; Time.time < end && Mathf.Abs(Mathf.DeltaAngle(ape.Facing, Number(3))) > 1f;)
                    {
                        ape.ExternalMove = way;
                        yield return new WaitForFixedUpdate();
                    }
                    ape.ExternalMove = Vector3.zero;
                    break;
                case "walk":
                    ape.ExternalMove = Quaternion.Euler(0f, Number(0), 0f) * Vector3.forward;
                    yield return new WaitForSeconds(Number(1));
                    ape.ExternalMove = Vector3.zero;
                    break;
                case "jump":
                    ape.PressTraverse();
                    yield return new WaitForFixedUpdate();
                    break;
                case "hang":
                    Grip hold = null;
                    foreach (var grip in game.Level.Grips)
                    {
                        if (grip.Name == value)
                        {
                            hold = grip;
                        }
                    }
                    if (hold == null)
                    {
                        Debug.LogError("[os-test] There is no hold called " + value);
                        yield return new WaitForSecondsRealtime(float.MaxValue);       // the step runs out of time: FAILED
                    }
                    ape.HangFrom(hold);
                    yield return new WaitForFixedUpdate();
                    break;
                case "pump":
                    for (float end = Time.time + Number(0); Time.time < end && game.Everyone.Count > 1;)
                    {
                        ape.ExternalMove = ape.Velocity.x < -0.1f ? Vector3.left : Vector3.right;
                        yield return null;
                    }
                    ape.ExternalMove = Vector3.zero;
                    break;
                case "climb":
                    ape.ExternalMove = Quaternion.Euler(0f, Number(0), 0f) * Vector3.forward;
                    while (ape.State != ApeState.Climb)
                    {
                        if (ape.State == ApeState.Ground && ape.Offer == TraverseOffer.Climb)
                        {
                            ape.PressTraverse();
                        }
                        yield return new WaitForFixedUpdate();
                    }
                    yield return new WaitForSeconds(Number(1));
                    ape.ExternalMove = Vector3.zero;
                    break;
                case "ground":
                    while (ape.State != ApeState.Ground || ape.StateTime < 0.3f)
                    {
                        yield return null;
                    }
                    break;
                case "look":
                    game.Cam.enabled = true;
                    game.Cam.Yaw = Number(0);
                    game.Cam.Pitch = Number(1);
                    game.Cam.Snap();
                    yield return null;
                    break;
                case "stage":
                    game.Cam.enabled = false;
                    game.Cam.transform.position = new Vector3(Number(0), Number(1), Number(2));
                    game.Cam.transform.LookAt(new Vector3(Number(3), Number(4), Number(5)));
                    game.Cam.Cam.fieldOfView = Number(6);
                    yield return null;
                    break;
                case "log":
                    // a townsperson's number may follow the file
                    int extra = value.IndexOf('*');
                    log = new GameObject(nameof(CoopTestLog)).AddComponent<CoopTestLog>();
                    log.Person = extra < 0 ? 0 : int.Parse(value.Substring(extra + 1), CultureInfo.InvariantCulture);
                    log.Open(extra < 0 ? value : value.Substring(0, extra));
                    break;
                case "logoff":
                    UnityEngine.Object.Destroy(log.gameObject);
                    yield return null;
                    break;
                case "uncap":
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    break;
                case "measure":
                    yield return Measure(Number(0), game.Everyone.Count);
                    break;
                case "pause":
                    ConceptRuntime.SetPaused(true);
                    yield return null;
                    break;
                case "resume":
                    ConceptRuntime.SetPaused(false);
                    yield return null;
                    break;
                case "exit":
                    ConceptRuntime.BackToHub();
                    break;
                case "sit":
                    ape.Teleport(game.Cart.SeatPosition + game.Cart.transform.right * (game.Cart.FreeSeat == CartSeat.Driver ? -1.3f : 1.3f));
                    while (ape.State != ApeState.Cart)
                    {
                        if (ape.Interaction == Interaction.EnterCart)
                        {
                            ape.PressInteract();
                        }
                        yield return null;
                    }
                    Mark("in the cart as " + game.Cart.OwnSeat);
                    break;
                case "out":
                    ape.PressInteract();
                    yield return new WaitForFixedUpdate();
                    break;
                case "leap":
                    while (ape.Target == null)
                    {
                        yield return null;
                    }
                    Mark("leaps for " + ape.Target.Name);
                    ape.PressTraverse();
                    yield return new WaitForFixedUpdate();
                    break;
                case "drive":
                    for (float end = Time.time + Number(2); Time.time < end;)
                    {
                        game.Cart.Drive(Number(0), Number(1), false);
                        yield return null;
                    }
                    game.Cart.Drive(0f, 0f, true);
                    break;
                case "round":
                    for (float end = Time.time + Number(1); Time.time < end;)
                    {
                        FollowRoad(game, Number(0));
                        yield return null;
                    }
                    game.Cart.Drive(0f, 0f, true);
                    break;
                case "dropin":
                    while (!ape.CartTargeted)
                    {
                        yield return null;
                    }
                    Mark("goes for the cart");
                    ape.PressTraverse();
                    while (ape.State != ApeState.Cart)
                    {
                        yield return null;
                    }
                    Mark("in the cart as " + game.Cart.OwnSeat);
                    break;
                case "stunt":
                    while (game.Cart.transform.position.x < Number(0))
                    {
                        ape.ExternalMove = game.Cart.transform.position.x > Number(0) - 3f ? new Vector3(1f, 0f, 1f).normalized : Vector3.zero;
                        if (game.Cart.OwnSeat == CartSeat.Driver)
                        {
                            FollowRoad(game, 7f);
                        }
                        yield return null;
                    }
                    Mark("leaps at " + game.Cart.Speed.ToString("0.0", CultureInfo.InvariantCulture) + " m/s from the seat of the " + game.Cart.OwnSeat);
                    ape.PressTraverse();
                    yield return OverTheRoofs(game);
                    Mark("stunt ends " + ape.State + " in seat " + game.Cart.OwnSeat);
                    break;
                case "escort":
                    for (float end = Time.time + Number(0); Time.time < end && game.Everyone.Count > 1;)
                    {
                        var other2 = game.Everyone[1];
                        var loop = game.Level.Loop;
                        float gap = other2.State == ApeState.Cart ? 0f : loop.Gap(loop.Closest(game.Cart.transform.position, out _), loop.Closest(other2.transform.position, out _));
                        FollowRoad(game, other2.State == ApeState.Cart ? 5f : Mathf.Clamp(other2.Velocity.x * 0.5f + gap * 0.8f, 0f, 9f));
                        yield return null;
                    }
                    game.Cart.Drive(0f, 0f, true);
                    break;
                case "call":
                    game.CallCart();
                    yield return null;
                    break;
                case "cart":
                    game.Cart.Place(new Vector3(Number(0), Number(1), Number(2)), Quaternion.Euler(0f, Number(3), 0f));
                    yield return new WaitForFixedUpdate();
                    break;
                case "take":
                    var wanted = Find(game, parts);
                    ape.Teleport(wanted.transform.position + new Vector3(0f, 0.1f, -0.8f));
                    while (ape.NearProp != wanted)
                    {
                        yield return null;
                    }
                    ape.PressInteract();
                    Mark("picks up " + value);
                    break;
                case "throw":
                    game.Cam.Yaw = Number(0);
                    game.Cam.Pitch = Number(1);
                    game.Cam.Snap();
                    yield return null;
                    ape.Throw();
                    break;
                case "putdown":
                    ape.PressInteract();
                    yield return null;
                    break;
                case "blow":
                    game.Cam.Yaw = Number(0);
                    game.Cam.Pitch = Number(1);
                    ape.ExternalBlow = true;
                    yield return new WaitForSeconds(Number(2));
                    ape.ExternalBlow = false;
                    break;
                case "watch":
                    Watched = Find(game, parts);
                    break;
                case "places":
                    System.IO.File.WriteAllText(value, Places(game));
                    break;
                case "snatch":
                case "giveback":
                    var owner = game.Level.People[(int)Number(0)];
                    var wish = verb == "snatch" ? Interaction.Snatch : Interaction.GiveBack;
                    while (ape.Interaction != wish || ape.NearPerson != owner)
                    {
                        var beside = owner.transform.position - ape.transform.position;
                        beside.y = 0f;
                        if (beside.magnitude > 0.95f)
                        {
                            ape.Teleport(owner.transform.position + new Vector3(-0.8f, 0.1f, 0f));
                        }
                        yield return new WaitForSeconds(0.1f);
                    }
                    var thing = wish == Interaction.Snatch ? owner.Things.Loot.Item : ape.Carried;
                    ape.PressInteract();
                    Mark(verb + " " + thing.Type + " of " + value + ", now " + ape.State + " with " + (ape.Carried != null ? ape.Carried.Type : "nothing"));
                    yield return null;
                    break;
                case "hour":
                    game.Day.Hold(Number(0));
                    break;
                case "hourspeed":
                    game.Day.SetSpeed(Number(0));
                    game.Day.Release();
                    break;
                case "here":
                    var told = UnityEngine.Object.FindAnyObjectByType<CoopItems>();
                    while (!told.IsTold)
                    {
                        yield return null;
                    }
                    Mark("knows the whole town");
                    break;
                case "wear":
                    var item = game.Cosmetics.Catalog.Find(value);
                    game.Cosmetics.Earn(item, false);
                    Mark("wears " + value + ": " + game.Cosmetics.Wear(item.Slot, item));
                    break;
                case "bare":
                    game.Cosmetics.Wear((CosmeticSlot)Enum.Parse(typeof(CosmeticSlot), value), null);
                    break;
                case "sees":
                    while (game.Everyone.Count < 2 || !Clothes(game.Everyone[1]).Contains(value))
                    {
                        yield return null;
                    }
                    Mark("sees " + value + " on the other");
                    break;
                case "collect":
                    var find = CosmeticPickup.Placed[(int)Number(0)];
                    ape.Teleport(find.Point + new Vector3(0f, 0.3f, -0.9f));
                    while (find.IsShown)
                    {
                        ape.ExternalMove = game.PickupInReach == find ? Vector3.zero : Vector3.ProjectOnPlane(find.Point - ape.transform.position, Vector3.up).normalized * 0.15f;
                        if (game.PickupInReach == find)
                        {
                            ape.PressInteract();
                        }
                        yield return new WaitForSeconds(0.1f);
                    }
                    ape.ExternalMove = Vector3.zero;
                    Mark("found " + find.Item.Id + ", now owns " + game.Cosmetics.Owned.Count);
                    break;
                case "mine":
                    while (game.IsShared || game.IsWaiting)
                    {
                        yield return null;
                    }
                    Mark("plays on alone as " + ape.State);
                    break;
                case "kill":
                    Mark("is killed");
                    System.Diagnostics.Process.GetCurrentProcess().Kill();
                    break;
                case "coins":
                    game.Wallet.Add((int)Number(0));
                    break;
                case "sell":
                case "buy":
                    yield return Trade(game, parts[0], verb == "sell" ? -1 : (int)Number(1));
                    break;
                case "visit":
                    ape.Teleport(game.Level.People[(int)Number(0)].transform.position + new Vector3(-Number(1), 0.2f, 0f));
                    yield return null;
                    break;
                case "push":
                    Mark("knocks over " + parts[0]);
                    game.Level.People[(int)Number(0)].KnockOver(new Vector3(Number(1), Number(2), Number(3)));
                    yield return null;
                    break;
                case "quiet":
                    var items = UnityEngine.Object.FindAnyObjectByType<CoopItems>();
                    while (items.ActiveCount > 0)
                    {
                        yield return null;
                    }
                    break;
            }
        }

        /// <summary>One line for every prop, townsperson and gull, to lay the two windows side by side.</summary>
        private static string Places(SandboxGame game)
        {
            var lines = new StringBuilder("n,type,x,y,z,upX,upY,upZ,has\n");
            void Line(string name, int n, Transform at, string has)
            {
                var p = at.position;
                var up = at.up;
                lines.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2:0.0000},{3:0.0000},{4:0.0000},{5:0.000},{6:0.000},{7:0.000},{8}\n", n, name, p.x, p.y, p.z, up.x, up.y, up.z, has));
            }
            for (int i = 0; i < game.Level.Props.Count; i++)
            {
                var prop = game.Level.Props[i];
                var b = prop.Belonging;
                Line(prop.Type, i, prop.transform, b == null ? prop.Held ? "held" : "loose" : (b.Worn ? b.Owner.PlaceOf(b).ToString() : prop.Held ? "held" : "loose") + (b.Broken ? " broken" : ""));
            }
            for (int i = 0; i < game.Level.People.Count; i++)
            {
                var person = game.Level.People[i];
                Line("person", i, person.transform, person.IsAway ? "indoors" : person.State + " " + person.Reaction);
            }
            for (int i = 0; i < game.Life.Gulls.Count; i++)
            {
                var gull = game.Life.Gulls[i];
                Line("gull", i, gull.transform, gull.Now + (gull.Loot != null ? " " + gull.Loot.Type : ""));
            }
            var boats = game.Life.GetComponentsInChildren<BoatRoute>();
            for (int i = 0; i < boats.Length; i++)
            {
                Line("boat", i, boats[i].Boat, "sails");
            }
            Line("cart", 0, game.Cart.transform, "stands");
            for (int i = 0; i < game.Everyone.Count; i++)
            {
                var one = game.Everyone[i];
                bool isHost = one is RemoteOrangutan other ? other.Number == 1 : game.DecidesWorld;
                Line("orangutan", isHost ? 1 : 2, one.transform, one.State + " " + (one.Carried != null ? one.Carried.Type : "-") + " wears " + Clothes(one));
            }
            return lines.ToString();
        }

        private static string Clothes(IOrangutan one)
        {
            var wearer = one.transform.GetComponent<CosmeticWearer>();
            var text = new StringBuilder();
            foreach (CosmeticSlot slot in Enum.GetValues(typeof(CosmeticSlot)))
            {
                text.Append(wearer.At(slot)?.Item.Id ?? "-").Append(' ');
            }
            return text.ToString().TrimEnd();
        }

        /// <summary>Walks up to the counter and presses the buttons of the shop menu. Good -1 sells what is in the hand.</summary>
        private static IEnumerator Trade(SandboxGame game, string shop, int good)
        {
            foreach (var counter in ShopCounter.Placed)
            {
                if (counter.Shop.name == shop)
                {
                    game.Ape.Teleport(counter.transform.position + Vector3.up * 0.1f);
                }
            }
            while (game.CounterInReach == null || game.CounterInReach.Shop.name != shop)
            {
                yield return null;
            }
            game.Ape.PressInteract();
            yield return new WaitForSecondsRealtime(0.5f);
            Press(good < 0 ? "shopSell" : "good" + good);
            yield return new WaitForSecondsRealtime(0.5f);
            if (good < 0)
            {
                Press("shopConfirm");
            }
            Mark((good < 0 ? "sells" : "buys") + " at " + shop + ": " + game.Menus.Shop.Status + " Coins: " + game.Wallet.Coins + ", in the hand: " + (game.Ape.Carried != null ? game.Ape.Carried.Type : "nothing"));
            game.Menus.Resume();
            yield return null;
        }

        private static void Press(string element)
        {
            foreach (var document in UnityEngine.Object.FindObjectsByType<UIDocument>())
            {
                if (document.rootVisualElement?.Q(element) is { } found)
                {
                    using var press = NavigationSubmitEvent.GetPooled();
                    press.target = found;
                    found.SendEvent(press);
                    return;
                }
            }
            Debug.LogError("[os-test] The shop menu has no " + element);
        }

        private static PropItem Find(SandboxGame game, string[] parts)
        {
            int left = parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : 0;
            foreach (var prop in game.Level.Props)
            {
                if (prop.Type == parts[0] && left-- == 0)
                {
                    return prop;
                }
            }
            throw new ArgumentException("There is no prop " + string.Join(":", parts));
        }

        /// <summary>A line with the wall clock, to compare the two windows.</summary>
        public static void Mark(string what)
        {
            Debug.Log("[os-mark] " + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture) + " " + what);
        }

        /// <summary>The simple player of SignatureStuntTests: hold east, let go on a forward swing, keep to the holds until the landing is near.</summary>
        private static IEnumerator OverTheRoofs(SandboxGame game)
        {
            var ape = game.Ape;
            yield return new WaitForFixedUpdate();
            while (ape.State != ApeState.Cart && ape.State != ApeState.Flop && !(ape.State == ApeState.Ground && ape.transform.position.y < game.Rules.StreetHeight))
            {
                ape.ExternalMove = Vector3.right;
                if (ape.State == ApeState.Swing)
                {
                    bool isNear = ape.transform.position.x > game.Level.Landing.x - 15f;
                    bool isOffered = isNear ? ape.CartTargeted || ape.Target != null : ape.Target != null && !ape.CartTargeted;
                    if (ape.StateTime > 0.35f && (ape.Velocity.x > 1.5f || ape.StateTime > 1.5f) && (isOffered || ape.StateTime > 6f))
                    {
                        ape.PressTraverse();
                    }
                }
                else if (ape.State == ApeState.Air && ape.StateTime > 0.2f && (ape.Target != null || ape.CartTargeted))
                {
                    ape.PressTraverse();
                }
                else if (ape.State == ApeState.Ground && ape.StateTime > (ape.Target != null ? 0.2f : 0.6f))
                {
                    ape.PressTraverse();
                }
                yield return null;
            }
            ape.ExternalMove = Vector3.zero;
        }

        private static void FollowRoad(SandboxGame game, float speed)
        {
            var cart = game.Cart;
            var loop = game.Level.Loop;
            var local = cart.transform.InverseTransformPoint(loop.At(loop.Closest(cart.transform.position, out _) + LookAhead + cart.Speed * 0.45f));
            cart.Drive(Mathf.Clamp((speed - cart.Speed) * 1.5f, -0.5f, 1f), Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 20f, -1f, 1f), false);
        }

        private static IEnumerator Measure(float seconds, int players)
        {
            var frames = new List<float>(20000);
            using var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            long allocated = 0;
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                allocated += garbage.LastValue;
            }
            frames.Sort();
            float sum = 0f;
            foreach (float ms in frames)
            {
                sum += ms;
            }
            string memory = garbage.Valid ? (allocated / frames.Count).ToString(CultureInfo.InvariantCulture) + " bytes" : "not available in this build";
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[os-test] frame time with {0} orangutans: average {1:0.000} ms, middle {2:0.000} ms, 95% below {3:0.000} ms, {4} frames, garbage per frame {5}",
                players, sum / frames.Count, frames[frames.Count / 2], frames[frames.Count * 95 / 100], frames.Count, memory));
        }

        public static string Describe()
        {
            var game = SandboxGame.Instance;
            if (game == null)
            {
                return "";
            }
            var text = new StringBuilder(" players=").Append(game.Everyone.Count).Append(" waiting=").Append(game.IsWaiting)
                .Append(" timescale=").Append(Time.timeScale.ToString(CultureInfo.InvariantCulture))
                .Append(" networkObjects=").Append(UnityEngine.Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include).Length);
            foreach (var one in game.Everyone)
            {
                text.Append(one is RemoteOrangutan ? " | other " : " | own ").Append(one.State)
                    .Append(one.transform.position.ToString("0.000", CultureInfo.InvariantCulture))
                    .Append(" facing ").Append(one.Facing.ToString("0", CultureInfo.InvariantCulture));
                if (one is RemoteOrangutan other)
                {
                    text.Append(" received ").Append(other.Track.Received).Append(" dropped ").Append(other.Track.Dropped);
                }
            }
            text.Append(string.Format(CultureInfo.InvariantCulture, " | cart {0:0.000} {1:0.0} m/s {2} own seat {3} other seat {4}", game.Cart.transform.position, game.Cart.Speed,
                game.Cart.IsMirror ? "follows" : "moves here", game.Cart.OwnSeat, game.Cart.OtherSeat));
            text.Append(" | carries ").Append(game.Ape.Carried != null ? game.Ape.Carried.Type : "nothing");
            if (game.Everyone.Count > 1)
            {
                text.Append(", other ").Append(game.Everyone[1].Carried != null ? game.Everyone[1].Carried.Type : "nothing");
            }
            var props = UnityEngine.Object.FindAnyObjectByType<CoopItems>();
            var progress = UnityEngine.Object.FindAnyObjectByType<CoopProgress>();
            if (props != null)
            {
                float places = 0f;      // one number for where everything lies
                foreach (var prop in game.Level.Props)
                {
                    if (prop.Belonging != null && prop.Belonging.Worn)
                    {
                        continue;
                    }
                    places += prop.transform.position.x + prop.transform.position.y * 3f + prop.transform.position.z * 7f;
                }
                text.Append(string.Format(CultureInfo.InvariantCulture, " | props moving {0} sum {1:0.00} | stunts {2} \"{3}\" best {4} | knocked {5} job done {6}",
                    props.ActiveCount, places, progress.StuntsShown, progress.LastResult, StuntBests.Holds, game.Knocked, game.MissionDone));
            }
            if (game.Day != null)
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, " | hour {0:0.0000} speed {1:0.#} at {2}", game.Day.Hour, game.Day.Speed, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            }
            return text.ToString();
        }
    }
}
