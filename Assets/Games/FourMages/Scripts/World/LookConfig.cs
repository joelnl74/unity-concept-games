using UnityEngine;

namespace ConceptGames.FourMages
{
    /// <summary>
    /// Colours and shapes of the grey-box test. A colour shows the player, a shape shows the element, and red
    /// is only for an attack that is about to land.
    /// </summary>
    [CreateAssetMenu(menuName = "Concept Games/Four Mages/Look", fileName = "LookConfig")]
    public sealed class LookConfig : ScriptableObject
    {
        [Header("Players, in the order of their slots")]
        [SerializeField] private Color[] players;

        [Header("Elements: Fire, Water, Storm, Earth")]
        [SerializeField] private Color[] elements;
        [SerializeField] private Sprite[] elementShapes;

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

        public Color Skeleton => skeleton;
        public Color Dummy => dummy;
        public Color Hurt => hurt;
        public float FriendsStrength => friendsStrength;
        public float BurstSeconds => burstSeconds;
        public float ComboSeconds => comboSeconds;

        public Color OfPlayer(int slot) => players[slot];

        public Color OfElement(Element element) => elements[(int)element];

        public Sprite ShapeOf(Element element) => elementShapes[(int)element];

        public Color OfZone(ZoneKind zone) => zones[(int)zone - 1];
    }
}
