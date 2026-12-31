using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The same prop in a shared town. The window of whoever last touched it moves it; in the other one it is taken along. A prop at
    /// rest is an ordinary sleeping prop in both, so either player can bump into it without waiting.
    /// </summary>
    public partial class PropItem
    {
        private const float LongestCorrection = 2f;     // m
        private const float FastestSpin = 40f;          // rad/s; the usual limit is too slow for something that was thrown

        private Vector3 mirrorPosition;
        private Quaternion mirrorRotation;
        private bool hadGravity;
        private float usualSpin;
        private int settleSteps;

        /// <summary>True while another window moves it.</summary>
        public bool IsMirror { get; private set; }

        /// <summary>Something ran into it, however softly.</summary>
        public event Action<PropItem, Collision> Struck;
        /// <summary>The leaf blower of the orangutan of this window has it.</summary>
        public event Action<PropItem> Blown;

        public void BeginMirror()
        {
            if (IsMirror)
            {
                return;
            }
            IsMirror = true;
            settleSteps = 0;
            hadGravity = Body.useGravity;
            usualSpin = Body.maxAngularVelocity;
            Body.useGravity = false;
            Body.maxAngularVelocity = FastestSpin;
            Body.linearDamping = Body.angularDamping = 0f;
            mirrorPosition = Body.position;
            mirrorRotation = Body.rotation;
            holdSteps = 0;
        }

        /// <summary>This window moves it from now on, from where it is shown here and with the speed it has.</summary>
        public void EndMirror()
        {
            settleSteps = 0;
            if (!IsMirror)
            {
                return;
            }
            IsMirror = false;
            Body.useGravity = hadGravity;
            Body.maxAngularVelocity = usualSpin;
            Body.linearDamping = damping;
            Body.angularDamping = spinDamping;
            slowFor = rocking = 0f;
        }

        public void Mirror(Vector3 position, Quaternion rotation)
        {
            mirrorPosition = position;
            mirrorRotation = rotation;
        }

        /// <summary>Out of the hands of somebody whose window decides where it flies.</summary>
        public void LetGo()
        {
            if (!Held)
            {
                return;
            }
            Held = false;
            transform.SetParent(homeParent, true);
            Body.position = transform.position;
            Body.rotation = transform.rotation;
            foreach (var c in colliders)
            {
                if (c != null)
                {
                    c.enabled = true;
                }
            }
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        /// <summary>Whether it was handled, and so whether goods of a shop are paid for, as the window knows that moved it.</summary>
        public void ShowHandled(bool isHandled) => Handled = isHandled;

        /// <summary>It came to rest here.</summary>
        public void SettleAt(Vector3 position, Quaternion rotation)
        {
            LetGo();
            EndMirror();
            mirrorPosition = position;
            mirrorRotation = rotation;
            LieStill();
            settleSteps = 4;        // physics wakes a moved prop once it notices the old contacts are gone
        }

        private void LieStill()
        {
            transform.SetPositionAndRotation(mirrorPosition, mirrorRotation);
            Body.position = mirrorPosition;
            Body.rotation = mirrorRotation;
            Body.linearVelocity = Body.angularVelocity = Vector3.zero;
            Body.Sleep();
        }

        private void FollowReal()
        {
            if (Held)
            {
                settleSteps = 0;
                return;
            }
            if (settleSteps > 0)
            {
                settleSteps--;
                LieStill();
                return;
            }
            BodyFollow.Steer(Body, mirrorPosition, mirrorRotation, LongestCorrection, Time.fixedDeltaTime);
            stirredAt = Time.time;
            bool isWet = Centre.y < BayBelow && Centre.y < game.Level.Water.Height(Centre.x, Centre.z);
            if (isWet && afloatFor <= 0f)
            {
                Splash(Centre);
            }
            afloatFor = isWet ? afloatFor + Time.fixedDeltaTime : 0f;
        }
    }
}
