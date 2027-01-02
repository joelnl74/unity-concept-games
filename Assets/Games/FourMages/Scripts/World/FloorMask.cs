using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Keeps mud, magma and circles of runes on the floor: they never lie over a wall.</summary>
    [RequireComponent(typeof(SpriteMask))]
    public sealed class FloorMask : MonoBehaviour
    {
        /// <summary>For a room without a map, metres.</summary>
        private const float WholeRoom = 200f;

        private static readonly int FloorId = Shader.PropertyToID("_FourMagesFloor");
        private static readonly int FloorSizeId = Shader.PropertyToID("_FourMagesFloorSize");

        [SerializeField] private SpriteMask mask;
        [SerializeField, Tooltip("Off: what it holds also stays off the stone rims of the pools. On: the red warnings use this floor too.")]
        private bool coversRims;

        private WalkGrid shown;
        private Texture2D picture;

        private void OnDestroy() => Clear();

        /// <param name="grid">Null: everything is floor.</param>
        public void Show(WalkGrid grid)
        {
            if (picture != null && grid == shown)
            {
                return;
            }
            Clear();
            shown = grid;
            picture = new Texture2D(grid?.Width ?? 1, grid?.Height ?? 1, TextureFormat.RGBA32, false)
            {
                name = "Floor", filterMode = FilterMode.Point
            };
            var pixels = new Color32[picture.width * picture.height];
            for (int i = 0; i < pixels.Length; i++)
            {
                bool isFloor = grid == null || (!grid.StopsShots(grid.MiddleOf(i)) && (coversRims || !grid.IsKerb(i)));
                pixels[i] = isFloor ? new Color32(255, 255, 255, 255) : default;
            }
            picture.SetPixels32(pixels);
            picture.Apply();
            if (coversRims)
            {
                float cell = grid?.CellSize ?? WholeRoom;
                Shader.SetGlobalTexture(FloorId, picture);
                Shader.SetGlobalVector(FloorSizeId, new Vector2(picture.width, picture.height) * cell);
            }
            mask.sprite = Sprite.Create(
                picture, new Rect(0f, 0f, picture.width, picture.height), Vector2.one * 0.5f, 1f / (grid?.CellSize ?? WholeRoom), 0,
                SpriteMeshType.FullRect);
        }

        private void Clear()
        {
            if (picture == null)
            {
                return;
            }
            Destroy(mask.sprite);
            Destroy(picture);
            picture = null;
        }
    }
}
