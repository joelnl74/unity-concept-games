using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// The dodge of a mage looks like a jump through the air: it comes apart where it starts, leaves faint shapes
    /// on its way, and comes together where it ends. In the fight it is the same dodge as before.
    /// </summary>
    public sealed class BlinkView : MonoBehaviour
    {
        private const float GhostStrength = 0.6f;

        [SerializeField] private SpriteRenderer leaving;
        [SerializeField] private SpriteRenderer arriving;
        [SerializeField, Tooltip("The shapes it leaves on its way.")]
        private SpriteRenderer[] ghosts;
        [SerializeField] private SpriteStrip leavingStrip;
        [SerializeField] private SpriteStrip arrivingStrip;
        [SerializeField, Min(0.05f), Tooltip("How long one of the two takes, seconds.")]
        private float stripSeconds = 0.36f;
        [SerializeField, Min(0.05f), Tooltip("How long a shape stays, seconds.")]
        private float ghostSeconds = 0.3f;
        [SerializeField, Min(0.1f), Tooltip("Metres between two shapes.")]
        private float ghostSpacing = 1f;

        private Vector2 leavingPlace;
        private Vector2 arrivingPlace;
        private Vector2 lastGhost;
        private Vector2[] ghostPlaces;
        private float[] ghostTimes;
        private int nextGhost;
        private float leavingTime = float.NegativeInfinity;
        private float arrivingTime = float.NegativeInfinity;
        private bool wasAway;

        private void Awake()
        {
            ghostPlaces = new Vector2[ghosts.Length];
            ghostTimes = new float[ghosts.Length];
            System.Array.Fill(ghostTimes, float.NegativeInfinity);
        }

        /// <param name="isAway">Between its start and its end, where the mage itself does not show.</param>
        /// <param name="place">Where the mage is now.</param>
        public void Show(bool isAway, Vector2 place, Sprite pose, Color colour)
        {
            if (isAway && !wasAway)
            {
                leavingPlace = place;
                lastGhost = place;
                leavingTime = Time.time;
            }
            else if (!isAway && wasAway)
            {
                arrivingPlace = place;
                arrivingTime = Time.time;
            }
            wasAway = isAway;
            if (isAway && Vector2.Distance(place, lastGhost) >= ghostSpacing)
            {
                LeaveGhost(place, pose);
            }
            ShowStrip(leaving, leavingStrip, leavingPlace - place, leavingTime, colour);
            ShowStrip(arriving, arrivingStrip, arrivingPlace - place, arrivingTime, colour);
            for (int i = 0; i < ghosts.Length; i++)
            {
                float left = 1f - (Time.time - ghostTimes[i]) / ghostSeconds;
                ghosts[i].enabled = left > 0f;
                ghosts[i].transform.localPosition = ghostPlaces[i] - place;
                colour.a = GhostStrength * left;
                ghosts[i].color = colour;
            }
        }

        private void LeaveGhost(Vector2 place, Sprite pose)
        {
            lastGhost = place;
            ghostPlaces[nextGhost] = place;
            ghostTimes[nextGhost] = Time.time;
            ghosts[nextGhost].sprite = pose;
            nextGhost = (nextGhost + 1) % ghosts.Length;
        }

        private void ShowStrip(SpriteRenderer shown, SpriteStrip strip, Vector2 away, float startTime, Color colour)
        {
            float share = (Time.time - startTime) / stripSeconds;
            shown.enabled = share < 1f;
            if (shown.enabled)
            {
                shown.sprite = strip.At(share);
                shown.color = colour;
                shown.transform.localPosition = away;
            }
        }
    }
}
