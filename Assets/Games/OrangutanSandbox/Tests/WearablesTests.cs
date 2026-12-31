using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Move = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace OrangutanSandbox.Tests
{
    /// <summary>Everything that can be worn: the sunglasses from the start, five places on the body, and each item found or earned where it is.</summary>
    public class WearablesTests
    {
        private static readonly Vector3 Street = new Vector3(-57f, 0.3f, 2f);

        private CosmeticStage stage;

        private OrangutanController Ape => stage.Ape;
        private SandboxGame Game => stage.Game;
        private PlayerCosmetics Cosmetics => stage.Cosmetics;
        private CosmeticDefinition Sunglasses => stage.Item("eyes.sunglasses");

        [UnitySetUp]
        public IEnumerator Open()
        {
            stage = new CosmeticStage();
            yield return stage.Open();
        }

        [TearDown]
        public void Close()
        {
            PanelShot.Release();
            stage.Close();
        }

        [UnityTest]
        public IEnumerator TheSunglassesAreOnFromTheStartAndCanComeOffForGood()
        {
            Assert.AreSame(Sunglasses, Cosmetics.Worn(CosmeticSlot.Eyes));
            AssertGlasses(true);
            Assert.IsFalse(File.Exists(Cosmetics.Store.FilePath), "Starting the game wrote a save");

            yield return stage.StandAt(Street, 90f);
            stage.OpenClothes();
            UiPress.Submit(stage.Part<Button>("wardrobeTab1"));
            Game.Menus.Backpack.First.Focus();
            Assert.AreEqual(CosmeticSlot.Eyes, Game.Menus.Backpack.Wardrobe.Slot);
            Assert.AreSame(Sunglasses, Game.Menus.Backpack.Wardrobe.Chosen.Item);
            Assert.AreEqual("Equipped", stage.Part<Button>("wardrobeEquip").text);
            UiPress.Move(stage.Menus, Move.Left);
            AssertGlasses(false);
            yield return CosmeticStage.Settle(0.1f);      // the menu ignores a second Back right after the first
            UiPress.Cancel(stage.Menus);
            AssertGlasses(true);        // it was only a look

            stage.OpenClothes();
            Assert.AreEqual(CosmeticSlot.Eyes, Game.Menus.Backpack.Wardrobe.Slot, "It opens where it was closed");
            UiPress.Move(stage.Menus, Move.Left);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            Game.Menus.Resume();
            AssertGlasses(false);
            Assert.IsNull(Cosmetics.Worn(CosmeticSlot.Eyes));

            yield return stage.Load();
            AssertGlasses(false);
            Assert.IsTrue(Cosmetics.Wear(CosmeticSlot.Eyes, Sunglasses));
            AssertGlasses(true);
            yield return stage.Load();
            AssertGlasses(true);
        }

        [UnityTest]
        public IEnumerator ASaveFromBeforeTheSunglassesKeepsThemOn()
        {
            Cosmetics.Store.Commit(p =>
            {
                p.Add(CosmeticStage.CapId);
                p.Wear(CosmeticSlot.Head, CosmeticStage.CapId);
            });
            yield return stage.Load();
            AssertGlasses(true);
            Assert.AreSame(stage.Cap, stage.Wearer.At(CosmeticSlot.Head).Item);
        }

        [UnityTest]
        public IEnumerator EverythingCanBeWornAtOnceAndComesOffWithoutATrace()
        {
            string before = Shown();
            int children = Ape.GetComponentsInChildren<Transform>(true).Length;
            stage.GiveAll();
            foreach (CosmeticDefinition item in Cosmetics.Catalog.Items)
            {
                Assert.IsTrue(Cosmetics.Wear(item.Slot, item), item.name);
                WornCosmetic worn = stage.Wearer.At(item.Slot);
                Assert.AreSame(item, worn.Item);
                Assert.AreEqual(item.IsBuiltIn ? 0 : 1 + item.OtherPieces.Count, worn.Pieces.Count, item.name);
                foreach (GameObject piece in worn.Pieces)
                {
                    Assert.IsEmpty(piece.GetComponentsInChildren<Collider>(true), item.name);
                    Assert.IsTrue(piece.transform.IsChildOf(Ape.transform));
                    Assert.Less(Vector3.Distance(piece.GetComponentInChildren<Renderer>().bounds.center, Ape.Centre), 1.1f, piece.name + " floats");
                }
                foreach (string part in item.HiddenParts)
                {
                    Assert.IsFalse(Part(part).enabled, item.name + " shows " + part);
                }
                Assert.AreEqual(item == Sunglasses || item.Slot != CosmeticSlot.Eyes && stage.Wearer.At(CosmeticSlot.Eyes)?.Item == Sunglasses, Part("HeadGlasses").enabled, item.name);
            }
            Assert.IsTrue(Cosmetics.Wear(CosmeticSlot.Feet, stage.Item("feet.blue_sneakers")));
            CosmeticDefinition apron = Cosmetics.Catalog.Items.First(i => i.Slot == CosmeticSlot.Torso && i.OtherPieces.Count > 0);
            Assert.IsTrue(Cosmetics.Wear(CosmeticSlot.Torso, apron));
            Transform shoe = stage.Wearer.At(CosmeticSlot.Feet).Pieces[1].transform;
            Assert.IsTrue(shoe.IsChildOf(Part("FootR").transform), "The right shoe is on " + shoe.parent.name);
            Assert.IsTrue(stage.Wearer.At(CosmeticSlot.Torso).Pieces[1].transform.IsChildOf(Part("Pelvis").transform));
            yield return null;

            foreach (CosmeticSlot slot in System.Enum.GetValues(typeof(CosmeticSlot)))
            {
                Assert.IsTrue(Cosmetics.Wear(slot, null));
            }
            Cosmetics.Wear(CosmeticSlot.Eyes, Sunglasses);
            yield return null;
            Assert.AreEqual(before, Shown());
            Assert.AreEqual(children, Ape.GetComponentsInChildren<Transform>(true).Length, "Something was left on the body");
        }

        [UnityTest]
        public IEnumerator ThePackIsPutAwayWhileDriving()
        {
            stage.GiveAll();
            Cosmetics.Wear(CosmeticSlot.Back, stage.Item("back.trail_pack"));
            GameObject pack = stage.Wearer.At(CosmeticSlot.Back).Pieces[0];
            yield return null;
            Assert.IsTrue(pack.activeInHierarchy);
            Ape.SitInCart();
            yield return null;
            yield return null;
            Assert.IsFalse(pack.activeInHierarchy, "It sticks through the seat");
            Cosmetics.Preview(CosmeticSlot.Back, stage.Item("back.trail_pack"));
            yield return null;
            Assert.IsTrue(pack.activeInHierarchy, "It cannot be seen in the wardrobe");
            Cosmetics.EndPreview();
            yield return null;
            Assert.IsFalse(pack.activeInHierarchy);
            Ape.Teleport(Street);
            yield return null;
            yield return null;
            Assert.IsTrue(pack.activeInHierarchy, "It was left in the cart");
        }

        [UnityTest]
        public IEnumerator NoHandAboveTheEyesUnderAWideBrim()
        {
            Vector3 far = new Vector3(600f, 20f, 600f);     // nobody to wave at
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = far + Vector3.down * 0.5f;
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            Game.Level.Area.enabled = false;        // it would fetch the orangutan back
            OrangutanPose pose = stage.Wearer.Pose;
            stage.GiveAll();
            Assert.IsTrue(Cosmetics.Wear(CosmeticSlot.Head, stage.Item("head.hard_hat")));
            Assert.IsFalse(pose.HasWideHat);
            Assert.IsTrue(Cosmetics.Wear(CosmeticSlot.Head, stage.Item("head.straw_hat")));
            Assert.IsTrue(pose.HasWideHat);
            yield return stage.StandAt(far + Vector3.up * 0.1f, 0f);
            HashSet<IdleAct> seen = new HashSet<IdleAct>();
            HashSet<string> scratches = new HashSet<string>();      // by a clip
            Time.captureFramerate = 30;
            for (float end = Time.time + 90f; Time.time < end;)
            {
                yield return null;
                seen.Add(pose.Act);
                if (pose.Playing != null)
                {
                    scratches.Add(pose.Playing.name);
                }
            }
            Assert.Greater(seen.Count + scratches.Count, 4, "It did next to nothing: " + string.Join(", ", seen) + ", " + string.Join(", ", scratches));
            Assert.IsFalse(scratches.Contains("ActIdleHead"), "It scratches its head through the hat");
            Assert.IsFalse(seen.Contains(IdleAct.LookOut), "The fingers go through the brim");

            Assert.IsTrue(Cosmetics.Wear(CosmeticSlot.Head, null));
            Assert.IsFalse(pose.HasWideHat);
            for (float end = Time.time + 240f; Time.time < end && pose.Act != IdleAct.LookOut;)
            {
                yield return null;
            }
            Assert.AreEqual(IdleAct.LookOut, pose.Act, "It never looks out without a hat either");
            Object.Destroy(floor);
        }

        [UnityTest]
        public IEnumerator EveryHiddenItemCanBeTakenWhereItLies()
        {
            Assert.AreEqual(5, CosmeticPickup.Placed.Count);
            foreach (CosmeticPickup pickup in CosmeticPickup.Placed.ToArray())
            {
                Transform place = pickup.transform;
                Vector3 spot = pickup.Point + place.forward * 1.15f;
                Assert.IsTrue(Physics.Raycast(spot + Vector3.up * 1.2f, Vector3.down, out RaycastHit ground, 4f, Layers.World), pickup.name);
                yield return stage.StandAt(ground.point + Vector3.up * 0.1f, place.eulerAngles.y + 180f);
                Assert.AreEqual(CollectVerdict.Granted, CollectRules.Check(Ape, pickup, Cosmetics.Config), pickup.name + " from " + Ape.transform.position + " " + Ape.State);
                Ape.PressInteract();
                Assert.IsTrue(Cosmetics.Owns(pickup.Item), pickup.name);
                Assert.AreEqual(MenuScreen.Found, Game.Menus.Screen);
                Game.Menus.Resume();
                yield return null;
                Assert.IsFalse(pickup.IsShown, pickup.name);
            }
        }

        [UnityTest]
        public IEnumerator ThreePiecesOfFruitEarnTheApron()
        {
            DeliveryObjective basket = Objective<DeliveryObjective>("torso.market_apron");
            yield return stage.StandAt(basket.Zone + basket.transform.forward * 2.5f, 0f);
            yield return Told(basket);
            List<PropItem> fruit = Game.Level.Props.Where(p => p.Type == "Apple" && !p.IsShopStock).Take(3).ToList();
            PropItem wrong = Game.Level.Props.First(p => p.Type == "Bucket" && !p.IsShopStock);
            yield return Drop(wrong, basket.Zone);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual(0, basket.Delivered, "A bucket is no fruit");
            wrong.SendHome();
            for (int i = 0; i < fruit.Count; i++)
            {
                Assert.IsFalse(Cosmetics.Owns(basket.Item));
                yield return Drop(fruit[i], basket.Zone);
                yield return InputStage.Until(() => basket.Delivered == i + 1, 6f);
                Assert.AreEqual(i + 1, basket.Delivered, "It is at " + fruit[i].Centre);
                if (i == 0)
                {
                    fruit[i].SendHome();        // a gull, or somebody tidy
                }
            }
            yield return Earned(basket, MenuScreen.Found);
        }

        [UnityTest]
        public IEnumerator TheToolboxOnTheRoofEarnsThePack()
        {
            DeliveryObjective bench = Objective<DeliveryObjective>("back.trail_pack");
            PropItem box = Game.Level.Props.Single(p => p.Type == "Toolbox" && !p.IsShopStock);
            yield return stage.StandAt(box.transform.position + new Vector3(0f, 0.1f, -1.1f), 0f);
            Assert.AreEqual(ApeState.Ground, Ape.State);
            Assert.Greater(Ape.transform.position.y, 7f, "The toolbox is not on the roof");
            Ape.PressInteract();
            Assert.AreSame(box, Ape.Carried);
            Assert.AreEqual(0, bench.Delivered);
            yield return stage.StandAt(bench.transform.position + bench.transform.forward * 1.6f + Vector3.up * 0.2f, bench.transform.eulerAngles.y + 180f);
            Assert.AreSame(box, Ape.Carried);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual(0, bench.Delivered, "Still in the hand");
            Ape.PressInteract();
            yield return Earned(bench, MenuScreen.Found);
        }

        [UnityTest]
        public IEnumerator WhatToDoIsSaidOnTheWayInAndNotAtTheStart()
        {
            LapObjective lap = Objective<LapObjective>("head.fairway_visor");
            yield return StyleCapture.Wait(1f);
            CollectionAssert.IsEmpty(Game.Hud.Toasts.History.Where(t => t.Text == lap.TaskText), "The game starts with a job");
            Ape.Teleport(Street + Vector3.right * 14f);
            yield return StyleCapture.Wait(0.3f);
            Ape.Teleport(lap.transform.position + lap.transform.forward * 2f + Vector3.up * 0.2f);
            yield return Told(lap);
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual(1, Game.Hud.Toasts.History.Count(t => t.Text == lap.TaskText));
        }

        [UnityTest]
        public IEnumerator WhatToDoCanBeReadInTheLogAtEverySize([Values(100, 150)] int text)
        {
            foreach (CosmeticObjective objective in CosmeticObjective.Placed)
            {
                Game.Toast(objective.TaskText, ConceptGames.ToastKind.Info, 1f);
            }
            yield return StyleCapture.Wait(1.5f);
            Game.Options.TextSize = text;
            Game.ToggleMenu();
            UiPress.Submit(stage.Part<Button>("openLog"));
            Assert.AreEqual(MenuScreen.Log, Game.Menus.Screen);
            foreach (Vector2Int size in new[] { new Vector2Int(1280, 800), new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
            {
                PanelShot.Stay(size.x, size.y);
                yield return CosmeticStage.Settle(0.4f);
                CollectionAssert.IsEmpty(UiScreen.Problems(stage.Menus, stage.Part<VisualElement>("safe").worldBound), size.ToString());
            }
            Game.Menus.Resume();
        }

        [UnityTest]
        public IEnumerator AFullLapAndParkingEarnTheVisor()
        {
            LapObjective lap = Objective<LapObjective>("head.fairway_visor");
            LoopPath loop = Game.Level.Loop;
            float start = loop.Closest(lap.Parking, out _);
            yield return Ride(start, start + loop.Length * 0.4f);
            Assert.Less(lap.Lap, 0.01f, "The cart went round without the orangutan");
            Ape.SitInCart();
            yield return null;
            yield return Ride(start, start + loop.Length * 0.6f);
            Assert.AreEqual(0.6f, lap.Lap, 0.03f);
            Set(start);                             // R, or a shortcut: neither helps nor hurts
            yield return null;
            yield return null;
            Assert.AreEqual(0.6f, lap.Lap, 0.03f);
            Set(start + loop.Length * 0.6f);
            yield return null;
            yield return Ride(start + loop.Length * 0.6f, start + loop.Length);
            Assert.Greater(lap.Lap, 0.95f);
            Assert.IsFalse(Cosmetics.Owns(lap.Item), "Not parked yet");
            Game.Cart.Body.linearVelocity = Vector3.zero;
            for (float end = Time.time + 6f; Time.time < end && !Cosmetics.Owns(lap.Item);)
            {
                Set(start);
                yield return null;
            }
            yield return Earned(lap, MenuScreen.Found);

            IEnumerator Ride(float from, float to)
            {
                for (float s = from; s < to; s += 2f)
                {
                    Set(s);
                    yield return null;
                }
                Set(to);
                yield return null;
            }

            void Set(float s)
            {
                Game.Cart.Place(loop.At(s) + Vector3.up * 0.3f, Quaternion.LookRotation(loop.At(s + 1f) - loop.At(s)));
            }
        }

        [UnityTest]
        public IEnumerator TheStuntEarnsTheSneakersWithoutAMenuInTheWay()
        {
            StuntObjective stunt = Objective<StuntObjective>("feet.blue_sneakers");
            yield return null;
            Ape.SitInCart();
            Game.OnLeapFromCart(20f);
            for (int i = 0; i < Game.Rules.StuntMinHolds; i++)
            {
                Game.OnGrab(Game.Level.Grips[0], Vector3.zero);
            }
            Assert.IsTrue(Game.OnEnterCart(true));
            yield return Earned(stunt, MenuScreen.None);
            StringAssert.Contains("Blue Sneakers earned", Game.Hud.Toasts.History[Game.Hud.Toasts.History.Count - 1].Text);
        }

        [UnityTest]
        public IEnumerator WhatIsEarnedIsAskedToBeSavedUntilItIs()
        {
            StuntObjective stunt = Objective<StuntObjective>("feet.blue_sneakers");
            using (CosmeticStage.BlockSaving())
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                Assert.IsFalse(Cosmetics.Earn(stunt.Item, true));
                Assert.IsFalse(Game.Menus.IsOpen);
                yield return null;
                Assert.IsTrue(stunt.IsOpen, "It is gone without being saved");
            }
            Assert.IsTrue(Cosmetics.Earn(stunt.Item, false));
            Assert.IsTrue(Cosmetics.Earn(stunt.Item, false));
            Assert.AreEqual(1, Cosmetics.Store.Current.owned.Count);
        }

        private string All(CosmeticSlot slot)
        {
            int count = Cosmetics.Catalog.Items.Count(i => i.Slot == slot);
            return count + " of " + count;
        }

        [UnityTest]
        public IEnumerator TheTabsWorkWithKeysShouldersAndMouse()
        {
            stage.GiveAll();
            yield return stage.StandAt(Street, 90f);
            stage.OpenClothes();
            Assert.AreEqual(CosmeticSlot.Head, Game.Menus.Backpack.Wardrobe.Slot);
            StringAssert.Contains(All(CosmeticSlot.Head), stage.Part<Label>("wardrobeCount").text);
            UiPress.Move(stage.Menus, Move.Up);
            Assert.AreEqual("wardrobeTab0", UiPress.Focused(stage.Menus).name);
            UiPress.Move(stage.Menus, Move.Right);
            Assert.AreEqual("wardrobeTab1", UiPress.Focused(stage.Menus).name);
            StringAssert.Contains(All(CosmeticSlot.Eyes), stage.Part<Label>("wardrobeCount").text);
            UiPress.Move(stage.Menus, Move.Down);
            Assert.AreSame(Game.Menus.Backpack.Wardrobe.Chosen, UiPress.Focused(stage.Menus));
            UiPress.Move(stage.Menus, Move.Up);
            UiPress.Move(stage.Menus, Move.Right);
            UiPress.Move(stage.Menus, Move.Right);
            UiPress.Move(stage.Menus, Move.Down);
            Assert.AreEqual(CosmeticSlot.Back, Game.Menus.Backpack.Wardrobe.Slot);
            UiPress.Move(stage.Menus, Move.Right);
            Assert.IsNotNull(stage.Wearer.At(CosmeticSlot.Back));
            yield return CosmeticStage.Settle(1f);
            Vector3 toCamera = Game.Cam.Cam.transform.position - Ape.Centre;
            Assert.Greater(Vector3.Angle(toCamera, Quaternion.Euler(0f, Ape.Facing, 0f) * Vector3.forward), 90f, "A pack is seen from behind");
            UiPress.Submit(stage.Part<Button>("wardrobeTab4"));
            Assert.AreEqual(CosmeticSlot.Feet, Game.Menus.Backpack.Wardrobe.Slot);
            Assert.IsNull(stage.Wearer.At(CosmeticSlot.Back), "What was only tried on stayed on");
            stage.Part<Button>("wardrobeTab4").Focus();
            UiPress.Move(stage.Menus, Move.Right);
            Assert.AreEqual(CosmeticSlot.Head, Game.Menus.Backpack.Wardrobe.Slot, "It goes round");
            Game.Menus.TurnPage(1);
            Assert.AreEqual(BackpackTab.Collection, Game.Menus.Backpack.Tab, "The shoulders turn the pages of the backpack");
            Game.Menus.TurnPage(-1);
            Assert.AreEqual(CosmeticSlot.Head, Game.Menus.Backpack.Wardrobe.Slot);
            Game.Menus.Resume();
        }

        [UnityTest]
        public IEnumerator EveryPageCanBeReadAtEverySize([Values(1280, 1920)] int width, [Values(100, 150)] int text, [Values(false, true)] bool contrast)
        {
            PanelShot.Stay(width, width * 9 / 16);
            Game.Options.TextSize = text;
            Game.Options.HighContrast = contrast;
            stage.GiveAll();
            stage.OpenClothes();
            for (int i = 0; i < Cosmetics.Catalog.Slots.Count; i++)
            {
                UiPress.Submit(stage.Part<Button>("wardrobeTab" + i));
                yield return CosmeticStage.Settle(0.4f);
                CollectionAssert.IsEmpty(UiScreen.Problems(stage.Menus, stage.Part<VisualElement>("safe").worldBound), Game.Menus.Backpack.Wardrobe.Slot.ToString());
            }
            Game.Menus.Resume();
        }

        private T Objective<T>(string id) where T : CosmeticObjective => (T)CosmeticObjective.Placed.Single(o => o.Item.Id == id);

        private IEnumerator Told(CosmeticObjective objective)
        {
            yield return InputStage.Until(() => Game.Hud.Toasts.History.Any(t => t.Text == objective.TaskText), 3f);
            Assert.IsTrue(Game.Hud.Toasts.History.Any(t => t.Text == objective.TaskText), "Nobody says what to do");
        }

        private IEnumerator Earned(CosmeticObjective objective, MenuScreen screen)
        {
            Assert.IsTrue(objective.IsOpen || Cosmetics.Owns(objective.Item));
            for (float end = Time.realtimeSinceStartup + 20f; Time.realtimeSinceStartup < end && !Cosmetics.Owns(objective.Item);)
            {
                yield return null;
            }
            Assert.IsTrue(Cosmetics.Owns(objective.Item));
            Assert.AreEqual(screen, Game.Menus.Screen);
            Game.Menus.Resume();
            yield return null;
            Assert.IsFalse(objective.IsOpen, "It is still on show");
            yield return StyleCapture.Wait(1f);
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen, "It was given twice");
            Assert.AreEqual(1, Cosmetics.Store.Current.owned.Count(id => id == objective.Item.Id));
        }

        private static IEnumerator Drop(PropItem prop, Vector3 into)
        {
            prop.PickUp(prop.transform.parent);
            prop.Release(into + Vector3.up * 0.7f, Vector3.zero);
            yield return null;
        }

        private void AssertGlasses(bool areOn)
        {
            Assert.AreEqual(areOn, Part("HeadGlasses").enabled, "The glasses");
            Assert.IsTrue(Part("HeadEyes").enabled, "The eyes");
            Assert.AreEqual(areOn, stage.Wearer.At(CosmeticSlot.Eyes) != null);
        }

        private Renderer Part(string name) => stage.Wearer.Pose.GetComponentsInChildren<Renderer>(true).Single(r => r.name == name);

        private string Shown() => string.Join(",", Ape.GetComponentsInChildren<Renderer>(true).Where(r => !r.name.StartsWith("Hand")).Select(r => r.name + (r.enabled ? "+" : "-")).OrderBy(n => n));
    }
}
