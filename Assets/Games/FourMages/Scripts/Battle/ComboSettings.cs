namespace ConceptGames.FourMages
{
    /// <summary>The numbers of finishing each other's spells, as the rules use them.</summary>
    public struct ComboSettings
    {
        public float MarkSeconds;
        public float PartyPower;
        public float PartySizeShare;
        public float AlonePower;
        public float SecretPower;
        public float SecretFriendPower;
        public float ChargedPower;
        public float ChargedSizeShare;
        public float PowerPerExtraMark;
        public float LargestMarkBonus;
        public TeamUpSettings TeamUp;
    }
}
