using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OrangutanSandbox.Tests
{
    /// <summary>
    /// Townspeople notice an orangutan that walks by, lose their cameras and hats and get them back. Everything is done through the calls the keyboard makes.
    /// Set OSB_SHOTS to a folder to save what the player's own camera shows.
    /// </summary>
    public class MischiefTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        SandboxGame game;
        OrangutanController ape;
        CameraProbe probe;
        Townsperson who;

        IEnumerator Load(string name = "PersonB_008", float faces = 270f)
        {
            Random.InitState(11);
            SceneManager.LoadScene("OrangutanSandbox");
            yield return null;
            yield return null;
            game = SandboxGame.Instance;
            ape = game.Ape;
            ape.ExternalInput = true;
            ape.ExternalMove = Vector3.zero;
            ape.Teleport(new Vector3(-20f, 9.5f, 14f));     // on a roof, out of sight
            who = game.Level.People.First(p => p.name == name);
            who.Posted = faces;
            probe = new GameObject("Probe").AddComponent<CameraProbe>();
            probe.Game = game;
            probe.Folder = System.Environment.GetEnvironmentVariable("OSB_SHOTS");
            yield return new WaitForSeconds(1.2f);
        }

        [TearDown]
        public void Restore() => Time.timeScale = 1f;

        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float end = Time.time + seconds;
            while (!done() && Time.time < end) yield return null;
        }

        /// <summary>Sets the orangutan down with the camera behind it, looking at them.</summary>
        void Put(Vector3 offset)
        {
            ape.Teleport(who.transform.position + offset + Vector3.up * 0.02f);
            Aim(who.transform.position + Vector3.up);
        }

        void Aim(Vector3 at)
        {
            var to = at - ape.Centre;
            game.Cam.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            game.Cam.Pitch = 6f;
            game.Cam.Snap();
        }

        Belonging Camera => who.Things.Slots.First(s => s.Item.Kind == BelongingKind.Camera).Item;
        Belonging Hat => who.Things.Slots.First(s => s.Item.Kind == BelongingKind.Hat).Item;

        IEnumerator UntilTheyFilm()
        {
            Put(Vector3.left * 4f + Vector3.back * 0.3f);
            yield return Until(() => who.Things.Up != null, 5f);
            Assert.AreEqual(Reaction.Film, who.Reaction, who.Describe());
            Assert.IsTrue(Camera.Worn && Camera.Visible, "Films without a camera");
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator Grab(string type)
        {
            var p = game.Level.Props.Where(x => x.Type == type && !x.IsShopStock && x.Chain == null && !x.Held).OrderBy(x => (x.Home - who.transform.position).sqrMagnitude).FirstOrDefault()
                    ?? game.Level.Props.First(x => x.Type == type && !x.IsShopStock && !x.Held);
            var at = ape.transform.position + Vector3.left * 0.7f + Vector3.up * 0.2f;
            p.Body.position = at;
            p.transform.position = at;
            p.Body.linearVelocity = Vector3.zero;
            yield return Until(() => ape.NearProp == p && ape.Interaction == Interaction.PickUp, 1.5f);
            Assert.AreEqual(p, ape.NearProp, "Not in reach: " + type);
            ape.PressInteract();
            Assert.AreEqual(p, ape.Carried);
        }

        // ------------------------------------------------------------------ walking by
        [UnityTest]
        public IEnumerator WalkingByGetsNoticedInDifferentWays()
        {
            yield return Load("PersonC_007");
            var home = who.transform.position;
            var seen = new List<Reaction>();
            for (int pass = 0; pass < 7; pass++)
            {
                // along the street in front of them, never standing still
                ape.Teleport(home + new Vector3(-7f, 0.02f, 3.2f));
                who.Posted = 330f;
                ape.ExternalMove = Vector3.right * 0.5f;
                yield return Until(() => who.State == TownState.React, 3.2f);
                if (who.State == TownState.React)
                {
                    seen.Add(who.Reaction);
                    yield return new WaitForSeconds(0.7f);
                    game.Cam.Yaw = 160f; game.Cam.Snap();
                    yield return null;
                    probe.Shot("walkby_" + pass + "_" + who.Reaction);
                }
                ape.ExternalMove = Vector3.zero;
                ape.Teleport(new Vector3(-20f, 9.5f, 14f));
                Time.timeScale = 3f;
                yield return Until(() => who.State == TownState.Idle, 14f);
                yield return new WaitForSeconds(6f);
                Time.timeScale = 1f;
                Assert.Less((who.transform.position - home).magnitude, 3f, "Wandered into the way after " + string.Join(", ", seen));
            }
            string all = string.Join(", ", seen);
            Debug.Log("[Mischief] walking by: " + all);
            Assert.GreaterOrEqual(seen.Count, 5, "Hardly ever noticed: " + all);
            for (int i = 1; i < seen.Count; i++) Assert.AreNotEqual(seen[i - 1], seen[i], "Twice in a row: " + all);
            Assert.GreaterOrEqual(seen.Distinct().Count(), 3, "Always the same: " + all);
        }

        /// <summary>Everyone has a character that decides what they do: with only one thing in it, that is what happens.</summary>
        [UnityTest]
        public IEnumerator CharacterDecides([Values(Reaction.Wave, Reaction.Clutch, Reaction.Selfie, Reaction.StepAside, Reaction.Look)] Reaction only)
        {
            yield return Load("PersonC_007", 0f);
            Only(who, only);
            var at = who.transform.position;
            ape.Teleport(at + new Vector3(only == Reaction.StepAside ? -0.3f : -5f, 0.02f, only == Reaction.StepAside ? 6.5f : 3f));
            Aim(at);
            ape.ExternalMove = (only == Reaction.StepAside ? Vector3.back : Vector3.right) * 0.45f;
            yield return Until(() => who.State == TownState.React, 3f);
            Assert.AreEqual(only, who.Reaction, who.Describe());
            yield return new WaitForSeconds(0.8f);
            ape.ExternalMove = Vector3.zero;
            probe.Shot("character_" + only);
            if (only == Reaction.StepAside) Assert.Greater((who.transform.position - at).magnitude, 0.3f, "Did not step aside");
            if (only == Reaction.Selfie)
            {
                Assert.Greater(Vector3.Angle(who.transform.forward, ape.Centre - who.transform.position), 90f, "Does not turn round for a selfie");
                yield return Until(() => who.Photos.Taken > 0, 2f);
                Assert.Greater(who.Photos.Taken, 0, "No picture taken");
            }
        }

        static void Only(Townsperson p, Reaction r)
        {
            var c = ScriptableObject.CreateInstance<TownCharacter>();
            c.Look = c.Wave = c.StepAside = c.Nudge = c.Clutch = c.Selfie = c.Film = 0f;
            typeof(TownCharacter).GetField(r.ToString()).SetValue(c, 1f);
            typeof(TownspersonRemarks).GetField("character", Hidden).SetValue(p.Remarks, c);
        }

        [UnityTest]
        public IEnumerator NudgesAFriendWhoLooksToo()
        {
            yield return Load("PersonC_002", 180f);
            Only(who, Reaction.Nudge);
            var friend = game.Level.People.First(p => p.name == "PersonE_020");
            friend.Posted = 0f;     // looks the other way
            yield return new WaitForSeconds(1f);
            Assert.Less((friend.transform.position - who.transform.position).magnitude, 3.2f, "They no longer stand together");
            ape.Teleport(who.transform.position + new Vector3(-3.5f, 0.02f, -3.5f));
            Aim(who.transform.position);
            ape.ExternalMove = Vector3.right * 0.2f;
            yield return Until(() => who.Reaction == Reaction.Nudge, 3f);
            Assert.AreEqual(Reaction.Nudge, who.Reaction, who.Describe());
            yield return Until(() => friend.State != TownState.Idle, 1f);
            Assert.AreNotEqual(TownState.Idle, friend.State, "The friend does not care");
            yield return new WaitForSeconds(0.9f);
            probe.Shot("nudge");
        }

        [UnityTest]
        public IEnumerator PeopleWhoSawTheStuntApplaud()
        {
            yield return Load("PersonC_002", 180f);
            game.Cart.Place(who.transform.position + new Vector3(2f, 0.3f, -6f), Quaternion.LookRotation(Vector3.right));
            yield return new WaitForSeconds(0.5f);
            typeof(SandboxGame).GetProperty("HoldsThisStunt").SetValue(game, 5);
            typeof(SandboxGame).GetField("stuntLive", Hidden).SetValue(game, true);
            Assert.IsTrue(game.OnEnterCart(true), "Not a stunt");
            yield return Until(() => who.Reaction == Reaction.Applaud, 1.5f);
            Assert.AreEqual(Reaction.Applaud, who.Reaction, who.Describe());
            yield return new WaitForSeconds(0.5f);
            int clapping = game.Level.People.Count(p => p.Reaction == Reaction.Applaud);
            Debug.Log("[Mischief] applauding: " + clapping);
            Assert.Less(clapping, game.Level.People.Count, "Even people who could not see it applaud");
            yield return Until(() => who.State == TownState.Idle, 5f);
            Assert.AreEqual(TownState.Idle, who.State);
        }

        // ------------------------------------------------------------------ cameras
        [UnityTest]
        public IEnumerator AThrownPropBreaksTheCameraAndTheyComeBackWithANewOne([Values("Apple", "Box")] string prop)
        {
            yield return Load();
            yield return UntilTheyFilm();
            var phone = Camera;
            yield return Grab(prop);
            yield return null;
            yield return Until(() => who.Things.Up != null, 16f);      // taking the prop may have interrupted them
            Assert.IsNotNull(who.Things.Up, who.Describe());
            Aim(who.transform.position + Vector3.up * 1.2f);
            game.Cam.Pitch = prop == "Apple" ? 6f : 0f;
            yield return null;
            ape.Throw();
            yield return Until(() => !phone.Worn, 1.5f);
            Assert.IsFalse(phone.Worn, prop + " did not knock it out of their hands: " + who.Describe());
            yield return new WaitForSeconds(0.25f);
            probe.Shot("camera_hit_" + prop);
            yield return Until(() => phone.Broken, 3f);
            Assert.IsTrue(phone.Broken, "It survived");
            var seen = new HashSet<Reaction>();
            yield return Until(() => { seen.Add(who.Reaction); return seen.Contains(Reaction.Inspect); }, 16f);
            CollectionAssert.Contains(seen, Reaction.Inspect, "Never picked it up: " + string.Join(", ", seen));
            yield return new WaitForSeconds(1.9f);
            probe.Shot("camera_cracked_" + prop);
            Time.timeScale = 4f;
            yield return Until(() => phone.Worn && !phone.Broken, 45f);
            Assert.IsTrue(phone.Worn && !phone.Broken, "No new camera");
            Time.timeScale = 1f;
            // and with the new one they film again
            ape.Teleport(new Vector3(-20f, 9.5f, 14f));
            yield return Until(() => who.State == TownState.Idle, 15f);
            yield return new WaitForSeconds(4f);
            Put(Vector3.left * 5f + Vector3.back * 0.3f);
            Time.timeScale = 3f;
            yield return Until(() => who.Things.Up != null, 40f);
            Assert.IsNotNull(who.Things.Up, "Does not film with the new one: " + who.Describe());
        }

        [UnityTest]
        public IEnumerator WindLandingsAndFrightsKnockItAwayToo([Values("wind", "landing", "fright")] string by)
        {
            yield return Load();
            yield return UntilTheyFilm();
            var phone = Camera;
            // they were startled just now, so only the wind or the landing itself can do it
            if (by != "fright") typeof(Townsperson).GetField("startleAt", Hidden).SetValue(who, Time.time);
            if (by == "wind") who.Blow(Vector3.right, 0.6f);
            else if (by == "fright") who.Scare(ape.Centre);
            else ape.Teleport(who.transform.position + new Vector3(-1.0f, 1.5f, -1.2f));
            yield return Until(() => !phone.Worn, 2f);
            Assert.IsFalse(phone.Worn, by + ": " + who.Describe());
            yield return Until(() => phone.Broken, 3f);
            Assert.IsTrue(phone.Broken, "It survived");
        }

        // ------------------------------------------------------------------ two players
        StubOrangutan Second(Vector3 at)
        {
            var second = new GameObject("Second").AddComponent<StubOrangutan>();
            second.transform.position = at;
            game.Join(second);
            return second;
        }

        /// <summary>Holds them still with the camera up and picks who they look at.</summary>
        void LookOnlyAt(IOrangutan one)
        {
            who.enabled = false;
            typeof(Townsperson).GetField("watched", Hidden).SetValue(who, one);
        }

        [UnityTest]
        public IEnumerator SomebodyElseFallingIsNoLandingOfTheOneStandingThere()
        {
            yield return Load();
            yield return UntilTheyFilm();
            var phone = Camera;
            var second = Second(who.transform.position + new Vector3(-12f, 6f, 0f));
            second.State = ApeState.Air;
            second.Velocity = Vector3.down * 9f;
            LookOnlyAt(second);
            Put(new Vector3(-1.2f, 0f, -0.6f));
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(ApeState.Ground, ape.State);
            Assert.IsTrue(phone.Worn, "Lost before anybody looked away");
            LookOnlyAt(ape);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(phone.Worn && !phone.Broken, "The one standing there did nothing");
        }

        [UnityTest]
        public IEnumerator ALandingCountsWhoeverTheyLookAt()
        {
            yield return Load();
            yield return UntilTheyFilm();
            var phone = Camera;
            LookOnlyAt(ape);
            var second = Second(who.transform.position + new Vector3(0.8f, 1.6f, 1.0f));
            second.State = ApeState.Air;
            second.Velocity = Vector3.down * 4f;        // a landing, but too slow for the rush of a swing
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(phone.Worn, "Lost before the landing");
            second.State = ApeState.Ground;
            second.Velocity = Vector3.zero;
            yield return Until(() => !phone.Worn, 0.5f);
            Assert.IsFalse(phone.Worn, "Nobody noticed the second one land");
        }

        [UnityTest]
        public IEnumerator WhoMayNotCarryCannotTakeFromPeople()
        {
            yield return Load();
            Put(Vector3.left * 0.9f);
            yield return Until(() => ape.Interaction == Interaction.Snatch, 2f);
            Assert.AreEqual(Interaction.Snatch, ape.Interaction, "Nothing to take here: " + who.Describe());
            typeof(SandboxGame).GetProperty(nameof(SandboxGame.MayCarry)).SetValue(game, false);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
            Assert.AreNotEqual(Interaction.Snatch, ape.Interaction);
            ape.PressInteract();
            Assert.IsNull(ape.Carried);
        }

        [UnityTest]
        public IEnumerator BringingBackABrokenCameraGetsAThankYou()
        {
            yield return Load();
            yield return UntilTheyFilm();
            var phone = Camera;
            who.Photos.Knock(Vector3.left * 3f);
            yield return Until(() => phone.Broken, 3f);
            // the orangutan is there first
            ape.Teleport(phone.Position + new Vector3(-0.5f, 0.05f, 0f));
            yield return Until(() => ape.NearProp == phone.Item && ape.State == ApeState.Ground, 1f);
            ape.PressInteract();
            Assert.AreEqual(phone.Item, ape.Carried, "It cannot be picked up like a normal prop");
            yield return new WaitForSeconds(0.3f);
            ape.Teleport(who.transform.position + who.transform.forward * 1.3f + Vector3.up * 0.02f);
            yield return Until(() => ape.Interaction == Interaction.GiveBack, 1.5f);
            Assert.AreEqual(Interaction.GiveBack, ape.Interaction, who.Describe());
            yield return null;
            Aim(who.transform.position);
            yield return null;
            probe.Shot("give_back");
            StringAssert.Contains("Give it back", game.Hud.PromptShown);
            ape.PressInteract();
            Assert.IsNull(ape.Carried);
            Assert.AreEqual(Reaction.Thank, who.Reaction);
            yield return new WaitForSeconds(0.9f);
            probe.Shot("thanks");
            yield return Until(() => who.Reaction == Reaction.Inspect, 3f);
            Assert.AreEqual(Reaction.Inspect, who.Reaction, "Does not notice the cracks");
        }

        // ------------------------------------------------------------------ hats
        IEnumerator Snatch()
        {
            ape.Teleport(who.transform.position - who.transform.forward * 0.95f + Vector3.up * 0.02f);
            Aim(who.transform.position + Vector3.up);
            yield return Until(() => ape.Interaction == Interaction.Snatch, 1.5f);
            Assert.AreEqual(Interaction.Snatch, ape.Interaction);
            yield return null;
            yield return null;
            StringAssert.Contains(who.Things.Loot.Definition.Label, game.Hud.PromptShown);
            probe.Shot("snatch_prompt_" + who.name);
            ape.PressInteract();
            Assert.IsNotNull(ape.Carried);
            Assert.AreEqual(who, ape.Carried.Belonging.Owner.GetComponent<Townsperson>());
        }

        [UnityTest]
        public IEnumerator AStolenHatStartsAShortChase()
        {
            yield return Load("PersonC_007", 90f);
            yield return Snatch();
            var hat = Hat;
            Assert.IsFalse(hat.Worn);
            Assert.AreEqual(Reaction.Protest, who.Reaction);
            var from = who.transform.position;
            ape.ExternalMove = Vector3.left;
            float far = 0f, started = Time.time;
            bool chased = false, shot = false;
            yield return Until(() =>
            {
                far = Mathf.Max(far, (who.transform.position - from).magnitude);
                chased |= who.Things.Chasing;
                if (!shot && far > 1.5f) { shot = true; game.Cam.Yaw = 70f; game.Cam.Snap(); probe.Shot("chase"); }
                return who.Things.GaveUp;
            }, 9f);
            ape.ExternalMove = Vector3.zero;
            Assert.IsTrue(chased, "Did not run after it");
            Assert.IsTrue(who.Things.GaveUp, "Never gives up: " + who.Describe());
            Assert.Greater(far, 2f, "Hardly moved");
            Assert.Less(far, 9f, "Chased too far");
            Assert.Less(Time.time - started, 7f);
            yield return Until(() => who.Reaction != Reaction.Protest, 4f);
            Assert.AreNotEqual(Reaction.Protest, who.Reaction);
            // dropped, it is fetched and worn again
            who.Posted = null;
            ape.Teleport(who.transform.position + new Vector3(-3.5f, 0.02f, 0f));
            ape.PressInteract();
            Assert.IsNull(ape.Carried);
            yield return Until(() => hat.Worn, 15f);
            Assert.IsTrue(hat.Worn, "Left it lying: " + who.Describe());
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual("HatSpot", hat.transform.parent.name, "Not on their head");
        }

        [UnityTest]
        public IEnumerator WhatEndsUpInTheBayComesBack()
        {
            yield return Load("PersonC_007", 90f);
            yield return Snatch();
            var hat = Hat;
            ape.Teleport(new Vector3(66f, 0.3f, -11f));
            ape.Forget(hat.Item);
            hat.Item.Body.position = new Vector3(66f, -0.5f, -22f);
            Time.timeScale = 4f;
            yield return Until(() => hat.Worn, 60f);
            Assert.IsTrue(hat.Worn, "Gone for good, at " + hat.Position);
        }

        [UnityTest]
        public IEnumerator CartAndPropsComeBeforePeople()
        {
            yield return Load("PersonC_007", 90f);
            // a prop that lies nearer than the person
            ape.Teleport(who.transform.position - who.transform.forward * 1.25f + Vector3.up * 0.02f);
            yield return Until(() => ape.Interaction == Interaction.Snatch, 1.5f);
            Assert.AreEqual(Interaction.Snatch, ape.Interaction);
            yield return Grab("Apple");
            Assert.AreEqual(Interaction.PutDown, ape.Interaction, "Something that is not theirs cannot be given back");
            ape.PressInteract();
            Assert.IsNull(ape.Carried);
            game.Cart.Place(ape.transform.position + new Vector3(0f, 0.3f, -1.6f), Quaternion.LookRotation(Vector3.right));
            yield return Until(() => ape.NearCart, 1f);
            Assert.AreEqual(Interaction.EnterCart, ape.Interaction);
        }

        // ------------------------------------------------------------------ clean streets
        [UnityTest]
        public IEnumerator NothingIsLeftOverAfterAReload()
        {
            yield return Load("PersonC_007", 90f);
            int things = Object.FindObjectsByType<Belonging>(FindObjectsInactive.Include).Length, props = game.Level.Props.Count;
            yield return Snatch();
            ape.ExternalMove = Vector3.left;
            yield return new WaitForSeconds(1f);
            ape.Throw();
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(things, Object.FindObjectsByType<Belonging>(FindObjectsInactive.Include).Length, "Something was copied");
            yield return Load("PersonC_007", 90f);
            Assert.AreEqual(things, Object.FindObjectsByType<Belonging>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(props, game.Level.Props.Count);
            foreach (var p in game.Level.People)
                foreach (var s in p.Things.Slots) Assert.IsTrue(s.Has, p.name + " starts without " + s.Item.name);
        }
    }
}
