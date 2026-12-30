using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>How many townspeople stay out at night, when the others go home and come back, and when nobody is looking.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Town Night Config", fileName = "TownNightConfig")]
    public sealed class TownNightConfig : ScriptableObject
    {
        [Header("Who and when")]
        [Tooltip("How many people stay out all night. The names on the Town Night object in the scene come first.")]
        [SerializeField, Min(0)] private int stayOut = 8;
        [Tooltip("The others set off for home within this time after nightfall, shortest and longest, s.")]
        [SerializeField] private Vector2 leaveWithin = new Vector2(1f, 45f);
        [Tooltip("They come out again within this time after daybreak, shortest and longest, s.")]
        [SerializeField] private Vector2 returnWithin = new Vector2(1f, 40f);
        [Tooltip("Somebody who cannot get to the door strolls about for this long before trying again, s.")]
        [SerializeField, Min(0f)] private float tryAgain = 12f;

        [Header("Going in and coming out unseen, at a door")]
        [Tooltip("Nobody may have seen them for this long, s.")]
        [SerializeField, Min(0f)] private float doorUnseen = 0.4f;
        [Tooltip("No orangutan may be nearer than this, m.")]
        [SerializeField, Min(0f)] private float doorGap = 5f;

        [Header("The same out in the street")]
        [Tooltip("Nobody may have seen them for this long, s. Longer than a glance over the shoulder.")]
        [SerializeField, Min(0f)] private float streetUnseen = 3f;
        [Tooltip("No orangutan may be nearer than this, m.")]
        [SerializeField, Min(0f)] private float streetGap = 20f;

        [Header("What counts as seen")]
        [Tooltip("This much more than the picture shows counts as in view, m. For shadows and quick turns.")]
        [SerializeField, Min(0f)] private float viewMargin = 1f;
        [Tooltip("The same for the picture of the other player, m. More, because it is a moment old when it arrives here.")]
        [SerializeField, Min(0f)] private float otherViewMargin = 3f;
        [Tooltip("Their picture counts for this long. Without news everything in a clear line from their orangutan counts as seen, s.")]
        [SerializeField, Min(0f)] private float otherViewAge = 1.5f;
        [Tooltip("How far the other player sees, m.")]
        [SerializeField, Min(0f)] private float otherPlayerSees = 250f;

        public int StayOut => stayOut;
        public Vector2 LeaveWithin => leaveWithin;
        public Vector2 ReturnWithin => returnWithin;
        public float TryAgain => tryAgain;
        public float DoorUnseen => doorUnseen;
        public float DoorGap => doorGap;
        public float StreetUnseen => streetUnseen;
        public float StreetGap => streetGap;
        public float ViewMargin => viewMargin;
        public float OtherViewMargin => otherViewMargin;
        public float OtherViewAge => otherViewAge;
        public float OtherPlayerSees => otherPlayerSees;
    }
}
