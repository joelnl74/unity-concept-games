using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Move = UnityEngine.UIElements.NavigationMoveEvent.Direction;

namespace OrangutanSandbox.Tests
{
    /// <summary>Pictures of everything that can be worn, in the wardrobe and in motion. Does nothing without OSB_SHOTS.</summary>
    public class WearablePictureTests
    {
        private static readonly Vector3 Street = new Vector3(-57f, 0.3f, 2f);
        private static readonly string[][] Outfits =
        {
            new string[0],
            new[] { "eyes.sunglasses", "head.fairway_visor", "torso.market_apron", "feet.blue_sneakers" },
            new[] { "eyes.reading_glasses", "head.straw_hat", "back.trail_pack" },
            new[] { "eyes.swim_goggles", "head.hard_hat", "torso.market_apron", "back.trail_pack", "feet.blue_sneakers" },
        };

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
            stage.GiveAll();
        }

        [TearDown]
        public void Close()
        {
            PanelShot.Release();
            stage?.Close();
        }

        [UnityTest]
        public IEnumerator Wardrobe()
        {
            stage.Cosmetics.Wear(CosmeticSlot.Head, stage.Cap);
            yield return stage.StandAt(Street, 200f);
            yield return StyleCapture.Wait(4f);
            stage.OpenClothes();
            for (int i = 0; i < stage.Cosmetics.Catalog.Slots.Count; i++)
            {
                CosmeticSlotInfo page = stage.Cosmetics.Catalog.Slots[i];
                UiPress.Submit(stage.Part<Button>("wardrobeTab" + i));
                Game.Menus.Backpack.First.Focus();
                if (stage.Cosmetics.Worn(page.Slot) == null)
                {
                    UiPress.Move(stage.Menus, Move.Right);
                }
                yield return CosmeticStage.Settle(1f);
                StyleCapture.Shot("wardrobe_" + page.Title);
                if (page.Slot == CosmeticSlot.Eyes)
                {
                    UiPress.Move(stage.Menus, Move.Left);
                    yield return CosmeticStage.Settle(0.5f);
                    StyleCapture.Shot("wardrobe_Eyes_none");
                }
            }
            Game.Menus.Resume();
        }

        [UnityTest]
        public IEnumerator Outfit([Values(0, 1, 2, 3)] int index)
        {
            foreach (CosmeticSlot slot in System.Enum.GetValues(typeof(CosmeticSlot)))
            {
                Assert.IsTrue(stage.Cosmetics.Wear(slot, Outfits[index].Select(stage.Item).FirstOrDefault(i => i.Slot == slot)), slot.ToString());
            }
            string name = "outfit" + index + "_";
            yield return stage.StandAt(Street, 200f);
            yield return InputStage.Until(() => Ape.GetComponent<HatTip>().IsTipping, 2f);
            yield return StyleCapture.Wait(0.6f);
            Shot(name + "tip", new Vector3(0.7f, 0f, 1f), 2.1f, 0.25f);
            yield return StyleCapture.Wait(2f);
            Shot(name + "front", new Vector3(0.45f, 0f, 1f), 2.5f, 0.3f);
            Shot(name + "back", new Vector3(0.6f, 0f, -1f), 2.6f, 0.7f);
            StyleCapture.Release();

            Ape.Teleport(new Vector3(-58f, 0.4f, 0f));
            Ape.ExternalMove = Vector3.right;
            yield return StyleCapture.Wait(1.4f);
            Shot(name + "run", new Vector3(1f, 0f, 0.35f), 3f, 0.4f);
            StyleCapture.Release();
            Ape.ExternalMove = Vector3.zero;

            Ape.HangFrom(Game.Level.Grips.First(g => g.Name == "pergola_0"));
            yield return StyleCapture.Wait(0.7f);
            Shot(name + "hang", new Vector3(0.8f, 0f, 0.8f), 3f, 0.1f);
            Shot(name + "hang_back", new Vector3(-0.5f, 0f, -1f), 3f, 0.3f);
            StyleCapture.Release();

            Ape.SitInCart();
            yield return StyleCapture.Wait(1f);
            Shot(name + "cart", new Vector3(0.8f, 0f, 1f), 3.2f, 0.5f);
            Shot(name + "cart_back", new Vector3(0.5f, 0f, -1f), 3.6f, 1.2f);
        }

        /// <summary>From a direction in the space of the body: z is in front of it.</summary>
        private void Shot(string name, Vector3 from, float distance, float up)
        {
            Vector3 middle = Ape.Centre + Vector3.up * 0.1f;
            Vector3 way = Quaternion.Euler(0f, Ape.Facing, 0f) * from.normalized;
            StyleCapture.Frame(middle + way * distance + Vector3.up * up, middle, 42f);
            StyleCapture.Shot(name, 720, 720, false);
        }
    }
}
