using System.Collections;
using System.Linq;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    /// <summary>
    /// A can of beer in a shared town. One process holds one town, so the own orangutan drinks one can and its reports, packed and
    /// unpacked, go to a second orangutan with another can: that one shows what the other window would show.
    /// </summary>
    public sealed class CoopDrinkTests : CoopTownFixture
    {
        private const float Soon = 0.3f, ShownAfter = 0.4f;     // s
        private const float FastestBack = 12f;                  // m/s, seen from the body
        private const float SendInterval = 1f / 30f;

        private CoopItems items;
        private OrangutanPose own, shown;
        private RemoteOrangutan partner;
        private SharedItem mine, theirs;
        private float sentAt;

        private static double Now() => CoopTime.Partner.Hear(CoopTime.Clock, CoopTime.Now);

        private IEnumerator Open()
        {
            yield return OpenTown();
            Town.Ape.ExternalInput = true;
            own = Town.Ape.GetComponent<OrangutanPose>();
            items = Object.FindAnyObjectByType<CoopItems>();
            SharedItem[] cans = items.Items.Where(i => i.Prop.Drink != null && !i.Prop.IsShopStock).ToArray();
            mine = cans[0];
            theirs = cans[1];
            yield return WaitFor(() => Town.Ape.State == ApeState.Ground);
            Town.Ape.Receive(mine.Prop);
            Assert.AreSame(mine.Prop, Town.Ape.Carried);
        }

        private IEnumerator MakePartnerWithCan()
        {
            NetworkObject made = Object.Instantiate(OrangutanPrefab(), Town.Ape.transform.position, Quaternion.identity);
            partner = made.GetComponent<RemoteOrangutan>();
            shown = made.GetComponent<OrangutanPose>();
            shown.enabled = partner.enabled = true;
            partner.Begin(Town, 2);
            partner.PassThrough(Town.Ape.GetComponent<CapsuleCollider>());
            foreach (KeepDistance one in Object.FindObjectsByType<KeepDistance>(FindObjectsInactive.Include))
            {
                one.enabled = false;        // it is shown where the own one is, and would push it away
            }
            Town.Join(partner);
            items.Receive(new ItemEvent(theirs.Index, (byte)(theirs.Turn + 1), ItemEvent.Orangutan, theirs.Prop.transform.position, theirs.Prop.transform.rotation, CoopTime.Clock), Now());
            yield return Watch(2f, () => partner.Carried == theirs.Prop);
            Assert.AreSame(theirs.Prop, partner.Carried);
        }

        private void Report()
        {
            if (Time.unscaledTime - sentAt < SendInterval - Time.unscaledDeltaTime * 0.5f)
            {
                return;
            }
            sentAt = Time.unscaledTime;
            var now = OrangutanSnapshot.Take(Town.Ape, own, Town.Level, CoopTime.Clock);
            using var writer = new FastBufferWriter(256, Allocator.Temp);
            writer.WriteNetworkSerializable(now);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            reader.ReadNetworkSerializable(out OrangutanSnapshot received);
            Assert.IsTrue(received.IsValid(Town.Level.Grips.Count), "the other window throws the report away");
            Assert.AreEqual(own.Act, received.Act);
            partner.Receive(received);
        }

        /// <summary>The can in the hand of the partner, seen from its body.</summary>
        private Vector3 SeenCan()
        {
            DrinkCan can = theirs.Prop.Drink;
            return Quaternion.Inverse(Quaternion.Euler(0f, partner.Facing, 0f)) * (can.transform.TransformPoint(can.Middle) - shown.transform.position);
        }

        private IEnumerator Watch(float seconds, System.Func<bool> done = null)
        {
            for (float end = Time.unscaledTime + seconds; Time.unscaledTime < end && (done == null || !done());)
            {
                yield return null;
                Report();
            }
        }

        [UnityTest]
        public IEnumerator TheOtherWindowSeesItDrinkAndTheCanBeingCrushed([Values(false, true)] bool isClip)
        {
            yield return Open();
            Town.ClipChoice.Drink = isClip;
            yield return MakePartnerWithCan();
            yield return Watch(0.5f);
            Assert.IsTrue(own.Drink());
            float began = Time.unscaledTime, seen = -1f, empty = -1f, seenEmpty = -1f, highest = 0f, apart = 0f;
            yield return Watch(8f, () =>
            {
                float t = Time.unscaledTime - began;
                seen = seen < 0f && shown.IsDrinking ? t : seen;
                empty = empty < 0f && mine.Prop.Drink.IsEmpty ? t : empty;
                seenEmpty = seenEmpty < 0f && theirs.Prop.Drink.IsEmpty ? t : seenEmpty;
                highest = Mathf.Max(highest, shown.Drinking.Lift);
                if (own.IsDrinking && shown.IsDrinking)
                {
                    apart = Mathf.Max(apart, Mathf.Abs(own.DrinkAge - shown.DrinkAge));
                }
                return seen >= 0f && !own.IsDrinking && !shown.IsDrinking;
            });
            Debug.Log($"[CoopDrink] seen after {seen:0.00} s, empty at {empty:0.00} s, seen empty at {seenEmpty:0.00} s, at most {apart:0.00} s apart");
            Assert.That(seen, Is.InRange(0f, Soon));
            Assert.Greater(highest, 0.99f, "the can does not come to its mouth");
            Assert.Less(apart, Soon);
            Assert.Greater(empty, 0f);
            Assert.That(seenEmpty - empty, Is.InRange(-0.05f, Soon));
            Assert.IsFalse(shown.IsDrinking);
            Assert.AreSame(theirs.Prop, partner.Carried);
        }

        [UnityTest]
        public IEnumerator WalkingOffEndsItInTheOtherWindowAndTheCanStaysFull([Values(false, true)] bool isClip)
        {
            yield return Open();
            Town.ClipChoice.Drink = isClip;
            yield return MakePartnerWithCan();
            yield return Watch(0.5f);
            own.Drink();
            yield return Watch(1.5f);
            Assert.IsTrue(shown.IsDrinking);
            Town.Ape.ExternalMove = Vector3.right;
            Vector3 was = SeenCan();
            float jump = 0f, sample = 0f;
            yield return Watch(0.1f + Soon, () =>
            {
                Vector3 now = SeenCan();
                float speed = (now - was).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
                if (speed > jump)
                {
                    jump = speed;
                    sample = Time.deltaTime;
                }
                was = now;
                return false;
            });
            Debug.Log($"[CoopDrink] walking off, the can in the other window goes back at most {jump:0.0} m/s, in a frame of {sample * 1000f:0} ms");
            Assert.Less(jump, FastestBack, "the can jumps from the mouth in the other window, m/s");
            Assert.IsFalse(own.IsDrinking || shown.IsDrinking, "it goes on while it walks");
            Town.Ape.ExternalMove = Vector3.zero;
            yield return Watch(0.6f);
            Assert.IsFalse(mine.Prop.Drink.IsEmpty || theirs.Prop.Drink.IsEmpty);
        }

        [UnityTest]
        public IEnumerator WhoComesWhileItDrinksSeesTheRestOfIt([Values(false, true)] bool isClip)
        {
            yield return Open();
            Town.ClipChoice.Drink = isClip;
            yield return new WaitForSeconds(0.5f);
            own.Drink();
            yield return WaitFor(() => own.DrinkAge > 1.6f);
            yield return MakePartnerWithCan();
            yield return Watch(1f, () => shown.IsDrinking);
            Assert.IsTrue(shown.IsDrinking);
            Assert.Greater(shown.DrinkAge, 1f, "it starts all over before the eyes of the new one");
            yield return Watch(8f, () => !own.IsDrinking && !shown.IsDrinking);
            Assert.IsTrue(mine.Prop.Drink.IsEmpty);
            Assert.IsTrue(theirs.Prop.Drink.IsEmpty);
        }

        [UnityTest]
        public IEnumerator AnEmptyCanIsToldAtTheRightMomentAndToWhoComesLate()
        {
            yield return Open();
            DrinkCan can = theirs.Prop.Drink;
            items.ReceiveDrunk(theirs.Index, true, Now());
            Assert.IsFalse(can.IsEmpty, "ahead of the picture of the one who drinks it");
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsTrue(can.IsEmpty);
            items.ReceiveDrunk(theirs.Index, false, Now());
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsFalse(can.IsEmpty, "a new one at its place");

            items.ReceiveDrunk(theirs.Index, false, Now());
            items.AdoptDrunk(theirs.Index, true);
            Assert.IsTrue(can.IsEmpty, "who comes late sees it at once");
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsTrue(can.IsEmpty, "older news came after it");
            items.AdoptDrunk(items.Items.First(i => i.Prop.Drink == null).Index, true);     // no can: nothing happens
            items.ReceiveDrunk(255, true, Now());
        }
    }
}
