namespace OrangutanSandbox
{
    /// <summary>Why a hold nearby is not an option.</summary>
    public enum GripRejection
    {
        None,
        Disabled,
        JustReleased,
        WrongAction,
        NoFreeHand,
        NotFromTheCart,
        OutOfReach,
        TooHigh,
        TooLow,
        WrongDirection,
        WrongSide,
        /// <summary>Set by the motor, which asks the physics scene. A query never knows this.</summary>
        Blocked,
    }
}
