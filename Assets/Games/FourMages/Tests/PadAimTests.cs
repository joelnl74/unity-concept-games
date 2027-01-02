using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>The aim with a controller.</summary>
    public sealed class PadAimTests
    {
        private static readonly PadAimSettings Settings = new PadAimSettings
        {
            DeadZone = 0.3f, Range = 10f, ConeDegrees = 20f, FreeMetres = 7f, AngleWorth = 2f, FriendMarkWorth = 0.8f, StayWorth = 0.3f
        };

        [Test]
        public void Find_WithTheStickPushed_PicksTheEnemyInThatDirection()
        {
            Battle battle = CreateAround(new Vector2(-2f, 0f), new Vector2(6f, 1f));
            Assert.AreEqual(battle.Crowd.Enemies[1].Position, Find(battle, Vector2.right));
        }

        [Test]
        public void Find_WithNobodyInThatDirection_AimsStraightAhead()
        {
            Battle battle = CreateAround(new Vector2(-2f, 0f));
            Vector2 wanted = battle.Mages[0].Position + Vector2.down * Settings.FreeMetres;
            Assert.Less((Find(battle, Vector2.down) - wanted).magnitude, 0.001f);
        }

        [Test]
        public void Find_WithTheStickLetGo_PrefersAFriendsMarkToANearerEnemy()
        {
            Battle battle = CreateAround(new Vector2(2f, 0f), new Vector2(5f, 0f));
            battle.Crowd.Enemies[1].Mark = new ElementMark { OwnerSlot = 1, Element = Element.Fire, RemainingSeconds = 2f };
            Assert.AreEqual(battle.Crowd.Enemies[1].Position, Find(battle, Vector2.zero));
        }

        [Test]
        public void Find_WithTheStickLetGo_StaysOnTheEnemyYouPicked()
        {
            Battle battle = CreateAround(new Vector2(3f, 0f), new Vector2(-4f, 0f));
            var aim = new PadAim(Settings);
            aim.Find(battle.Crowd, battle.Mages[0], Vector2.left, Vector2.zero);
            Vector2 later = aim.Find(battle.Crowd, battle.Mages[0], Vector2.zero, Vector2.zero);
            Assert.AreEqual(battle.Crowd.Enemies[1].Position, later);
        }

        private static Vector2 Find(Battle battle, Vector2 stick)
        {
            return new PadAim(Settings).Find(battle.Crowd, battle.Mages[0], stick, Vector2.zero);
        }

        private static Battle CreateAround(params Vector2[] fromMage)
        {
            Vector2 place = TestFight.Create().Mages[0].Position;
            var dummies = new Vector2[fromMage.Length];
            for (int i = 0; i < dummies.Length; i++)
            {
                dummies[i] = place + fromMage[i];
            }
            return TestFight.Create(dummies);
        }
    }
}
