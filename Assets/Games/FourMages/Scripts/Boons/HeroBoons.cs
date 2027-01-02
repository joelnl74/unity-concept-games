namespace ConceptGames.FourMages
{
    /// <summary>The upgrades that one hero carries in this run, as far as they are not simply better numbers of that hero.</summary>
    public sealed class HeroBoons
    {
        /// <summary>How much harder the combos hit that this hero finishes with a friend. 1 without an upgrade.</summary>
        public float PartyPower { get; private set; } = 1f;

        /// <summary>The same for how far they reach.</summary>
        public float PartySize { get; private set; } = 1f;

        /// <summary>How fast a fallen friend gets up beside this hero. 1 without an upgrade.</summary>
        public float HelpSpeed { get; private set; } = 1f;

        /// <summary>Small spells fire several times. A share of 0: not taken.</summary>
        public BoonSettings Rapid { get; private set; }

        /// <summary>Stronger beside a friend, weaker alone. A share of 0: not taken.</summary>
        public BoonSettings Close { get; private set; }

        /// <summary>One for each element. A share of 0: not taken.</summary>
        public BoonSettings Steps { get; private set; }
        public BoonSettings Steam { get; private set; }
        public BoonSettings Spark { get; private set; }
        public BoonSettings Stone { get; private set; }

        public void Add(in BoonSettings boon)
        {
            switch (boon.kind)
            {
                case BoonKind.PartyPower:
                    PartyPower *= 1f + boon.share;
                    break;
                case BoonKind.PartySize:
                    PartySize *= 1f + boon.share;
                    break;
                case BoonKind.ReviveTime:
                    HelpSpeed /= 1f - boon.share;
                    break;
                case BoonKind.RapidFire:
                    Rapid = boon;
                    break;
                case BoonKind.CloseFriends:
                    Close = boon;
                    break;
                case BoonKind.BurningSteps:
                    Steps = boon;
                    break;
                case BoonKind.KindSteam:
                    Steam = boon;
                    break;
                case BoonKind.LastSpark:
                    Spark = boon;
                    break;
                case BoonKind.GatheringStone:
                    Stone = boon;
                    break;
            }
        }
    }
}
