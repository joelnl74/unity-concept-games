using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>Which panels are on the screen together, with the real UXML.</summary>
    public sealed class BattleHudViewTests
    {
        private const string Folder = "Assets/Games/FourMages/";

        private VisualElement root;
        private BattleHudView view;

        [SetUp]
        public void SetUp()
        {
            root = Load<VisualTreeAsset>("UI/BattleHud.uxml").CloneTree();
            view = new BattleHudView(
                root, Load<HudTexts>("Config/NorthWalkTexts.asset"), Load<WarriorTexts>("Config/WarriorTexts.asset"),
                Load<SpellBook>("Config/SpellBook.asset"), Load<LookConfig>("Config/LookConfig.asset"), new HeroClass[Battle.PartySize], 0, true,
                new FoundSpells(false));
        }

        [TearDown]
        public void TearDown() => view.Dispose();

        [Test]
        public void ShowResults_AfterTheFight_TakesThePanelsOfTheFightAway()
        {
            Assert.IsFalse(Hud.ClassListContains("hud--over"));
            view.ShowResults(true, new ResultsViewModel(TestFight.Create().Score, 60, 0));
            Assert.IsTrue(Hud.ClassListContains("hud--over"));
        }

        [Test]
        public void CoverWithPage_OpenedAndClosed_BringsThePanelsBack()
        {
            view.CoverWithPage(true);
            Assert.IsTrue(Hud.ClassListContains("hud--page"));
            view.CoverWithPage(false);
            Assert.IsFalse(Hud.ClassListContains("hud--page"));
        }

        [Test]
        public void Render_WhileLearningTheKeys_FramesTheTitleInTheMiddle()
        {
            view.Render(BattleHudViewModelMapper.Map(TestFight.Create(), 0));
            VisualElement top = root.Q("top");
            Assert.IsTrue(top.ClassListContains("top--middle"));
            Assert.IsFalse(top.ClassListContains("top--side"));
        }

        [Test]
        public void Render_WhenTheGatesWaitForYou_SaysSoInTheMiddle()
        {
            Battle battle = DoorTests.CreateFight(0, 1);
            DoorTests.PlaceEverybody(battle, new UnityEngine.Vector2(4f, -4f));
            battle.Mages[0].Place(new UnityEngine.Vector2(-5f, -4f));
            TestFight.Wait(battle, 0.1f);
            view.Render(BattleHudViewModelMapper.Map(battle, 0));
            Assert.AreEqual("The gates are closing", root.Q<Label>("title").text);
            StringAssert.StartsWith("1 of 2 inside", root.Q<Label>("subtitle").text);
            Assert.IsTrue(root.Q("top").ClassListContains("top--middle"));
            Assert.IsTrue(root.Q("top").ClassListContains("top--under-boss"), "The health of the boss is in that place");
            view.Render(BattleHudViewModelMapper.Map(battle, 1));
            Assert.IsFalse(root.Q("top").ClassListContains("top--under-boss"));
            Assert.IsFalse(root.Q("top").ClassListContains("top--middle"), "Who is inside keeps the boss in view");
        }

        [Test]
        public void Render_WithTheGatesShut_SaysSoUntilTheBossFalls()
        {
            Battle battle = DoorTests.CreateFight(0);
            DoorTests.PlaceEverybody(battle, new UnityEngine.Vector2(4f, -4f));
            TestFight.Wait(battle, 0.1f);
            view.Render(BattleHudViewModelMapper.Map(battle, 0));
            Assert.AreEqual("The gates are shut", root.Q<Label>("title").text);
            battle.Crowd.BeatAll();
            TestFight.Wait(battle, 0.1f);
            view.Render(BattleHudViewModelMapper.Map(battle, 0));
            Assert.AreNotEqual("The gates are shut", root.Q<Label>("title").text);
        }

        private VisualElement Hud => root.Q("hud");

        private static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(Folder + path);
    }
}
