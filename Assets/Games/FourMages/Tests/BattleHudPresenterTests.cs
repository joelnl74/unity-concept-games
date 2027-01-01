using System;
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

            Assert.AreEqual(1, view.Announcements);
            Assert.AreEqual(SpellKind.ChainLightning, view.LastCombo.Spell);
            Assert.AreEqual(2, view.LastCombo.SetterSlot);
            Assert.AreEqual(0, view.LastCombo.FinisherSlot);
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

        private sealed class FakeView : IBattleHudView
        {
            public event Action RestartRequested { add { } remove { } }

            public int Renders { get; private set; }
            public int Announcements { get; private set; }
            public ComboViewModel LastCombo { get; private set; }

            public void Render(in BattleHudViewModel viewModel) => Renders++;

            public void Announce(in ComboViewModel combo)
            {
                Announcements++;
                LastCombo = combo;
            }

            public void AnnounceTeamUp(SpellKind spell)
            {
            }

            public void ShowResults(bool isWon, in ResultsViewModel results)
            {
            }
        }
    }
}
