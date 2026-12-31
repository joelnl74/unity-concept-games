namespace OrangutanSandbox
{
    /// <summary>What the traverse button does when it stays down. The numbers are saved.</summary>
    public enum KeepMovingMode
    {
        /// <summary>Keeps moving for as long as it is held: from hold to hold.</summary>
        Hold = 0,

        /// <summary>One press starts that and the next one ends it.</summary>
        Toggle = 1,

        /// <summary>One press for every hold.</summary>
        Off = 2,
    }
}
