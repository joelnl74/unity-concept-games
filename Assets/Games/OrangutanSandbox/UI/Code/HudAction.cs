namespace OrangutanSandbox
{
    /// <summary>
    /// What a prompt can ask for. The values are saved in the glyph sets and in UXML: add new ones at the end.
    /// </summary>
    public enum HudAction
    {
        None,
        Move,
        Look,
        Traverse,       // jump, grab, let go
        Interact,       // drive, pick up, drop
        Use,            // throw, blow
        Handbrake,
        CallCart,
        Pause,
        Submit,
        Back,
        Change,         // left and right on a setting
        NextPage,
        Drop,           // let go, climb down over an edge
        Throttle,
        Brake,          // and drive backwards
        Steer,
        Aim,            // raise and lower a camera
        TurnCamera      // for a selfie
    }
}
