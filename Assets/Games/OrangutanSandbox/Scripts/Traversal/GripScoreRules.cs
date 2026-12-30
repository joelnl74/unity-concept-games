namespace OrangutanSandbox
{
    /// <summary>Numbers for ranking holds, copied from OrangutanTuning for one query. Plain data.</summary>
    public struct GripScoreRules
    {
        public float PerpendicularWeight, PerpendicularFullSpeed;
        public float OnwardWeight;
        /// <summary>Score by which another hold has to be better before the target changes.</summary>
        public float KeepTarget;
        public float ArmLength, HangDrop, CatchDistance;
        public float Gravity, ReachSpeed, ReachSpeedTimed, TimedReleaseSpeed;
        /// <summary>For releases while swinging away from the next hold.</summary>
        public float ReachSpeedBackswing, BackswingSpeed;
        public float ArcSpeedTimed, LongestFlight;
        /// <summary>Timing of a leap that does not start from a hold, -1 to 1.</summary>
        public float LeapTiming;
    }
}
