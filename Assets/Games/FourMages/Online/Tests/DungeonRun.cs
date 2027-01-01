using UnityEditor;
using UnityEngine;

namespace ConceptGames.FourMages.Online.Tests
{
    /// <summary>The real dungeon with the real numbers, without a scene.</summary>
    internal static class DungeonRun
    {
        public const float Step = 0.02f;
        private const string Folder = "Assets/Games/FourMages/Config/";
        private static readonly string[] Floors = { "NorthWalk", "Ossuary", "DrownedWorks" };

        public static AutoPilot Pilot(int slot, int seed)
        {
            return new AutoPilot(slot, seed, Load<AiMageConfig>("AiMageConfig").ToSettings(),
                System.Array.ConvertAll(Floors, name => Load<FloorConfig>(name).ToSettings()));
        }

        /// <summary>Every call makes its own settings, as on two computers.</summary>
        public static BattleRunner Create(int seed)
        {
            var settings = new BattleSettings(
                Load<MageConfig>("MageConfig").ToSettings(), Load<EnemyConfig>("EnemyConfig").ToSettings(),
                Load<ComboConfig>("ComboConfig").ToSettings(), Load<SwarmConfig>("NorthWalkSwarm").ToSettings(),
                Load<SpellBook>("SpellBook").ToSettings(),
                System.Array.ConvertAll(Floors, name => Load<FloorConfig>(name).ToSettings()));
            return new BattleRunner(settings, Load<AiMageConfig>("AiMageConfig"), seed, Step);
        }

        private static T Load<T>(string name) where T : ScriptableObject
        {
            return AssetDatabase.LoadAssetAtPath<T>($"{Folder}{name}.asset");
        }
    }
}
