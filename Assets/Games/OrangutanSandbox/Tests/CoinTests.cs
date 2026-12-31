using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>Loose coins, lost things, and what bins and the holes of the golf course pay: taken once, saved, and only for the player of this window.</summary>
    public class CoinTests
    {
        private const float Saved = 8f;         // the loose coins are in the save by then, s of the clock on the wall

        private CosmeticStage stage;

        private SandboxGame Game => stage.Game;
        private OrangutanController Ape => stage.Ape;
        private LooseCoins Coins => Game.LooseCoins;
        private LostAndFound Finds => Game.LostAndFound;
        private CoinRules Rules => Game.Wallet.Rules;
        private int InSave => Game.Cosmetics.Store.Current.coins;

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
            Game.Level.Area.enabled = false;        // it would fetch the orangutan back from far away
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            stage.Close();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ACoinIsTakenByTouchAndIsInTheSaveAMomentLater()
        {
            int changes = 0;
            Game.Wallet.Changed += () => changes++;
            Hover(Coins.PlaceOf(0));
            yield return null;
            Assert.IsFalse(Coins.IsThere(0));
            int first = Game.Wallet.Coins;
            Assert.AreEqual(Taken() * Coins.Config.Worth, first);
            Assert.AreEqual(Taken(), changes);
            Assert.AreEqual(0, InSave, "Writing a file for every coin would be felt in a jump");
            yield return UntilSaved();
            Assert.AreEqual(first, InSave);
            Assert.AreEqual(first, Game.Wallet.Coins, "They count twice");
            Hover(Coins.PlaceOf(0));
            yield return StyleCapture.Wait(0.2f);
            Assert.AreEqual(first, Game.Wallet.Coins, "It was taken again");
            int[] gone = Gone();
            yield return stage.Load();
            Assert.AreEqual(first, Game.Wallet.Coins, "They are gone after loading");
            CollectionAssert.AreEqual(gone, Gone(), "The same coins can be taken again after loading");
            Hover(Coins.PlaceOf(0));
            yield return StyleCapture.Wait(0.2f);
            Assert.AreEqual(first, Game.Wallet.Coins, "It pays again after loading");
        }

        [UnityTest]
        public IEnumerator CoinsJustTakenCanBePaidWithAndSurviveTheEndOfTheGame()
        {
            Hover(Coins.PlaceOf(0));
            yield return null;
            int have = Game.Wallet.Coins;
            Assert.Greater(have, 0);
            Assert.IsTrue(Game.Wallet.Pay(1));
            Assert.AreEqual(have - 1, InSave);
            int last = Enumerable.Range(0, Coins.Count).Last();
            Hover(Coins.PlaceOf(last));
            yield return null;
            int all = Game.Wallet.Coins;
            Assert.Greater(all, have - 1);
            yield return stage.Load();
            Assert.AreEqual(all, InSave, "The town closed before the coins were saved");
        }

        [UnityTest]
        public IEnumerator CoinsThatCannotBeSavedAreNotLost()
        {
            Hover(Coins.PlaceOf(0));
            yield return null;
            int have = Game.Wallet.Coins;
            LogAssert.ignoreFailingMessages = true;
            using (FileStream blocked = CosmeticStage.BlockSaving())
            {
                for (float end = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < end;)
                {
                    yield return null;
                }
                Assert.AreEqual(0, InSave);
                Assert.AreEqual(have, Game.Wallet.Coins);
            }
            yield return UntilSaved();
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(have, InSave);
        }

        [UnityTest]
        public IEnumerator EachCoinOfATrailSoundsHigher()
        {
            CoinTrail trail = Coins.TrailOf(0);
            List<float> pitches = new List<float>();
            AudioSource[] voices = Game.Audio.GetComponentsInChildren<AudioSource>();
            for (int i = 0; i < Coins.Count && Coins.TrailOf(i) == trail; i++)
            {
                if (!Coins.IsThere(i))
                {
                    continue;
                }
                int before = Taken();
                Hover(Coins.PlaceOf(i));
                yield return null;
                if (Taken() == before + 1)
                {
                    pitches.Add(voices.Where(v => v.clip != null && v.clip.name == "pickup").Max(v => v.pitch));
                }
                yield return StyleCapture.Wait(0.3f);
            }
            Debug.Log("[Coins] pitches " + string.Join(" ", pitches.Select(p => p.ToString("0.00"))));
            Assert.Greater(pitches.Count, 1);
            CollectionAssert.IsOrdered(pitches);
            Assert.Greater(pitches.Last(), pitches.First());
        }

        [UnityTest]
        public IEnumerator CoinsComeBackInTheMorningWhereNobodyLooks()
        {
            Hover(Coins.PlaceOf(0));
            yield return null;
            int[] gone = Gone();
            Assert.IsNotEmpty(gone);
            Game.Day.Hold(23f);
            yield return StyleCapture.Wait(0.5f);
            Assert.IsTrue(gone.All(i => !Coins.IsThere(i)), "It came back at night");
            Game.Day.Hold(9f);
            Hover(Coins.PlaceOf(0));
            yield return StyleCapture.Wait(4f);
            Assert.IsTrue(gone.All(i => !Coins.IsThere(i)), "It came back beside the player");
            Ape.Teleport(new Vector3(600f, 20f, 600f));
            Game.Cam.Snap();
            yield return StyleCapture.Wait(4f);
            Assert.IsTrue(gone.All(i => Coins.IsThere(i)), "It is still gone in the morning");
            yield return stage.Load();
            Assert.IsEmpty(Gone(), "The save does not know that they are back");
        }

        [UnityTest]
        public IEnumerator EveryLostThingPaysOnceForEachSave()
        {
            Assert.AreEqual(16, Finds.Total);
            Assert.AreEqual(0, Finds.Found);
            int sum = 0, count = 0;
            foreach (LostThing thing in Finds.Things)
            {
                sum += Rules.ForFinding(thing.Effort);
                Hover(thing.Point);
                yield return StyleCapture.Wait(0.1f);
                Assert.IsFalse(thing.IsThere, thing.name + " cannot be touched");
                Assert.AreEqual(++count, Finds.Found);
            }
            int loose = Taken() * Coins.Config.Worth;
            Debug.Log("[Coins] all lost things pay " + sum);
            yield return UntilSaved();
            Assert.AreEqual(sum + loose, Game.Wallet.Coins);
            PanelShot.Stay(1280, 720);
            yield return StyleCapture.Wait(0.3f);
            StyleCapture.Shot("all_found", 1280, 720);
            PanelShot.Release();
            yield return stage.Load();
            Assert.AreEqual(16, Finds.Found, "They are not saved");
            Assert.IsTrue(Finds.Things.All(t => !t.IsThere));
            Hover(Finds.Things[0].Point);
            yield return UntilSaved();
            Assert.AreEqual(sum + Taken() * Coins.Config.Worth, Game.Wallet.Coins, "It pays again");
        }

        [UnityTest]
        public IEnumerator ALostThingThatCannotBeSavedStays()
        {
            LostThing thing = Finds.Things[0];
            LogAssert.ignoreFailingMessages = true;
            using (FileStream blocked = CosmeticStage.BlockSaving())
            {
                Hover(thing.Point);
                yield return StyleCapture.Wait(0.3f);
                Assert.IsTrue(thing.IsThere);
                Assert.AreEqual(0, Finds.Found);
            }
            LogAssert.ignoreFailingMessages = false;
            for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && thing.IsThere;)
            {
                Hover(thing.Point);
                yield return null;
            }
            Assert.IsFalse(thing.IsThere);
        }

        [UnityTest]
        public IEnumerator ACoinThatTheOtherPlayerTouchesIsTakenForBothAndALostThingIsNot()
        {
            FakeOrangutan other = new GameObject("Other").AddComponent<FakeOrangutan>();
            Game.Join(other);
            Ape.Teleport(new Vector3(600f, 20f, 600f));
            yield return null;
            int own = 0;
            Game.Feedback.Rewarded += _ => own++;
            other.transform.position = Coins.PlaceOf(0);
            yield return StyleCapture.Wait(0.3f);
            Assert.IsFalse(Coins.IsThere(0), "It still hangs where the other has just taken it");
            Assert.AreEqual(Taken() * Coins.Config.Worth, Game.Wallet.Coins);
            Assert.AreEqual(Rules.FriendReason, Game.Wallet.Reason);
            Assert.AreEqual(0, own, "The controller shakes for a coin far away");
            int taken = Taken();
            other.transform.position = Finds.Things[0].Point;
            yield return StyleCapture.Wait(0.3f);
            Assert.AreEqual(0, Finds.Found);
            Assert.IsTrue(Finds.Things[0].IsThere, "Everybody finds these for themselves");
            Game.Leave(other);
            Object.Destroy(other.gameObject);
            yield return StyleCapture.Wait(0.2f);
            Ape.Teleport(Coins.PlaceOf(0) + new Vector3(0f, 0f, 3f));
            yield return null;
            Assert.GreaterOrEqual(Taken(), taken);
            yield return UntilSaved();
            int[] gone = Gone();
            yield return stage.Load();
            CollectionAssert.AreEqual(gone, Gone());
        }

        [UnityTest]
        public IEnumerator AnEmptyCanPaysInABinButNotTwiceInARow()
        {
            PropItem can = Game.Level.Props.First(p => p.Drink != null && !p.IsShopStock);
            RewardSpot bin = RewardSpot.Placed.First(s => s.Kind == RewardKind.Deposit && s.GetComponent<PropItem>() != null);
            int paid = 0;
            Game.GetComponentInChildren<RewardSpots>().Paid += (spot, coins) => paid += coins;
            yield return PutInto(can, bin, false);
            Assert.AreEqual(0, paid, "A full can paid");
            yield return PutInto(can, bin, true);
            Assert.AreEqual(Rules.Deposit, paid);
            Assert.Less(Vector3.Distance(can.transform.position, can.Home), 0.3f, "The can is still in the bin");
            Assert.IsFalse(can.Drink.IsEmpty, "There is no new can where it came from");
            yield return PutInto(can, bin, true);
            Assert.AreEqual(Rules.Deposit, paid, "One can is a mint");
            PropItem apple = Game.Level.Props.First(p => p.Type == "Apple" && !p.IsShopStock);
            yield return PutInto(apple, bin, false);
            Assert.AreEqual(Rules.Deposit, paid, "An apple paid");
        }

        [UnityTest]
        public IEnumerator SomethingThrownIntoTheHolePaysOnceInAWhile()
        {
            PropItem apple = Game.Level.Props.First(p => p.Type == "Apple" && !p.IsShopStock);
            RewardSpot[] holes = RewardSpot.Placed.Where(s => s.Kind == RewardKind.Hole).ToArray();
            Assert.AreEqual(3, holes.Length);
            int paid = 0;
            Game.GetComponentInChildren<RewardSpots>().Paid += (spot, coins) => paid += coins;
            yield return ThrowInto(apple, holes[0], Rules.HoleDistance * 0.4f);
            Assert.AreEqual(0, paid, "It was only put down there");
            yield return ThrowInto(apple, holes[0], Rules.HoleDistance + 2f);
            Assert.AreEqual(Rules.Hole, paid);
            yield return ThrowInto(apple, holes[0], Rules.HoleDistance + 2f);
            Assert.AreEqual(Rules.Hole, paid, "The same hole paid twice in a row");
            yield return ThrowInto(apple, holes[1], Rules.HoleDistance + 2f);
            Assert.AreEqual(Rules.Hole * 2, paid);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator NothingIsAllocatedWhileCoinsTurn()
        {
            using GarbageWatch watch = new GarbageWatch();
            yield return StyleCapture.Wait(2.5f);
            yield return watch.Run(240, () => Ape.ExternalMove = Quaternion.Euler(0f, Time.time * 60f, 0f) * Vector3.forward * 0.5f);
            Debug.Log("[Coins] " + watch.Describe());
            CollectionAssert.IsEmpty(watch.Habits.Where(m => m.Contains("Coin") || m.Contains("Lost") || m.Contains("Reward") || m.Contains("Wallet")), watch.Describe());
            Assert.Greater(watch.Seen, 0, "This measures nothing");
        }

        /// <summary>With a full save. The rest of the work, up to a tenth of a second on a slow disk, is done beside the game.</summary>
        [UnityTest]
        public IEnumerator SavingHoldsUpNoFrame()
        {
            stage.GiveAll();
            ProfileStore store = Game.Cosmetics.Store;
            store.Commit(profile =>
            {
                for (int i = 0; i < Coins.Count; i++)
                {
                    profile.MarkCoin(Coins.TrailOf(i).TrailId, i % 8, true);
                }
                profile.AddCoins(5000);
            });
            LostThing[] things = Finds.Things.ToArray();
            List<double> held = new List<double>(), whole = new List<double>();
            System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < 48; i++)
            {
                ProfileStore.FinishWriting();       // or it would only be put behind the one before
                yield return null;
                watch.Restart();
                bool isDone = i < things.Length ? Game.Wallet.AddFind(things[i].Find.Id, 10) : i % 2 == 0 ? Game.Wallet.Pay(1) : Game.Wallet.Add(1);
                held.Add(watch.Elapsed.TotalMilliseconds);
                Assert.IsTrue(isDone);
                ProfileStore.FinishWriting();
                whole.Add(watch.Elapsed.TotalMilliseconds);
            }
            held.Sort();
            whole.Sort();
            Debug.Log("[Coins] finds and purchases hold up a frame for " + held[24].ToString("0.00") + " ms, 9 of 10 below " + held[43].ToString("0.00") + ", at most " + held[47].ToString("0.00") + "; with the disk " + whole[24].ToString("0.0") + ", at most " + whole[47].ToString("0.0"));
            Assert.Less(held[43], 4.0, "This is felt");
            Assert.AreEqual(16, store.Current.found.Count);
        }

        /// <summary>Saving goes by the clock on the wall, and the tests run faster than that.</summary>
        private IEnumerator UntilSaved()
        {
            for (float end = Time.realtimeSinceStartup + Saved; InSave != Game.Wallet.Coins && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }
        }

        private int[] Gone() => Enumerable.Range(0, Coins.Count).Where(i => !Coins.IsThere(i)).ToArray();

        private int Taken() => Enumerable.Range(0, Coins.Count).Count(i => !Coins.IsThere(i));

        /// <summary>With its middle at a point, also in the air: only for a frame or two.</summary>
        private void Hover(Vector3 point)
        {
            Ape.Teleport(point - (Ape.Centre - Ape.transform.position));
            Physics.SyncTransforms();
        }

        private IEnumerator PutInto(PropItem prop, RewardSpot bin, bool isEmpty)
        {
            Vector3 side = Vector3.back * 1.1f;
            Ape.Teleport(bin.transform.position + side + Vector3.up * 0.1f);
            yield return StyleCapture.Wait(0.4f);
            Assert.IsTrue(Ape.Receive(prop));
            if (isEmpty)
            {
                prop.Drink.Empty();
            }
            yield return null;
            Ape.Forget(prop);
            prop.Body.position = prop.transform.position = bin.Opening + Vector3.up * 0.2f;
            prop.Body.linearVelocity = Vector3.down;
            yield return StyleCapture.Wait(0.6f);
        }

        private IEnumerator ThrowInto(PropItem prop, RewardSpot hole, float from)
        {
            Ape.Teleport(hole.transform.position + Vector3.right * from + Vector3.up * 0.3f);
            yield return StyleCapture.Wait(0.4f);
            Assert.IsTrue(Ape.Receive(prop));
            yield return null;
            Ape.Forget(prop);
            prop.Body.position = prop.transform.position = hole.Opening + Vector3.up * 0.3f + Vector3.right * 0.2f;
            prop.Body.linearVelocity = Vector3.left;
            yield return StyleCapture.Wait(0.6f);
        }
    }
}
