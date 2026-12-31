namespace OrangutanSandbox
{
    /// <summary>
    /// Whether the player wants to keep moving with the button held. Each way of moving reads KeepsMoving and decides what that
    /// means there; until now only swinging does (OrangutanController.SwingOn.cs).
    /// </summary>
    public partial class OrangutanController
    {
        private readonly HeldTraverse held = new HeldTraverse();

        /// <summary>Test hook, next to the others: the button is held.</summary>
        public bool ExternalTraverse { get; set; }

        /// <summary>The player chose that a held button keeps it moving.</summary>
        public bool CanKeepMoving => input.Options.KeepMoving != KeepMovingMode.Off;

        /// <summary>One press starts it and the next one ends it.</summary>
        public bool TogglesKeepMoving => input.Options.KeepMoving == KeepMovingMode.Toggle;

        /// <summary>The button has been down for longer than a tap.</summary>
        public bool KeepsMoving => held.IsHeld && CanKeepMoving && held.KeepsMoving(UnityEngine.Time.time, Tuning.KeepMovingAfter);

        /// <summary>Once a frame, before a press of this frame is handled.</summary>
        private void HoldTraverse(bool isDown)
        {
            if (!isDown && held.IsDown)
            {
                BeforeTraverseUp();
            }
            held.Set(isDown);
        }

        private void MeanTraverse()
        {
            if (ExternalInput && ExternalTraverse)
            {
                held.Set(true);
            }
            held.Press(UnityEngine.Time.time);
        }

        private void ForgetTraverse()
        {
            held.Forget();
            isHopWaiting = false;
        }
    }
}
