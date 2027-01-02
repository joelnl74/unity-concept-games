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
            FloorSettings[] floors = null,
            HeroSettings[] party = null,
            in WarriorSettings warrior = default,
            in TalentSettings talents = default)
        {
            Talents = talents;
            Mage = mage;
            Enemy = enemy;
            Combo = combo;
            Swarm = swarm;
            Spells = spells;
            Floors = floors ?? new FloorSettings[0];
            Party = party ?? FourMagesOf(mage);
            Warrior = warrior;
        }

        public MageSettings Mage { get; }

        /// <summary>One per place.</summary>
        public HeroSettings[] Party { get; }

        /// <summary>Only used when somebody is a warrior.</summary>
        public WarriorSettings Warrior { get; }
        public TalentSettings Talents { get; }
        public EnemySettings Enemy { get; }
        public ComboSettings Combo { get; }
        public SwarmSettings Swarm { get; }

        /// <summary>At the index of the spell's kind.</summary>
        public SpellSettings[] Spells { get; }

        /// <summary>From the top down, one per room of the swarm. Empty when the fight goes from room to room.</summary>
        public FloorSettings[] Floors { get; }

        private static HeroSettings[] FourMagesOf(in MageSettings mage)
        {
            var party = new HeroSettings[Battle.PartySize];
            for (int i = 0; i < party.Length; i++)
            {
                party[i] = new HeroSettings(HeroClass.Mage, mage);
            }
            return party;
        }
    }
}
