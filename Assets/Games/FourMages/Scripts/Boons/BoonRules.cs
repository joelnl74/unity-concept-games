namespace ConceptGames.FourMages
{
    /// <summary>What an upgrade does to the numbers.</summary>
    public static class BoonRules
    {
        public static MageSettings Improve(MageSettings mage, in BoonSettings boon)
        {
            switch (boon.kind)
            {
                case BoonKind.WalkingSpeed:
                    mage.Speed *= 1f + boon.share;
                    break;
                case BoonKind.CastingSpeed:
                    mage.CastSeconds *= 1f - boon.share;
                    break;
                case BoonKind.Health:
                    mage.Health *= 1f + boon.share;
                    break;
                case BoonKind.DodgeWait:
                    mage.DodgeWaitSeconds *= 1f - boon.share;
                    break;
                case BoonKind.ReviveTime:
                    mage.ReviveSeconds *= 1f - boon.share;
                    break;
            }
            return mage;
        }

        public static ComboSettings Improve(ComboSettings combo, in BoonSettings boon)
        {
            switch (boon.kind)
            {
                case BoonKind.PartyPower:
                    combo.PartyPower *= 1f + boon.share;
                    break;
                case BoonKind.PartySize:
                    combo.PartySizeShare *= 1f + boon.share;
                    break;
            }
            return combo;
        }
    }
}
