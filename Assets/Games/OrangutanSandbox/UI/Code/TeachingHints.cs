using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Teaches by doing: shows one hint at a time, moves on when the player has done it, and skips one that is ignored for
    /// a while. Things done before their turn are never shown.
    /// </summary>
    internal sealed class TeachingHints
    {
        private const float MovedEnough = 4f;       // metres
        private const float LookedEnough = 60f;     // degrees

        private readonly HudHint[] hints;
        private readonly float patience;
        private int index;
        private float shownFor;
        private float moved;
        private float looked;
        private float lastYaw = float.NaN;
        private bool grabbed;
        private bool interacted;

        public TeachingHints(HudHint[] hints, float patience)
        {
            this.hints = hints;
            this.patience = patience;
        }

        public bool IsRunning => index < hints.Length;
        public HudHint Current => hints[index];

        public void Tick(OrangutanController ape, float yaw, float seconds)
        {
            var v = ape.Velocity;
            if (ape.State == ApeState.Ground)
            {
                moved += new Vector2(v.x, v.z).magnitude * seconds;
            }
            if (!float.IsNaN(lastYaw))
            {
                looked += Mathf.Abs(Mathf.DeltaAngle(lastYaw, yaw));
            }
            lastYaw = yaw;
            grabbed |= ape.State == ApeState.Swing || ape.State == ApeState.Climb;
            interacted |= ape.State == ApeState.Cart || ape.Carried != null;
            shownFor += seconds;
            while (IsRunning && (shownFor > patience || IsDone(hints[index].Action)))
            {
                index++;
                shownFor = 0f;
            }
        }

        private bool IsDone(HudAction action)
        {
            switch (action)
            {
                case HudAction.Move: return moved > MovedEnough;
                case HudAction.Look: return looked > LookedEnough;
                case HudAction.Traverse: return grabbed;
                case HudAction.Interact: return interacted;
                default: return false;
            }
        }
    }
}
