using System.Collections;
using System.IO;
using ConceptGames;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>The town with a profile of its own, and what the tests of finding and wearing do in it again and again.</summary>
    public sealed class CosmeticStage
    {
        public const string CapId = "head.harbor_cap";
        public const string CapPlace = "marina.shed.crate_01";

        public SandboxGame Game { get; private set; }
        public OrangutanController Ape => Game.Ape;
        public PlayerCosmetics Cosmetics => Game.Cosmetics;
        public CosmeticDefinition Cap => Cosmetics.Catalog.Find(CapId);
        public CosmeticPickup Crate => CosmeticPickup.Find(CapPlace);
        public CosmeticWearer Wearer => Ape.GetComponent<CosmeticWearer>();
        public VisualElement Menus => Game.Menus.GetComponent<UIDocument>().rootVisualElement;

        public CosmeticDefinition Item(string id) => Cosmetics.Catalog.Find(id);

        /// <summary>A scene that somebody else loaded.</summary>
        public IEnumerator Use(SandboxGame game)
        {
            Game = game;
            yield return null;
        }

        /// <summary>Nothing is owned yet.</summary>
        public IEnumerator Open()
        {
            Forget();
            yield return Load();
        }

        /// <summary>The scene again, with the profile as it is on the disk.</summary>
        public IEnumerator Load()
        {
            yield return StyleCapture.Load();
            Game = SandboxGame.Instance;
            Game.Options.StopSaving();
            Game.Options.Reset();
        }

        public void Close()
        {
            Time.captureFramerate = 0;
            ConceptRuntime.SetPaused(false);
            Forget();
        }

        public static void Forget()
        {
            Assert.IsTrue(TestProfiles.IsInUse, "The tests would delete the save of the player: " + ProfileStore.Folder);
            if (SandboxGame.Instance != null && SandboxGame.Instance.Wallet != null)
            {
                SandboxGame.Instance.Wallet.KeepLoose();        // or the town that is still open writes its coins into the next save
            }
            TestProfiles.Clear();
        }

        /// <summary>The save as it is on the disk, once everything has got there.</summary>
        public static string SaveOnDisk()
        {
            ProfileStore.FinishWriting();
            return File.ReadAllText(SandboxGame.Instance.Cosmetics.Store.FilePath);
        }

        /// <summary>Holds the file every save goes through first, so saving fails until this is disposed.</summary>
        public static FileStream BlockSaving()
        {
            ProfileStore.FinishWriting();
            Directory.CreateDirectory(ProfileStore.Folder);
            return new FileStream(Path.Combine(ProfileStore.Folder, "profile.json.tmp"), FileMode.Create, FileAccess.Write, FileShare.None);
        }

        /// <summary>On its feet in front of the crate, this far from the cap, turned this many degrees away from it.</summary>
        public IEnumerator StandAtCrate(float distance = 1.15f, float turnedAway = 0f)
        {
            Vector3 away = Crate.transform.forward;
            Vector3 spot = Crate.Point + away * distance;
            spot.y = Crate.transform.position.y + 0.15f;
            yield return StandAt(spot, Quaternion.LookRotation(-away).eulerAngles.y + turnedAway);
        }

        public IEnumerator StandAt(Vector3 spot, float facing)
        {
            for (int i = 0; i < 90 && (i < 5 || Mathf.Abs(Mathf.DeltaAngle(Ape.Facing, facing)) > 1f); i++)
            {
                if (i % 5 == 0)
                {
                    Ape.Teleport(spot);
                }
                Ape.ExternalMove = Quaternion.Euler(0f, facing, 0f) * Vector3.forward * 0.25f;
                yield return null;
            }
            Ape.ExternalMove = Vector3.zero;
            Ape.Teleport(spot);
            for (float end = Time.time + 3f; Time.time < end && !(Ape.State == ApeState.Ground && Ape.StateTime > 0.4f && Ape.Velocity.magnitude < 0.05f);)
            {
                yield return null;
            }
        }

        /// <summary>Owns the cap without walking to it.</summary>
        public void Give()
        {
            Cosmetics.Store.Commit(profile => profile.Add(CapId));
            Cosmetics.Reload();
        }

        /// <summary>Owns everything there is.</summary>
        public void GiveAll()
        {
            Cosmetics.Store.Commit(profile =>
            {
                foreach (CosmeticDefinition item in Cosmetics.Catalog.Items)
                {
                    profile.Add(item.Id);
                }
            });
            Cosmetics.Reload();
        }

        public void GiveAndWear()
        {
            Give();
            Cosmetics.Wear(CosmeticSlot.Head, Cap);
        }

        /// <summary>The clothes in the backpack, by way of the pause menu.</summary>
        public void OpenClothes()
        {
            Game.Menus.Open();
            UiPress.Submit(Part<Button>("openBackpack"));
            Assert.AreEqual(MenuScreen.Backpack, Game.Menus.Screen);
            if (Game.Menus.Backpack.Tab != BackpackTab.Clothes)
            {
                UiPress.Submit(Part<Button>("packClothes"));
                Game.Menus.Backpack.First.Focus();
            }
        }

        public T Part<T>(string name) where T : VisualElement => Menus.Q<T>(name);

        /// <summary>Real time, because the menus stop the clock of the game.</summary>
        public static IEnumerator Settle(float seconds = 0.3f)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }
        }
    }
}
