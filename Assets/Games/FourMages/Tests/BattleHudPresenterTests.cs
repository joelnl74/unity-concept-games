using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class BattleHudPresenterTests
    {
        private static readonly Vector2 Target = new Vector2(0f, 5f);

        [Test]
        public void Changed_NothingVisible_DoesNotRenderAgain()
        {
            Battle battle = TestFight.Create();
            var view = new FakeView();
            using var presenter = new BattleHudPresenter(battle, view, 0);
            TestFight.Wait(battle, 0.2f);
            Assert.AreEqual(1, view.Renders);
        }

        [Test]
        public void PartyCombo_Finished_NamesBothMages()
        {
            Battle battle = TestFight.Create(Target);
            var view = new FakeView();
            using var presenter = new BattleHudPresenter(battle, view, 0);
            TestFight.Cast(battle, 2, Target, Element.Water);
            TestFight.Cast(battle, 0, Target, Element.Storm);
            Assert.AreEqual(SpellKind.ChainLightning, view.LastFound);
            Assert.AreEqual(0, view.Announcements, "The first time it says that the spell is new, in the same place");

            TestFight.Cast(battle, 2, Target, Element.Water);
            TestFight.Cast(battle, 0, Target, Element.Storm);
            Assert.AreEqual(1, view.Announcements);
            Assert.AreEqual(SpellKind.ChainLightning, view.LastCombo.Spell);
            Assert.AreEqual(2, view.LastCombo.SetterSlot);
            Assert.AreEqual(0, view.LastCombo.FinisherSlot);
        }

        [Test]
        public void SecretSpell_MadeTwice_IsAnnouncedOnce()
        {
            Battle battle = TestFight.Create();
            var view = new FakeView();
            using var presenter = new BattleHudPresenter(battle, view, 0);
            TestFight.Cast(battle, 1, Target, Element.Storm, Element.Water, Element.Storm);
            Assert.AreEqual(0, view.FoundCount, "Somebody else made it");
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water, Element.Fire);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water, Element.Fire);
            Assert.AreEqual(SpellKind.Pressure, view.LastFound);
            Assert.AreEqual(5, view.FoundCount, "Beside the four single elements");
            TestFight.Cast(battle, 0, Target, Element.Earth, Element.Fire, Element.Earth);
            Assert.AreEqual(6, view.FoundCount);
        }

        [Test]
        public void NextKey_WhileTheHiddenSpellRests_ShowsThePlainOne()
        {
            SpellSettings[] spells = TestFight.Spells();
            spells[(int)SpellKind.Pressure].RestSeconds = 3f;
            Battle battle = TestFight.Create(spells, new SwarmWave[0]);
            TestFight.Cast(battle, 0, Target, Element.Fire, Element.Water, Element.Fire);
            Assert.AreEqual(SpellKind.Steam, AfterFireWater(battle).Spell);
            TestFight.Wait(battle, 3f);
            Assert.AreEqual(SpellKind.Pressure, AfterFireWater(battle).Spell);
        }

        [Test]
        public void Found_PlainSpell_CountsOnceAndSingleElementsAreKnownFromTheStart()
        {
            Battle battle = TestFight.Create(new SwarmWave[0]);
            var view = new FakeView();
            var found = new FoundSpells(false);
            int atStart = found.Count;
            using var presenter = new BattleHudPresenter(battle, view, 0, found);
            TestFight.Cast(battle, 0, Target, Element.Storm);
            Assert.AreEqual(0, view.FoundCount);
            TestFight.Cast(battle, 0, Target, Element.Water, Element.Earth);
            Assert.AreEqual(SpellKind.Mud, view.LastFound);
            Assert.AreEqual(atStart + 1, view.FoundCount);
            TestFight.Cast(battle, 0, Target, Element.Water, Element.Earth);
            Assert.AreEqual(atStart + 1, found.Count);
        }

        [Test]
        public void SpellsPage_ShowsOnlyWhatWasFound()
        {
            var found = new FoundSpells(false);
            found.TryAdd(SpellKind.Shatter);
            SpellsPageViewModel page = SpellsPageViewModelMapper.Map(found);
            Assert.AreEqual(5, page.Rows.Count);
            Assert.AreEqual(FoundSpells.Total - 5, page.EmptyCount);
            SpellRowViewModel last = page.Rows[page.Rows.Count - 1];
            Assert.AreEqual(SpellKind.Shatter, last.Spell);
            Assert.AreEqual(3, last.Casts.Count);
        }

        private static SpellRecipe AfterFireWater(Battle battle)
        {
            foreach (Element element in new[] { Element.Storm, Element.Fire, Element.Water })
            {
                TestFight.Tick(battle, 0, new MageCommand { AimPoint = Target, Rune = element });
            }
            return BattleHudViewModelMapper.Map(battle, 0).Runes.After(Element.Fire);
        }

        [Test]
        public void Dispose_ThenAChange_IsNotShown()
        {
            Battle battle = TestFight.Create();
            var view = new FakeView();
            var presenter = new BattleHudPresenter(battle, view, 0);
            presenter.Dispose();
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Fire });
            Assert.AreEqual(1, view.Renders);
        }

        [Test]
        public void AnnounceElement_AfterTheFirstFight_WaitsForTheUpgradeAndForAnotherName()
        {
            FloorSettings floor = FloorTests.MakeFloor(new SpawnGroup { points = new[] { new Vector2(5f, 4f) }, skeletons = 1 });
            floor.OpenElements = 1;
            floor.Encounters[0].offersBoon = true;
            floor.BoonWaitSeconds = 15f;
            floor.Boons = Array.ConvertAll(
                new[] { BoonKind.WalkingSpeed, BoonKind.CastingSpeed, BoonKind.DodgeWait }, kind => new BoonSettings { kind = kind, share = 0.1f });
            Battle battle = TestFight.Create(floor, new[] { 0 }, new HeroProgress(1, 0, true));
            var view = new FakeView();
            using var presenter = new BattleHudPresenter(battle, view, 0);
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 1f);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.5f);
            Assert.IsTrue(battle.Floor.Boons[0].IsOpen);
            Assert.IsNull(view.Opened, "The same key chooses an upgrade now");

            view.IsAnnouncing = true;
            TestFight.Tick(battle, 0, new MageCommand { Rune = Element.Fire });
            TestFight.Wait(battle, 0.1f);
            Assert.IsFalse(battle.Floor.Boons[0].IsOpen);
            Assert.IsNull(view.Opened);

            view.IsAnnouncing = false;
            TestFight.Wait(battle, 0.1f);
            Assert.AreEqual(Element.Water, view.Opened);
        }

        [Test]
        public void AnnounceElement_TwoAtOnce_NamesBoth()
        {
            FloorSettings floor = FloorTests.MakeFloor(new SpawnGroup { points = new[] { new Vector2(5f, 4f) }, skeletons = 1 });
            floor.OpenElements = 1;
            FloorEncounter first = floor.Encounters[0];
            floor.Encounters = new[] { first, new FloorEncounter { zone = new Rect(-9f, -5f, 8f, 10f), groups = first.groups } };
            Battle battle = TestFight.Create(floor, new[] { 0 }, new HeroProgress(1, 0, true));
            var view = new FakeView();
            using var presenter = new BattleHudPresenter(battle, view, 0);
            TestFight.Wait(battle, 0.5f);
            battle.Mages[0].Place(new Vector2(5f, 0f));
            TestFight.Wait(battle, 0.5f);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);

            CollectionAssert.AreEqual(new[] { Element.Water, Element.Storm }, view.AllOpened);
        }

        private sealed class FakeView : IBattleHudView
        {
            public event Action RestartRequested { add { } remove { } }

            public bool IsAnnouncing { get; set; }
            public int Renders { get; private set; }
            public int Announcements { get; private set; }
            public ComboViewModel LastCombo { get; private set; }
            public SpellKind LastFound { get; private set; }
            public int FoundCount { get; private set; }

            public void Render(in BattleHudViewModel viewModel) => Renders++;

            public void Announce(in ComboViewModel combo)
            {
                Announcements++;
                LastCombo = combo;
            }

            public void AnnounceTeamUp(SpellKind spell)
            {
            }

            public Element? Opened { get; private set; }

            public List<Element> AllOpened { get; } = new List<Element>();

            public void AnnounceElement(Element opened)
            {
                Opened = opened;
                AllOpened.Add(opened);
            }

            public void AnnounceFound(SpellKind secret, int foundCount)
            {
                LastFound = secret;
                FoundCount = foundCount;
            }

            public void ShowResults(bool isWon, in ResultsViewModel results)
            {
            }
        }
    }
}
