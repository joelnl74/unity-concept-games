using System.Collections.Generic;
using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Keeps the fires burning and the dust drifting around the camera. Spells blow through the fires. It carries
    /// no information of its own.
    /// </summary>
    public sealed class RoomLifeView : MonoBehaviour
    {
        [SerializeField, Tooltip("Slow particles, apart from those of the fight.")]
        private ParticleStage particles;
        [SerializeField] private Transform eye;
        [SerializeField, Tooltip("Half the width and height around the camera in which things live, metres.")]
        private Vector2 livingHalfSize = new Vector2(26f, 17f);
        [SerializeField, Min(0f), Tooltip("How far fires feel a spell, as a multiple of its size.")]
        private float gustReach = 2.5f;

        private LevelView level;

        public void Init(LevelView levelView) => level = levelView;

        /// <summary>Called after every step of the fight.</summary>
        public void Play(IReadOnlyList<BattleEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent happened = events[i];
                if (happened.Kind == BattleEventKind.Burst || happened.Kind == BattleEventKind.ThreatLanded)
                {
                    Blow(happened.To, happened.Radius * gustReach);
                }
            }
        }

        public void Show(float deltaSeconds)
        {
            foreach (FlameView flame in level.Current.Flames)
            {
                if (IsNear(flame.Place))
                {
                    flame.Tick(deltaSeconds);
                    FlameConfig fire = flame.Config;
                    particles.Emit(
                        fire.Embers, flame.Place + Vector2.up * fire.EmberHeight, fire.Width, fire.EmbersPerSecond * deltaSeconds);
                    particles.Emit(
                        fire.Smoke, flame.Place + Vector2.up * fire.SmokeHeight, fire.Width, fire.SmokeTint,
                        fire.SmokePerSecond * deltaSeconds);
                }
            }
            foreach (DriftSpot spot in level.Current.Drifts)
            {
                if (IsNear(spot.Place))
                {
                    DriftConfig drift = spot.Config;
                    particles.Emit(drift.Puff, spot.Place, drift.Radius, drift.Tint, drift.PerSecond * deltaSeconds);
                }
            }
        }

        private void Blow(Vector2 from, float reach)
        {
            foreach (FlameView flame in level.Current.Flames)
            {
                float share = reach > 0f ? 1f - Vector2.Distance(flame.Place, from) / reach : 0f;
                if (share > 0f)
                {
                    flame.Duck(share);
                    particles.Emit(flame.Config.Embers, flame.Place, flame.Config.Width, flame.Config.GustEmbers * share);
                }
            }
        }

        private bool IsNear(Vector2 place)
        {
            Vector2 away = place - (Vector2)eye.position;
            return Mathf.Abs(away.x) < livingHalfSize.x && Mathf.Abs(away.y) < livingHalfSize.y;
        }
    }
}
