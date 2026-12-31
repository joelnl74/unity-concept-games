using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Tells somebody on a hold that the button can stay down, and somebody who does that how it ends. Not before the first
    /// steps are over, never over another hint, and not any more once the player has done both.
    /// </summary>
    internal sealed class SwingOnHint
    {
        private const float HangsFor = 0.6f;        // s, before it says something
        private const int MostTimes = 3;            // each
        private const int KnowsHowTo = 3;           // holds in one go

        private float hung;
        private int startShown, endShown, holds, grabs;
        private bool hasEnded, wasOn;
        private string shown;

        public void Tick(OrangutanController ape, SandboxHud hud, SandboxRules rules, bool isTaken, float seconds)
        {
            bool isHanging = ape.State == ApeState.Swing, isOn = ape.SwingsOn;
            hung = isHanging && !isOn ? hung + seconds : 0f;
            holds = isOn ? holds + ape.GrabCount - grabs : holds;
            grabs = ape.GrabCount;
            hasEnded |= wasOn && !isOn && holds >= KnowsHowTo;
            wasOn = isOn;
            if (shown != null && (hud.HintShown != shown || isOn == (shown != End(ape, rules)) || !isOn && !isHanging))
            {
                hud.HideHint(shown);
                shown = null;
            }
            if (shown != null || isTaken || !ape.CanKeepMoving)
            {
                return;
            }
            if (isOn && isHanging && !hasEnded && endShown < MostTimes && holds > 0)
            {
                endShown++;
                Show(hud, End(ape, rules), rules.SwingOnHintTime);
            }
            else if (!isOn && hung > HangsFor && ape.Target != null && holds < KnowsHowTo && startShown < MostTimes)
            {
                startShown++;
                Show(hud, ape.TogglesKeepMoving ? rules.PressToSwingHint : rules.HoldToSwingHint, rules.SwingOnHintTime);
            }
        }

        private static string End(OrangutanController ape, SandboxRules rules) => ape.TogglesKeepMoving ? rules.PressToFlyHint : rules.LetGoToFlyHint;

        private void Show(SandboxHud hud, string text, float seconds)
        {
            shown = text;
            hung = 0f;
            hud.Hint(text, seconds, HudAction.Traverse);
        }
    }
}
