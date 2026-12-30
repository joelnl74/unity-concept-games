using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Going home and coming out in the guest's window. The host decides, with both cameras in mind, but its word takes a moment to
    /// arrive and the guest may have turned round since. So whoever is in the guest's picture stays in it until the guest looks away,
    /// and whoever is not does not turn up in it. Used by CoopPeople.
    /// </summary>
    public sealed class CoopNight
    {
        private const float SayAgain = 0.4f;        // s; also when the camera stands still, because the host forgets old news

        private readonly PlayerSight sight;
        private CameraReport told;
        private float sinceTold = float.MaxValue;

        public CoopNight(PlayerSight sight) => this.sight = sight;

        /// <summary>The host has them indoors or out there. True when they are in the street in this window as well.</summary>
        public bool Follows(Townsperson person, bool isAway, Vector3 at, bool isFirstNews)
        {
            if (person.IsAway != isAway)
            {
                bool isInPicture = !isFirstNews && sight.SeesPersonHere(isAway ? person.transform.position : at);
                if (!isInPicture)
                {
                    person.ShowAway(isAway, at);
                }
            }
            return !person.IsAway;
        }

        /// <summary>Guest: whether it is time to tell the host what the camera shows.</summary>
        public bool IsViewDue(Camera camera, float interval, float dt, out CameraReport report)
        {
            sinceTold += dt;
            report = default;
            if (sinceTold < interval)
            {
                return false;
            }
            report = new CameraReport(PlayerView.Of(camera));
            if (report.Equals(told) && sinceTold < SayAgain)
            {
                return false;
            }
            told = report;
            sinceTold = 0f;
            return true;
        }

        /// <summary>Host: what the guest's camera shows.</summary>
        public void Hear(in CameraReport report) => sight.TellOther(report.View);
    }
}
