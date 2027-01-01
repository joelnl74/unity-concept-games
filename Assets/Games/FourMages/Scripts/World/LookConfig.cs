using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Colours, shapes and pictures of the game. A colour shows the player, a shape shows the element, and red
    /// is only for an attack that is about to land.
    /// </summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Look", fileName = "LookConfig")]
    public sealed class LookConfig : ScriptableObject
    {
        [Header("Players, in the order of their slots")]
        [SerializeField] private Color[] players;
        [SerializeField, Tooltip("The face beside the health bar.")]
        private Sprite[] portraits;

        [Header("Elements: Fire, Water, Storm, Earth")]
        [SerializeField] private Color[] elements;
        [SerializeField] private Sprite[] elementShapes;
        [SerializeField, Tooltip("Small ones for above an enemy.")]
        private Sprite[] markShapes;
        [SerializeField, Tooltip("The ring around a mark, from full to empty.")]
        private SpriteStrip markRing;

        [Header("Pictures")]
        [SerializeField, Tooltip("In the order of the slots, in the colour of the player.")]
        private WalkSheet[] mages;
        [SerializeField] private WalkSheet skeletonSheet;
        [SerializeField] private Sprite dummySprite;
        [SerializeField, Tooltip("Spells in the air: Fire, Water, Storm, Earth.")]
        private SpriteStrip[] flights;
        [SerializeField, Tooltip("Spells that land: Fire, Water, Storm, Earth.")]
        private SpriteStrip[] impacts;
        [SerializeField, Tooltip("The big explosion of Fire and Storm together.")]
        private SpriteStrip blast;
        [SerializeField, Tooltip("Steam, Magma, Mud.")]
        private Sprite[] zoneSprites;

        [Header("Enemies")]
        [SerializeField] private Color skeleton = Color.gray;
        [SerializeField] private Color dummy = Color.gray;
        [SerializeField] private Color hurt = Color.white;

        [Header("Floor: Steam, Magma, Mud")]
        [SerializeField] private Color[] zones;

        [Header("Calm")]
        [SerializeField, Range(0f, 1f), Tooltip("How strong the spells of your friends look beside your own.")]
        private float friendsStrength = 0.55f;
        [SerializeField, Min(0.05f), Tooltip("How long a burst stays on screen, seconds.")]
        private float burstSeconds = 0.3f;
        [SerializeField, Min(0.05f), Tooltip("How long the lines of a party combo stay on screen, seconds.")]
        private float comboSeconds = 0.9f;

        public SpriteStrip MarkRing => markRing;
        public WalkSheet SkeletonSheet => skeletonSheet;
        public Sprite DummySprite => dummySprite;
        public Color Skeleton => skeleton;
        public Color Dummy => dummy;
        public Color Hurt => hurt;
        public float FriendsStrength => friendsStrength;
        public float BurstSeconds => burstSeconds;
        public float ComboSeconds => comboSeconds;

        public Color OfPlayer(int slot) => players[slot];

        public Color OfElement(Element element) => elements[(int)element];

        public Sprite ShapeOf(Element element) => elementShapes[(int)element];

        public Sprite MarkOf(Element element) => markShapes[(int)element];

        public Sprite PortraitOf(int slot) => portraits[slot];

        public WalkSheet MageSheet(int slot) => mages[slot];

        public SpriteStrip FlightOf(Element element) => flights[(int)element];

        public SpriteStrip ImpactOf(SpellKind spell)
        {
            return spell == SpellKind.Blast ? blast : impacts[(int)RecipeRules.Parts(spell).Item1];
        }

        public Sprite PictureOf(ZoneKind zone) => zoneSprites[(int)zone - 1];

        public Color OfZone(ZoneKind zone) => zones[(int)zone - 1];
    }
}
