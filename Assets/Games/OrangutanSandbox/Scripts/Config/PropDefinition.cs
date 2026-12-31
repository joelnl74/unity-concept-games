using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>What flies off a prop that hits something hard.</summary>
    public enum PropBits { None, Crumbs, WoodChips, Drops }

    /// <summary>
    /// What kind of thing a prop is and how it behaves. Mass, damping and colliders are on the prop's prefab, where Unity
    /// users expect them.
    /// </summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Prop Definition", fileName = "NewProp")]
    public class PropDefinition : ScriptableObject
    {
        [Tooltip("Name used by the debug panel and the tests, for example Crate.")]
        public string TypeName = "Prop";
        [Tooltip("The knock it makes when it hits something.")]
        public AudioClip HitSound;
        [Tooltip("Gulls steal it when somebody leaves it lying about.")]
        public bool Food;

        [Header("In the backpack")]
        [SerializeField, Tooltip("For saves, such as prop.toolbox. Never change it once players can have stored one.")]
        private string id = "";
        [SerializeField, Tooltip("What the player reads.")]
        private string displayName = "";
        [SerializeField, TextArea(1, 2), Tooltip("One line about what it is good for.")]
        private string use = "";
        [SerializeField, Tooltip("Square picture with a transparent background.")]
        private Texture2D icon;

        public string Id => id;
        public string DisplayName => displayName;
        public string Use => use;
        public Texture2D Icon => icon;

        [Header("Handling")]
        [Tooltip("A leaf blower: held by its handle, and Throw blows instead.")]
        public bool IsBlower;
        [Tooltip("Takes pictures: held up to look through it, and Throw presses the button instead.")]
        public bool IsCamera;
        [Tooltip("Where the hand holds a leaf blower, from its origin.")]
        public Vector3 Handle = new Vector3(0f, 0.16f, 0f);

        [Header("Wind")]
        [Tooltip("Height at which it catches the wind, m. A parasol catches it high up, so it tips over. 0 pushes at its middle.")]
        [Min(0f)] public float WindHeight;

        [Header("Coming to rest")]
        [Tooltip("Round things lose their last bit of roll below this speed, m/s. 0 for everything else.")]
        [Min(0f)] public float RollStopSpeed;
        [Tooltip("Slower than this it counts as rocking, m/s and rad/s.")]
        [Min(0f)] public float RockingSpeed = 0.4f;
        [Min(0f)] public float RockingSpin = 2f;
        [Tooltip("Seconds of rocking before it is held back until it stops.")]
        [Min(0f)] public float RockingPatience = 4f;

        [Header("Knocks")]
        [Tooltip("Slowest hit that makes a sound, m/s.")]
        [Min(0f)] public float MinHit = 1.5f;
        [Tooltip("Slowest hit that raises dust, m/s.")]
        [Min(0f)] public float DustHit = 7f;
        [Tooltip("How far a knock is heard, m per m/s.")]
        [Min(0f)] public float NoisePerSpeed = 1.2f;
        [Min(0f)] public float NoiseMax = 12f;
        [Tooltip("What flies off when it hits something hard. The prop itself stays whole.")]
        public PropBits Bits;
        [ColorUsage(false)] public Color BitsColor = Color.white;
        [Tooltip("Slowest hit that knocks bits off, m/s.")]
        [Min(0f)] public float BitsHit = 4.5f;
    }
}
