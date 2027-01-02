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
        [SerializeField, Tooltip("The time a mark has left, from full to empty.")]
        private SpriteStrip markBar;

        [Header("Pictures")]
        [SerializeField, Tooltip("In the order of the slots, in the colour of the player.")]
        private MageSheet[] mages;
        [SerializeField] private WarriorLook warrior;
        [SerializeField, Tooltip("Under the feet of your own mage.")]
        private Sprite ownRing;
        [SerializeField, Tooltip("Under the feet of a friend.")]
        private Sprite friendRing;
        [SerializeField, Tooltip("The light above a fallen mage.")]
        private SpriteStrip beacon;
        [SerializeField, Tooltip("How far a friend has helped a fallen mage up, from empty to full.")]
        private SpriteStrip reviveRing;
        [SerializeField, Tooltip("Skeleton, Runner, Brute, Archer, Bomber, Boss.")]
        private EnemyLook[] enemies;
        [SerializeField] private Sprite dummySprite;
        [SerializeField, Min(0f), Tooltip("Height of a mark above the feet of a dummy, metres.")]
        private float dummyMarkHeight = 2f;
        [SerializeField, Tooltip("Spells in the air: Fire, Water, Storm, Earth.")]
        private SpriteStrip[] flights;
        [SerializeField, Tooltip("Spells that land, in the order of SpellKind.")]
        private SizedStrips[] impacts;
        [SerializeField, Tooltip("The burning rock on its way down.")]
        private SpriteStrip meteorFall;
        [SerializeField, Tooltip("Where it will land.")]
        private SpriteStrip meteorTarget;
        [SerializeField, Tooltip("The circle of runes under a party combo.")]
        private SizedStrips seals;
        [SerializeField, Tooltip("Steam, Magma, Mud, Storm, Boil.")]
        private SizedStrips[] zonePictures;
        [SerializeField, Tooltip("The spells that players have to find themselves.")]
        private SecretLooks secrets;

        [Header("Enemies")]
        [SerializeField] private Color skeleton = Color.gray;
        [SerializeField, Tooltip("Keeps his iron from turning white between the fires.")]
        private Color boss = new Color(0.76f, 0.76f, 0.79f);
        [SerializeField, Tooltip("The light of a paladin and the healing circle of a priest.")]
        private Color lightColour = new Color(1f, 0.86f, 0.45f);
        [SerializeField, Tooltip("The ring that stops arrows.")]
        private Color stoneRing = new Color(0.62f, 0.8f, 0.45f);
        [SerializeField] private Color dummy = Color.gray;
        [SerializeField, Tooltip("The edge of a lightning bolt around its white heart.")]
        private Color boltEdge = new Color(0.62f, 0.24f, 0.94f);
        [SerializeField] private Color hurt = Color.white;
        [SerializeField, Range(0f, 1f), Tooltip("How much a marked enemy takes the colour of the element.")]
        private float markTint = 0.3f;
        [SerializeField, Min(0f), Tooltip("Enemies closer together than this show one mark between them, metres.")]
        private float markSpacing = 1.6f;
        [SerializeField, Min(0f), Tooltip("A small skeleton shows its mark when it is this close to your own mage, metres.")]
        private float markReach = 9f;

        [Header("Floor: Steam, Magma, Mud, Storm, Boil")]
        [SerializeField] private Color[] zones;

        [Header("Calm")]
        [SerializeField, Range(0f, 1f), Tooltip("How strong the spells of your friends look beside your own.")]
        private float friendsStrength = 0.55f;
        [SerializeField, Range(0f, 1f), Tooltip("How much of a spell that lands on the boss shows, so that you keep seeing what it does.")]
        private float overBossStrength = 0.45f;
        [SerializeField, Tooltip("How far the boss covers what stands behind it: to each side and up, metres.")]
        private Vector2 bossCover = new Vector2(2.2f, 5f);
        [SerializeField, Min(0f), Tooltip("Your own hero still stands in front of the boss this far behind its feet, metres.")]
        private float besideBoss = 1f;
        [SerializeField, Range(0f, 1f), Tooltip("What an older spell keeps when a newer one lands on it.")]
        private float underNewer = 0.3f;

        [Header("Clear of the keys and panels")]
        [SerializeField, Tooltip("Where the keys are, as shares of the screen from the lower left. They fade while a warning, an enemy or a hero is under them.")]
        private Rect keysArea = new Rect(0.23f, 0f, 0.54f, 0.15f);
        [SerializeField, Tooltip("The same for the list of the party.")]
        private Rect partyArea = new Rect(0f, 0.6f, 0.2f, 0.4f);
        [SerializeField, Min(0f), Tooltip("They come back this long after the last one left, seconds.")]
        private float panelHoldSeconds = 0.6f;
        [SerializeField, Min(0f), Tooltip("How much darkness the picture shows below the lowest floor, metres. The keys are about 3 high.")]
        private float belowFloor = 5f;

        [Header("Times")]
        [SerializeField, Min(0.05f), Tooltip("How long a burst stays on screen, seconds.")]
        private float burstSeconds = 0.3f;
        [SerializeField, Min(0.05f), Tooltip("How long a spell that lands is animated, seconds.")]
        private float impactSeconds = 0.42f;
        [SerializeField, Min(0.05f), Tooltip("The same for a spell of the whole party, which has a much larger picture, seconds.")]
        private float hugeImpactSeconds = 0.8f;
        [SerializeField, Min(0.05f), Tooltip("How long a skeleton takes to fall apart, seconds.")]
        private float fallSeconds = 0.6f;
        [SerializeField, Min(0.05f), Tooltip("How long the lines of a party combo stay on screen, seconds.")]
        private float comboSeconds = 0.9f;
        [SerializeField, Min(0.05f), Tooltip("How long the circle of runes stays. Short, so that it does not outshine the hit.")]
        private float sealSeconds = 0.3f;

        public WarriorLook Warrior => warrior;
        public SecretLooks Secrets => secrets;
        public SpriteStrip MarkBar => markBar;
        public Sprite OwnRing => ownRing;
        public Sprite FriendRing => friendRing;
        public SpriteStrip Beacon => beacon;
        public SpriteStrip ReviveRing => reviveRing;
        public SpriteStrip MeteorFall => meteorFall;
        public SpriteStrip MeteorTarget => meteorTarget;
        public float DummyMarkHeight => dummyMarkHeight;
        public float MarkTint => markTint;
        public float MarkSpacing => markSpacing;
        public float MarkReach => markReach;
        public float HugeImpactSeconds => hugeImpactSeconds;
        public float ImpactSeconds => impactSeconds;
        public float FallSeconds => fallSeconds;
        public Sprite DummySprite => dummySprite;
        public Color Skeleton => skeleton;
        public Color Boss => boss;
        public Color LightColour => lightColour;
        public Color StoneRing => stoneRing;
        public Color BoltEdge => boltEdge;
        public Color Dummy => dummy;
        public Color Hurt => hurt;
        public float FriendsStrength => friendsStrength;
        public float OverBossStrength => overBossStrength;
        public Vector2 BossCover => bossCover;
        public float BesideBoss => besideBoss;
        public float UnderNewer => underNewer;
        public Rect KeysArea => keysArea;
        public Rect PartyArea => partyArea;
        public float PanelHoldSeconds => panelHoldSeconds;
        public float BelowFloor => belowFloor;
        public float BurstSeconds => burstSeconds;
        public float ComboSeconds => comboSeconds;
        public float SealSeconds => sealSeconds;

        public Color OfPlayer(int slot) => players[slot];

        public Color OfElement(Element element) => elements[(int)element];

        public Sprite ShapeOf(Element element) => elementShapes[(int)element];

        public Sprite MarkOf(Element element) => markShapes[(int)element];

        public Sprite PortraitOf(int slot) => portraits[slot];

        public MageSheet MageSheet(int slot) => mages[slot];

        public SpriteStrip FlightOf(Element element) => flights[(int)element];

        /// <param name="kind">Not for a dummy, which has one picture.</param>
        public EnemyLook OfEnemy(EnemyKind kind) => enemies[(int)kind];

        /// <param name="hit">Which hit of a spell that hits more than once, from 0.</param>
        public SpriteStrip ImpactOf(SpellKind spell, float radius, int hit = 0)
        {
            SizedStrips pictures = HiddenRecipes.IsSecret(spell) ? secrets.Of(spell).At(hit) : impacts[(int)spell];
            return pictures.Pick(radius * 2f);
        }

        public SpriteStrip SealOf(float radius) => seals.Pick(radius * 2f);

        public SizedStrips PictureOf(in SpellZone zone)
        {
            if (SecretLooks.Has(zone.Kind))
            {
                return secrets.Of(zone.Kind).Pictures;
            }
            bool hasOwn = HiddenRecipes.IsSecret(zone.Spell) && !secrets.Of(zone.Spell).Floor.IsEmpty;
            return hasOwn ? secrets.Of(zone.Spell).Floor : zonePictures[(int)zone.Kind - 1];
        }

        public Color OfZone(ZoneKind zone) => SecretLooks.Has(zone) ? secrets.Of(zone).Tint : zones[(int)zone - 1];

        /// <summary>It stands up from the floor.</summary>
        public bool IsUpright(ZoneKind zone) => SecretLooks.Has(zone) && secrets.Of(zone).IsUpright;
    }
}
