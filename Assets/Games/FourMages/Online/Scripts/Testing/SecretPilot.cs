namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// Takes over the keys of the pilot now and then, so that a test online also has every secret spell in it: all
    /// that are typed, ahead and around, and after each of them something to change on the floor.
    /// </summary>
    public sealed class SecretPilot
    {
        private const float RestSeconds = 0.8f;
        private const float KeySeconds = 0.14f;
        private const float Reach = 10f;

        // White fog with storm in it, with fire in it, magma with water on it, mud with fire and then earth on it, and a
        // thundercloud with earth under it
        private static readonly string[] OnTheFloor = { "101", "222", "101", "000", "003", "111", "113", "000", "333", "210", "333" };

        private readonly Mage self;
        private float waitSeconds = RestSeconds;
        private string typed;
        private int next;
        private int round;
        private bool isAround;

        public SecretPilot(Mage self)
        {
            this.self = self;
        }

        /// <summary>Changes only what is typed and cast. Where the mage goes stays with the pilot.</summary>
        public void Think(Battle battle, float stepSeconds, ref MageCommand command)
        {
            int nearest = battle.Crowd.FindNearest(self.Position, Reach);
            if (battle.Phase != BattlePhase.Fighting || battle.TeamUp.IsOpen || nearest < 0 || self.IsDown)
            {
                typed = null;
                return;
            }
            waitSeconds -= stepSeconds;
            if (typed == null)
            {
                if (waitSeconds > 0f)
                {
                    return;
                }
                int inList = round % (HiddenRecipes.Count + OnTheFloor.Length);
                typed = inList < HiddenRecipes.Count ? TypedSpell(inList) : OnTheFloor[inList - HiddenRecipes.Count];
                isAround = inList < HiddenRecipes.Count && round / (HiddenRecipes.Count + OnTheFloor.Length) % 2 == 1;
                next = 0;
            }
            command.Rune = null;
            command.CastForward = false;
            command.CastAround = false;
            command.AimPoint = battle.Crowd.Enemies[nearest].Position;
            if (waitSeconds > 0f)
            {
                return;
            }
            if (next < typed.Length)
            {
                command.Rune = (Element)(typed[next++] - '0');
                waitSeconds = KeySeconds;
            }
            else if (self.CanCast && !command.Dodge)
            {
                command.CastForward = !isAround;
                command.CastAround = isAround;
                typed = null;
                round++;
                waitSeconds = RestSeconds;
            }
        }

        private static string TypedSpell(int index)
        {
            SpellKind spell = SpellKind.Pressure + index;
            return $"{(int)HiddenRecipes.OutsideOf(spell)}{(int)HiddenRecipes.InsideOf(spell)}{(int)HiddenRecipes.OutsideOf(spell)}";
        }
    }
}
