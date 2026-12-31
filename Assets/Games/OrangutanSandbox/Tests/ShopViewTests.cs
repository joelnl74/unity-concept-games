using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Pictures of the café and the four shops from eye height on the street, for comparing them side by side, and what the
    /// frontal view of each one costs. Writes files only when OSB_SHOTS is set.
    /// </summary>
    public class ShopViewTests
    {
        [TearDown]
        public void Restore() => Time.captureFramerate = 0;

        [UnityTest]
        public IEnumerator Fronts()
        {
            yield return StyleCapture.Load();
            var game = SandboxGame.Instance;
            game.Ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            yield return StyleCapture.Wait(0.5f);
            var shops = new (string name, float x, float z)[] { ("cafe", -37.5f, 9f), ("books", -21f, 9.6f), ("outfitter", 0.5f, 9f), ("bakery", 17.5f, 9.8f), ("boathouse", 39.5f, 9f) };
            foreach (var (name, x, z) in shops)
            {
                View(name + "_street", new Vector3(x - 11.5f, 1.9f, -0.6f), new Vector3(x, 3f, z), 50f);
                View(name + "_front", new Vector3(x, 2.2f, -4.5f), new Vector3(x, 3.9f, z), 50f);
                StyleCapture.Cost(name + "_front");
                View(name + "_close", new Vector3(x - 4.5f, 1.75f, z - 3.4f), new Vector3(x - 2.2f, 1.5f, z + 1f), 60f);
                View(name + "_door", new Vector3(x + 0.6f, 1.8f, z - 3.2f), new Vector3(x + 2.8f, 1.6f, z + 0.4f), 62f);
                View(name + "_east", new Vector3(x + 11.5f, 2.4f, 1.5f), new Vector3(x + 5f, 4.2f, z), 60f);
            }
            Assert.IsNotNull(game);
        }

        /// <summary>The same views with the old shop fronts and with the new ones, in turns within one run, so that other work on the PC hits both alike.</summary>
        [UnityTest]
        public IEnumerator OldAndNewFrontsCost()
        {
            yield return StyleCapture.Load();
            SandboxGame.Instance.Ape.Teleport(new Vector3(-57.2f, 0.1f, -0.3f));
            yield return StyleCapture.Wait(0.5f);
            for (int round = 0; round < 4; round++)
            {
                foreach (bool old in new[] { true, false })
                {
                    ShowOldShops(old);
                    string tag = old ? "_old" : "_new";
                    StyleCapture.Frame(new Vector3(-43f, 1.9f, -0.6f), new Vector3(0f, 3f, 9f), 60f);
                    StyleCapture.Cost("street_east" + tag);
                    StyleCapture.Frame(new Vector3(9f, 2.2f, -7f), new Vector3(9f, 3.9f, 9f), 75f);
                    StyleCapture.Cost("outfitter_bakery" + tag);
                    StyleCapture.Frame(new Vector3(54f, 2.4f, -4f), new Vector3(0f, 3f, 9f), 60f);
                    StyleCapture.Cost("street_west" + tag);
                }
            }
        }

        static void ShowOldShops(bool old)
        {
            var world = GameObject.Find("Game/World").transform;
            world.Find("ShopKit").gameObject.SetActive(!old);
            foreach (Transform part in world.Find("Level"))
            {
                if (part.name.StartsWith("Shop_") || part.name == "ShopGlass")
                {
                    part.gameObject.SetActive(old);     // their collision is in the buildings now
                    part.GetComponent<MeshRenderer>().enabled = old;
                }
                else if (part.name.StartsWith("NC_Sign_") || part.name.StartsWith("NC_Letters_"))
                {
                    foreach (string shop in new[] { "BOOKS", "OUTFITTER", "BAKERY", "BOATHOUSE" })
                    {
                        if (part.name.EndsWith("_" + shop)) part.gameObject.SetActive(old);
                    }
                }
            }
        }

        static void View(string name, Vector3 eye, Vector3 lookAt, float fov)
        {
            StyleCapture.Frame(eye, lookAt, fov);
            StyleCapture.Shot(name, false);
        }
    }
}
