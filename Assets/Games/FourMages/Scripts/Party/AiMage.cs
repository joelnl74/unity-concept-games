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
        private readonly Element favourite;
        private readonly AiMageSteering steering;
        private readonly AiMageTargeting targeting;
        private readonly System.Random random;
        private EnemyId target;
        private Element nextRune;
        private Vector2 aimError;
        private int runesToType;
        private bool isPlanning = true;
        private bool isFinishing;
        private float waitSeconds;

        public AiMage(in AiMageSettings settings, Mage self, Element favourite, int seed)
        {
            this.settings = settings;
            this.self = self;
            this.favourite = favourite;
            steering = new AiMageSteering(settings, self);
            targeting = new AiMageTargeting(settings, self, favourite);
            random = new System.Random(seed);
            waitSeconds = Between(0.3f, 1.5f);
        }

        public MageCommand Think(Battle battle, float deltaSeconds)
        {
            var command = new MageCommand { AimPoint = self.AimPoint };
            if (self.IsDown)
            {
                isPlanning = true;
                return command;
            }
            command.Move = steering.Steer(battle);
            command.Dodge = steering.WantsToDodge;
            Enemy[] enemies = battle.Crowd.Enemies;
            if (!isPlanning && target.IsAlive(enemies))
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

        private void Plan(Battle battle)
        {
            nextRune = favourite;
            isFinishing = targeting.TryFindMarkToFinish(battle, out target, out Element finisher);
            int crowd = 1;
            if (isFinishing)
            {
                nextRune = finisher;
            }
            else if (!targeting.TryFindCrowd(battle, out target, out crowd))
            {
                waitSeconds = 0.25f;
                return;
            }
            int wanted = !isFinishing && crowd >= settings.BigSpellCrowd ? 2 : 1;
            runesToType = Mathf.Max(0, wanted - self.RuneCount);
            if (isFinishing && self.RuneCount > 0 && self.FirstRune != finisher)
            {
                // Typing it twice pushes the old element out
                runesToType = 2;
            }
            aimError = new Vector2(Between(-1f, 1f), Between(-1f, 1f)) * settings.AimError;
            isPlanning = false;
            waitSeconds = TypingTime();
        }

        private void Cast(Battle battle, ref MageCommand command)
        {
            isPlanning = true;
            if (!target.IsAlive(battle.Crowd.Enemies) || !self.TryGetSpell(out SpellKind spell))
            {
                return;
            }
            float radius = battle.SettingsOf(spell).Radius;
            if (!isFinishing && targeting.WouldStealCombo(battle, command.AimPoint, radius))
            {
                waitSeconds = 0.25f;
                return;
            }
            command.CastForward = true;
            waitSeconds = Between(settings.RestSecondsMin, settings.RestSecondsMax);
        }

        private float TypingTime() => Between(settings.TypeSecondsMin, settings.TypeSecondsMax);

        private float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
    }
}
