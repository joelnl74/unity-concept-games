using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Senses, temper and walking speed of the townspeople. Several assets can exist, so one person can be nosier than the next.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Townsperson Config", fileName = "TownspersonConfig")]
    public class TownspersonConfig : ScriptableObject
    {
        [Header("Senses")]
        [Tooltip("How far they see, m.")]
        [Min(1f)] public float SightRange = 10f;
        [Tooltip("Degrees to either side of the nose.")]
        [Range(5f, 180f)] public float SightAngle = 60f;
        [Tooltip("Nobody looks higher than this, so the roofs are safe, degrees.")]
        [Range(0f, 90f)] public float LooksUp = 40f;
        [Tooltip("How far a footstep carries, m per m/s. 0.42 gives 2.8 m at a full run.")]
        [Min(0f)] public float StepNoise = 0.42f;
        [Tooltip("How far a running leaf blower is heard, m.")]
        [Min(0f)] public float BlowerNoise = 9f;
        [Tooltip("First noticed nearer than this: startled, m.")]
        [Min(0f)] public float TooClose = 3.3f;

        [Header("Temper, seconds")]
        [Tooltip("Before they film again.")]
        [Min(0f)] public float FilmAgain = 14f;
        [Min(0f)] public float ComplainAgain = 8f;
        [Min(0f)] public float StartleAgain = 2.5f;
        [Tooltip("After a reaction, they ignore the orangutan for this long.")]
        [Min(0f)] public float Bored = 6f;

        [Header("Looking after props")]
        [Tooltip("They look after props that live this near, unless someone lives nearer, m.")]
        [Min(0f)] public float Patch = 13f;

        [Header("Walking, m/s")]
        [Min(0f)] public float StrollSpeed = 1.3f;
        [Min(0f)] public float FetchSpeed = 2.6f;
        [Min(0f)] public float CarrySpeed = 1.9f;
        [Min(0f)] public float HomeSpeed = 1.6f;
        [Tooltip("How far from home they wander along the pavement, m.")]
        [Min(0f)] public float StrollRange = 6f;
        [Tooltip("Speed of a dive out of the way of the cart.")]
        [Min(0f)] public float DodgeSpeed = 5.6f;

        [Header("Being knocked over: slowest hit, m/s")]
        [Min(0f)] public float KnockedByCart = 2.5f;
        [Min(0f)] public float KnockedByApe = 7.5f;
        [Min(0f)] public float KnockedByProp = 5f;
        [Tooltip("Fastest they are thrown, m/s.")]
        [Min(0f)] public float KnockMax = 6.5f;
    }
}
