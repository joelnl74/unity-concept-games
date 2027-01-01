using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>Where an AI mage walks: to a fallen friend, else near the player and away from skeletons.</summary>
    public sealed class AiMageSteering
    {
        private const float CloseEnough = 1f;
        private const float DodgeReach = 1.4f;
        private const float FleeWeight = 2.5f;

        private readonly AiMageSettings settings;
        private readonly Mage self;

        public AiMageSteering(in AiMageSettings settings, Mage self)
        {
            this.settings = settings;
            this.self = self;
        }

        public bool WantsToDodge { get; private set; }

        public Vector2 Steer(Battle battle)
        {
            Vector2 away = Flee(battle, out int crowd);
            WantsToDodge = crowd >= settings.DodgeCrowd && self.CanDodge;
            Mage fallen = FindFallenToHelp(battle);
            if (fallen != null)
            {
                Vector2 toFallen = fallen.Position - self.Position;
                WantsToDodge &= toFallen.magnitude > CloseEnough;
                return toFallen.magnitude > CloseEnough ? toFallen.normalized : Vector2.zero;
            }
            return Vector2.ClampMagnitude(away * FleeWeight + FollowParty(battle), 1f);
        }

        /// <summary>Only the closest standing AI mage goes, so the others keep fighting.</summary>
        private Mage FindFallenToHelp(Battle battle)
        {
            Mage chosen = null;
            foreach (Mage fallen in battle.Mages)
            {
                if (fallen.IsDown && IsClosestHelper(battle, fallen) && (chosen == null || fallen.IsHuman))
                {
                    chosen = fallen;
                }
            }
            return chosen;
        }

        private bool IsClosestHelper(Battle battle, Mage fallen)
        {
            float own = (self.Position - fallen.Position).sqrMagnitude;
            foreach (Mage mage in battle.Mages)
            {
                bool canHelp = mage != self && !mage.IsDown && !mage.IsHuman;
                if (canHelp && (mage.Position - fallen.Position).sqrMagnitude < own)
                {
                    return false;
                }
            }
            return true;
        }

        private Vector2 FollowParty(Battle battle)
        {
            Mage leader = FindLeader(battle);
            if (leader == null)
            {
                return -self.Position * 0.1f;
            }
            float angle = (self.Slot - leader.Slot) * Mathf.PI * 0.5f;
            var place = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * settings.FormationDistance;
            Vector2 toPlace = leader.Position + place - self.Position;
            return toPlace.magnitude > CloseEnough ? toPlace * 0.5f : Vector2.zero;
        }

        private static Mage FindLeader(Battle battle)
        {
            foreach (Mage mage in battle.Mages)
            {
                if (mage.IsHuman && !mage.IsDown)
                {
                    return mage;
                }
            }
            return null;
        }

        private Vector2 Flee(Battle battle, out int crowd)
        {
            Vector2 away = Vector2.zero;
            crowd = 0;
            foreach (Enemy enemy in battle.Crowd.Enemies)
            {
                if (!enemy.IsAlive || enemy.IsDummy)
                {
                    continue;
                }
                Vector2 fromEnemy = self.Position - enemy.Position;
                float distance = fromEnemy.magnitude;
                if (distance >= settings.FleeDistance)
                {
                    continue;
                }
                crowd += distance < DodgeReach ? 1 : 0;
                away += fromEnemy / Mathf.Max(distance, 0.1f) * (1f - distance / settings.FleeDistance);
            }
            return away;
        }
    }
}
