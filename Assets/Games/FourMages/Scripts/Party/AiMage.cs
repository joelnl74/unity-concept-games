using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Plays one mage for the computer. It fills in the same command as a player and presses one key at a
    /// time at human speed, so a real player can take its place later.
    /// </summary>
    public sealed class AiMage
    {
        private readonly AiMageSettings settings;
        private readonly Mage self;
        private readonly AiMageSteering steering;
        private readonly AiMageTargeting targeting;
        private readonly System.Random random;
        private EnemyId target;
        private Element nextRune;
        private Vector2 aimError;
        private int runesToType;
        private bool isPlanning = true;
        private bool isFinishing;
        private readonly WarriorHelp help;
        private readonly AiWarrior warrior;
        private readonly AiReaction reaction;
        private Mage helped;
        private float waitSeconds;

        public AiMage(in AiMageSettings settings, Mage self, Element favourite, WarriorHelp help, int seed)
        {
            this.help = help;
            this.settings = settings;
            this.self = self;
            Favourite = favourite;
            steering = new AiMageSteering(settings, self);
            targeting = new AiMageTargeting(settings, self);
            reaction = new AiReaction(settings, self);
            random = new System.Random(seed);
            waitSeconds = Between(0.3f, 1.5f);
            warrior = self.Warrior != null ? new AiWarrior(settings, self, random) : null;
        }

        /// <summary>The element it opens with. It can change from wave to wave.</summary>
        public Element Favourite { get; set; }

        public MageCommand Think(Battle battle, float deltaSeconds)
        {
            var command = new MageCommand { AimPoint = self.AimPoint, Attuned = Favourite };
            if (self.IsDown)
            {
                isPlanning = true;
                return command;
            }
            command.Move = steering.Steer(battle, deltaSeconds);
            command.Dodge = steering.WantsToDodge;
            if (warrior != null)
            {
                return warrior.Think(battle, command, deltaSeconds);
            }
            if (battle.TeamUp.WantsHelp(self, Favourite, out Element missing))
            {
                JoinTeamUp(battle, missing, ref command, deltaSeconds);
                return command;
            }
            Enemy[] enemies = battle.Crowd.Enemies;
            if (!isPlanning && helped != null)
            {
                command.AimPoint = help.AimPast(self, helped);
            }
            else if (!isPlanning && reaction.IsPlanned)
            {
                command.AimPoint = reaction.Place;
            }
            else if (!isPlanning && target.IsAlive(enemies))
            {
                command.AimPoint = enemies[target.Index].Position + aimError;
            }
            waitSeconds -= deltaSeconds;
            if (waitSeconds > 0f)
            {
                return command;
            }
            if (isPlanning)
            {
                Plan(battle);
            }
            else if (runesToType > 0)
            {
                command.Rune = nextRune;
                runesToType--;
                waitSeconds = TypingTime();
            }
            else
            {
                Cast(battle, ref command);
            }
            return command;
        }

        /// <summary>The last typed element counts, so there is one key to press before the cast.</summary>
        private void JoinTeamUp(Battle battle, Element missing, ref MageCommand command, float deltaSeconds)
        {
            isPlanning = true;
            helped = null;
            command.AimPoint = battle.TeamUp.Place;
            waitSeconds -= deltaSeconds;
            if (waitSeconds > 0f || command.Dodge)
            {
                return;
            }
            if (self.RuneCount == 0 || self.RuneAt(self.RuneCount - 1) != missing)
            {
                command.Rune = missing;
                waitSeconds = TypingTime();
                return;
            }
            command.CastForward = self.CanCast;
        }

        private void Plan(Battle battle)
        {
            if (help.TryPromise(battle, self, out helped))
            {
                PlanHelp();
                return;
            }
            if (reaction.TryPlan(battle, Favourite))
            {
                PlanHelp();
                return;
            }
            isFinishing = targeting.TryFindMarkToFinish(battle, Favourite, out target, out nextRune);
            int crowd = 1;
            if (!isFinishing)
            {
                nextRune = targeting.PickOpener(battle, Favourite);
                if (!targeting.TryFindCrowd(battle, nextRune, FewestRunes(nextRune), out target, out crowd))
                {
                    waitSeconds = 0.25f;
                    return;
                }
            }
            bool isClean = self.HasTypedOnly(nextRune);
            // Something else is still typed: three of the same push all of it out
            int fewest = FewestRunes(nextRune);
            int wanted = isFinishing || crowd < settings.BigSpellCrowd ? 1 : crowd < settings.HugeSpellCrowd ? 2 : 3;
            wanted = Mathf.Max(wanted, fewest);
            while (!isFinishing && wanted > fewest && WouldSteal(battle, wanted))
            {
                wanted--;
            }
            runesToType = isClean ? wanted - self.RuneCount : RecipeRules.LongestRecipe;
            aimError = new Vector2(Between(-1f, 1f), Between(-1f, 1f)) * settings.AimError;
            isPlanning = false;
            waitSeconds = TypingTime();
        }

        /// <summary>A doubled spell of its own element, or three of them when something else is still typed.</summary>
        private void PlanHelp()
        {
            nextRune = Favourite;
            isFinishing = false;
            runesToType = self.HasTypedOnly(nextRune) ? Mathf.Max(0, settings.HelpRunes - self.RuneCount) : RecipeRules.LongestRecipe;
            isPlanning = false;
            waitSeconds = TypingTime();
        }

        /// <summary>A larger spell of the same element can reach a mark that the smaller one leaves alone.</summary>
        private bool WouldSteal(Battle battle, int runes)
        {
            Vector2 place = battle.Crowd.Enemies[target.Index].Position;
            return targeting.WouldStealCombo(battle, target, place, targeting.RadiusOf(battle, nextRune, runes), nextRune);
        }

        private void Cast(Battle battle, ref MageCommand command)
        {
            if (command.Dodge || !self.CanCast)
            {
                return;
            }
            isPlanning = true;
            if (helped != null || reaction.IsPlanned)
            {
                helped = null;
                reaction.Finish();
                command.CastForward = true;
                waitSeconds = Between(settings.RestSecondsMin, settings.RestSecondsMax);
                return;
            }
            if (!target.IsAlive(battle.Crowd.Enemies) || !self.TryGetSpell(out SpellRecipe recipe))
            {
                return;
            }
            float radius = battle.RadiusOf(recipe);
            if (!isFinishing && targeting.WouldStealCombo(battle, target, command.AimPoint, radius, nextRune))
            {
                waitSeconds = 0.25f;
                return;
            }
            command.CastForward = true;
            waitSeconds = Between(settings.RestSecondsMin, settings.RestSecondsMax);
        }

        /// <summary>What is typed cannot be taken back, so the next spell has at least this many runes.</summary>
        private int FewestRunes(Element element)
        {
            return self.HasTypedOnly(element) ? Mathf.Max(1, self.RuneCount) : RecipeRules.LongestRecipe;
        }

        private float TypingTime() => Between(settings.TypeSecondsMin, settings.TypeSecondsMax);

        private float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
    }
}
