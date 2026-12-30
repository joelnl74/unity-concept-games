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
        private CoopItems items;

        public void Open(string path)
        {
            file = new StreamWriter(path);
            file.WriteLine("ms,frame,ownState,ownX,ownY,ownZ,ownFacing,otherState,otherX,otherY,otherZ,otherFacing,cartX,cartY,cartZ,cartYaw,cartSpeed,moves,ownInX,ownInY,ownInZ,otherInX,otherInY,otherInZ,propX,propY,propZ,held,moving,personX,personY,personZ,personState,personReaction");
            items = FindAnyObjectByType<CoopItems>();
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

        /// <summary>Which townsperson is written down.</summary>
        public int Person { get; set; }

        private static string In(Transform cart, IOrangutan one)
        {
            var p = one != null && one.State == ApeState.Cart ? cart.InverseTransformPoint(one.transform.position) : Vector3.zero;
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0000},{1:0.0000},{2:0.0000}", p.x, p.y, p.z);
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
            var other = game.Everyone.Count > 1 ? game.Everyone[1] : null;
            file.Write(string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.00},{2},{3},{4:0.0000},{5:0.0000},{6:0.0000},{7:0.00},{8:0.00},{9},{10},{11}", ms, Time.unscaledDeltaTime * 1000f,
                Of(game.Ape), Of(other), cart.x, cart.y, cart.z, game.Cart.transform.eulerAngles.y, game.Cart.Speed, game.Cart.IsMirror ? 0 : 1, In(game.Cart.transform, game.Ape), In(game.Cart.transform, other)));
            var prop = CoopTestSteps.Watched;
            var at = prop != null ? prop.transform.position : Vector3.zero;
            var person = game.Level.People[Person];
            var stands = person.transform.position;
            file.WriteLine(string.Format(CultureInfo.InvariantCulture, ",{0:0.0000},{1:0.0000},{2:0.0000},{3},{4},{5:0.0000},{6:0.0000},{7:0.0000},{8},{9}", at.x, at.y, at.z, prop != null && prop.Held ? 1 : 0,
                items != null ? items.ActiveCount : 0, stands.x, stands.y, stands.z, person.State, person.Reaction));
        }

        private void OnDestroy() => file?.Dispose();
    }
}
