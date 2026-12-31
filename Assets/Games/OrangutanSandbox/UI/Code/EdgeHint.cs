using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Tells somebody who hangs from an edge that the hands can go along it. Not before the first steps are over, never over
    /// another hint, and not any more once the player has done it.
    /// </summary>
    internal sealed class EdgeHint
    {
        private const float HangsFor = 0.7f;        // s, before it says something
        private const float MovedEnough = 0.8f;     // m along an edge
        private const int MostTimes = 3;

        private float hung, moved;
        private int shown;
        private bool isShowing;

        public void Tick(OrangutanController ape, SandboxHud hud, SandboxRules rules, bool isTaken, float seconds)
        {
            bool isHanging = ape.IsHanging;
            hung = isHanging ? hung + seconds : 0f;
            if (isHanging)
            {
                Vector3 speed = ape.Velocity - ape.WallVelocity;
                moved += new Vector2(speed.x, speed.z).magnitude * seconds * (hung > 0.4f ? 1f : 0f);
            }
            if (isShowing && (!isHanging || moved > MovedEnough))
            {
                isShowing = false;
                hud.HideHint(rules.ShimmyHint);
            }
            if (isShowing || isTaken || hung < HangsFor || moved > MovedEnough || shown >= MostTimes)
            {
                return;
            }
            isShowing = true;
            shown++;
            hung = 0f;
            hud.Hint(rules.ShimmyHint, rules.ShimmyHintTime, HudAction.Move);
        }
    }
}
