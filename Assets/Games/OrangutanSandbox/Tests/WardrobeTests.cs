using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Move = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace OrangutanSandbox.Tests
{
    /// <summary>C02: trying on, wearing and taking off the Harbor Cap, and that wearing it changes nothing but the look.</summary>
    public class WardrobeTests
    {
        private static readonly Vector3 Street = new Vector3(-57f, 0.3f, 2f);

        private CosmeticStage stage;

        private OrangutanController Ape => stage.Ape;
        private SandboxGame Game => stage.Game;
        private PlayerCosmetics Cosmetics => stage.Cosmetics;
        private CosmeticDefinition Saved
        {
            get
            {
                ProfileStore disk = new ProfileStore(ProfileStore.Folder);
                disk.Load();
                return Cosmetics.Catalog.Find(disk.Current.WornAt(CosmeticSlot.Head));
            }
        }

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
        public IEnumerator KeepingItForLaterChangesNothingOnTheBody()
        {
            yield return stage.StandAtCrate();
            Ape.PressInteract();
            Assert.AreEqual("foundEquip", UiPress.Focused(stage.Menus).name);
            StringAssert.Contains("Harbor Cap found", stage.Part<Label>("foundTitle").text);
            UiPress.Cancel(stage.Menus);
            Assert.AreEqual(MenuScreen.None, Game.Menus.Screen);
            Assert.IsNull(Saved);
            AssertBare();
            yield return CosmeticStage.Settle(0.1f);
            Assert.IsTrue(Game.Cam.enabled, "The camera was not given back");

            Game.ToggleMenu();
            UiPress.Submit(stage.Part<Button>("openWardrobe"));
            Assert.AreEqual(MenuScreen.Wardrobe, Game.Menus.Screen);
            Assert.AreSame(stage.Cap, Game.Menus.Wardrobe.Chosen.Item, "The wardrobe opens with what is new");
            Assert.AreEqual("Found at the marina", stage.Part<Label>("wardrobeSource").text);
        }

        [UnityTest]
        public IEnumerator LookingIsNotWearing()
        {
            int told = 0;
            Cosmetics.WornChanged += (_, _) => told++;
            yield return OpenWardrobe();
            Assert.AreEqual("tile0", UiPress.Focused(stage.Menus).name, "It opens with what is worn");
            UiPress.Move(stage.Menus, Move.Right);
            Assert.AreEqual("tile1", UiPress.Focused(stage.Menus).name);
            AssertWorn();
            Assert.IsNull(Saved);
            Assert.AreEqual(0, told, "A preview was told to the other players");
            UiPress.Cancel(stage.Menus);
            Assert.AreEqual(MenuScreen.Pause, Game.Menus.Screen);
            Assert.AreEqual("openWardrobe", UiPress.Focused(stage.Menus).name);
            AssertBare();
            Assert.AreEqual(0, told);
        }

        [UnityTest]
        public IEnumerator EquipKeepsItAndNoneTakesItOff()
        {
            List<CosmeticDefinition> told = new List<CosmeticDefinition>();
            Cosmetics.WornChanged += (_, item) => told.Add(item);
            yield return OpenWardrobe();
            UiPress.Move(stage.Menus, Move.Right);
            UiPress.Move(stage.Menus, Move.Down);
            Assert.AreEqual("wardrobeEquip", UiPress.Focused(stage.Menus).name);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            Assert.AreSame(stage.Cap, Saved);
            UiPress.Move(stage.Menus, Move.Right);
            Assert.AreEqual("wardrobeBack", UiPress.Focused(stage.Menus).name);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            Game.Menus.Resume();
            AssertWorn();
            Assert.IsFalse(ConceptRuntime.Paused);

            yield return stage.Load();
            AssertWorn();
            Cosmetics.WornChanged += (_, item) => told.Add(item);
            Game.ToggleMenu();
            UiPress.Submit(stage.Part<Button>("openWardrobe"));
            Assert.AreEqual("tile1", UiPress.Focused(stage.Menus).name);
            UiPress.Move(stage.Menus, Move.Left);
            Assert.AreEqual("Take off", stage.Part<Button>("wardrobeEquip").text);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            Assert.IsNull(Saved);
            Assert.IsTrue(Cosmetics.Store.Current.Owns(CosmeticStage.CapId), "Taking it off lost it");
            Game.Menus.Resume();
            AssertBare();
            Assert.AreEqual(2, told.Count);
            Assert.AreSame(stage.Cap, told[0]);
            Assert.IsNull(told[1]);
        }

        [UnityTest]
        public IEnumerator TheMouseChoosesWithAClickOnly()
        {
            yield return OpenWardrobe();
            CosmeticTile cap = stage.Part<CosmeticTile>("tile1"), none = stage.Part<CosmeticTile>("tile0");
            Click(cap);
            AssertWorn();
            Assert.IsNull(Saved);
            none.Focus();       // the mouse passes over it on its way to the button
            AssertWorn();
            Click(stage.Part<Button>("wardrobeEquip"));
            Assert.AreSame(stage.Cap, Saved);
        }

        [UnityTest]
        public IEnumerator AFailedSaveKeepsWhatWasWorn()
        {
            yield return OpenWardrobe();
            UiPress.Move(stage.Menus, Move.Right);
            using (CosmeticStage.BlockSaving())
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                UiPress.Submit(UiPress.Focused(stage.Menus));
                StringAssert.Contains("could not be saved", Game.Menus.Wardrobe.Status);
                Assert.AreEqual("Try again", stage.Part<Button>("wardrobeEquip").text);
                Assert.IsNull(Cosmetics.Worn(CosmeticSlot.Head));
            }
            UiPress.Submit(UiPress.Focused(stage.Menus));
            Assert.AreSame(stage.Cap, Saved, "The second try");
            UiPress.Move(stage.Menus, Move.Left);
            using (CosmeticStage.BlockSaving())
            {
                LogAssert.Expect(LogType.Warning, new Regex("could not be saved"));
                UiPress.Submit(UiPress.Focused(stage.Menus));
            }
            UiPress.Cancel(stage.Menus);
            AssertWorn();
            Assert.AreSame(stage.Cap, Saved);
        }

        [UnityTest]
        public IEnumerator UnknownAndMissingThingsAreSkipped()
        {
            Cosmetics.Store.Commit(p =>
            {
                p.Add("head.from_a_later_version");
                p.Wear(CosmeticSlot.Head, "head.from_a_later_version");
            });
            yield return stage.Load();
            AssertBare();
            Assert.IsNull(Cosmetics.Worn(CosmeticSlot.Head));
            Assert.AreEqual("head.from_a_later_version", Cosmetics.Store.Current.WornAt(CosmeticSlot.Head), "It was thrown away");

            CosmeticDefinition empty = ScriptableObject.CreateInstance<CosmeticDefinition>();
            stage.Wearer.Show(CosmeticSlot.Head, empty);
            AssertBare();
            // a head without the part the cap covers: it is worn all the same
            stage.Wearer.Pose.HeadCrown.name = "Renamed";
            CosmeticWearer second = Ape.gameObject.AddComponent<CosmeticWearer>();
            Set(second, "pose", stage.Wearer.Pose);
            second.Show(CosmeticSlot.Head, stage.Cap);
            Assert.IsNotNull(second.At(CosmeticSlot.Head));
            Assert.IsTrue(stage.Wearer.Pose.HeadCrown.enabled);
            Object.Destroy(empty);
        }

        [UnityTest]
        public IEnumerator AnotherItemNeedsNoCode()
        {
            CosmeticDefinition second = Object.Instantiate(stage.Cap);
            Set(second, "id", "head.second");
            Set(second, "displayName", "Second Cap");
            CosmeticDefinition[] before = Cosmetics.Catalog.Items.ToArray();
            Set(Cosmetics.Catalog, "items", new[] { before[0], second });
            try
            {
                Cosmetics.Store.Commit(p => p.Add("head.second"));
                yield return OpenWardrobe();
                UiPress.Move(stage.Menus, Move.Right);
                UiPress.Move(stage.Menus, Move.Right);
                Assert.AreEqual("tile2", UiPress.Focused(stage.Menus).name);
                Assert.AreSame(second, stage.Wearer.At(CosmeticSlot.Head).Item);
                UiPress.Move(stage.Menus, Move.Up);
                Assert.AreEqual("tile0", UiPress.Focused(stage.Menus).name);
                UiPress.Move(stage.Menus, Move.Right);
                UiPress.Move(stage.Menus, Move.Down);
                Assert.AreEqual("tile2", UiPress.Focused(stage.Menus).name, "The last row is not full");
                UiPress.Submit(UiPress.Focused(stage.Menus));
                Assert.AreSame(second, Saved);
            }
            finally
            {
                Set(Cosmetics.Catalog, "items", before);
            }
        }

        [UnityTest]
        public IEnumerator ThereIsNeverMoreThanOne()
        {
            stage.GiveAndWear();
            for (int i = 0; i < 6; i++)
            {
                Cosmetics.Preview(CosmeticSlot.Head, i % 2 == 0 ? null : stage.Cap);
                Cosmetics.EndPreview();
                Assert.AreEqual(1, stage.Wearer.Pose.HeadSocket.childCount);
            }
            yield return null;
            AssertWorn();
        }

        [UnityTest]
        public IEnumerator ItStaysOnThroughEverything()
        {
            stage.GiveAndWear();
            Transform cap = stage.Wearer.At(CosmeticSlot.Head).Visual;
            Transform socket = stage.Wearer.Pose.HeadSocket;
            Vector3 edge = Vector3.forward * CosmeticWearer.FrontEdge;
            Vector3 front = Quaternion.Inverse(stage.Cap.Rotation) * (edge - stage.Cap.Position);
            yield return stage.StandAt(Street, 90f);
            yield return Check("standing");
            Ape.HangFrom(Game.Level.Grips.First(g => g.Name == "pergola_0"));
            yield return StyleCapture.Wait(0.5f);
            Assert.AreEqual(ApeState.Swing, Ape.State);
            yield return Check("hanging");
            Ape.SitInCart();
            yield return StyleCapture.Wait(0.5f);
            Assert.AreEqual(ApeState.Cart, Ape.State);
            yield return Check("in the cart");
            Ape.Teleport(Street + Vector3.up * 14f);
            yield return InputStage.Until(() => Ape.State == ApeState.Flop, 4f);
            Assert.AreEqual(ApeState.Flop, Ape.State);
            yield return Check("tumbling");
            Ape.Teleport(Street);
            yield return Check("back again");

            IEnumerator Check(string when)
            {
                yield return null;
                Assert.IsTrue(cap != null && cap.parent == socket, when);
                Assert.Less(Vector3.Distance(edge, cap.localPosition + cap.localRotation * front), 0.0001f, when + ": its front edge moved");
                Assert.LessOrEqual(Quaternion.Angle(stage.Cap.Rotation, cap.localRotation), stage.Cap.PushedUp + 0.1f, when + ": the neck pushed it too far");
                Assert.IsFalse(stage.Wearer.Pose.HeadCrown.enabled, when);
            }
        }

        [UnityTest]
        public IEnumerator TheSameInputGivesTheSameRunAndSwing()
        {
            List<Vector3> bare = new List<Vector3>(), worn = new List<Vector3>();
            yield return Record(bare);
            stage.GiveAndWear();
            yield return Record(worn);
            Assert.AreEqual(bare.Count, worn.Count);
            for (int i = 0; i < bare.Count; i++)
            {
                Assert.Less(Vector3.Distance(bare[i], worn[i]), 0.001f, "Frame " + i);
            }
            Assert.IsEmpty(stage.Wearer.At(CosmeticSlot.Head).Visual.GetComponentsInChildren<Collider>(true));

            IEnumerator Record(List<Vector3> path)
            {
                Random.InitState(3);
                Time.captureFramerate = 50;         // one physics step in every frame, or the start depends on the moment
                yield return null;
                Ape.Teleport(Street);
                for (int i = 0; i < 60; i++)
                {
                    yield return null;
                }
                Ape.ExternalMove = Vector3.right;
                for (int i = 0; i < 90; i++)
                {
                    if (i == 60)
                    {
                        Ape.PressTraverse();
                    }
                    yield return null;
                    path.Add(Ape.Centre - Street);
                }
                Ape.ExternalMove = Vector3.zero;
                Ape.HangFrom(Game.Level.Grips.First(g => g.Name == "pergola_0"));
                for (int i = 0; i < 60; i++)
                {
                    yield return null;
                    path.Add(Ape.Centre - Street);
                }
            }
        }

        [UnityTest]
        public IEnumerator WhenTheBodyIsOnlyAShadowSoIsTheCap()
        {
            stage.GiveAndWear();
            Renderer look = stage.Wearer.At(CosmeticSlot.Head).Looks[0];
            stage.Wearer.Pose.HeadCrown.shadowCastingMode = ShadowCastingMode.ShadowsOnly;     // what the camera does when it is too close
            yield return null;
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, look.shadowCastingMode);
            stage.Wearer.Pose.HeadCrown.shadowCastingMode = ShadowCastingMode.On;
            yield return null;
            Assert.AreEqual(ShadowCastingMode.On, look.shadowCastingMode);
        }

        [UnityTest]
        public IEnumerator OnlineTheTownGoesOnBehindTheWardrobe()
        {
            Game.Menus.StopsTime = false;
            yield return OpenWardrobe();
            Assert.IsFalse(ConceptRuntime.Paused);
            float before = Time.time;
            yield return CosmeticStage.Settle(0.3f);
            Assert.Greater(Time.time, before);
            Assert.IsTrue(Game.InputBlocked);
            Vector3 eye = Game.Cam.Cam.transform.position;
            Assert.Less(Vector3.Distance(eye, Ape.Centre), 3.2f, "The camera does not look at the orangutan");
            Game.Menus.Resume();
            yield return null;
            Assert.IsTrue(Game.Cam.enabled);
        }

        [UnityTest]
        public IEnumerator TheTouchAtTheBrimEndsWithTheFirstInput()
        {
            stage.Give();
            yield return stage.StandAt(Street, 90f);
            HatTip tip = Ape.GetComponent<HatTip>();
            Cosmetics.Wear(CosmeticSlot.Head, stage.Cap);
            yield return InputStage.Until(() => tip.IsTipping, 2f);
            Assert.IsTrue(tip.IsTipping);
            yield return StyleCapture.Wait(0.5f);
            LimbState hand = stage.Wearer.Pose.Read(Limb.HandR);
            Assert.Less(hand.Error, 0.03f, "The hand does not reach the brim");
            Ape.ExternalMove = Vector3.right;
            yield return null;
            yield return null;
            Assert.IsFalse(tip.IsTipping, "It holds on to the brim while walking");
            Ape.ExternalMove = Vector3.zero;
            yield return StyleCapture.Wait(1f);
            Cosmetics.Wear(CosmeticSlot.Head, stage.Cap);
            Ape.HangFrom(Game.Level.Grips.First(g => g.Name == "pergola_0"));
            yield return StyleCapture.Wait(0.5f);
            Assert.IsFalse(tip.IsTipping, "A hand let go of the hold");
        }

        [UnityTest]
        public IEnumerator EverythingCanBeReadAtEverySize([Values(1280, 1920)] int width, [Values(100, 150)] int text, [Values(false, true)] bool contrast)
        {
            int height = width * 9 / 16;
            PanelShot.Stay(width, height);
            Game.Options.TextSize = text;
            Game.Options.HighContrast = contrast;
            stage.Give();
            Game.Menus.ShowFound(stage.Cap);
            yield return Read("found");
            Game.Menus.Resume();
            Game.ToggleMenu();
            yield return Read("pause");
            UiPress.Submit(stage.Part<Button>("openWardrobe"));
            UiPress.Move(stage.Menus, Move.Right);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            yield return Read("wardrobe");

            IEnumerator Read(string card)
            {
                yield return CosmeticStage.Settle(0.4f);
                CollectionAssert.IsEmpty(UiScreen.Problems(stage.Menus, stage.Part<VisualElement>("safe").worldBound), card);
            }
        }

        private IEnumerator OpenWardrobe()
        {
            stage.Give();
            yield return stage.StandAt(Street, 90f);
            Game.ToggleMenu();
            UiPress.Move(stage.Menus, Move.Down);
            UiPress.Move(stage.Menus, Move.Down);
            UiPress.Move(stage.Menus, Move.Down);
            Assert.AreEqual("openWardrobe", UiPress.Focused(stage.Menus).name);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            Assert.AreEqual(MenuScreen.Wardrobe, Game.Menus.Screen);
            yield return CosmeticStage.Settle(0.1f);
        }

        private void AssertWorn()
        {
            Assert.AreSame(stage.Cap, stage.Wearer.At(CosmeticSlot.Head)?.Item);
            Assert.AreEqual(1, stage.Wearer.Pose.HeadSocket.childCount);
            Assert.IsFalse(stage.Wearer.Pose.HeadCrown.enabled, "The tufts stick through the cap");
        }

        private void AssertBare()
        {
            Assert.IsNull(stage.Wearer.At(CosmeticSlot.Head));
            Assert.AreEqual(0, stage.Wearer.Pose.HeadSocket.childCount);
            Assert.IsTrue(stage.Wearer.Pose.HeadCrown.enabled, "The tufts are missing");
        }

        private static void Click(VisualElement at)
        {
            if (at is Button)
            {
                UiPress.Submit(at);
                return;
            }
            using ClickEvent e = ClickEvent.GetPooled();
            e.target = at;
            at.SendEvent(e);
        }

        private static void Set(object on, string field, object value) =>
            on.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(on, value);
    }
}
