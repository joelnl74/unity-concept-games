namespace ConceptGames.FourMages.Online
{
    /// <summary>
    /// A stand-in for a person in tests: fights like a friend of the computer, walks to the stair, and takes the first upgrade.
    /// Everything goes through the same commands as those of a person.
    /// </summary>
    public sealed class AutoPilot
    {
        private const float BodyRadius = 0.4f;

        private readonly int slot;
        private readonly int seed;
        private readonly AiMageSettings settings;
        private readonly FloorSettings[] floors;
        private AiFriend brain;
        private SecretPilot secrets;
        private PathField way;
        private int floor = -1;
        private bool isChoosing;

        public AutoPilot(int slot, int seed, AiMageSettings settings, FloorSettings[] floors)
        {
            this.slot = slot;
            this.seed = seed;
            this.settings = settings;
            this.floors = floors;
        }

        public MageCommand Think(Battle battle, float stepSeconds)
        {
            Mage self = battle.Mages[slot];
            brain ??= new AiFriend(settings, self, Element.Storm, new WarriorHelp(settings), seed);
            MageCommand command = brain.Think(battle, stepSeconds);
            if (self.Warrior == null)
            {
                secrets ??= new SecretPilot(self);
                secrets.Think(battle, stepSeconds, ref command);
            }
            command.Attuned = null;
            command.TeamUp = battle.Phase == BattlePhase.Fighting && battle.TeamUp.IsFull && !battle.TeamUp.IsOpen;
            if (floor != battle.RoomNumber)
            {
                floor = battle.RoomNumber;
                way = new PathField(floors[floor].Grid, BodyRadius);
                way.Aim(floors[floor].Stair);
            }
            if (battle.Phase == BattlePhase.Exploring)
            {
                command.Move = way.DirectionFrom(self.Position, true);
            }
            BoonOffer offer = battle.Floor.Boons[slot];
            if (offer.IsOpen)
            {
                command.Rune = Element.Fire;
            }
            if (offer.IsOpen && !isChoosing)
            {
                UnityEngine.Debug.Log($"Pilot {slot} takes {offer[0].kind}");
            }
            isChoosing = offer.IsOpen;
            return command;
        }
    }
}
