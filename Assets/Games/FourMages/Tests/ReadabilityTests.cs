using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>What keeps a crowded fight readable: older spells fade, and keys and panels hide nobody.</summary>
    public sealed class ReadabilityTests
    {
        private static readonly Rect Keys = new Rect(-10f, -12f, 20f, 3f);

        [Test]
        public void GroundLayers_NewerSpellOverOlder_OnlyTheOlderFades()
        {
            SpellZone[] zones = new SpellZone[2];
            var layers = new GroundLayers(2);
            zones[0] = Zone(ZoneKind.Steam, SpellKind.Steam, Vector2.zero, 5f);
            layers.Show(zones);
            Assert.IsFalse(layers.IsUnderNewer(0));

            zones[1] = Zone(ZoneKind.Magma, SpellKind.Magma, Vector2.right, 5f);
            layers.Show(zones);
            Assert.IsTrue(layers.IsUnderNewer(0));
            Assert.IsFalse(layers.IsUnderNewer(1));

            zones[1].RemainingSeconds = 0f;
            layers.Show(zones);
            Assert.IsTrue(layers.IsUnderNewer(0), "It does not come back");
        }

        [Test]
        public void GroundLayers_SpellsApart_BothStay()
        {
            SpellZone[] zones = { Zone(ZoneKind.Steam, SpellKind.Steam, Vector2.zero, 5f), default };
            var layers = new GroundLayers(2);
            layers.Show(zones);
            zones[1] = Zone(ZoneKind.Magma, SpellKind.Magma, Vector2.right * 9f, 5f);
            layers.Show(zones);
            layers.Land(SpellKind.Blast, Vector2.right * 20f, 2f);
            Assert.IsFalse(layers.IsUnderNewer(0));
            Assert.IsFalse(layers.IsUnderNewer(1));
        }

        [Test]
        public void GroundLayers_BurstOnOlder_FadesItButNotWhatTheBurstLeaves()
        {
            SpellZone[] zones = { Zone(ZoneKind.Steam, SpellKind.Steam, Vector2.zero, 5f), default };
            var layers = new GroundLayers(2);
            layers.Show(zones);
            zones[1] = Zone(ZoneKind.Magma, SpellKind.Magma, Vector2.zero, 5f);
            layers.Land(SpellKind.Magma, Vector2.zero, 2.5f);
            layers.Show(zones);
            Assert.IsTrue(layers.IsUnderNewer(0));
            Assert.IsFalse(layers.IsUnderNewer(1));
        }

        [Test]
        public void GroundLayers_SameSpellHitsAgain_StaysClear()
        {
            SpellZone[] zones = { Zone(ZoneKind.Magma, SpellKind.Magma, Vector2.zero, 5f) };
            var layers = new GroundLayers(1);
            layers.Show(zones);
            layers.Land(SpellKind.Magma, Vector2.zero, 2f);
            layers.Show(zones);
            Assert.IsFalse(layers.IsUnderNewer(0));
        }

        [Test]
        public void GroundLayers_PlaceUsedAgain_StartsClear()
        {
            SpellZone[] zones = { Zone(ZoneKind.Steam, SpellKind.Steam, Vector2.zero, 1f) };
            var layers = new GroundLayers(1);
            layers.Show(zones);
            layers.Land(SpellKind.Blast, Vector2.zero, 2f);
            Assert.IsTrue(layers.IsUnderNewer(0));
            zones[0] = Zone(ZoneKind.Steam, SpellKind.Steam, Vector2.up, 5f);
            layers.Show(zones);
            Assert.IsFalse(layers.IsUnderNewer(0));
        }

        [Test]
        public void HidesSomebody_LastEnemyBehindTheKeys_IsNoticed()
        {
            Battle battle = TestFight.Create();
            PlaceParty(battle, Vector2.up * 5f);
            Assert.IsFalse(Coverage.HidesSomebody(battle, Keys));
            battle.Crowd.TrySpawn(new Vector2(4f, -11f), EnemyKind.Archer);
            Assert.IsTrue(Coverage.HidesSomebody(battle, Keys));
        }

        [Test]
        public void HasEnemyBehind_BeforeOrBesideAPillar_IsFalse()
        {
            Battle battle = TestFight.Create();
            var pillar = new Rect(-1f, 2f, 2f, 4f);
            battle.Crowd.TrySpawn(new Vector2(0f, 1f), EnemyKind.Skeleton);
            battle.Crowd.TrySpawn(new Vector2(3f, 3f), EnemyKind.Skeleton);
            Assert.IsFalse(Coverage.HasEnemyBehind(battle, pillar));
            battle.Crowd.TrySpawn(new Vector2(0f, 3f), EnemyKind.Skeleton);
            Assert.IsTrue(Coverage.HasEnemyBehind(battle, pillar));
        }

        [Test]
        public void HasEnemyBehind_BossReachesPastThePillar_IsTrue()
        {
            Battle battle = TestFight.Create();
            battle.Crowd.TrySpawn(new Vector2(2.5f, 3f), EnemyKind.Boss);
            Assert.IsTrue(Coverage.HasEnemyBehind(battle, new Rect(-1f, 2f, 2f, 4f)));
        }

        [Test]
        public void HidesSomebody_HeadUnderThePanel_IsNoticed()
        {
            Battle battle = TestFight.Create();
            PlaceParty(battle, new Vector2(0f, -13f));
            Assert.IsTrue(Coverage.HidesSomebody(battle, Keys));
            PlaceParty(battle, new Vector2(0f, -15f));
            Assert.IsFalse(Coverage.HidesSomebody(battle, Keys));
        }

        [Test]
        public void LowestFloor_SmallRoom_IsItsLowerEdge()
        {
            var grid = new WalkGrid(new[] { "000000", "011110", "011110", "000000", "000000", "000000" }, 1f);
            Assert.AreEqual(0f, FloorFrame.LowestFloor(grid, new Vector2(0f, 1.5f), new Vector2(3f, 9f)), 0.001f);
        }

        [Test]
        public void LowestFloor_RoomBelowInSight_IsThatRoom()
        {
            var grid = new WalkGrid(new[] { "111111", "111111", "000100", "111111", "111111", "000000" }, 1f);
            Assert.AreEqual(-2f, FloorFrame.LowestFloor(grid, new Vector2(0f, 2.5f), new Vector2(3f, 9f)), 0.001f);
            Assert.AreEqual(1f, FloorFrame.LowestFloor(grid, new Vector2(-2f, 2.5f), new Vector2(0.4f, 2f)), 0.001f, "Out of sight");
        }

        [Test]
        public void HeldSwitch_SomebodyWalksPast_StaysOnForAMoment()
        {
            var held = new HeldSwitch();
            Assert.IsFalse(held.Show(false, 0.5f, 0.1f));
            Assert.IsTrue(held.Show(true, 0.5f, 0.1f));
            Assert.IsTrue(held.Show(false, 0.5f, 0.1f));
            Assert.IsFalse(held.Show(false, 0.5f, 0.6f));
        }

        private static void PlaceParty(Battle battle, Vector2 place)
        {
            foreach (Mage mage in battle.Mages)
            {
                mage.Place(place);
            }
        }

        private static SpellZone Zone(ZoneKind kind, SpellKind spell, Vector2 place, float seconds)
        {
            return new SpellZone { Kind = kind, Spell = spell, Position = place, PreviousPosition = place, Radius = 2f, RemainingSeconds = seconds };
        }
    }
}
