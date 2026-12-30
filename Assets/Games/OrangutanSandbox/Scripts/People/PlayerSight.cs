using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Whether any player could see something that stands there. That is what a camera shows and nothing solid hides. The camera of
    /// another player is known while their window reports it; until then everything in a clear line from their orangutan counts.
    /// </summary>
    public sealed class PlayerSight
    {
        private const float HeadRoom = 2.5f, Inset = 0.05f, BodyWidth = 0.8f, BodyHeight = 1.9f;

        private readonly SandboxGame game;
        private readonly TownNightConfig config;
        private readonly Plane[] frame = new Plane[6];
        private PlayerView otherView;
        private float otherToldAt = float.MinValue;

        public PlayerSight(SandboxGame game, TownNightConfig config)
        {
            this.game = game;
            this.config = config;
        }

        private bool KnowsOther => Time.unscaledTime - otherToldAt < config.OtherViewAge;

        /// <summary>What the other player's camera shows at the moment. Tell it again and again: old news does not count.</summary>
        public void TellOther(in PlayerView view)
        {
            otherView = view;
            otherToldAt = Time.unscaledTime;
        }

        /// <summary>Feet is a spot on the ground; the thing is this wide and this high.</summary>
        public bool Sees(Vector3 feet, float width, float height)
        {
            return SeesHere(feet, width, height) || OtherSees(feet, width, height);
        }

        /// <summary>Somebody who stands there.</summary>
        public bool SeesPerson(Vector3 feet) => Sees(feet, BodyWidth, BodyHeight);

        /// <summary>The same for the player of this window only.</summary>
        public bool SeesPersonHere(Vector3 feet) => SeesHere(feet, BodyWidth, BodyHeight);

        private bool SeesHere(Vector3 feet, float width, float height)
        {
            Camera camera = game.Cam.Cam;
            GeometryUtility.CalculateFrustumPlanes(camera, frame);
            return Shows(camera.transform.position, config.ViewMargin, feet, width, height);
        }

        private bool OtherSees(Vector3 feet, float width, float height)
        {
            for (int i = 0; i < game.Everyone.Count; i++)
            {
                IOrangutan other = game.Everyone[i];
                if (ReferenceEquals(other, game.Ape))
                {
                    continue;
                }
                if (KnowsOther)
                {
                    otherView.Frame(frame, config.OtherPlayerSees);
                    return Shows(otherView.Eye, config.OtherViewMargin, feet, width, height);
                }
                if ((other.Centre - feet).sqrMagnitude <= config.OtherPlayerSees * config.OtherPlayerSees
                    && (IsClear(other.Centre, feet, width, height) || IsClear(other.Centre + Vector3.up * HeadRoom, feet, width, height)))
                {
                    return true;
                }
            }
            return false;
        }

        private bool Shows(Vector3 eye, float margin, Vector3 feet, float width, float height)
        {
            Bounds bounds = new Bounds(feet + Vector3.up * (height * 0.5f), new Vector3(width, height, width));
            bounds.Expand(margin * 2f);
            return GeometryUtility.TestPlanesAABB(frame, bounds) && IsClear(eye, feet, width, height);
        }

        /// <summary>A clear line to the bottom, middle or top, on either side or in between.</summary>
        private static bool IsClear(Vector3 eye, Vector3 feet, float width, float height)
        {
            Vector3 side = Vector3.Cross(Vector3.up, feet - eye).normalized * (width * 0.5f);
            for (int row = 0; row < 3; row++)
            {
                Vector3 at = feet + Vector3.up * Mathf.Lerp(Inset, height, row * 0.5f);
                for (int column = -1; column <= 1; column++)
                {
                    if (!Physics.Linecast(eye, at + side * column, Layers.World, QueryTriggerInteraction.Ignore))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
