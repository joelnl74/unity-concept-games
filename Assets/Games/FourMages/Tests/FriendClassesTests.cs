using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    public sealed class FriendClassesTests
    {
        private const HeroClass Mage = HeroClass.Mage;
        private const HeroClass Warrior = HeroClass.Warrior;

        private static readonly HeroClass[] Wanted = { Warrior, Mage, Mage, Mage };

        [Test]
        public void Fill_AroundTheFirstPlayers_GivesWhatTheyAreNot()
        {
            CollectionAssert.AreEqual(new[] { Mage, Warrior, Mage, Mage }, Filled(Wanted, Mage));
            CollectionAssert.AreEqual(new[] { Warrior, Mage, Mage, Mage }, Filled(Wanted, Warrior));
            CollectionAssert.AreEqual(new[] { Mage, Mage, Warrior, Mage }, Filled(Wanted, Mage, Mage));
            CollectionAssert.AreEqual(new[] { Mage, Warrior, Mage, Mage }, Filled(Wanted, Mage, Warrior));
            CollectionAssert.AreEqual(new[] { Warrior, Warrior, Mage, Mage }, Filled(Wanted, Warrior, Warrior));
            CollectionAssert.AreEqual(new[] { Mage, Mage, Mage, Warrior }, Filled(Wanted, Mage, Mage, Mage));
            CollectionAssert.AreEqual(new[] { Warrior, Warrior, Warrior, Mage }, Filled(Wanted, Warrior, Warrior, Warrior));
        }

        [Test]
        public void Fill_AFullParty_ChangesNobody()
        {
            CollectionAssert.AreEqual(new[] { Mage, Mage, Mage, Mage }, Filled(Wanted, Mage, Mage, Mage, Mage));
        }

        [Test]
        public void Fill_WithAPlayerInTheLastPlace_LooksAtThemFirst()
        {
            HeroClass[] party = { Mage, Mage, Mage, Warrior };
            FriendClasses.Fill(party, new[] { false, false, false, true }, Wanted);
            CollectionAssert.AreEqual(new[] { Mage, Mage, Mage, Warrior }, party);
        }

        [Test]
        public void Fill_WithAShortList_GoesOnWithItsLastClass()
        {
            CollectionAssert.AreEqual(new[] { Mage, Warrior, Warrior, Warrior }, Filled(new[] { Mage, Warrior }, Mage));
            CollectionAssert.AreEqual(new[] { Warrior, Mage, Mage, Mage }, Filled(Array.Empty<HeroClass>(), Warrior));
        }

        [Test]
        public void PartyConfig_Asset_WantsAWholePartyAndKnowsEveryClass()
        {
            var config = AssetDatabase.LoadAssetAtPath<PartyConfig>("Assets/Games/FourMages/Config/PartyConfig.asset");
            Assert.AreEqual(Battle.PartySize, config.Wanted.Length);
            Assert.DoesNotThrow(() => config.ToSettings((HeroClass[])Enum.GetValues(typeof(HeroClass))));
        }

        [Test]
        public void AiFriend_EveryClass_HasAMindOfItsOwn([Values] HeroClass hero)
        {
            AiMageSettings settings = ScriptableObject.CreateInstance<AiMageConfig>().ToSettings();
            Battle battle = TestFight.CreateWithWarrior(new Vector2(3f, 0f));
            Mage friend = Array.Find(battle.Mages, each => each.Class == hero);
            Assert.IsNotNull(friend, "Add the new class to this party");
            var brain = new AiFriend(settings, friend, default, new WarriorHelp(settings), 1);
            Assert.DoesNotThrow(() => brain.Think(battle, TestFight.Step));
        }

        private static HeroClass[] Filled(HeroClass[] wanted, params HeroClass[] players)
        {
            var party = new HeroClass[Battle.PartySize];
            var isPerson = new bool[Battle.PartySize];
            for (int i = 0; i < players.Length; i++)
            {
                party[i] = players[i];
                isPerson[i] = true;
            }
            FriendClasses.Fill(party, isPerson, wanted);
            return party;
        }
    }
}
