namespace OrangutanSandbox
{
    /// <summary>
    /// All there is to know about the time: it was this hour at that moment of the time source, and goes on at this speed.
    /// It only changes when somebody sets the clock, never by itself, so two players can share it without sending it all the time.
    /// </summary>
    public readonly struct DayAnchor
    {
        public DayAnchor(float hour, double at, float speed)
        {
            Hour = hour;
            At = at;
            Speed = speed;
        }

        public float Hour { get; }
        /// <summary>Seconds on the time source.</summary>
        public double At { get; }
        /// <summary>1 is the speed of the config, 0 stands still.</summary>
        public float Speed { get; }
    }
}
