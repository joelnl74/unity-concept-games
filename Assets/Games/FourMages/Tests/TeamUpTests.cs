using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class TeamUpTests
    {
        private static readonly Vector2 Place = new Vector2(0f, 5f);

        [Test]
        public void Meter_FilledByCombosWithFriends_LetsAPlayerOpenTheCircle()
        {
            Battle battle = TestFight.Create(Place);
            Call(battle, 0);
            Assert.IsFalse(battle.TeamUp.IsOpen, "Nothing in the meter yet");

            FillMeter(battle);
            Call(battle, 0);

            Assert.IsTrue(battle.TeamUp.IsOpen);
            Assert.AreEqual(0f, (battle.TeamUp.Place - Place).magnitude, 0.01f);
        }

        [Test]
        public void Circle_WithTwoElements_CastsThePairMuchStronger()
        {
            Battle battle = TestFight.Create(Place);
            FillMeter(battle);
            TestFight.Wait(battle, TestFight.MarkSeconds);
            Call(battle, 0);
            float before = battle.Crowd.Enemies[0].Health;
            TestFight.Cast(battle, 0, Place, Element.Fire);
            TestFight.Cast(battle, 1, Place, Element.Storm);
            Assert.AreEqual(before, battle.Crowd.Enemies[0].Health, "Nothing comes before the time is over or everybody is in");
            TestFight.Wait(battle, TestFight.TeamUpSeconds);

            Assert.AreEqual(SpellKind.Blast, battle.LatestTeamUp);
            Assert.AreEqual(1, battle.Score.TeamUps);
            Assert.AreEqual(TestFight.SpellDamage * 2f * TestFight.TeamUpPower, before - battle.Crowd.Enemies[0].Health, 0.01f);
            Assert.AreEqual(0, battle.TeamUp.Filled);
        }

        [Test]
        public void Circle_NobodyJoins_KeepsTheMeter()
        {
            Battle battle = TestFight.Create(Place);
            FillMeter(battle);
            Call(battle, 0);
            TestFight.Wait(battle, TestFight.TeamUpSeconds + 0.1f);

            Assert.IsFalse(battle.TeamUp.IsOpen);
            Assert.IsTrue(battle.TeamUp.IsFull);
        }

        [Test]
        public void Cast_AwayFromTheCircle_IsANormalSpell()
        {
            Battle battle = TestFight.Create(Place);
            FillMeter(battle);
            Call(battle, 0);
            TestFight.Cast(battle, 0, new Vector2(0f, -12f), Element.Fire);

            Assert.IsFalse(battle.TeamUp.HasJoined(0));
        }

        [Test]
        public void Warrior_WithoutMagic_MakesItLarger()
        {
            Battle battle = TestFight.CreateWithWarrior(Place);
            FillMeter(battle);
            Call(battle, 0);
            float before = battle.TeamUp.SizeShare();
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Place, CastForward = true });

            Assert.IsTrue(battle.TeamUp.HasJoined(0));
            Assert.AreEqual(before * 1.25f, battle.TeamUp.SizeShare(), 0.001f);
        }

        [Test]
        public void AiFriends_LeaveRoomForThePlayer()
        {
            Battle battle = TestFight.Create(Place);
            FillMeter(battle);
            Call(battle, 0);
            TestFight.Wait(battle, 1.1f);
            Assert.IsFalse(battle.TeamUp.WantsHelp(battle.Mages[0], Element.Fire, out _), "Players decide for themselves");
            Assert.IsTrue(battle.TeamUp.WantsHelp(battle.Mages[1], Element.Fire, out Element first));
            Assert.AreEqual(Element.Fire, first);

            TestFight.Tick(battle, 1, new MageCommand { AimPoint = Place, Rune = Element.Fire });
            TestFight.Tick(battle, 1, new MageCommand { AimPoint = Place, CastForward = true });
            Assert.IsTrue(battle.TeamUp.WantsHelp(battle.Mages[2], Element.Fire, out Element second));
            Assert.AreNotEqual(Element.Fire, second);

            TestFight.Tick(battle, 2, new MageCommand { AimPoint = Place, Rune = second });
            TestFight.Tick(battle, 2, new MageCommand { AimPoint = Place, CastForward = true });
            Assert.IsFalse(battle.TeamUp.WantsHelp(battle.Mages[3], Element.Fire, out _), "The third element is for the player");
            TestFight.Wait(battle, 2f);
            Assert.IsTrue(battle.TeamUp.WantsHelp(battle.Mages[3], Element.Fire, out _), "The time is nearly over");
        }

        private static void FillMeter(Battle battle)
        {
            battle.TeamUp.Fill(TestFight.TeamUpSteps);
            TestFight.Wait(battle, TestFight.Step);
            Assert.IsTrue(battle.TeamUp.IsFull);
        }

        private static void Call(Battle battle, int slot) => TestFight.Tick(battle, slot, new MageCommand { AimPoint = Place, TeamUp = true });
    }
}
