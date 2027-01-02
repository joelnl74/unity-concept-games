using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>How far down the picture has to reach, so that it does not show the darkness below a room.</summary>
    public static class FloorFrame
    {
        /// <param name="place">Where the hero stands.</param>
        /// <param name="reach">How far the picture shows from there: to each side and down, metres.</param>
        /// <returns>The lower edge of the lowest floor in sight. The place itself when there is none.</returns>
        public static float LowestFloor(WalkGrid grid, Vector2 place, Vector2 reach)
        {
            for (float y = place.y - reach.y; y < place.y; y += grid.CellSize)
            {
                for (float x = place.x - reach.x; x <= place.x + reach.x; x += grid.CellSize)
                {
                    int cell = grid.CellAt(new Vector2(x, y));
                    if (grid.RoomAt(cell, false) > 0f)
                    {
                        return Mathf.Min(place.y, grid.MiddleOf(cell).y - grid.CellSize * 0.5f);
                    }
                }
            }
            return place.y;
        }
    }
}
