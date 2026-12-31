using System;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Sound, dust and shake for the key moments. The debug panel (F3) switches parts of them off for a comparison.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Feedback Config", fileName = "FeedbackConfig")]
    public class FeedbackConfig : ScriptableObject
    {
        [Serializable]
        public struct MomentSettings
        {
            [Tooltip("Name of a clip in the Sound Library.")]
            public string Sound;
            [Tooltip("Used instead in the special case: grabbing a branch, or letting go with good timing.")]
            public string OtherSound;
            [Range(0f, 1f)] public float Volume;
            [Min(0)] public int Dust;
            [Min(0f)] public float DustSize;
        }

        [Tooltip("Random pitch, up or down.")]
        [Range(0f, 0.5f)] public float PitchVariation = 0.07f;

        public MomentSettings Grab = new MomentSettings { Sound = "grab_metal", OtherSound = "grab_leaf", Volume = 0.6f, Dust = 4, DustSize = 0.13f };
        public MomentSettings Release = new MomentSettings { Sound = "release", OtherSound = "whoosh_big", Volume = 0.55f, Dust = 5, DustSize = 0.11f };
        public MomentSettings CartLanding = new MomentSettings { Sound = "cart_land", Volume = 0.9f, Dust = 10, DustSize = 0.26f };
        public MomentSettings HardLanding = new MomentSettings { Sound = "land_hard", Volume = 1f, Dust = 10, DustSize = 0.28f };
        public MomentSettings MissedGrab = new MomentSettings { Sound = "grab_miss", Volume = 0.6f, Dust = 6, DustSize = 0.2f };
        public MomentSettings CartImpact = new MomentSettings { Sound = "crash", Volume = 1f, Dust = 4, DustSize = 0.25f };
        [Tooltip("A picture taken by an orangutan. It makes no dust.")]
        public MomentSettings Photo = new MomentSettings { Sound = "camera_shutter", Volume = 0.7f };
        [Tooltip("Size of its flash. 1 is a good camera.")]
        [Range(0f, 2f)] public float PhotoFlash = 1f;
        [Range(0f, 2f), Tooltip("For a selfie or a finger on the glass. More than a little and it is white.")] public float WeakFlash = 0.03f;

        [Header("Loose coins")]
        [Tooltip("Name of a clip in the Sound Library.")]
        public string CoinSound = "pickup";
        [Range(0f, 1f)] public float CoinVolume = 0.4f;
        [Tooltip("How much higher each coin of a trail sounds than the first one, in semitones. The last one stays for all that follow.")]
        public int[] CoinNotes = { 0, 2, 4, 7, 9, 12, 14, 16 };

        [Header("Bigger versions")]
        [Tooltip("Dust when the landing in the cart completes the stunt.")]
        [Min(0)] public int StuntLandingDust = 18;
        [Tooltip("Dust after a fall that ends in a roll.")]
        [Min(0)] public int TumbleDust = 16;

        [Header("Camera shake in a crash, m")]
        [Tooltip("Softest and hardest shake.")]
        public Vector2 Shake = new Vector2(0.12f, 0.40f);
        [Tooltip("Speed of the hardest crash, m/s.")]
        [Min(1f)] public float HardestCrash = 12f;
    }
}
