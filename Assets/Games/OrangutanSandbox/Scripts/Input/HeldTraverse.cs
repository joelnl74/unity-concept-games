using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The traverse button as something that is held: after a moment it says "keep moving". It knows nothing about swinging, so
    /// every way of moving can ask it the same question. Only a press that was made while the orangutan listened counts.
    /// </summary>
    public sealed class HeldTraverse
    {
        private bool isMeant;       // pressed while somebody was listening, and not taken back since
        private float pressedAt;    // s

        /// <summary>The button is down, after a press that counts.</summary>
        public bool IsDown { get; private set; }

        public void Press(float now)
        {
            isMeant = true;
            pressedAt = now;
        }

        /// <summary>The button as it is in this frame, before a press of this frame is handled.</summary>
        public void Set(bool isDown)
        {
            IsDown = isDown;
            isMeant &= isDown;
        }

        /// <summary>Whatever is held does not count any more. It takes a new press.</summary>
        public void Forget() => isMeant = IsDown = false;

        /// <summary>A press that counts is still held, however short it is.</summary>
        public bool IsHeld => isMeant && IsDown;

        /// <summary>It has been held for longer than a tap.</summary>
        public bool KeepsMoving(float now, float after) => IsHeld && now - pressedAt >= after;
    }
}
