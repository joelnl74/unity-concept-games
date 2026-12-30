using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>Pictures of finding and wearing the Harbor Cap, to compare with 06_Customization. Does nothing without OSB_SHOTS.</summary>
    public class CosmeticPictureTests
    {
        private CosmeticStage stage;

        private OrangutanController Ape => stage.Ape;
        private SandboxGame Game => stage.Game;

        [UnitySetUp]
        public IEnumerator Open()
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("OSB_SHOTS is not set");
            }
            stage = new CosmeticStage();
            yield return stage.Open();
        }

        [TearDown]
        public void Close()
        {
            PanelShot.Release();
            stage?.Close();
        }

        [UnityTest]
        public IEnumerator Crate()
        {
            Vector3 cap = stage.Crate.Point;
            // the moment of a glint, seen the way of CapFind.png
            yield return stage.StandAtCrate(1.5f);
            StyleCapture.Frame(cap + new Vector3(-4.2f, 1.6f, -2.1f), cap + new Vector3(-0.7f, 0.05f, 0.2f), 50f);
            yield return InputStage.Until(() => Mathf.Repeat(Time.time, 3.6f) is > 0.55f and < 0.7f, 5f);
            StyleCapture.Shot("cap_find", false);
            StyleCapture.Frame(cap + new Vector3(-1.5f, 0.55f, -0.35f), cap, 40f);
            yield return null;
            StyleCapture.Shot("cap_close", false);
            StyleCapture.Frame(new Vector3(88f, 6.5f, 2f), cap, 50f);       // hanging from the crane, the landing it leads to
            yield return null;
            StyleCapture.Shot("cap_from_crane", false);
            StyleCapture.Frame(new Vector3(92f, 1.8f, 12f), cap + Vector3.up * 0.8f, 45f);
            yield return null;
            StyleCapture.Shot("cap_from_yard", false);
            StyleCapture.Cost("yard with the crate");
            foreach (Renderer part in stage.Crate.GetComponentsInChildren<Renderer>())
            {
                part.enabled = false;
            }
            stage.Crate.GetComponentInChildren<Glint>().enabled = false;
            StyleCapture.Cost("yard without it");
        }

        [UnityTest]
        public IEnumerator Found()
        {
            yield return stage.StandAtCrate();
            Game.Cam.Yaw = 60f;
            Game.Cam.Pitch = 12f;
            Game.Cam.Snap();
            yield return StyleCapture.Wait(1.5f);
            StyleCapture.Shot("cap_prompt");
            Ape.PressInteract();
            yield return CosmeticStage.Settle(1f);
            Assert.AreEqual(MenuScreen.Found, Game.Menus.Screen);
            StyleCapture.Shot("cap_found");
            yield return At("cap_found_1280x720", 1280, 720);
            UiPress.Submit(stage.Part<Button>("foundEquip"));
            yield return CosmeticStage.Settle(0.1f);
            yield return InputStage.Until(() => Ape.GetComponent<HatTip>().IsTipping, 2f);
            yield return StyleCapture.Wait(0.6f);
            Look(new Vector3(1f, 0f, 0.45f), 2f, 0.25f);
            StyleCapture.Shot("cap_tip", false);
            Look(new Vector3(1f, 0f, -0.6f), 2f, 0.35f);
            StyleCapture.Shot("cap_tip_back", false);
        }

        [UnityTest]
        public IEnumerator Wardrobe()
        {
            stage.Give();
            yield return stage.StandAt(new Vector3(-57f, 0.3f, 2f), 200f);
            Game.ToggleMenu();
            yield return CosmeticStage.Settle();
            StyleCapture.Shot("cap_pause");
            UiPress.Submit(stage.Part<Button>("openWardrobe"));
            UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Right);
            yield return CosmeticStage.Settle(1f);
            StyleCapture.Shot("cap_wardrobe");
            yield return At("cap_wardrobe_1280x720", 1280, 720);
            UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Left);
            yield return CosmeticStage.Settle(0.4f);
            StyleCapture.Shot("cap_wardrobe_none");
            UiPress.Move(stage.Menus, NavigationMoveEvent.Direction.Right);
            UiPress.Submit(UiPress.Focused(stage.Menus));
            yield return CosmeticStage.Settle(0.4f);
            StyleCapture.Shot("cap_wardrobe_saved");
            Game.Options.TextSize = 150;
            Game.Options.HighContrast = true;
            yield return At("cap_wardrobe_150_contrast_1280x720", 1280, 720);
        }

        [UnityTest]
        public IEnumerator Worn()
        {
            stage.GiveAndWear();
            yield return stage.StandAt(new Vector3(-57f, 0.3f, 2f), 200f);
            stage.Cosmetics.Wear(CosmeticSlot.Head, stage.Cap);
            yield return InputStage.Until(() => Ape.GetComponent<HatTip>().IsTipping, 2f);
            yield return StyleCapture.Wait(0.8f);
            Front(2f, 0.1f);
            StyleCapture.Shot("cap_tip_front", false);
            Look(Vector3.right, 2f, 0.2f);
            StyleCapture.Shot("cap_tip_side", false);
            yield return InputStage.Until(() => !Ape.GetComponent<HatTip>().IsTipping, 6f);
            yield return StyleCapture.Wait(0.8f);
            Front(2.6f, 0.4f);
            StyleCapture.Shot("cap_worn_front", false);
            Look(Vector3.right, 2.4f, 0.3f);
            StyleCapture.Shot("cap_worn_side", false);
            Look(Vector3.back, 2.4f, 0.8f);
            StyleCapture.Shot("cap_worn_back", false);
            StyleCapture.Release();

            Ape.Teleport(new Vector3(-58f, 0.4f, 0f));
            Ape.ExternalMove = Vector3.right;
            yield return StyleCapture.Wait(1.4f);
            Look(Vector3.right, 3.2f, 0.4f);
            StyleCapture.Shot("cap_run_side", false);
            Look(Vector3.back, 3.4f, 1.0f);
            StyleCapture.Shot("cap_run_back", false);
            StyleCapture.Release();
            Ape.ExternalMove = Vector3.zero;

            Grip hold = Game.Level.Grips.First(g => g.Name == "pergola_0");
            Ape.HangFrom(hold);
            yield return StyleCapture.Wait(0.7f);
            Look(new Vector3(1f, 0f, 0.5f), 3.2f, 0.1f);
            StyleCapture.Shot("cap_hang", false);
            Look(Vector3.back, 3.4f, 0.6f);
            StyleCapture.Shot("cap_hang_back", false);
            StyleCapture.Release();

            Ape.SitInCart();
            yield return StyleCapture.Wait(1f);
            Look(new Vector3(1f, 0f, 1f), 3.6f, 0.6f);
            StyleCapture.Shot("cap_cart", false);
            Look(Vector3.back, 4.5f, 1.4f);
            StyleCapture.Shot("cap_cart_back", false);
        }

        private static IEnumerator At(string name, int width, int height)
        {
            PanelShot.Stay(width, height);
            yield return CosmeticStage.Settle(0.6f);
            StyleCapture.Shot(name, width, height);
            PanelShot.Stay(StyleCapture.Width, StyleCapture.Height);
            yield return CosmeticStage.Settle();
        }

        private void Front(float distance, float up) => Look(new Vector3(0.55f, 0f, 1f), distance, up);

        /// <summary>From a direction in the space of the body: z is in front of it.</summary>
        private void Look(Vector3 from, float distance, float up)
        {
            Vector3 middle = Ape.Centre + Vector3.up * 0.1f;
            Vector3 way = Quaternion.Euler(0f, Ape.Facing, 0f) * from.normalized;
            StyleCapture.Frame(middle + way * distance + Vector3.up * up, middle, 42f);
        }
    }
}
