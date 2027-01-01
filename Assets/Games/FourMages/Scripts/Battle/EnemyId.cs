namespace ConceptGames.FourMages
{
    /// <summary>Points at one enemy and notices when that enemy is gone.</summary>
    public readonly struct EnemyId
    {
        private readonly int generation;

        public EnemyId(int index, int generation)
        {
            Index = index;
            this.generation = generation;
        }

        public int Index { get; }

        public bool IsAlive(Enemy[] enemies)
        {
            return generation > 0 && enemies[Index].IsAlive && enemies[Index].Generation == generation;
        }
    }
}
