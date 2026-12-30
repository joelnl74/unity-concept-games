using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Shows where the other player is: a badge with a shape and number of their own, name and distance. Above their head when they
    /// are in the picture, otherwise at the edge of the screen with an arrow. Side by side only the badge is left, so that it covers
    /// neither of the two, and it keeps clear of the prompt and the hint of the HUD. Its look is in PartnerMarker.uxml and .uss.
    /// </summary>
    [DefaultExecutionOrder(110)]        // after the camera and the HUD
    [RequireComponent(typeof(UIDocument))]
    public sealed class PartnerMarker : MonoBehaviour
    {
        private const string HostClass = "partner--one", GuestClass = "partner--two", AwayClass = "partner--away", NearClass = "partner--near", LateClass = "partner--late";
        private const float AbovePlate = 18f, ArrowGap = 22f, ArrowCorner = 16f, Clear = 14f;     // pixels at 1080p
        private const float DodgeRate = 700f;       // pixels per second
        private const float StaysNear = 0.7f;       // m further before the name comes back, or it would flicker

        [SerializeField] private UIDocument document;
        [SerializeField, Range(0f, 0.15f), Tooltip("Free edge of the screen, share of its width and height")]
        private float safeArea = 0.05f;
        [SerializeField, Min(0f), Tooltip("Metres above the feet")]
        private float height = 1.75f;
        [SerializeField, Min(0f), Tooltip("Metres. Nearer than this and in the picture, only the badge with the number is shown")]
        private float nearDistance = 4f;
        [SerializeField, Tooltip("Instead of the distance while the other window does not answer")]
        private string lateText = "no news…";

        private VisualElement marker, plate, arrow;
        private Label number, title, distance;
        private RemoteOrangutan partner;
        private int shownMetres = -1, shownSince;
        private float dodged;       // how far it has stepped aside for the prompt, pixels, up is below 0
        private CoopSession session;

        public bool IsShown { get; private set; }
        /// <summary>The partner is outside the picture and the marker is at its edge.</summary>
        public bool IsAtEdge { get; private set; }
        /// <summary>Only the badge.</summary>
        public bool IsNear { get; private set; }
        /// <summary>The plate, in shares of the screen from the top left.</summary>
        public Rect Area
        {
            get
            {
                var all = marker.parent.layout.size;
                var now = plate.worldBound;
                return new Rect(now.position / all, now.size / all);
            }
        }

        private void OnEnable()
        {
            var root = document.rootVisualElement;
            marker = root.Q("partner");
            plate = root.Q("plate");
            arrow = root.Q("arrow");
            number = root.Q<Label>("number");
            title = root.Q<Label>("name");
            distance = root.Q<Label>("distance");
            marker.style.display = DisplayStyle.None;
            IsShown = IsAtEdge = IsNear = false;
            shownMetres = -1;
            dodged = 0f;
            partner = null;
            session = NetworkManager.Singleton != null ? NetworkManager.Singleton.GetComponent<CoopSession>() : null;
        }

        private static RemoteOrangutan Other(SandboxGame game)
        {
            for (int i = 0; i < game.Everyone.Count; i++)
            {
                if (game.Everyone[i] is RemoteOrangutan other)
                {
                    return other;
                }
            }
            return null;
        }

        private void LateUpdate()
        {
            var game = SandboxGame.Instance;
            var other = game == null || game.IsWaiting ? null : Other(game);
            if (other != partner)
            {
                partner = other;
                if (partner != null)
                {
                    number.text = partner.Number.ToString();
                    title.text = "Player " + partner.Number;
                    marker.EnableInClassList(HostClass, partner.Number == 1);
                    marker.EnableInClassList(GuestClass, partner.Number == 2);
                }
            }
            // side by side in the cart they need no sign, and it would cover the road
            bool isBeside = partner != null && partner.State == ApeState.Cart && game.Ape.State == ApeState.Cart;
            bool show = partner != null && partner.Track.HasAny && !isBeside;
            if (show != IsShown)
            {
                IsShown = show;
                marker.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                // the layout knows its size a frame later; until then it could stand half outside the picture
                marker.style.visibility = Visibility.Hidden;
                shownSince = Time.frameCount;
            }
            if (!show)
            {
                return;
            }
            float gap = (partner.Centre - game.Ape.Centre).magnitude;
            bool isLate = session != null && session.IsPartnerLate;
            int metres = isLate ? -2 : Mathf.RoundToInt(gap);
            if (metres != shownMetres)
            {
                shownMetres = metres;
                distance.text = isLate ? lateText : metres + " m";
                marker.EnableInClassList(LateClass, isLate);
            }
            Place(game, partner.transform.position + Vector3.up * height);
            bool isNear = !IsAtEdge && !isLate && gap < nearDistance + (IsNear ? StaysNear : 0f);
            if (isNear != IsNear)
            {
                IsNear = isNear;
                marker.EnableInClassList(NearClass, isNear);
            }
        }

        /// <summary>How far to move up (below 0) or down so that the plate does not lie on this. 0 when it does not.</summary>
        private static float StepAside(Vector2 at, Vector2 half, Rect share, Vector2 size, float top)
        {
            var area = new Rect(share.position * size, share.size * size);
            if (area.width <= 0f || at.x + half.x < area.xMin - Clear || at.x - half.x > area.xMax + Clear || at.y + half.y < area.yMin - Clear || at.y - half.y > area.yMax + Clear)
            {
                return 0f;
            }
            float above = area.yMin - Clear - half.y;
            return above > top ? above - at.y : area.yMax + Clear + half.y - at.y;
        }

        private void Place(SandboxGame game, Vector3 world)
        {
            var cam = game.Cam.Cam;
            var size = marker.parent.layout.size;
            if (float.IsNaN(size.x) || size.x < 1f)
            {
                return;             // not laid out yet
            }
            var view = cam.WorldToViewportPoint(world);
            var half = plate.layout.size * 0.5f;
            if (float.IsNaN(half.x))
            {
                return;             // nor is the plate
            }
            if (marker.style.visibility == Visibility.Hidden && Time.frameCount > shownSince + 1)
            {
                marker.style.visibility = StyleKeyword.Null;
            }
            var at = new Vector2(view.x * size.x, (1f - view.y) * size.y - half.y - AbovePlate);
            var middle = size * 0.5f;
            float edgeX = size.x * safeArea + half.x + ArrowGap, edgeY = size.y * safeArea + half.y + ArrowGap;
            bool isIn = view.z > 0.3f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
            var way = Vector2.down;
            float head = at.x;
            if (isIn)
            {
                // near the edge the plate stays whole and its arrow still points at the head
                at = new Vector2(Mathf.Clamp(at.x, edgeX, size.x - edgeX), Mathf.Clamp(at.y, edgeY, size.y - edgeY));
            }
            else
            {
                // somebody behind the camera is left or right, the way the player would turn
                var local = cam.transform.InverseTransformPoint(world);
                bool isAhead = local.z > 0.3f;
                way = isAhead ? at - middle : new Vector2(local.x < 0f ? -1f : 1f, 0f);
                float fit = Mathf.Min((middle.x - edgeX) / Mathf.Max(Mathf.Abs(way.x), 0.001f), (middle.y - edgeY) / Mathf.Max(Mathf.Abs(way.y), 0.001f));
                at = middle + way * (isAhead ? Mathf.Min(fit, 1f) : fit);
            }
            float aside = StepAside(at, half, game.Hud.PromptArea, size, edgeY);
            aside = aside != 0f ? aside : StepAside(at, half, game.Hud.HintArea, size, edgeY);
            dodged = Mathf.MoveTowards(dodged, aside, DodgeRate * Time.unscaledDeltaTime);
            at.y += dodged;
            if (isIn == IsAtEdge)
            {
                IsAtEdge = !isIn;
                marker.EnableInClassList(AwayClass, IsAtEdge);
            }
            marker.style.translate = new Translate(at.x, at.y);
            if (IsAtEdge)
            {
                way.Normalize();
                // around the plate and not in a circle, because the plate is wide
                float reach = Mathf.Min((half.x + ArrowGap) / Mathf.Max(Mathf.Abs(way.x), 0.001f), (half.y + ArrowGap) / Mathf.Max(Mathf.Abs(way.y), 0.001f));
                arrow.style.translate = new Translate(way.x * reach, way.y * reach);
                arrow.style.rotate = new Rotate(Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            }
            else
            {
                float side = Mathf.Max(half.x - ArrowCorner, 0f);
                arrow.style.translate = new Translate(Mathf.Clamp(head - at.x, -side, side), half.y + 8f);
                arrow.style.rotate = new Rotate(90f);
            }
        }
    }
}
