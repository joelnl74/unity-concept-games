using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>Which sound belongs to what happens.</summary>
    public sealed class BattleSoundsTests
    {
        private const string ConfigPath = "Assets/Games/FourMages/Config/SoundConfig.asset";

        [Test]
        public void Listen_AfterTypingAnElement_PlaysItOnce()
        {
            Battle battle = TestFight.Create();
            var stage = new FakeStage();
            BattleSounds sounds = Create(battle, stage);
            battle.Mages[0].Type(Element.Storm);
            sounds.Listen();
            sounds.Listen();
            CollectionAssert.AreEqual(new[] { SoundKind.RuneStorm }, stage.Played);
        }

        [Test]
        public void Listen_WhenAFriendTypes_StaysSilent()
        {
            Battle battle = TestFight.Create();
            var stage = new FakeStage();
            BattleSounds sounds = Create(battle, stage);
            battle.Mages[1].Type(Element.Fire);
            sounds.Listen();
            Assert.IsEmpty(stage.Played);
        }

        [Test]
        public void Config_EverySound_HasAClip()
        {
            SoundConfig config = Load();
            Assert.AreEqual(System.Enum.GetValues(typeof(SoundKind)).Length, config.CueCount);
            foreach (SoundKind kind in System.Enum.GetValues(typeof(SoundKind)))
            {
                Assert.IsNotEmpty(config.Of(kind).Clips, kind.ToString());
                CollectionAssert.AllItemsAreNotNull(config.Of(kind).Clips, kind.ToString());
            }
        }

        private static BattleSounds Create(Battle battle, ISoundStage stage) => new BattleSounds(battle, Load(), stage, 0);

        private static SoundConfig Load() => AssetDatabase.LoadAssetAtPath<SoundConfig>(ConfigPath);

        private sealed class FakeStage : ISoundStage
        {
            public List<SoundKind> Played { get; } = new List<SoundKind>();

            public void Play(SoundKind kind, Vector2 place, float share = 1f) => Played.Add(kind);
        }
    }
}
