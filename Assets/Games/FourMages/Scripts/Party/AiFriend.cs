using System;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Plays one hero for the computer. It fills in the same command as a player, so a player can take its place at
    /// any moment. Walking, dodging and helping a fallen friend are the same for every class, the rest is up to the
    /// mind of the class.
    /// </summary>
    public sealed class AiFriend
    {
        private readonly Mage self;
        private readonly AiMageSteering steering;

        // One field per class and not one for all of them: a saved fight has to know the real type of everything in it
        private readonly AiMage mage;
        private readonly AiWarrior warrior;

        public AiFriend(in AiMageSettings settings, Mage self, Element favourite, WarriorHelp help, int seed)
        {
            this.self = self;
            Favourite = favourite;
            steering = new AiMageSteering(settings, self);
            var random = new System.Random(seed);
            switch (self.Class)
            {
                case HeroClass.Mage:
                    mage = new AiMage(settings, self, help, random);
                    break;
                case HeroClass.Warrior:
                    warrior = new AiWarrior(settings, self, steering, random);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(self), self.Class, "The computer cannot play this class yet.");
            }
        }

        /// <summary>The element a mage opens with. It can change from wave to wave. Means nothing to a warrior.</summary>
        public Element Favourite { get; set; }

        private IFriendMind Mind => warrior ?? (IFriendMind)mage;

        public MageCommand Think(Battle battle, float deltaSeconds)
        {
            var command = new MageCommand { AimPoint = self.AimPoint, Attuned = mage != null ? Favourite : (Element?)null };
            if (self.IsDown)
            {
                Mind.Forget();
                return command;
            }
            command.Move = steering.Steer(battle, deltaSeconds);
            command.Dodge = steering.WantsToDodge;
            return Mind.Think(battle, command, deltaSeconds);
        }
    }
}
