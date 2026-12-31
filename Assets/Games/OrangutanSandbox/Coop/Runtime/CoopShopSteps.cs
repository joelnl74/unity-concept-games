using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The steps of the two-window test about buying the same thing. Written like those in CoopTestSteps, which passes them on.
    ///   counter=Books                stand at that counter and open it
    ///   buynow=0                     press the n-th thing on the list in this very frame, with the coins before and after
    ///   sellback=Books               sell what is in the hand there, when there is something
    ///   closeshop                    away from the counter
    ///   purse=note                   write down the coins, what is in the hand and what the counter says
    ///   stock=Books:0                write down every one the shop has of the n-th thing on its list
    ///   forsale=Books:0:1            wait until so many of them are for sale
    ///   reach=Books:0:1              stand beside the k-th one of them and pick it up if that is offered within a second
    ///   board                        stand at the board of the treehouse and open its page; then click=homeTile0 and click=homeConfirm
    ///   home=note                    write down the coins, what is in the save of the treehouse and what stands there
    ///   trail=cafe.wall              run along that trail of loose coins, and hop to those that are too high
    ///   loose=note                   write down the coins and which loose ones are gone in this window
    ///   click=name                   press that button of the menus; leaveAsk/askSecond is one inside another
    /// </summary>
    public static class CoopShopSteps
    {
        private static readonly string[] Verbs = { "counter", "buynow", "sellback", "closeshop", "purse", "stock", "forsale", "reach", "board", "home", "click", "trail", "loose" };

        public static bool Knows(string verb) => Array.IndexOf(Verbs, verb) >= 0;

        private static IEnumerator RunAlong(SandboxGame game, string trail)
        {
            const float Patience = 1.5f, HopTime = 0.3f;        // s for each coin
            LooseCoins loose = game.LooseCoins;
            OrangutanController ape = game.Ape;
            int[] coins = Enumerable.Range(0, loose.Count).Where(i => loose.TrailOf(i).TrailId == trail).ToArray();
            ape.Teleport(loose.PlaceOf(coins[0]) + (loose.PlaceOf(coins[0]) - loose.PlaceOf(coins[1])).normalized * 2f);
            foreach (int coin in coins)
            {
                Vector3 place = loose.PlaceOf(coin);
                for (float end = Time.time + Patience; Time.time < end && loose.IsThere(coin);)
                {
                    Vector3 way = place - ape.transform.position;
                    ape.ExternalMove = new Vector3(way.x, 0f, way.z).normalized;
                    yield return null;
                }
                ape.ExternalMove = Vector3.zero;
                if (loose.IsThere(coin))
                {
                    ape.Teleport(place + Vector3.down * 0.5f);
                    yield return new WaitForSeconds(HopTime);
                }
            }
        }

        public static IEnumerator Run(string verb, string value)
        {
            SandboxGame game = SandboxGame.Instance;
            string[] parts = value.Split(':');
            int Number(int i) => int.Parse(parts[i], CultureInfo.InvariantCulture);
            switch (verb)
            {
                case "counter":
                    yield return OpenCounter(game, parts[0]);
                    break;
                case "buynow":
                    string before = Purse(game);
                    Press("good" + value);
                    CoopTestSteps.Mark("buys now | before: " + before + " | at once: " + Purse(game));
                    break;
                case "sellback":
                    if (game.Ape.Carried == null)
                    {
                        CoopTestSteps.Mark("has nothing to sell back");
                        break;
                    }
                    game.Menus.Resume();
                    yield return null;
                    yield return OpenCounter(game, parts[0]);
                    Press("shopSell");
                    yield return null;
                    Press("shopConfirm");
                    CoopTestSteps.Mark("sells back | " + Purse(game));
                    break;
                case "trail":
                    yield return RunAlong(game, value);
                    break;
                case "loose":
                    LooseCoins loose = game.LooseCoins;
                    CoopTestSteps.Mark("loose " + value + " | " + game.Wallet.Coins + " coins | gone: " + string.Join(" ", Enumerable.Range(0, loose.Count).Where(i => !loose.IsThere(i)).Select(i => loose.TrailOf(i).TrailId + "#" + i)));
                    break;
                case "closeshop":
                    game.Menus.Resume();
                    yield return null;
                    break;
                case "purse":
                    CoopTestSteps.Mark(value + " | " + Purse(game));
                    break;
                case "stock":
                    CoopTestSteps.Mark("stock of " + value + ": " + string.Join("; ", StockOf(game, parts[0], Number(1)).Select(Describe)));
                    break;
                case "forsale":
                    yield return new WaitUntil(() => StockOf(game, parts[0], Number(1)).Count(p => p.IsForSale) == Number(2));
                    CoopTestSteps.Mark("for sale now: " + value);
                    break;
                case "reach":
                    PropItem wanted = StockOf(game, parts[0], Number(1))[Number(2)];
                    string at = Describe(wanted);
                    game.Ape.Teleport(wanted.transform.position + new Vector3(0f, 0.1f, -0.8f));
                    float end = Time.time + 1f;
                    while (Time.time < end && game.Ape.NearProp != wanted)
                    {
                        yield return null;
                    }
                    bool isOffered = game.Ape.NearProp == wanted;
                    if (isOffered)
                    {
                        game.Ape.PressInteract();
                    }
                    yield return new WaitForSeconds(1f);
                    CoopTestSteps.Mark("reaches for " + at + " | offered: " + isOffered + " | " + Purse(game));
                    break;
                case "board":
                    Transform spot = game.Home.transform.Find("Board").GetComponentInChildren<StandingArea>().transform;
                    game.Ape.Teleport(spot.TransformPoint(new Vector3(0f, 0.1f, -0.5f)));
                    yield return new WaitUntil(() => game.HomeOffer.Use == HomeUse.Plan);
                    game.Ape.PressInteract();
                    yield return new WaitUntil(() => game.IsHomeOpen);
                    yield return new WaitForSecondsRealtime(0.3f);
                    break;
                case "home":
                    CoopTestSteps.Mark(value + " | " + HomeNow(game));
                    break;
                case "click":
                    CoopTestSteps.Mark("clicks " + value);
                    Press(value);
                    yield return null;
                    break;
            }
        }

        private static ShopCounter CounterOf(string shop) => ShopCounter.Placed.First(c => c.Shop.name == shop);

        /// <summary>In the order of the level, the same in both windows.</summary>
        private static List<PropItem> StockOf(SandboxGame game, string shop, int good)
        {
            PropDefinition kind = CounterOf(shop).Shop.Goods[good].Prop;
            return game.Level.Props.Where(p => p.IsShopStock && p.Definition == kind).ToList();
        }

        private static string Describe(PropItem prop) => prop.Type + " " + (prop.IsForSale ? "for sale" : prop.Held ? "held" : "paid for") + " at " +
            prop.transform.position.ToString("0.00", CultureInfo.InvariantCulture);

        private static string Purse(SandboxGame game) => "coins " + game.Wallet.Coins + ", in the hand " + (game.Ape.Carried != null ? game.Ape.Carried.Type : "nothing") +
            ", counter says \"" + game.Menus.Shop.Status + "\"";

        private static string HomeNow(SandboxGame game)
        {
            HomeSave save = game.Home.Shown;
            return "coins " + game.Wallet.Coins + ", bought " + string.Join(" ", save.upgrades) + ", chosen " + string.Join(" ", save.variants.Select(v => v.place + "=" + v.item)) +
                ", stands there " + string.Join(" ", game.Home.Upgrades.Where(u => u.Built.activeInHierarchy).Select(u => u.Upgrade.Id));
        }

        private static IEnumerator OpenCounter(SandboxGame game, string shop)
        {
            game.Ape.Teleport(CounterOf(shop).transform.position + Vector3.up * 0.1f);
            yield return new WaitUntil(() => game.CounterInReach != null && game.CounterInReach.Shop.name == shop);
            game.Ape.PressInteract();
            yield return new WaitUntil(() => game.Menus.Screen == MenuScreen.Shop);
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private static void Press(string element)
        {
            foreach (UIDocument document in UnityEngine.Object.FindObjectsByType<UIDocument>())
            {
                VisualElement found = document.rootVisualElement;
                foreach (string part in element.Split('/'))
                {
                    found = found?.Q(part);
                }
                if (found != null)
                {
                    using NavigationSubmitEvent press = NavigationSubmitEvent.GetPooled();
                    press.target = found;
                    found.SendEvent(press);
                    return;
                }
            }
            Debug.LogError("[os-test] The menus have no " + element);
        }
    }
}
