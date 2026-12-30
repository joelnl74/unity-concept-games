using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>One line per frame for the two-window test: when, how long the frame took, and where this window shows both orangutans.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class CoopTestLog : MonoBehaviour
    {
        private StreamWriter file;

        public void Open(string path)
        {
            file = new StreamWriter(path);
            file.WriteLine("ms,frame,ownState,ownX,ownY,ownZ,ownFacing,otherState,otherX,otherY,otherZ,otherFacing,cartX,cartY,cartZ");
        }

        private static string Of(IOrangutan one)
        {
            if (one == null)
            {
                return ",,,,";
            }
            var p = one.transform.position;
            return string.Format(CultureInfo.InvariantCulture, "{0},{1:0.0000},{2:0.0000},{3:0.0000},{4:0.0}", one.State, p.x, p.y, p.z, one.Facing);
        }

        private void LateUpdate()
        {
            var game = SandboxGame.Instance;
            if (file == null || game == null || game.IsWaiting)
            {
                return;
            }
            var cart = game.Cart.transform.position;
            double ms = (DateTime.UtcNow - DateTime.UnixEpoch).TotalMilliseconds;
            file.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.00},{2},{3},{4:0.000},{5:0.000},{6:0.000}", ms, Time.unscaledDeltaTime * 1000f,
                Of(game.Ape), Of(game.Everyone.Count > 1 ? game.Everyone[1] : null), cart.x, cart.y, cart.z));
        }

        private void OnDestroy() => file?.Dispose();
    }
}
