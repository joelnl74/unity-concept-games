using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OrangutanSandbox.Tests
{
    /// <summary>A camera out of the hands of somebody in the street, for the tests of taking pictures.</summary>
    public static class PhotoStage
    {
        /// <summary>Open ground at the marina side of the street, with a view.</summary>
        public static readonly Vector3 Roof = new Vector3(-20f, 9.5f, 14f);

        public static Townsperson Owner(SandboxGame game) => game.Level.People.First(p => p.Things != null && p.Things.Slots.Any(s => s.Item.Item.IsCamera));

        /// <summary>The camera is in its hand, as after taking it. The owner is far away and does not come after it.</summary>
        public static PropItem Give(SandboxGame game, Townsperson owner = null)
        {
            Belonging loot = (owner != null ? owner : Owner(game)).Things.Slots.First(s => s.Item.Item.IsCamera).Item;
            if (game.Ape.Carried != null)
            {
                game.Ape.Forget(game.Ape.Carried);
            }
            Assert.IsTrue(game.Ape.Receive(loot.Item));
            Assert.IsTrue(game.Ape.HoldsCamera, "It is not a camera that works");
            return loot.Item;
        }

        /// <summary>Waits until something is so, in real seconds. Gives up without a word, because the test asks for it anyway.</summary>
        public static IEnumerator Until(Func<bool> isSo, float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; !isSo() && Time.realtimeSinceStartup < end;)
            {
                yield return null;
            }
        }
    }
}
