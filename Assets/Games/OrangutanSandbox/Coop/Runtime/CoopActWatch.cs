using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// For the two-window test: writes down whenever one of the orangutans in this window starts or ends something it does by itself,
    /// with the wall clock, so that the logs of both windows can be laid side by side.
    /// </summary>
    [DefaultExecutionOrder(210)]
    public sealed class CoopActWatch : MonoBehaviour
    {
        private readonly Dictionary<IOrangutan, IdleAct> last = new Dictionary<IOrangutan, IdleAct>();

        private void LateUpdate()
        {
            SandboxGame game = SandboxGame.Instance;
            if (game == null || game.IsWaiting)
            {
                return;
            }
            var everyone = game.Everyone;
            for (int i = 0; i < everyone.Count; i++)
            {
                OrangutanPose pose = everyone[i].transform.GetComponent<OrangutanPose>();
                last.TryGetValue(everyone[i], out IdleAct before);
                if (pose.Act == before)
                {
                    continue;
                }
                last[everyone[i]] = pose.Act;
                CoopTestSteps.Mark((everyone[i] is RemoteOrangutan ? "the other: " : "own: ") + pose.Act + " arm " + pose.ActHand + " age " + pose.ActAge.ToString("0.00") + " sitting " + pose.Seated.ToString("0.0"));
            }
        }
    }
}
