using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>One handful of particles: how many, how big, how fast and in what colour.</summary>
    [Serializable]
    public struct FxBurst
    {
        [Tooltip("How many particles.")]
        [Min(0)] public int Count;
        [Tooltip("How big one of them is on average, m.")]
        [Min(0f)] public float Size;
        [Tooltip("How fast they fly apart, m/s.")]
        [Min(0f)] public float Spread;
        [Tooltip("How fast they go up, m/s.")]
        public float Rise;
        [Tooltip("The alpha is how solid clouds, water and air look. Stones, leaves and the like are always solid.")]
        public Color Color;

        public FxBurst(int count, float size, float spread, float rise, Color color)
        {
            Count = count;
            Size = size;
            Spread = spread;
            Rise = rise;
            Color = color;
        }
    }

    /// <summary>
    /// Amounts, sizes and colours of the effects. How a kind of particle moves, fades and is lit is in the VFX graphs in the
    /// Vfx folder.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Fx Config", fileName = "FxConfig")]
    public class FxConfig : ScriptableObject
    {
        [Header("Dust")]
        [Tooltip("Whoever asks for dust says how many puffs and how big. This is the rest.")]
        [SerializeField] private FxBurst dust = new FxBurst(0, 0f, 1.6f, 0.7f, new Color(1f, 0.90f, 0.73f));
        [Tooltip("A puff fills only part of its picture, so the picture is drawn this many times bigger than the size asked for.")]
        [SerializeField, Min(0.1f)] private float cloudScale = 3.2f;
        [Tooltip("Speed at which a ring of dust runs outwards, m/s.")]
        [SerializeField, Min(0f)] private float ringSpeed = 3.2f;
        [Tooltip("Little stones thrown up by a puff of dust.")]
        [SerializeField] private FxBurst grit = new FxBurst(2, 0.032f, 1.7f, 1.9f, new Color(0.60f, 0.54f, 0.46f));
        [Tooltip("Puffs smaller than this throw up no stones, m.")]
        [SerializeField, Min(0f)] private float gritFrom = 0.17f;

        [Header("Bits and pieces")]
        [Tooltip("Off a branch that is grabbed.")]
        [SerializeField] private FxBurst leaves = new FxBurst(5, 0.11f, 1.5f, 0.6f, new Color(0.34f, 0.55f, 0.17f));
        [Tooltip("Cedar twigs, together with the leaves.")]
        [SerializeField] private FxBurst sprigs = new FxBurst(2, 0.17f, 1.0f, 0.4f, new Color(0.30f, 0.52f, 0.26f));
        [Tooltip("Off a gull. The gull says how many.")]
        [SerializeField] private FxBurst feathers = new FxBurst(0, 0.2f, 1.5f, 1.6f, new Color(0.95f, 0.95f, 0.93f));
        [Tooltip("Off food that hits something hard. The colour is on the prop.")]
        [SerializeField] private FxBurst crumbs = new FxBurst(10, 0.06f, 1.6f, 1.7f, Color.white);
        [Tooltip("Off wood that hits something hard. The colour is on the prop.")]
        [SerializeField] private FxBurst chips = new FxBurst(9, 0.11f, 1.8f, 1.9f, Color.white);

        [Header("Water")]
        [Tooltip("The sheet of water round something heavy that falls in.")]
        [SerializeField] private FxBurst crown = new FxBurst(1, 2.6f, 0f, 0f, new Color(0.80f, 0.93f, 0.97f));
        [SerializeField] private FxBurst splashDrops = new FxBurst(70, 0.075f, 2.5f, 4.8f, new Color(0.72f, 0.90f, 0.96f, 0.86f));
        [Tooltip("Spray that hangs in the air after a splash.")]
        [SerializeField] private FxBurst mist = new FxBurst(9, 0.4f, 1.9f, 1.6f, new Color(0.95f, 0.98f, 1f, 0.7f));
        [Tooltip("Something small falls in. Whoever asks says how many drops.")]
        [SerializeField] private FxBurst plop = new FxBurst(0, 0.075f, 1.2f, 2.6f, new Color(0.72f, 0.90f, 0.96f, 0.86f));
        [Tooltip("Size of the little sheet of water at a plop, m for each drop.")]
        [SerializeField, Min(0f)] private float plopCrown = 0.075f;
        [Tooltip("A fountain or a hose, each time.")]
        [SerializeField] private FxBurst trickle = new FxBurst(7, 0.06f, 0.3f, 0f, new Color(0.76f, 0.92f, 0.97f, 0.86f));

        [Header("Air")]
        [Tooltip("One puff out of a chimney.")]
        [SerializeField] private FxBurst smoke = new FxBurst(1, 0.36f, 0.12f, 0.75f, new Color(0.92f, 0.93f, 0.95f, 0.62f));
        [Tooltip("The wind that takes smoke along, m/s.")]
        [SerializeField] private Vector3 smokeWind = new Vector3(0.45f, 0f, 0.15f);
        [Tooltip("Streaks of air out of the leaf blower. Rise is not used.")]
        [SerializeField] private FxBurst gust = new FxBurst(2, 0.05f, 0.9f, 0f, new Color(0.96f, 0.98f, 1f, 0.34f));
        [Tooltip("How fast the air leaves the leaf blower, m/s.")]
        [SerializeField, Min(0f)] private float gustSpeed = 11f;
        [Tooltip("How far away it still stirs up dust, m.")]
        [SerializeField, Min(0f)] private float gustReach = 5f;
        [Tooltip("How often the air raises a puff of dust when it hits the ground.")]
        [SerializeField, Range(0f, 1f)] private float gustDust = 0.35f;
        [Tooltip("How often the air takes a leaf along when it hits the ground.")]
        [SerializeField, Range(0f, 1f)] private float gustLeaves = 0.08f;

        [Header("Light")]
        [SerializeField] private FxBurst sparks = new FxBurst(16, 0.035f, 2.6f, 1.9f, new Color(1f, 0.66f, 0.26f));
        [Tooltip("The star in front of a lens, at full strength.")]
        [SerializeField] private FxBurst glint = new FxBurst(1, 0.55f, 0f, 0f, Color.white);

        [Tooltip("Round a coin that is taken. Twice as many for a lost thing.")]
        [SerializeField] private FxBurst coinSparks = new FxBurst(6, 0.03f, 1.6f, 1.2f, new Color(1f, 0.82f, 0.30f));
        [Tooltip("Size of the star that lights up where the coin was, m.")]
        [SerializeField, Min(0f)] private float coinStar = 0.5f;

        [Header("Tools")]
        [Tooltip("Fire extinguisher, each time.")]
        [SerializeField] private FxBurst foam = new FxBurst(2, 0.16f, 0.9f, 0f, new Color(0.95f, 0.96f, 0.97f));
        [Tooltip("Speed of the foam as it leaves the nozzle, m/s.")]
        [SerializeField, Min(0f)] private float foamSpeed = 7f;
        [Tooltip("Speed of the water as it leaves the hose, m/s.")]
        [SerializeField, Min(0f)] private float hoseSpeed = 9f;
        [Tooltip("Under a saw, each time.")]
        [SerializeField] private FxBurst sawdust = new FxBurst(3, 0.03f, 0.8f, 0.6f, new Color(0.86f, 0.68f, 0.44f));

        public FxBurst Dust => dust;
        public float CloudScale => cloudScale;
        public float RingSpeed => ringSpeed;
        public FxBurst Grit => grit;
        public float GritFrom => gritFrom;
        public FxBurst Leaves => leaves;
        public FxBurst Sprigs => sprigs;
        public FxBurst Feathers => feathers;
        public FxBurst Crumbs => crumbs;
        public FxBurst Chips => chips;
        public FxBurst Crown => crown;
        public FxBurst SplashDrops => splashDrops;
        public FxBurst Mist => mist;
        public FxBurst Plop => plop;
        public float PlopCrown => plopCrown;
        public FxBurst Trickle => trickle;
        public FxBurst Smoke => smoke;
        public Vector3 SmokeWind => smokeWind;
        public FxBurst Gust => gust;
        public float GustSpeed => gustSpeed;
        public float GustReach => gustReach;
        public float GustDust => gustDust;
        public float GustLeaves => gustLeaves;
        public FxBurst Sparks => sparks;
        public FxBurst Glint => glint;
        public FxBurst CoinSparks => coinSparks;
        public float CoinStar => coinStar;
        public FxBurst Foam => foam;
        public float FoamSpeed => foamSpeed;
        public float HoseSpeed => hoseSpeed;
        public FxBurst Sawdust => sawdust;
    }
}
