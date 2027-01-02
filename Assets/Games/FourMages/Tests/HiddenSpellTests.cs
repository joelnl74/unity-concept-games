using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class HiddenSpellTests
    {
        private static readonly Vector2 Target = new Vector2(0f, 5f);

        [Test]
        public void Typed_OneElementAroundAnother_MakesTwelveDifferentHiddenSpells()
        {
            var found = new HashSet<SpellKind>();
            for (int i = 0; i < 16; i++)
            {
                Element outside = (Element)(i / 4), inside = (Element)(i % 4);
                SpellRecipe made = RecipeRules.Typed(outside, inside, outside);
                if (outside == inside)
                {
                    Assert.IsFalse(HiddenRecipes.IsHidden(made.Spell));
                    continue;
                }
                Assert.IsTrue(HiddenRecipes.IsHidden(made.Spell), $"{outside} {inside}");
                Assert.AreEqual(outside, HiddenRecipes.OutsideOf(made.Spell));
                Assert.AreEqual(inside, HiddenRecipes.InsideOf(made.Spell));
                Assert.AreEqual(RecipeRules.Combine(outside, inside, outside), HiddenRecipes.PlainOf(made.Spell));
                found.Add(made.Spell);
            }
            Assert.AreEqual(HiddenRecipes.Count, found.Count);
            Assert.AreEqual(RecipeRules.SpellCount, (int)SpellKind.Pressure + HiddenRecipes.SecretCount);
        }

        [Test]
        public void Typed_AnyOtherOrder_StaysTheSpellEverybodyKnows()
        {
            for (int i = 0; i < 64; i++)
            {
                Element a = (Element)(i % 4), b = (Element)(i / 4 % 4), c = (Element)(i / 16);
                if (a != c || a == b)
                {
                    Assert.AreEqual(RecipeRules.Combine(a, b, c), RecipeRules.Typed(a, b, c), $"{a} {b} {c}");
                }
            }
        }

        [Test]
        public void Cast_SameHiddenSpellTooSoon_MakesThePlainOne()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.Pressure].RestSeconds = 3f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0]);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water, Element.Fire);
            Assert.AreEqual(SpellKind.Steam, TypeAgain(battle).Spell);
            TestFight.Wait(battle, 3f);
            Assert.AreEqual(SpellKind.Pressure, TypeAgain(battle).Spell);
        }

        [Test]
        public void Repeat_SpellWithThreeHits_HurtsThreeTimesAndLeavesItsSteamLast()
        {
            SpellSettings[] spells = TestFight.Spells();
            ref SpellSettings spell = ref spells[(int)SpellKind.Pressure];
            spell.Repeat = new RepeatSettings { count = 2, seconds = 0.3f, leavesLast = true };
            spell.Zone = ZoneKind.Steam;
            spell.ZoneSeconds = 10f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Target);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water, Element.Fire);
            TestFight.Wait(battle, 0.25f);
            Assert.AreEqual(1000f - 2f * TestFight.SpellDamage, battle.Crowd.Enemies[0].Health, 0.01f);
            Assert.IsFalse(HasZone(battle, ZoneKind.Steam));
            TestFight.Wait(battle, 0.4f);
            Assert.AreEqual(1000f - 3f * TestFight.SpellDamage, battle.Crowd.Enemies[0].Health, 0.01f);
            Assert.IsTrue(HasZone(battle, ZoneKind.Steam));
        }

        [Test]
        public void Line_HitsEverybodyOnTheWayAndNobodyBeside()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.RailShard].IsLine = true;
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Target, Target * 2f, Target + Vector2.right * 4f);
            Vector2 from = battle.Mages[0].Position;
            Vector2 at = from + (Target - from) * 3f;
            TestFight.Cast(battle, 0, at, Element.Storm, Element.Earth, Element.Storm);
            Assert.Less(battle.Crowd.Enemies[0].Health, 1000f);
            Assert.AreEqual(1000f, battle.Crowd.Enemies[2].Health);
        }

        [Test]
        public void Trap_WaitsForSomebodyAndThenHits()
        {
            SpellSettings[] spells = TestFight.Spells();
            ref SpellSettings spell = ref spells[(int)SpellKind.BuriedEmber];
            spell.Zone = ZoneKind.BuriedEmber;
            spell.ZoneSeconds = 20f;
            spell.Roam = new RoamSettings { isOnlyFloor = true, isTrap = true, armSeconds = 1f, endRadius = 2f };
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Target);
            TestFight.Cast(battle, 0, Target, Element.Earth, Element.Fire, Element.Earth);
            Assert.AreEqual(1000f, battle.Crowd.Enemies[0].Health);
            TestFight.Wait(battle, 0.7f);
            Assert.AreEqual(1000f - TestFight.SpellDamage, battle.Crowd.Enemies[0].Health, 0.01f);
            Assert.IsFalse(HasZone(battle, ZoneKind.BuriedEmber));
        }

        [Test]
        public void Roam_FollowsItsMageOrGoesItsWay()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.StormMantle].Zone = ZoneKind.StormMantle;
            spells[(int)SpellKind.StormMantle].ZoneSeconds = 5f;
            spells[(int)SpellKind.StormMantle].Roam = new RoamSettings { isOnlyFloor = true, followsMage = true };
            spells[(int)SpellKind.FireWhirl].Zone = ZoneKind.FireWhirl;
            spells[(int)SpellKind.FireWhirl].ZoneSeconds = 5f;
            spells[(int)SpellKind.FireWhirl].Roam = new RoamSettings { isOnlyFloor = true, speed = 2f };
            Battle battle = TestFight.Create(spells, new SwarmWave[0]);
            TestFight.Cast(battle, 0, Target, Element.Storm, Element.Water, Element.Storm);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Storm, Element.Fire);
            Vector2 before = Find(battle, ZoneKind.FireWhirl).Position;
            for (int i = 0; i < 50; i++)
            {
                TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, Move = Vector2.right });
            }
            Assert.AreEqual(battle.Mages[0].Position, Find(battle, ZoneKind.StormMantle).Position);
            Assert.AreEqual(2f, (Find(battle, ZoneKind.FireWhirl).Position - before).magnitude, 0.1f);
        }

        [Test]
        public void React_DoubledStormIntoSteam_MakesTheLivingStorm()
        {
            Battle battle = WithSteam();
            TestFight.Cast(battle, 0, Target, Element.Storm);
            Assert.IsTrue(HasZone(battle, ZoneKind.Steam), "One storm alone is no accident waiting to happen.");
            TestFight.Cast(battle, 0, Target, Element.Storm, Element.Storm);
            Assert.IsFalse(HasZone(battle, ZoneKind.Steam));
            Assert.IsTrue(HasZone(battle, ZoneKind.StormFog));
        }

        [Test]
        public void React_OntoWhatAFriendPutThere_IsStronger()
        {
            Assert.AreEqual(1.5f, LostToFiredamp(1) / LostToFiredamp(0), 0.01f);
        }

        [Test]
        public void React_ToTheSteamOfTheSameHit_DoesNotHappen()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.Steam].Zone = ZoneKind.Steam;
            spells[(int)SpellKind.Steam].ZoneSeconds = 9f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Target);
            TestFight.Cast(battle, 1, Target, Element.Water);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Fire);
            Assert.IsTrue(HasZone(battle, ZoneKind.Steam), "The combo leaves its steam");
            Assert.IsFalse(battle.HasShown(SpellKind.Firedamp));
        }

        [Test]
        public void CastAround_SeveralLines_HitWhoeverStandsCloseOnce()
        {
            SpellSettings[] spells = TestFight.Spells();
            ref SpellSettings rail = ref spells[(int)SpellKind.RailShard];
            rail.IsLine = true;
            rail.Damage = 1f;
            rail.Range = 10f;
            rail.Radius = 2f;
            rail.AroundArms = 6;
            rail.ArmShare = 1f;
            var close = new Vector2(0.3f, 1f);
            Battle battle = TestFight.Create(spells, new SwarmWave[0], close);
            float before = battle.Crowd.Enemies[0].Health;
            foreach (Element element in new[] { Element.Storm, Element.Earth, Element.Storm })
            {
                TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, Rune = element });
            }
            TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, CastAround = true });
            TestFight.Wait(battle, 0.5f);
            Assert.AreEqual(1f, before - battle.Crowd.Enemies[0].Health, 0.01f);
        }

        private static float LostToFiredamp(int steamSlot)
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.Steam].Zone = ZoneKind.Steam;
            spells[(int)SpellKind.Steam].ZoneSeconds = 9f;
            spells[(int)SpellKind.Steam].Damage = 0f;
            spells[(int)SpellKind.FireBig].Damage = 0f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0], Target);
            TestFight.Cast(battle, steamSlot, Target, Element.Fire, Element.Water);
            float before = battle.Crowd.Enemies[0].Health;
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Fire);
            return before - battle.Crowd.Enemies[0].Health;
        }

        [Test]
        public void React_ByTheComputer_OnlyAfterAPlayerHasShownIt()
        {
            Battle battle = WithSteam();
            TestFight.Cast(battle, 1, Target, Element.Storm, Element.Storm);
            Assert.IsFalse(HasZone(battle, ZoneKind.StormFog));
            TestFight.Cast(battle, 0, Target, Element.Storm, Element.Storm);
            Assert.IsTrue(battle.HasShown(SpellKind.StormFog));
            TestFight.Wait(battle, 2f);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water);
            TestFight.Cast(battle, 1, Target, Element.Storm, Element.Storm);
            Assert.IsTrue(HasZone(battle, ZoneKind.StormFog));
        }

        [Test]
        public void Guide_EverySpell_ComesFromThePressesItNames()
        {
            SpellSettings[] spells = TestFight.Spells();
            foreach ((SpellKind spell, ZoneKind zone) in new[]
            {
                (SpellKind.Steam, ZoneKind.Steam), (SpellKind.Magma, ZoneKind.Magma), (SpellKind.Mud, ZoneKind.Mud),
                (SpellKind.Thunderstorm, ZoneKind.Storm), (SpellKind.BakedClay, ZoneKind.BakedClay)
            })
            {
                spells[(int)spell].Zone = zone;
                spells[(int)spell].ZoneSeconds = 20f;
            }
            Assert.AreEqual(RecipeRules.SpellCount, SpellGuide.All.Count);
            foreach (SpellGuideEntry entry in SpellGuide.All)
            {
                Battle battle = TestFight.Create(spells, new SwarmWave[0]);
                var seen = new List<SpellKind>();
                battle.Changed += () =>
                {
                    foreach (BattleEvent happened in battle.Events)
                    {
                        seen.Add(happened.Kind == BattleEventKind.Cast || happened.Kind == BattleEventKind.Reaction ? happened.Spell : default);
                    }
                };
                foreach (IReadOnlyList<Element> cast in entry.Casts)
                {
                    TestFight.Cast(battle, 0, Target, new List<Element>(cast).ToArray());
                    TestFight.Wait(battle, 2f);
                }
                Assert.Contains(entry.Spell, seen, entry.Spell.ToString());
            }
        }

        private static Battle WithSteam()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.StormFog].Zone = ZoneKind.StormFog;
            spells[(int)SpellKind.StormFog].ZoneSeconds = 1f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0]);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water);
            return battle;
        }

        private static SpellRecipe TypeAgain(Battle battle)
        {
            foreach (Element element in new[] { Element.Fire, Element.Water, Element.Fire })
            {
                TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, Rune = element });
            }
            battle.Mages[0].TryGetSpell(out SpellRecipe recipe);
            return recipe;
        }

        private static bool HasZone(Battle battle, ZoneKind kind) => Array.Exists(battle.Zones, zone => zone.IsActive && zone.Kind == kind);

        private static SpellZone Find(Battle battle, ZoneKind kind) => Array.Find(battle.Zones, zone => zone.IsActive && zone.Kind == kind);
    }
}
