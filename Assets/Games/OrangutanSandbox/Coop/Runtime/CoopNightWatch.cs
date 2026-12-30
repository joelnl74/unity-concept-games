using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// For the two-window test: writes down whenever somebody goes home or comes out, and whether that happened in the picture of this
    /// window. It looks for itself and does not ask PlayerSight, which it is there to check.
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed class CoopNightWatch : MonoBehaviour
    {
        private const float Tall = 1.7f, Clear = 0.05f;

        private readonly Plane[] frame = new Plane[6];
        private bool[] wasAway;
        private Vector3[] stood;
        private bool[] wasShown;
        private int wentIn, cameOut, seen;

        public string Result => "went in " + wentIn + ", came out " + cameOut + ", in the picture " + seen;

        private void LateUpdate()
        {
            SandboxGame game = SandboxGame.Instance;
            if (game == null)
            {
                return;
            }
            var people = game.Level.People;
            bool isFirst = wasAway == null;
            if (isFirst)
            {
                wasAway = new bool[people.Count];
                wasShown = new bool[people.Count];
                stood = new Vector3[people.Count];
            }
            Camera camera = game.Cam.Cam;
            GeometryUtility.CalculateFrustumPlanes(camera, frame);
            for (int i = 0; i < people.Count; i++)
            {
                bool isAway = people[i].IsAway;
                Vector3 at = isAway ? stood[i] : people[i].transform.position;
                bool isShown = IsInPicture(camera.transform.position, at);
                if (!isFirst && isAway != wasAway[i])
                {
                    // gone from the last picture, or new in this one
                    bool isSeen = isAway ? wasShown[i] : isShown;
                    wentIn += isAway ? 1 : 0;
                    cameOut += isAway ? 0 : 1;
                    seen += isSeen ? 1 : 0;
                    CoopTestSteps.Mark((isSeen ? "IN THE PICTURE: " : "") + "person " + i + (isAway ? " went in at " : " came out at ") + at.ToString("0.0"));
                }
                wasAway[i] = isAway;
                wasShown[i] = isShown;
                stood[i] = at;
            }
        }

        private bool IsInPicture(Vector3 eye, Vector3 feet)
        {
            Bounds body = new Bounds(feet + Vector3.up * (Tall * 0.5f), new Vector3(0.5f, Tall, 0.5f));
            if (!GeometryUtility.TestPlanesAABB(frame, body))
            {
                return false;
            }
            for (int i = 0; i < 3; i++)
            {
                if (!Physics.Linecast(eye, feet + Vector3.up * Mathf.Lerp(Clear, Tall, i * 0.5f), Layers.World, QueryTriggerInteraction.Ignore))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
