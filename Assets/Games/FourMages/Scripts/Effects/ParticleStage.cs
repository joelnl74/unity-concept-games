using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// One particle system per kind for the whole courtyard. Nothing is created during a fight: a system that is
    /// full skips new particles.
    /// </summary>
    public sealed class ParticleStage : MonoBehaviour
    {
        [SerializeField, Tooltip("In the order of ParticleKind.")]
        private ParticleSystem[] systems;

        /// <param name="radius">They start somewhere inside this circle.</param>
        public void Emit(in ParticlePuff puff, Vector2 centre, float radius, float countShare = 1f)
        {
            Emit(puff, centre, radius, Color.white, countShare);
        }

        public void Emit(in ParticlePuff puff, Vector2 centre, float radius, Color tint, float countShare = 1f)
        {
            int count = WholeCount(puff.Count * countShare);
            if (count == 0)
            {
                return;
            }
            ParticleSystem system = systems[(int)puff.Kind];
            ParticleSystem.ShapeModule shape = system.shape;
            shape.radius = Mathf.Max(0.01f, radius);
            ParticleSystem.MainModule main = system.main;
            main.startSpeedMultiplier = puff.Speed;
            var place = new ParticleSystem.EmitParams
            {
                position = centre,
                applyShapeToPosition = true,
                startColor = tint
            };
            system.Emit(place, count);
        }

        /// <summary>Half a particle becomes one particle half of the time.</summary>
        private static int WholeCount(float count)
        {
            int whole = (int)count;
            return Random.value < count - whole ? whole + 1 : whole;
        }
    }
}
