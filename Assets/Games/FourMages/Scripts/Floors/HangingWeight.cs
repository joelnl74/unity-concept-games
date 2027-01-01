using System.Collections.Generic;

namespace ConceptGames.FourMages
{
    /// <summary>Hangs, falls when a spell hits its chain, lies there for a while and is pulled up again.</summary>
    public sealed class HangingWeight
    {
        private readonly WeightSettings settings;
        private readonly ThreatField threats;
        private float downSeconds;

        public HangingWeight(in WeightSettings settings, ThreatField threats)
        {
            this.settings = settings;
            this.threats = threats;
        }

        public WeightSettings Settings => settings;
        public bool IsUp => settings.isThere && downSeconds <= 0f;

        /// <summary>0 while it hangs, 1 when it has landed.</summary>
        public float FallShare { get; private set; }

        /// <param name="events">What has happened in this step.</param>
        public void Tick(IReadOnlyList<BattleEvent> events, float deltaSeconds)
        {
            if (!settings.isThere)
            {
                return;
            }
            if (!IsUp)
            {
                downSeconds -= deltaSeconds;
                float fallen = settings.liftSeconds + settings.fallSeconds - downSeconds;
                FallShare = IsUp ? 0f : settings.fallSeconds > 0f && fallen < settings.fallSeconds ? fallen / settings.fallSeconds : 1f;
                return;
            }
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent happened = events[i];
                float reach = happened.Radius + settings.radius;
                if (happened.Kind == BattleEventKind.Burst && (happened.To - settings.place).sqrMagnitude <= reach * reach)
                {
                    Drop();
                    return;
                }
            }
        }

        private void Drop()
        {
            downSeconds = settings.fallSeconds + settings.liftSeconds;
            threats.Add(new Threat
            {
                Shape = ThreatShape.Circle,
                Kind = EnemyKind.Brute,
                Place = settings.place,
                Reach = settings.radius,
                TotalSeconds = settings.fallSeconds,
                Damage = settings.mageDamage,
                EnemyDamage = settings.enemyDamage
            });
        }
    }
}
