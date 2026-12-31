using System.Collections;
using System.Linq;
using ConceptGames;
using NUnit.Framework;
using OrangutanSandbox;
using OrangutanSandbox.Coop;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Orangutan.Playtest.Tests
{
    // Coming late, going away and what the other one wears. One process holds one town, so the guest is played by calling what its
    // messages call; the real way with two windows is part of the two-window runs.
    public sealed class CoopJoinTests : CoopTownFixture
    {
        private const float ShownAfter = 0.4f;      // s

        private static RemoteOrangutan MakePartner(Vector3 at, float facing = 0f)
        {
            var made = Object.Instantiate(OrangutanPrefab(), at, Quaternion.Euler(0f, facing, 0f));
            var partner = made.GetComponent<RemoteOrangutan>();
            made.GetComponent<OrangutanPose>().enabled = partner.enabled = true;
            partner.Begin(Town, 2);
            Town.Join(partner);
            Town.Ape.ExternalInput = true;
            return partner;
        }

        private static void Report(RemoteOrangutan partner) =>
            partner.Receive(OrangutanSnapshot.Take(Town.Ape, Town.Ape.GetComponent<OrangutanPose>(), Town.Level, CoopTime.Clock));

        private static double Now() => CoopTime.Partner.Hear(CoopTime.Clock, CoopTime.Now);

        private static CosmeticDefinition Item(string id) => Town.Cosmetics.Catalog.Find(id);

        [UnityTest]
        public IEnumerator TheHostMayGoIntoTheTownAheadOfTheGuest()
        {
            yield return OpenTown();        // presses the button without anybody else there
            Assert.AreEqual(1, Town.Everyone.Count);
            Assert.IsTrue(Town.IsShared && Town.DecidesWorld);
            Assert.AreEqual(PlayerPhase.Town, NetworkManager.Singleton.GetComponent<CoopSession>().Phase);
            Assert.IsTrue(Object.FindAnyObjectByType<CoopItems>().IsTold);
        }

        // Let in on the way, they would load the town twice: once with what is open here, once with everybody else.
        [UnityTest]
        public IEnumerator WhoKnocksWhileTheHostLoadsTheTownWaitsUntilItIsThere()
        {
            yield return SceneManager.LoadSceneAsync("OrangutanPlaytest");
            yield return null;
            yield return null;
            panel = Object.FindAnyObjectByType<PlaytestPanel>();
            FreePort.GiveTo(panel);
            Click("hostLocal");
            yield return WaitFor(() => NetworkManager.Singleton.IsHost);
            var manager = NetworkManager.Singleton;
            var session = manager.GetComponent<CoopSession>();
            NetworkManager.ConnectionApprovalResponse Knock(ulong client, byte[] version)
            {
                var answer = new NetworkManager.ConnectionApprovalResponse();
                manager.PendingClients[client] = new PendingClient();
                manager.ConnectionApprovalCallback(new NetworkManager.ConnectionApprovalRequest { ClientNetworkId = client, Payload = version }, answer);
                return answer;
            }

            var same = manager.NetworkConfig.ConnectionData;
            var last = Knock(6, same);
            Assert.IsTrue(last.Approved, "the host is still in the room");
            Click("start");
            Assert.AreEqual(PlayerPhase.Loading, session.Phase);
            Assert.IsTrue(last.Pending && !last.Approved, "told yes in the frame in which the host set off");
            var friend = Knock(7, same);
            var gone = Knock(8, same);
            manager.PendingClients.Remove(8);
            var other = Knock(9, new byte[] { 1 });
            Assert.IsTrue(friend.Pending && gone.Pending);
            Assert.IsFalse(other.Pending || other.Approved, "another build is told so at once");
            while (!session.IsInTown)
            {
                Assert.IsTrue(friend.Pending && last.Pending, "let in on the way");
                yield return null;
            }
            for (int i = 0; i < 5 && friend.Pending; i++)
            {
                yield return null;
            }
            Assert.IsTrue(last.Approved && friend.Approved && !friend.Pending, "forgotten at the door");
            yield return null;
            Assert.IsFalse(gone.Approved, "nobody is there any more");
        }

        // The number that says who moved a thing last starts over at 256. A fresh window would take 200 for old news.
        [UnityTest]
        public IEnumerator SomebodyWhoComesLateIsToldAboutAThingThatChangedHandsManyTimes()
        {
            yield return OpenTown();
            var items = Object.FindAnyObjectByType<CoopItems>();
            var item = items.Items.First(i => i.Prop.Type == "Cone");
            var there = item.Prop.transform.position + new Vector3(0f, 0.02f, 3f);
            var report = new ItemEvent(item.Index, 200, ItemEvent.Nobody, there, item.Prop.transform.rotation, CoopTime.Clock);

            item.IsMine = false;            // as in the window of a guest
            items.Receive(report, Now());
            Assert.IsFalse(item.HasPending, "taken for old news");
            items.Adopt(report, Now());
            Assert.IsTrue(item.HasPending);
            Assert.AreEqual(200, item.Turn);
            yield return new WaitForSeconds(ShownAfter);
            Assert.Less((item.Prop.transform.position - there).magnitude, 0.02f);
        }

        [UnityTest]
        public IEnumerator WhatLiesWhereItShouldIsLeftAlone()
        {
            yield return OpenTown();
            var items = Object.FindAnyObjectByType<CoopItems>();
            var item = items.Items.First(i => i.Prop.Type == "Cone");
            item.IsMine = false;
            var at = item.Prop.transform;
            items.Adopt(new ItemEvent(item.Index, 7, ItemEvent.Nobody, at.position + Vector3.right * 0.005f, at.rotation, CoopTime.Clock), Now());
            Assert.AreEqual(7, item.Turn);
            Assert.IsFalse(item.HasPending || item.IsActive);
        }

        [UnityTest]
        public IEnumerator BoatsAndWavesGoByTheClockAlone()
        {
            yield return OpenTown();
            var boats = Town.Life.GetComponentsInChildren<BoatRoute>().Select(b => b.Boat).ToArray();
            Assert.Greater(boats.Length, 0);
            WorldClock.Set(100f);
            yield return null;
            var first = boats.Select(b => b.position).ToArray();
            float at = WorldClock.Now;
            yield return new WaitForSeconds(1.5f);
            for (int i = 0; i < boats.Length; i++)
            {
                Assert.Greater((boats[i].position - first[i]).magnitude, 1f, "it sails");
            }
            WorldClock.Set(at - Time.deltaTime);
            yield return null;
            for (int i = 0; i < boats.Length; i++)
            {
                Assert.Less((boats[i].position - first[i]).magnitude, 0.6f, "a window that comes in later sees it in the same place");
            }
        }

        // The guest's way on when the host is gone: everything that was led from the other window is led from here.
        [UnityTest]
        public IEnumerator WhoIsLeftPlaysOnAloneFromWhereTheyAre()
        {
            yield return OpenTown();
            Town.Ape.ExternalInput = true;
            Town.Ape.Teleport(Town.Level.Starts[1].position + Vector3.forward * 1.5f);
            yield return new WaitForSeconds(0.6f);
            var heights = Town.Level.People.Select(p => p.transform.position.y).ToArray();
            foreach (var person in Town.Level.People)
            {
                person.BeginMirror();
            }
            foreach (var gull in Town.Life.Gulls)
            {
                gull.BeginMirror();
            }
            var fallen = Town.Level.People[0];
            fallen.Show(new TownView { State = TownState.React, Reaction = Reaction.Tumble, IsDown = true, Yaw = fallen.HeadYaw }, fallen.transform.position, Quaternion.Euler(90f, 0f, 0f));
            yield return new WaitForSeconds(0.3f);

            var there = Town.Ape.transform.position;
            var before = Town.Ape;
            foreach (var person in Town.Level.People)
            {
                person.EndMirror();
            }
            foreach (var gull in Town.Life.Gulls)
            {
                gull.EndMirror();
            }
            NetworkManager.Singleton.LocalClient.PlayerObject.Despawn();
            Assert.IsTrue(Town.IsWaiting);
            Town.GoOnAlone();

            Assert.AreNotSame(before, Town.Ape);
            Assert.IsFalse(Town.IsWaiting || Town.IsShared);
            Assert.IsTrue(Town.DecidesWorld);
            Assert.AreEqual(1, Town.Everyone.Count);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(ApeState.Ground, Town.Ape.State);
            Assert.Less(Flat(Town.Ape.transform.position - there), 0.3f);
            Assert.AreEqual(1, Enabled<OrangutanController>());
            yield return WaitFor(() => fallen.State == TownState.Idle || !fallen.View.IsDown, 6f);
            for (int i = 0; i < heights.Length; i++)
            {
                var person = Town.Level.People[i];
                Assert.IsFalse(person.IsMirror);
                Assert.IsTrue(person.Body.useGravity);
                Assert.AreEqual(heights[i], person.transform.position.y, 0.3f, person.name + " stands where they stood, some of them down on the floats");
            }
            Assert.IsTrue(Town.Life.Gulls.All(g => !g.IsMirror));
        }

        [UnityTest]
        public IEnumerator WhoIsLeftInTheCartTakesTheWheel()
        {
            yield return OpenTown();
            Town.Ape.ExternalInput = true;
            Town.Cart.OtherSeat = CartSeat.Driver;
            Town.Ape.SitInCart();
            Assert.AreEqual(CartSeat.Passenger, Town.Cart.OwnSeat);
            NetworkManager.Singleton.LocalClient.PlayerObject.Despawn();
            Town.Cart.OtherSeat = CartSeat.None;
            Town.GoOnAlone();
            Assert.AreEqual(ApeState.Cart, Town.Ape.State);
            Assert.AreEqual(CartSeat.Driver, Town.Cart.OwnSeat);
        }

        [UnityTest]
        public IEnumerator WhatIsWornIsToldAtOnceAndWhenItChanges()
        {
            yield return OpenTown();
            var told = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<CoopOutfit>();
            Assert.IsTrue(told.Outfit.IsKnown);
            Assert.AreEqual("eyes.sunglasses", told.Outfit[CosmeticSlot.Eyes].ToString(), "everybody starts with them");
            Assert.IsTrue(told.Outfit[CosmeticSlot.Head].IsEmpty);

            Assert.IsTrue(Town.Cosmetics.Earn(Item("head.straw_hat"), false));
            Assert.IsTrue(Town.Cosmetics.Wear(CosmeticSlot.Head, Item("head.straw_hat")));
            Assert.AreEqual("head.straw_hat", told.Outfit[CosmeticSlot.Head].ToString());
            Town.Cosmetics.Preview(CosmeticSlot.Head, null);
            Assert.AreEqual("head.straw_hat", told.Outfit[CosmeticSlot.Head].ToString(), "trying on is nobody else's business");
            Assert.IsTrue(Town.Cosmetics.Wear(CosmeticSlot.Head, null));
            Assert.IsTrue(told.Outfit[CosmeticSlot.Head].IsEmpty);
            Assert.IsTrue(Town.Cosmetics.Wear(CosmeticSlot.Eyes, null));
            Assert.IsTrue(told.Outfit.IsKnown && told.Outfit[CosmeticSlot.Eyes].IsEmpty, "bare eyes are something else than no news");
        }

        [UnityTest]
        public IEnumerator ThePartnerWearsWhatTheirWindowSaysAndPutsThePackAwayInTheCart()
        {
            yield return OpenTown();
            var partner = MakePartner(Town.Level.Starts[1].position);
            var wearer = partner.GetComponent<CosmeticWearer>();
            var clothes = partner.GetComponent<CoopOutfit>();
            var outfit = new Outfit();
            outfit[CosmeticSlot.Head] = new FixedString32Bytes("head.straw_hat");
            outfit[CosmeticSlot.Back] = new FixedString32Bytes("back.trail_pack");
            outfit[CosmeticSlot.Feet] = new FixedString32Bytes("feet.from_a_later_version");
            clothes.Show(outfit);
            Assert.AreEqual("head.straw_hat", wearer.At(CosmeticSlot.Head).Item.Id);
            Assert.IsNull(wearer.At(CosmeticSlot.Eyes), "the sunglasses came off");
            Assert.IsNull(wearer.At(CosmeticSlot.Feet), "an unknown item is nothing");
            Assert.IsNull(Town.Ape.GetComponent<CosmeticWearer>().At(CosmeticSlot.Head), "the own orangutan keeps its own clothes");

            var pack = wearer.At(CosmeticSlot.Back).Looks[0];
            Report(partner);
            yield return new WaitForSeconds(ShownAfter);
            Assert.IsTrue(pack.enabled && pack.gameObject.activeInHierarchy);
            Town.Ape.SitInCart();
            for (int i = 0; i < 10; i++)
            {
                Report(partner);
                yield return new WaitForSeconds(0.05f);
            }
            Assert.AreEqual(ApeState.Cart, partner.State);
            Assert.IsFalse(pack.enabled && pack.gameObject.activeInHierarchy, "there is no room for it in the seat");

            clothes.Show(default);
            Assert.AreEqual("head.straw_hat", wearer.At(CosmeticSlot.Head).Item.Id, "no news changes nothing");
        }

        [UnityTest]
        public IEnumerator TheHostDecidesWhatTheGuestMayCollect()
        {
            yield return OpenTown();
            var door = Object.FindAnyObjectByType<CoopCollect>();
            Assert.AreSame(door, Town.Cosmetics.Arbiter);
            var find = CosmeticPickup.Placed.First(p => p.PlacementId == "marina.shed.crate_01");
            Assert.AreEqual(CollectVerdict.NotOnGround, door.MayGuestTake(find.PlacementId), "there is no guest");
            var partner = MakePartner(Town.Level.Starts[1].position);
            Town.Ape.Teleport(Town.Level.Starts[1].position);
            yield return StandAndReport(partner);
            Assert.AreEqual(CollectVerdict.TooFar, door.MayGuestTake(find.PlacementId));
            Assert.AreEqual(CollectVerdict.UnknownPlacement, door.MayGuestTake("nowhere"));

            // the partner stands wherever the own orangutan stood when it reported
            Town.Ape.Teleport(find.Point + new Vector3(0f, 0.3f, -0.9f));
            for (float end = Time.time + 3f; Time.time < end && Town.PickupInReach != find;)
            {
                Town.Ape.ExternalMove = Vector3.ProjectOnPlane(find.Point - Town.Ape.transform.position, Vector3.up).normalized * 0.15f;
                yield return new WaitForFixedUpdate();
            }
            Town.Ape.ExternalMove = Vector3.zero;
            Assert.AreSame(find, Town.PickupInReach);
            yield return StandAndReport(partner);
            Assert.AreEqual(CollectVerdict.Granted, door.MayGuestTake(find.PlacementId));

            // and the host finds it for itself
            Assert.IsFalse(Town.Cosmetics.Owns(find.Item));
            Assert.IsTrue(Town.TryCollect(Town.Ape));
            Assert.IsTrue(Town.Cosmetics.Owns(find.Item));
            door.GetComponent<NetworkObject>().Despawn();
            Assert.IsInstanceOf<SoloCollectArbiter>(Town.Cosmetics.Arbiter);
        }

        private static IEnumerator StandAndReport(RemoteOrangutan partner)
        {
            for (int i = 0; i < 14; i++)
            {
                Report(partner);
                yield return new WaitForSeconds(0.05f);
            }
        }

        [UnityTest]
        public IEnumerator TheMarkerIsOnlyABadgeUpCloseAndKeepsClearOfThePrompt()
        {
            yield return OpenTown();
            var marker = Object.FindAnyObjectByType<PartnerMarker>();
            var prop = Object.FindAnyObjectByType<CoopItems>().Items.First(i => i.Prop.Type == "Cone").Prop;
            var partner = MakePartner(prop.transform.position + new Vector3(0.3f, 0.1f, 1f));
            Town.Ape.Teleport(prop.transform.position + new Vector3(0.3f, 0.1f, 1f));
            yield return StandAndReport(partner);
            Town.Ape.Teleport(prop.transform.position + new Vector3(0f, 0.1f, -0.8f));
            Town.Cam.Yaw = 0f;
            Town.Cam.Snap();
            yield return WaitFor(() => Town.Ape.NearProp == prop && Town.Hud.PromptShown != null);
            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(marker.IsShown);
            Assert.IsFalse(marker.IsAtEdge);
            Assert.IsTrue(marker.IsNear);
            Assert.Greater(Town.Hud.PromptArea.width, 0f);
            Assert.Greater(marker.Area.width, 0f);
            Assert.IsFalse(marker.Area.Overlaps(Town.Hud.PromptArea), $"marker {marker.Area} prompt {Town.Hud.PromptArea}");
            Assert.IsFalse(marker.Area.Overlaps(Town.Hud.HintArea), $"marker {marker.Area} hint {Town.Hud.HintArea}");
            Town.Ape.Teleport(prop.transform.position + new Vector3(0f, 0.1f, -9f));
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(marker.IsNear, "further off it has a name");
        }
    }
}
