using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>The pictures of the warrior and of what the weapons leave in the air.</summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Warrior Look", fileName = "WarriorLook")]
    public sealed class WarriorLook : ScriptableObject
    {
        [System.Serializable]
        private struct Sheet
        {
            public Sprite[] pictures;
        }

        [SerializeField, Tooltip("In the order of WarriorPose.")]
        private WarriorClip[] clips;
        [SerializeField, Tooltip("In the order of the slots, in the colour of the player.")]
        private Sheet[] bodies;
        [SerializeField, Tooltip("The light of the weapon, white, in the same order as the bodies. Empty where there is none.")]
        private Sprite[] glows;
        [SerializeField, Tooltip("The white cut through the air: down, left, right, up, all round.")]
        private SpriteStrip[] cuts;
        [SerializeField, Min(0f), Tooltip("From the start of a sweep to the cut, seconds.")]
        private float cutDelay = 0.08f;
        [SerializeField, Min(0.01f), Tooltip("How long the cut shows, seconds.")]
        private float cutSeconds = 0.2f;
        [SerializeField, Range(0f, 1f), Tooltip("How much of the cut shows while the weapon holds no magic. Plain white is the brightest thing on screen.")]
        private float plainCutStrength = 0.5f;
        [SerializeField, Min(0f), Tooltip("From the start of a throw until the chain flies, seconds.")]
        private float chainDelay = 0.1f;
        [SerializeField, Min(0.01f), Tooltip("How long the chain takes out and back, seconds.")]
        private float chainSeconds = 0.34f;
        [SerializeField, Tooltip("Where the chain starts, metres from the feet.")]
        private float handHeight = 0.6f;
        [SerializeField, Tooltip("Sword, shield, hammer, chain.")]
        private Sprite[] weaponShapes;
        [SerializeField, Tooltip("The face beside the health bar, in the order of the slots.")]
        private Sprite[] portraits;

        public float CutDelay => cutDelay;
        public float CutSeconds => cutSeconds;
        public float PlainCutStrength => plainCutStrength;
        public float ChainDelay => chainDelay;
        public float ChainSeconds => chainSeconds;
        public float HandHeight => handHeight;

        public int Find(WarriorPose pose, Vector2 facing, float elapsed) => clips[(int)pose].Find(facing, elapsed);

        public Sprite BodyOf(int slot, int picture) => bodies[slot].pictures[picture];

        public Sprite GlowOf(int picture) => glows[picture];

        public SpriteStrip CutOf(Vector2 facing, bool isAround) => cuts[isAround ? cuts.Length - 1 : WalkSheet.RowOf(facing)];

        public Sprite ShapeOf(WeaponKind weapon) => weaponShapes[(int)weapon];

        public Sprite PortraitOf(int slot) => portraits[slot];
    }
}
