using UnityEngine;

namespace ConceptGames.FourMages.Tests
{
    /// <summary>
    /// A stand-in for a person who understands the combo: keeps away from the skeletons, looks for a friend's
    /// mark and finishes it with Storm, or with Fire when Storm would not work.
    /// </summary>
    internal sealed class ScriptedPlayer
    {
        private const float KeySeconds = 0.35f;
        private const float RestSeconds = 0.45f;
        private const float CastRange = 11f;

        private readonly AiMageSteering steering;
        private readonly Mage self;
        private readonly bool usesCombos;
        private readonly int exitChoice;
        private float waitSeconds;
        private bool hasTyped;

        /// <param name="exitChoice">Which exit it takes when there is a choice.</param>
        public ScriptedPlayer(in AiMageSettings settings, Mage self, bool usesCombos, int exitChoice)
        {
            steering = new AiMageSteering(settings, self);
            this.self = self;
            this.usesCombos = usesCombos;
            this.exitChoice = exitChoice;
        }

        public MageCommand Think(Battle battle, float deltaSeconds)
        {
            var command = new MageCommand { AimPoint = self.AimPoint, Move = steering.Steer(battle, deltaSeconds) };
            command.Dodge = steering.WantsToDodge;
            if (battle.Phase == BattlePhase.Leaving)
            {
                RoomExit[] exits = battle.Room.exits;
                Vector2 exit = exits[exitChoice % exits.Length].place;
                command.Move = battle.Arena.WalkAround(self.Position, (exit - self.Position).normalized, 0.5f);
                return command;
            }
            waitSeconds -= deltaSeconds;
            int target = FindTarget(battle);
            if (target < 0 || self.IsDown)
            {
                return command;
            }
            ref readonly Enemy enemy = ref battle.Crowd.Enemies[target];
            command.AimPoint = enemy.Position;
            if (waitSeconds > 0f)
            {
                return command;
            }
            bool isStormMark = enemy.Mark.IsActive && enemy.Mark.Element == Element.Storm;
            command.Rune = hasTyped ? (Element?)null : isStormMark ? Element.Fire : Element.Storm;
            command.CastForward = hasTyped;
            waitSeconds = hasTyped ? RestSeconds : KeySeconds;
            hasTyped = !hasTyped;
            return command;
        }

        private int FindTarget(Battle battle)
        {
            int found = -1;
            float best = float.MaxValue;
            Enemy[] enemies = battle.Crowd.Enemies;
            for (int i = 0; i < enemies.Length; i++)
            {
                float distance = (enemies[i].Position - self.Position).magnitude;
                if (!enemies[i].IsAlive || distance > CastRange || !battle.Arena.CanSee(self.Position, enemies[i].Position))
                {
                    continue;
                }
                bool isFriendsMark = enemies[i].Mark.IsActive && enemies[i].Mark.OwnerSlot != self.Slot;
                float value = distance + (usesCombos && !isFriendsMark ? 100f : 0f);
                if (value < best)
                {
                    best = value;
                    found = i;
                }
            }
            return found;
        }
    }
}
