using Unity.Scripting.LifecycleManagement;

namespace ConceptGames.FourMages
{
    /// <summary>What a lobby hands over to the dungeon: who plays, where the steps come from and how it all begins.</summary>
    public sealed partial class PartyRun
    {
        /// <summary>The run that the next dungeon scene plays. Null: one player, alone.</summary>
        [AutoStaticsCleanup]
        public static PartyRun Next { get; set; }

        public PartyRun(int seed, int ownSlot, string[] names, HeroClass[] heroes, IBattleSteps steps)
        {
            Seed = seed;
            OwnSlot = ownSlot;
            Names = names;
            Heroes = heroes;
            Steps = steps;
        }

        public int Seed { get; }
        public int OwnSlot { get; }

        /// <summary>One per slot. Null for a character that the computer plays.</summary>
        public string[] Names { get; }

        /// <summary>One per slot, the same on every computer and for the whole run.</summary>
        public HeroClass[] Heroes { get; }
        public IBattleSteps Steps { get; set; }

        /// <summary>The fight is over and a player wants to go on.</summary>
        public event System.Action Finished;

        /// <summary>Somebody came or left during the run.</summary>
        public event System.Action NamesChanged;

        public void Finish() => Finished?.Invoke();

        public void Rename(int slot, string name)
        {
            Names[slot] = name;
            NamesChanged?.Invoke();
        }
    }
}
