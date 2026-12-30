using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What somebody has to know to show a townsperson in another window. Where they are is told apart from this.</summary>
    public struct TownView
    {
        public TownState State;
        public Reaction Reaction;
        /// <summary>Which part of the tidying round they are at.</summary>
        public int Step;
        /// <summary>They have seen something out of place and are about to fetch it.</summary>
        public bool IsAboutToTidy;
        /// <summary>The head follows Look, also while idle.</summary>
        public bool Stares;
        /// <summary>Rolling over the pavement, or getting up from it: the whole body turns, not only the yaw.</summary>
        public bool IsDown;
        /// <summary>About a belonging of theirs, see TownspersonThings: after the thief, given up, bending down to it or holding it.</summary>
        public bool IsChasing, HasGivenUp, HasLifted;
        /// <summary>Degrees. Glance is how far they turn their head while idle.</summary>
        public float Yaw, Glance;
        public Vector3 Look;
        /// <summary>The way they dive.</summary>
        public Vector3 Dodge;
    }
}
