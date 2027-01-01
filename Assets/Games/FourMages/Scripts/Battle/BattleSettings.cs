namespace ConceptGames.FourMages
{
    /// <summary>Everything a fight needs to know before it starts.</summary>
    public sealed class BattleSettings
    {
        public BattleSettings(
            in MageSettings mage,
            in EnemySettings enemy,
            in ComboSettings combo,
            in SwarmSettings swarm,
            SpellSettings[] spells,
            FloorSettings floor = null)
        {
            Mage = mage;
            Enemy = enemy;
            Combo = combo;
            Swarm = swarm;
            Spells = spells;
            Floor = floor;
        }

        public MageSettings Mage { get; }
        public EnemySettings Enemy { get; }
        public ComboSettings Combo { get; }
        public SwarmSettings Swarm { get; }

        /// <summary>At the index of the spell's kind.</summary>
        public SpellSettings[] Spells { get; }

        /// <summary>Null when the fight goes from room to room.</summary>
        public FloorSettings Floor { get; }
    }
}
