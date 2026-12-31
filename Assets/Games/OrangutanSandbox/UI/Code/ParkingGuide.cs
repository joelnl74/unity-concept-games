using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The last metres of the valet job in words, so nobody stands next to the parking spot wondering why nothing happens.</summary>
    internal sealed class ParkingGuide
    {
        private string text;
        private string pattern;
        private int metres = -1;

        /// <summary>What the job should say now, or null for its usual text.</summary>
        public string Say(SandboxGame game, OrangutanController ape)
        {
            if (!game.MissionActive || ape.State != ApeState.Cart)
            {
                return null;
            }
            SandboxRules rules = game.Rules;
            Vector3 off = game.Cart.transform.position - game.GoalPosition;
            off.y = 0f;
            float distance = off.magnitude;
            if (distance > rules.ParkingHelpRadius)
            {
                return null;
            }
            return distance < rules.ParkingRadius ? rules.StopHereText : ToGo(rules.ParkThereText, distance - rules.ParkingRadius);
        }

        /// <summary>Makes a new text only when the number changes.</summary>
        private string ToGo(string form, float distance)
        {
            int now = Mathf.Max(1, Mathf.CeilToInt(distance));
            if (now != metres || form != pattern)
            {
                metres = now;
                pattern = form;
                text = string.Format(form, now);
            }
            return text;
        }
    }
}
