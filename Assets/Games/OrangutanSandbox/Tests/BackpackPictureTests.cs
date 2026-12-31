using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Pictures of every page of the backpack of somebody who has played for a while, with the signs of the keyboard and with
    /// those of a controller. Does nothing without OSB_SHOTS.
    /// </summary>
    public class BackpackPictureTests
    {
        private static readonly string[] Some = { "head.harbor_cap", "head.hard_hat", "torso.market_apron", "feet.blue_sneakers" };

        private SettingsStage stage;

        private SandboxGame Game => stage.Game;

        [UnityTest, Timeout(600000)]
        public IEnumerator EveryPage([Values(false, true)] bool pad)
        {
            if (!StyleCapture.Active)
            {
                Assert.Ignore("OSB_SHOTS is not set");
            }
            CosmeticStage.Forget();
            stage = new SettingsStage();
            yield return stage.Open(!pad, false, pad);
            Game.Cosmetics.Store.Commit(profile =>
            {
                foreach (string id in Some)
                {
                    profile.Add(id);
                }
                foreach (LostThing thing in Game.LostAndFound.Things.Take(3))
                {
                    profile.AddFound(thing.Find.Id);
                }
            });
            Game.Cosmetics.Reload();
            Game.Cosmetics.SeenNewest();
            Game.Wallet.Add(45);
            StuntBests.Add(4, 6.2f, out _, out _);
            string sign = pad ? "pad_" : "keys_";
            yield return Toggle(pad);
            yield return Shots(sign + "items_empty");
            yield return Toggle(pad);

            PackStage.Rack(Game, 3);
            Assert.IsTrue(Game.Ape.Receive(PackStage.Loose(Game, "prop.leaf_blower")));
            yield return StyleCapture.Wait(0.5f);
            yield return Toggle(pad);
            yield return Shots(sign + "items");
            foreach (string page in new[] { "clothes", "collection" })
            {
                yield return pad ? stage.Press(GamepadButton.RightShoulder) : stage.Key(Key.Tab);
                yield return Shots(sign + page);
            }
            for (int i = 1; i < Game.Menus.Backpack.Collection.Groups.Count; i++)
            {
                UiPress.Submit(stage.Menus.Q<Button>("collectionTab" + i));
                Game.Menus.Backpack.First.Focus();
                yield return Shots(sign + "collection_" + Game.Menus.Backpack.Collection.Group.Title);
            }
            Game.Options.HighContrast = true;
            yield return Shots(sign + "contrast");
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (stage != null)
            {
                yield return stage.Close();
                CosmeticStage.Forget();
                StuntBests.Forget();
            }
        }

        private IEnumerator Toggle(bool pad)
        {
            yield return pad ? stage.Press(GamepadButton.Select) : stage.Key(Key.B);
        }

        private IEnumerator Shots(string name)
        {
            foreach (int text in new[] { 100, 150 })
            {
                Game.Options.TextSize = text;
                Vector2Int size = text == 100 ? new Vector2Int(1920, 1080) : new Vector2Int(1280, 800);
                PanelShot.Stay(size.x, size.y);
                yield return CosmeticStage.Settle(0.4f);
                StyleCapture.Shot("pack_" + name + "_" + text, size.x, size.y);
            }
            Game.Options.TextSize = 100;
        }
    }
}
