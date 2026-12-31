using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Tests
{
    /// <summary>The photos in the backpack: tiles, one large, and throwing one away. With OSB_SHOTS set it saves pictures of the page.</summary>
    public class PhotoShelfTests
    {
        private const string LastTab = "collectionTab4";

        private readonly CosmeticStage stage = new();

        private SandboxGame Game => stage.Game;
        private BackpackScreen Pack => Game.Menus.Backpack;
        private PhotoShelf Shelf => Pack.Collection.Photos;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return stage.Open();
        }

        [TearDown]
        public void Close() => stage.Close();

        private T Part<T>(string name) where T : VisualElement => stage.Menus.Q<T>(name);

        /// <summary>Pictures of the street from different sides, as if they had been taken.</summary>
        private IEnumerator Take(int count)
        {
            PhotoAlbum album = Game.Photos.Album;
            var source = new RenderTexture(960, 640, 24);
            Camera camera = Game.Cam.Cam;
            Game.Cam.enabled = false;
            for (int i = 0; i < count; i++)
            {
                camera.transform.SetPositionAndRotation(Game.Ape.Centre + Vector3.up * 1.5f, Quaternion.Euler(8f, i * 47f, 0f));
                camera.targetTexture = source;
                camera.Render();
                camera.targetTexture = null;
                RenderTexture.active = source;
                var picture = new Texture2D(960, 640, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, 960, 640), 0, 0);
                RenderTexture.active = null;
                string file = album.NextFile();
                PhotoAlbum.Write(file, picture.EncodeToJPG(82));
                album.Add(file);
                Object.Destroy(picture);
                yield return null;
            }
            Game.Cam.enabled = true;
            source.Release();
        }

        private IEnumerator OpenPage()
        {
            Game.Menus.ToggleBackpack();
            yield return null;
            Pack.Turn(BackpackTab.Collection);
            UiPress.Submit(Part<Button>(LastTab));
            Pack.First.Focus();
            yield return CosmeticStage.Settle(0.3f);
            yield return PhotoStage.Until(() => !Shelf.IsFilling, 4f);
        }

        [UnityTest]
        public IEnumerator EmptyItSaysHowToGetSome()
        {
            yield return OpenPage();
            Assert.AreEqual(PhotoShelf.Title, Pack.Collection.Group.Title);
            Assert.AreEqual(PhotoShelf.EmptyText, Pack.Collection.Text);
            Assert.AreEqual(DisplayStyle.None, Part<VisualElement>("photoLarge").resolvedStyle.display);
            Assert.IsFalse(Pack.CanSelect);
            Assert.AreEqual("packBack", ((VisualElement)stage.Menus.focusController.focusedElement).name);
        }

        [UnityTest]
        public IEnumerator TilesOneLargeAndThrownAway()
        {
            yield return Take(5);
            string oldest = Game.Photos.Album.Files[0], newest = Game.Photos.Album.Files[^1];
            yield return OpenPage();
            Assert.AreEqual(5, Pack.Collection.Group.Things.Count);
            Assert.AreEqual("Photo 5", Pack.Collection.Group.Things[0].Title);
            Assert.AreEqual(960, Shelf.Shown.width);
            Rect large = Part<VisualElement>("photoLarge").worldBound, card = Part<VisualElement>("backpack").worldBound, screen = stage.Menus.worldBound;
            Assert.Greater(large.xMin, card.xMax, "Over the card");
            Assert.Less(large.xMax, screen.xMax * 0.951f, "Off the screen");
            Assert.Less(large.yMax, screen.yMax);
            foreach (CosmeticTile tile in stage.Menus.Q("collectionTiles").Children().Cast<CosmeticTile>())
            {
                Assert.IsNotNull(tile.Q(className: "tile__picture").resolvedStyle.backgroundImage.renderTexture, tile.name + " is empty");
            }
            Button delete = Part<Button>("photoDelete");
            UiPress.Submit(delete);
            Assert.AreEqual(5, Game.Photos.Album.Files.Count, "Gone after one press");
            StringAssert.Contains("again", delete.text);
            UiPress.Submit(delete);
            yield return CosmeticStage.Settle(0.3f);
            Assert.AreEqual(4, Game.Photos.Album.Files.Count);
            Assert.IsFalse(File.Exists(newest));
            Assert.IsTrue(File.Exists(oldest));
            Assert.AreEqual(4, stage.Menus.Q("collectionTiles").childCount);
            Assert.AreEqual("4", Part<Button>(LastTab).Q<Label>(className: "pack__sub-count").text);
            Assert.AreEqual("thing0", ((VisualElement)stage.Menus.focusController.focusedElement).name);
            // all of them
            for (int i = 0; i < 4; i++)
            {
                UiPress.Submit(delete);
                UiPress.Submit(delete);
                yield return null;
                yield return null;
            }
            Assert.AreEqual(0, Game.Photos.Album.Files.Count);
            Assert.AreEqual(PhotoShelf.EmptyText, Pack.Collection.Text);
            Assert.IsFalse(Pack.CanSelect);
            Assert.IsNull(delete.resolvedStyle.display == DisplayStyle.None ? null : delete, "Nothing left to throw away");
        }

        [UnityTest]
        public IEnumerator NothingIsKeptInMemoryAfterwards()
        {
            yield return Take(3);
            yield return OpenPage();
            Assert.AreEqual(3, Small());
            UiPress.Submit(Part<Button>("collectionTab0"));
            yield return null;
            Assert.AreEqual(0, Small(), "After another group");
            UiPress.Submit(Part<Button>(LastTab));
            yield return CosmeticStage.Settle(0.3f);
            Game.Menus.ToggleBackpack();
            yield return CosmeticStage.Settle(0.3f);
            Assert.AreEqual(0, Small(), "After the backpack");
            Assert.IsTrue(Game.Cam.enabled);
        }

        private static int Small() => Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name == "Small photo");

        [UnityTest]
        public IEnumerator AFileThatIsGoneOrBrokenDoesNotMatter()
        {
            yield return Take(3);
            File.Delete(Game.Photos.Album.Files[2]);
            File.WriteAllText(Game.Photos.Album.Files[1], "no picture");
            yield return OpenPage();
            Assert.AreEqual(3, Pack.Collection.Group.Things.Count);
            UiPress.Submit(Part<Button>("photoDelete"));
            UiPress.Submit(Part<Button>("photoDelete"));
            yield return CosmeticStage.Settle(0.2f);
            Assert.AreEqual(2, Game.Photos.Album.Files.Count);
        }

        /// <summary>No text is cut off and everything is inside its box, for each size of text and both shapes of screen.</summary>
        [UnityTest, Timeout(400000)]
        public IEnumerator ItIsAlignedAtEverySize()
        {
            yield return Take(6);
            yield return OpenPage();
            var wrong = new List<string>();
            foreach (Vector2Int size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 800) })
            {
                foreach (int text in new[] { 100, 120, 150 })
                {
                    Game.Options.TextSize = text;
                    PanelShot.Stay(size.x, size.y);
                    yield return CosmeticStage.Settle(0.4f);
                    string at = " at " + text + " % on " + size.x;
                    wrong.AddRange(Cut().Select(w => w + at));
                    Rect large = Part<VisualElement>("photoLarge").worldBound, card = Part<VisualElement>("backpack").worldBound;
                    if (large.width < 400f || large.xMin < card.xMax || large.xMax > stage.Menus.worldBound.xMax * 0.951f)
                    {
                        wrong.Add("The large one is " + large + at);
                    }
                    StyleCapture.Shot("photos_" + size.x + "_" + text, size.x, size.y);
                }
            }
            Game.Options.TextSize = 100;
            Game.Options.HighContrast = true;
            PanelShot.Stay(1920, 1080);
            yield return CosmeticStage.Settle(0.4f);
            StyleCapture.Shot("photos_contrast", 1920, 1080);
            PanelShot.Release();
            CollectionAssert.IsEmpty(wrong);
        }

        private IEnumerable<string> Cut()
        {
            foreach (VisualElement holder in new[] { Part<VisualElement>("collectionTabs"), Part<VisualElement>("packFoot") })
            {
                foreach (TextElement words in holder.Query<TextElement>().ToList().Where(t => !string.IsNullOrEmpty(t.text) && t.resolvedStyle.display == DisplayStyle.Flex))
                {
                    Vector2 needs = words.MeasureTextSize(words.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
                    if (words.contentRect.width > 0f && needs.x > words.contentRect.width + 1f && needs.y * 1.5f > words.contentRect.height)
                    {
                        yield return "\"" + words.text + "\" needs " + needs.x + " and has " + words.contentRect.width;
                    }
                }
            }
        }
    }
}
