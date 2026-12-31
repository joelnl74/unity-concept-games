using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Townspeople: what they notice, how they react and how they tidy up. Most tests use the one outside the café. Set OSB_SHOTS to a folder to save what the player's
    /// own camera shows at the height of each reaction.
    /// </summary>
    public class TownspersonTests
    {
        SandboxGame game;
        Townsperson who;
        OrangutanController ape;
        CameraProbe probe;
        static readonly Vector3 East = Vector3.right;

        IEnumerator Load(float faces = 270f)
        {
            Random.InitState(7);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            who = game.Nearest(new Vector3(-33f, 0f, 6.2f));      // outside the café
            ape = game.Ape;
            ape.ExternalInput = true;
            ape.ExternalMove = Vector3.zero;
            who.Posted = faces;                    // 270 looks west, towards the café tables
            probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = game;
            probe.Folder = System.Environment.GetEnvironmentVariable("OSB_SHOTS");
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(TownState.Idle, who.State, who.Describe());
        }

        /// <summary>Sets the orangutan down quietly, as if it had walked there, with the camera behind it looking at the keeper.</summary>
        void Put(Vector3 offset)
        {
            ape.Teleport(who.transform.position + offset + Vector3.up * 0.02f);
            var to = who.transform.position - ape.transform.position;
            game.Cam.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + 24f;
            game.Cam.Pitch = 9f;
            game.Cam.Snap();
        }

        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
        }

        IEnumerator Expect(Reaction r, float seconds)
        {
            yield return Until(() => who.Reaction == r, seconds);
            Assert.AreEqual(r, who.Reaction, "Wrong reaction: " + who.Describe());
        }

        PropItem Prop(string type) => game.Level.Props.Where(p => p.Type == type && !p.IsShopStock).OrderBy(p => (p.Home - who.transform.position).magnitude).First();

        void Move(PropItem p, Vector3 to)
        {
            p.Body.position = to;
            p.transform.position = to;
            p.Body.linearVelocity = Vector3.zero;
        }

        /// <summary>Moves something of everybody's at once and waits for the street to be tidy again.</summary>
        [UnityTest]
        public IEnumerator EverybodyLooksAfterTheirOwnCorner()
        {
            yield return Load();
            who.Posted = null;
            foreach (var p in game.Level.Props)
                Assert.LessOrEqual(game.Level.People.Count(t => t.LooksAfter(p)), 1, p.Type + " at " + p.Home + " has two caretakers");
            ape.Teleport(new Vector3(-20f, 9.5f, 14f));        // on a roof, out of sight
            var mess = new List<PropItem>();
            foreach (var t in game.Level.People)
                foreach (var p in game.Level.Props.Where(t.LooksAfter).OrderBy(p => p.Home.y).ThenBy(p => (p.Home - t.transform.position).magnitude).Take(2))
                {
                    var way = t.transform.position - p.Home; way.y = 0f;
                    Move(p, p.Home + way.normalized * Mathf.Min(1.6f, way.magnitude * 0.5f) + Vector3.up * 0.25f);
                    mess.Add(p);
                }
            string owners = string.Join(", ", game.Level.People.Select(t => t.name + " " + game.Level.Props.Count(t.LooksAfter)));
            Debug.Log("[TownTest] props each: " + owners);
            foreach (var t in game.Level.People) Assert.IsTrue(game.Level.Props.Any(t.LooksAfter), t.name + " at " + t.transform.position + " has nothing to tidy. " + owners);
            yield return new WaitForSeconds(0.5f);
            Time.timeScale = 3f;
            yield return Until(() => mess.All(p => !p.Moved && !p.Held), 120f);
            string left = string.Join("\n", mess.Where(p => p.Moved).Select(p => p.Type + " at " + p.transform.position + " belongs at " + p.Home + ", caretaker " + game.Level.People.First(t => t.LooksAfter(p)).Describe()));
            Time.timeScale = 1f;
            Assert.IsEmpty(left);
        }

        /// <summary>Two minutes of ordinary life. Nobody ends up in the bay or stuck, and nobody spoils a chain reaction.</summary>
        [UnityTest]
        public IEnumerator AQuietStreetStaysAsItIs()
        {
            yield return Load();
            who.Posted = null;
            ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            var start = game.Level.People.Select(t => t.transform.position).ToArray();
            var far = new float[start.Length];
            string trouble = "";
            Time.timeScale = 4f;
            float end = Time.time + 120f;
            while (Time.time < end)
            {
                for (int i = 0; i < start.Length; i++)
                {
                    var t = game.Level.People[i];
                    far[i] = Mathf.Max(far[i], (t.transform.position - start[i]).magnitude);
                    if (t.transform.position.y < start[i].y - 0.4f || t.Tumbling) trouble += i + " " + t.transform.position + " " + t.Describe() + "\n";
                }
                if (trouble.Length > 400) break;
                yield return null;
            }
            // now and then somebody brushes against their own box and puts it back within 15 s: let them finish. No waiting for a chain reaction
            float tidy = Time.time + 20f;
            while (Time.time < tidy && game.Level.Props.Any(p => p.Moved && p.Chain == null)) yield return null;
            Time.timeScale = 1f;
            Debug.Log("[TownTest] strolled " + string.Join(", ", far.Select(f => f.ToString("0.0"))));
            Assert.IsEmpty(trouble);
            foreach (var f in far) { Assert.Greater(f, 1f, "Someone never moves"); Assert.Less(f, 15f, "Someone wandered off"); }
            var spoiled = game.Level.Props.Where(p => p.Moved).Select(p => p.Type + " at " + p.transform.position + " belongs at " + p.Home + (p.Chain != null ? " (chain)" : "") + WhatHappensTo(p)).ToList();
            Assert.IsEmpty(string.Join("\n", spoiled));
        }

        /// <summary>Whether somebody has it, whether it falls, and what the person beside it is doing.</summary>
        string WhatHappensTo(PropItem p)
        {
            var near = game.Level.People.OrderBy(t => (t.transform.position - p.transform.position).sqrMagnitude).First();
            return (p.Held ? ", held" : ", loose") + " at " + p.Body.linearVelocity.magnitude.ToString("0.0") + " m/s, " + near.name + " at " + near.transform.position + ": " + near.Describe();
        }

        /// <summary>Walks up to each of them in turn: they all notice and react.</summary>
        [UnityTest]
        public IEnumerator EveryoneReacts()
        {
            yield return Load();
            var middle = game.Level.People.Select(t => t.transform.position.x).ToArray();       // they start on the middle of their dock
            for (int i = 0; i < game.Level.People.Count; i++)
            {
                who = game.Level.People[i];
                bool dock = who.transform.position.y < -0.4f;       // out there the only way to walk up is along the planks
                var side = dock ? Vector3.forward : who.transform.position.x > 50f ? -East : East;
                who.Posted = dock ? 0f : side == East ? 90f : 270f;
                yield return new WaitForSeconds(1f);
                // in the supermarket there is not always room on the usual side, or that far away
                float away = 4.5f;
                if (!dock && !HasRoom(side * away))
                {
                    (Vector3 way, float far)[] others = { (-side, 4.5f), (side, 3f), (-side, 3f), (side, 2.2f), (-side, 2.2f) };
                    int free = System.Array.FindIndex(others, o => HasRoom(o.way * o.far));
                    Assert.GreaterOrEqual(free, 0, "Nowhere to stand near " + who.name + " at " + who.transform.position);
                    (side, away) = others[free];
                    who.Posted = side == East ? 90f : 270f;
                    yield return new WaitForSeconds(1f);
                }
                Put(side * away + (dock ? East * (middle[i] - who.transform.position.x) : Vector3.zero));
                // whoever has just reacted to it, when it stood with their neighbour, is bored with it for a while
                yield return Until(() => who.State == TownState.React, who.Config.Bored + 5f);
                Assert.AreEqual(TownState.React, who.State, i + " " + who.name + " " + who.transform.position + " " + who.Describe());
                yield return new WaitForSeconds(0.4f);
                probe.Shot("all_" + i);
                who.Posted = null;
            }
        }

        /// <summary>The orangutan fits there and nothing hides it from the townsperson.</summary>
        bool HasRoom(Vector3 off)
        {
            const int Solid = Layers.World | (1 << Layers.Prop);
            Vector3 feet = who.transform.position + off, eye = who.transform.position + Vector3.up * 1.6f;
            return !Physics.CheckCapsule(feet + Vector3.up * 0.5f, feet + Vector3.up * 0.9f, 0.4f, Solid, QueryTriggerInteraction.Ignore)
                && !Physics.Linecast(eye, feet + Vector3.up * 0.5f, Solid, QueryTriggerInteraction.Ignore);
        }

        [UnityTest]
        public IEnumerator CanBeSneakedUpOnFromBehind()
        {
            yield return Load();
            // walk up behind at an easy pace, stop within arm's reach of a prop
            Put(East * 5f);
            ape.ExternalMove = -East * 0.35f;
            var seen = new HashSet<TownState>();
            yield return Until(() => { seen.Add(who.State); return (ape.transform.position - who.transform.position).magnitude < 1.8f; }, 5f);
            ape.ExternalMove = Vector3.zero;
            for (float t = 0f; t < 1f; t += Time.deltaTime) { seen.Add(who.State); yield return null; }
            Assert.Less((ape.transform.position - who.transform.position).magnitude, 2f, "Never got close");
            CollectionAssert.AreEquivalent(new[] { TownState.Idle }, seen, "The keeper noticed a quiet approach from behind");
            Assert.Less(who.Awareness, 0.15f);
        }

        [UnityTest]
        public IEnumerator SeesInFrontButNotOnRoofs()
        {
            yield return Load();
            ape.Teleport(who.transform.position + new Vector3(-6f, 0f, 0f));
            Assert.IsTrue(who.CanSee(ape.Centre), "Blind to what is right in front");
            Assert.IsFalse(who.CanSee(who.transform.position + new Vector3(-3f, 6f, 0f)), "Looks up at roofs");
            Assert.IsFalse(who.CanSee(who.transform.position + new Vector3(3f, 0.6f, 0f)), "Eyes in the back of the head");
            Assert.IsFalse(who.CanSee(who.transform.position + new Vector3(-13f, 0.6f, 0f)), "Sees too far");
        }

        [UnityTest]
        public IEnumerator RunningUpFromBehindStartles()
        {
            yield return Load();
            Put(East * 6f);
            yield return new WaitForSeconds(0.3f);
            ape.ExternalMove = -East;
            yield return Until(() => (ape.transform.position - who.transform.position).magnitude < 2.2f, 3f);
            ape.ExternalMove = Vector3.zero;
            yield return Expect(Reaction.Startled, 2.5f);
            yield return ThenSettles("folk_gasp");
        }

        [UnityTest]
        public IEnumerator FilmsTheOrangutan()
        {
            yield return Load();
            Put(-East * 5.5f + Vector3.back * 0.8f);
            yield return Until(() => who.State == TownState.Notice, 2f);
            Assert.AreEqual(TownState.Notice, who.State, "Skipped noticing: " + who.Describe());
            yield return new WaitForSeconds(0.25f);
            probe.Shot("npc_1_notice");
            yield return Expect(Reaction.Film, 3f);
            yield return new WaitForSeconds(0.5f);
            probe.Shot("npc_4_film");
            yield return ThenSettles("folk_film");
        }

        [UnityTest]
        public IEnumerator StartledPose()
        {
            yield return Load();
            Put(-East * 4.5f + Vector3.back * 0.8f);
            who.Scare(ape.Centre);
            yield return Expect(Reaction.Startled, 1f);
            yield return new WaitForSeconds(0.2f);
            probe.Shot("npc_2_startled");
            yield return ThenSettles("folk_gasp");
        }

        [UnityTest]
        public IEnumerator ComplainsAboutATakenChair()
        {
            yield return Load();
            var chair = Prop("Chair");
            Put(chair.Home + new Vector3(0.6f, 0f, -1f) - who.transform.position);
            yield return Until(() => ape.NearProp != null && ape.State == ApeState.Ground, 1f);
            ape.PressInteract();
            Assert.IsNotNull(ape.Carried);
            yield return Expect(Reaction.Complain, 3f);
            yield return new WaitForSeconds(0.5f);
            probe.Shot("npc_5_complain");
            yield return ThenSettles("folk_grumble", false);
        }

        [UnityTest]
        public IEnumerator DodgesTheCart([Values(5f, 8f, 12f)] float speed, [Values(0f, 60f, 120f)] float signTurn)
        {
            yield return Load(200f);
            // a clear run-up, so the cart arrives straight
            foreach (var p in game.Level.Props)
                if (p != null && p.transform.position.x > who.transform.position.x + 0.6f && p.transform.position.x < who.transform.position.x + 14f) Move(p, p.transform.position + Vector3.right * 90f);
            Prop("Sign").transform.rotation = Quaternion.Euler(0f, signTurn, 0f);      // it stands where they want to dive
            var at = who.transform.position;
            Put(new Vector3(-3.5f, 0f, -4.6f));
            game.Cart.Place(at + new Vector3(9f, 0.3f, 0.2f), Quaternion.LookRotation(-East));
            bool dodged = false;
            string trace = "";
            float end = Time.time + 9f / speed + 0.8f, dodgedAt = 0f;
            while (Time.time < end)
            {
                var cart = game.Cart.transform.position - at;
                if (cart.x > -1.5f) game.Cart.Body.linearVelocity = -East * speed + Vector3.up * game.Cart.Body.linearVelocity.y;
                trace += who.Describe().Split('\n')[0] + " at " + (who.transform.position - at) + " cart " + cart + "\n";
                if (who.Reaction == Reaction.Dodge && !dodged) { dodged = true; dodgedAt = Time.time; Assert.AreEqual("folk_whoa", who.LastSound); }
                if (dodged && dodgedAt > 0f && Time.time - dodgedAt > 0.2f) { dodgedAt = -1f; if (speed == 8f && signTurn == 0f) probe.Shot("npc_3_dodge"); }
                Assert.IsFalse(who.Tumbling, "The cart got them\n" + trace);
                yield return null;
            }
            Assert.IsTrue(dodged, "Never dodged\n" + trace);
        }

        [UnityTest]
        public IEnumerator AHitIsAHarmlessTumbleThenTheyTidyUp()
        {
            yield return Load();
            Put(-East * 5f + Vector3.back * 1.2f);
            var sign = Prop("Sign");
            Move(sign, sign.Home + new Vector3(2.5f, 0.05f, 0.5f));
            who.KnockOver(new Vector3(4f, 3f, -0.5f));
            yield return Expect(Reaction.Tumble, 0.1f);
            Assert.IsTrue(who.Tumbling);
            yield return new WaitForSeconds(0.35f);
            probe.Shot("npc_6_tumble");
            yield return Until(() => who.State == TownState.Recover, 5f);
            Assert.AreEqual(TownState.Recover, who.State);
            yield return new WaitForSeconds(1f);
            Assert.Greater(who.transform.up.y, 0.98f, "Did not get up");
            yield return Until(() => !sign.Moved && !sign.Held, 15f);
            Assert.IsFalse(sign.Moved, "Did not tidy up afterwards: " + who.Describe());
        }

        [UnityTest]
        public IEnumerator PutsAMovedChairBack()
        {
            yield return Load();
            var chair = Prop("Chair");
            Put(new Vector3(-6.5f, 0f, -3.5f));
            Move(chair, chair.Home + new Vector3(0.7f, 0.1f, -2.4f));      // out by the kerb
            yield return Until(() => who.Carrying == chair, 14f);
            Assert.AreEqual(chair, who.Carrying, who.Describe());
            Assert.AreEqual(TownState.Recover, who.State);
            Assert.AreEqual(Reaction.Tidy, who.Reaction);
            Assert.AreEqual("folk_hum", who.LastSound);
            Put(new Vector3(-5f, 0f, -1.8f));
            yield return new WaitForSeconds(0.55f);
            probe.Shot("npc_7_tidy");
            yield return Until(() => who.Carrying == null, 10f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(chair.Moved, "The chair is not back: " + chair.transform.position + " belongs at " + chair.Home);
            ape.Teleport(who.transform.position + new Vector3(30f, 0f, -6f));
            yield return Until(() => who.State == TownState.Idle, 14f);
            Assert.AreEqual(TownState.Idle, who.State, who.Describe());
        }

        [UnityTest]
        public IEnumerator LeavesChainReactionsAlone()
        {
            yield return Load();
            var links = game.Level.Props.Where(p => p != null && p.Chain != null && (p.Home - who.transform.position).magnitude < 12f).ToList();
            Assert.IsNotEmpty(links, "No chain prop near the café, so this proves nothing");
            ape.Teleport(who.transform.position + new Vector3(40f, 0f, -6f));
            var link = links[0];
            var to = who.transform.position + new Vector3(-2.5f, 0.1f, -1.2f);      // right in front of their nose
            Move(link, to);
            for (float t = 0f; t < 6f; t += Time.deltaTime) { Assert.AreNotEqual(link, who.Carrying, who.Describe()); yield return null; }
            Assert.IsTrue(link.Moved, "Someone put it back");
        }

        [UnityTest]
        public IEnumerator BumpedWhileCarryingDropsItAndStartsOver()
        {
            yield return Load();
            var chair = Prop("Chair");
            ape.Teleport(who.transform.position + new Vector3(30f, 0f, -6f));
            Move(chair, chair.Home + new Vector3(3f, 0.1f, -1.4f));
            yield return Until(() => who.Carrying == chair, 14f);
            Assert.AreEqual(chair, who.Carrying, who.Describe());
            yield return new WaitForSeconds(0.5f);
            who.Scare(who.transform.position + Vector3.back);
            yield return Expect(Reaction.Startled, 0.5f);
            Assert.IsNull(who.Carrying);
            Assert.IsFalse(chair.Held, "The chair hangs in the air");
            yield return Until(() => who.Carrying == null && !chair.Moved && !chair.Held, 20f);
            Assert.IsFalse(chair.Moved, "Gave up on the chair: " + who.Describe());
        }

        [UnityTest]
        public IEnumerator TidiesTheWholeCafe()
        {
            yield return Load();
            who.Posted = null;
            ape.Teleport(who.transform.position + new Vector3(40f, 0f, -6f));
            var mess = game.Level.Props.Where(p => (p.Home - who.transform.position).magnitude < 12f && !p.IsBlower && p.Home.y < 0.5f).Take(5).ToList();
            for (int i = 0; i < mess.Count; i++) Move(mess[i], who.transform.position + new Vector3(-1.5f - 1.3f * i, 0.2f, -1.6f - 1.1f * (i % 2)));
            yield return new WaitForSeconds(0.5f);
            Time.timeScale = 3f;
            yield return Until(() => mess.All(p => !p.Moved && !p.Held), 110f);
            string left = string.Join(", ", mess.Where(p => p.Moved).Select(p => p.Type + " at " + p.transform.position + " belongs at " + p.Home));
            Time.timeScale = 1f;
            Assert.IsEmpty(left, who.Describe());
        }

        /// <summary>A little film of one full round, 15 pictures a second. Only when OSB_REEL is set, as it takes a while.</summary>
        [UnityTest]
        public IEnumerator Reel()
        {
            string to = System.Environment.GetEnvironmentVariable("OSB_REEL");
            if (string.IsNullOrEmpty(to)) Assert.Ignore("OSB_REEL is not set");
            yield return Load();
            probe.Folder = to;
            Time.captureDeltaTime = 1f / 60f;
            int n = 0, shot = 0;
            probe.EachFrame = p => { if (n++ % 4 == 0) p.Shot((shot++).ToString("0000")); };
            var chair = Prop("Chair");
            Put(chair.Home + new Vector3(-1.2f, 0f, -1.2f) - who.transform.position);
            yield return Until(() => who.Reaction == Reaction.Film, 4f);
            yield return new WaitForSeconds(1.6f);
            ape.ExternalMove = (chair.Home - ape.transform.position).normalized * 0.7f;
            yield return Until(() => ape.NearProp == chair, 1.5f);
            ape.ExternalMove = Vector3.zero;
            yield return null;
            if (ape.NearProp != null) ape.PressInteract();
            yield return Until(() => who.Reaction == Reaction.Complain, 3f);
            yield return new WaitForSeconds(1.4f);
            if (ape.Carried != null) { game.Cam.Pitch = 2f; ape.Throw(); }
            yield return new WaitForSeconds(0.4f);
            ape.ExternalMove = Vector3.back * 0.6f;
            yield return new WaitForSeconds(0.7f);
            ape.ExternalMove = Vector3.zero;
            yield return Until(() =>
            {
                var d = who.transform.position - ape.transform.position;
                game.Cam.Yaw = Mathf.MoveTowardsAngle(game.Cam.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 30f, 110f * Time.deltaTime);
                return !chair.Moved && !chair.Held;
            }, 16f);
            yield return new WaitForSeconds(0.9f);
            who.KnockOver(new Vector3(3f, 3.4f, -1f));
            yield return new WaitForSeconds(3.6f);
            probe.EachFrame = null;
            Time.captureDeltaTime = 0f;
        }

        /// <summary>One sound for the reaction, then recovering, then calm.</summary>
        IEnumerator ThenSettles(string sound, bool oneSound = true)
        {
            Assert.AreEqual(sound, who.LastSound);
            int n = who.SoundsPlayed;
            yield return Until(() => who.State == TownState.Recover, 7f);
            Assert.AreEqual(TownState.Recover, who.State, who.Describe());
            if (oneSound) Assert.AreEqual(n, who.SoundsPlayed, "More than one sound for one reaction");
        }
    }
}
