using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Teaches by doing: shows one hint at a time, moves on when the player has done it, and skips one that is ignored for
    /// a while. Things done before their turn are never shown. While something else has the line it waits, but still sees
    /// what the player does.
    /// </summary>
    internal sealed class TeachingHints
    {
        private const float MovedEnough = 4f;       // metres
        private const float LookedEnough = 60f;     // degrees
        private const float FastEnough = 3f;        // m/s
        private const float SteeredEnough = 25f;    // degrees
        private const float BrakedEnough = 2f;      // m/s lost since the fastest moment

        private readonly HudHint[] hints;
        private readonly float patience;
        private int index;
        private float shownFor;
        private float moved;
        private float looked;
        private float lastYaw = float.NaN;
        private bool grabbed;
        private bool interacted;
        private float cartYaw = float.NaN;
        private float steered;
        private float topSpeed;
        private bool braked;

        public TeachingHints(HudHint[] hints, float patience)
        {
            this.hints = hints;
            this.patience = patience;
        }

        public bool IsRunning => index < hints.Length;
        public HudHint Current => hints[index];

        public void Tick(OrangutanController ape, GolfCart cart, float yaw, float seconds, bool isShown)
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
            if (ape.State == ApeState.Cart)
            {
                TickCart(cart);
            }
            shownFor += isShown ? seconds : 0f;
            while (IsRunning && (shownFor > patience || IsDone(hints[index].Action)))
            {
                index++;
                shownFor = 0f;
            }
        }

        private void TickCart(GolfCart cart)
        {
            float yaw = cart.transform.eulerAngles.y;
            if (!float.IsNaN(cartYaw))
            {
                steered += Mathf.Abs(Mathf.DeltaAngle(cartYaw, yaw));
            }
            cartYaw = yaw;
            topSpeed = Mathf.Max(topSpeed, cart.Speed);
            braked |= cart.Speed < topSpeed - BrakedEnough;
        }

        private bool IsDone(HudAction action)
        {
            switch (action)
            {
                case HudAction.Move: return moved > MovedEnough;
                case HudAction.Look: return looked > LookedEnough;
                case HudAction.Traverse: return grabbed;
                case HudAction.Interact: return interacted;
                case HudAction.Throttle: return topSpeed > FastEnough;
                case HudAction.Steer: return steered > SteeredEnough;
                case HudAction.Brake: return braked;
                default: return false;
            }
        }
    }
}
