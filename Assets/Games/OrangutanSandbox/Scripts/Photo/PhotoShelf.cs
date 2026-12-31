using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The pictures in the backpack: small ones for the tiles, made one a frame, a large one beside the card for the chosen
    /// one, and the button that throws it away. Holds them only while the page is open.
    /// </summary>
    public sealed class PhotoShelf
    {
        public const string Title = "Photos";
        public const string EmptyText = "No photos yet. Borrow a camera from a tourist, look through it and press the button.";

        private const int SmallWidth = 288, SmallHeight = 192;
        private const float Shape = 1.5f, Beside = 28f, Widest = 1080f, SureSeconds = 3f;
        private const string DeleteText = "Delete", SureText = "Press again to delete";

        private readonly PhotoAlbum album;
        private readonly VisualElement card, large, picture;
        private readonly List<string> files = new();        // the newest first
        private readonly Dictionary<string, RenderTexture> small = new();
        private Texture2D shown;
        private int next, chosen;
        private float sureUntil;

        public PhotoShelf(VisualElement backpack, PhotoAlbum album)
        {
            this.album = album;
            card = backpack;
            large = backpack.Q("photoLarge");
            picture = backpack.Q("photoPicture");
            Delete = backpack.Q<Button>("photoDelete");
            Delete.clicked += OnDelete;
            large.pickingMode = picture.pickingMode = PickingMode.Ignore;
            card.RegisterCallback<GeometryChangedEvent>(_ => SizeLarge());
            Hide();
        }

        /// <summary>Asks once more before it does it.</summary>
        public Button Delete { get; }
        public bool IsOpen { get; private set; }
        /// <summary>The chosen picture, large. Null when it cannot be read.</summary>
        public Texture2D Shown => shown;
        /// <summary>Some tiles have no picture yet.</summary>
        public bool IsFilling => IsOpen && next < files.Count;

        /// <summary>A picture is gone and the tiles have to be laid out again.</summary>
        public event Action Removed;

        public CollectionGroup Read()
        {
            var things = new List<CollectionThing>();
            for (int i = album.Files.Count - 1; i >= 0; i--)
            {
                string file = album.Files[i];
                things.Add(new CollectionThing("Photo " + PhotoAlbum.NumberOf(file), DateOf(file), "Kept on this computer: the newest " + album.Limit + ".", null, true));
            }
            return new CollectionGroup(Title, things, things.Count.ToString(CultureInfo.InvariantCulture));
        }

        public void Show()
        {
            IsOpen = true;
            files.Clear();
            for (int i = album.Files.Count - 1; i >= 0; i--)
            {
                files.Add(album.Files[i]);
            }
            next = 0;
            Delete.style.display = files.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            large.style.display = Delete.style.display;
            Calm();
        }

        public void Choose(int index)
        {
            chosen = index;
            Calm();
            if (shown == null)
            {
                shown = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "Photo" };
            }
            bool isRead = TryRead(files[index], shown);
            picture.style.backgroundImage = isRead ? Background.FromTexture2D(shown) : new StyleBackground(StyleKeyword.None);
        }

        /// <summary>Once a frame while the page is open.</summary>
        public void Tick(TileGrid grid)
        {
            if (sureUntil > 0f && Time.unscaledTime > sureUntil)
            {
                Calm();
            }
            if (next < files.Count)
            {
                RenderTexture made = SmallOf(files[next]);
                if (made != null && next < grid.Tiles.Count)
                {
                    grid.Tiles[next].Picture = made;
                }
                next++;
            }
        }

        /// <summary>Another page is shown.</summary>
        public void Hide()
        {
            IsOpen = false;
            files.Clear();
            next = 0;
            Delete.style.display = large.style.display = DisplayStyle.None;
            picture.style.backgroundImage = new StyleBackground(StyleKeyword.None);
            foreach (RenderTexture made in small.Values)
            {
                Throw(made);
            }
            small.Clear();
            if (shown != null)
            {
                UnityEngine.Object.Destroy(shown);
                shown = null;
            }
        }

        private void OnDelete()
        {
            if (!IsOpen || files.Count == 0)
            {
                return;
            }
            if (sureUntil <= 0f)
            {
                sureUntil = Time.unscaledTime + SureSeconds;
                Delete.text = SureText;
                return;
            }
            Calm();
            string file = files[chosen];
            if (!album.Delete(file))
            {
                return;
            }
            if (small.Remove(file, out RenderTexture made))
            {
                Throw(made);
            }
            Removed?.Invoke();
        }

        private void Calm()
        {
            sureUntil = 0f;
            Delete.text = DeleteText;
        }

        private RenderTexture SmallOf(string file)
        {
            if (small.TryGetValue(file, out RenderTexture made))
            {
                return made;
            }
            var whole = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (TryRead(file, whole))
            {
                made = new RenderTexture(SmallWidth, SmallHeight, 0, RenderTextureFormat.ARGB32) { name = "Small photo", useMipMap = false };
                RenderTexture before = RenderTexture.active;
                Graphics.Blit(whole, made);
                RenderTexture.active = before;
                small[file] = made;
            }
            UnityEngine.Object.Destroy(whole);
            return made;
        }

        private static bool TryRead(string file, Texture2D into)
        {
            try
            {
                return into.LoadImage(File.ReadAllBytes(file));
            }
            catch (Exception e) when (PhotoAlbum.IsDisk(e))
            {
                return false;       // somebody moved it: the tile stays empty and can still be deleted
            }
        }

        private static string DateOf(string file)
        {
            try
            {
                return File.GetLastWriteTime(file).ToString("d MMM, HH:mm", CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (PhotoAlbum.IsDisk(e))
            {
                return "";
            }
        }

        private static void Throw(RenderTexture made)
        {
            made.Release();
            UnityEngine.Object.Destroy(made);
        }

        /// <summary>As large as the room beside the card allows.</summary>
        private void SizeLarge()
        {
            VisualElement room = card;
            while (room.parent != null && room.name != "safe")
            {
                room = room.parent;
            }
            float width = Mathf.Min(Widest, room.worldBound.xMax - card.worldBound.xMax - Beside);
            if (width > 0f)
            {
                large.style.width = width;
                large.style.height = width / Shape;
            }
        }
    }
}
