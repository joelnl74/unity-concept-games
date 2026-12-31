using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>The job, the signature stunt and every text the game shows for them.</summary>
    [CreateAssetMenu(menuName = "Orangutan Sandbox/Rules", fileName = "SandboxRules")]
    public class SandboxRules : ScriptableObject
    {
        [Header("Valet job")]
        public string JobTitle = "Valet Service";
        public string JobText = "Return the golf cart";
        [Tooltip("In the cart and nearer to the parking spot than this, the job says how far there is to go, m.")]
        [Min(0f)] public float ParkingHelpRadius = 25f;
        [Tooltip("{0} metres to go.")]
        public string ParkThereText = "Park on the yellow spot: {0} m";
        [Tooltip("Close enough, but still rolling.")]
        public string StopHereText = "Right here. Stop!";
        public string JobDoneBanner = "VALET SERVICE";
        public string JobDoneText = "Cart returned. Mostly in one piece.";
        [Tooltip("How close to the parking spot the cart must stand, m.")]
        [Min(0.1f)] public float ParkingRadius = 2.2f;
        [Tooltip("Fastest speed that counts as standing, m/s.")]
        [Min(0f)] public float ParkedSpeed = 0.6f;
        [Tooltip("Seconds it must stand there.")]
        [Min(0f)] public float ParkedTime = 0.8f;

        [Header("After the job")]
        public string FreePlayTitle = "Main Street Mayhem";
        public string FreePlayText = "Cause chaos downtown";

        [Header("Signature stunt: cart > rooftop > cart")]
        public string StuntBanner = "CART > ROOFTOP > CART!";
        [Tooltip("Holds needed between leaving the cart and dropping back in.")]
        [Min(1)] public int StuntMinHolds = 2;
        [Tooltip("The cart must go at least this fast when leaping out, m/s.")]
        [Min(0f)] public float StuntMinSpeed = 2f;
        [Tooltip("Landing below this height ends the stunt. Roofs are higher, m.")]
        public float StreetHeight = 3f;
        [Tooltip("Dropping into the cart when it was no attempt at the stunt.")]
        public string SmoothLandingText = "Smooth landing.";
        [Tooltip("With two players the banner is the same for both. This tells the one who did it that it was their best.")]
        public string OwnBestTimeText = "Your best time!";
        public string OwnBestHoldsText = "Your most holds!";
        public string OwnBestBothText = "Your best time and most holds!";

        [Header("Stunt: the finish at the marina")]
        [Tooltip("Within this distance of the landing, dropping into the cart comes before the next hold, and the empty cart slows down, m.")]
        [Min(0f)] public float FinishRadius = 18f;
        [Tooltip("Once offered there, dropping in stays possible for at least this long, s.")]
        [Min(0f)] public float DropInTime = 0.8f;

        [Header("Stunt: the result on the banner")]
        [Tooltip("{0} holds and {1} seconds of this run. One of the texts below follows it.")]
        public string ResultText = "{0} holds in {1:0.0} s";
        [Tooltip("After the very first stunt.")]
        public string FirstResultText = "     First result. Now beat it!";
        [Tooltip("{2} most holds and {3} fastest seconds before this run. The same goes for the texts below.")]
        public string BestTimeText = "     NEW BEST TIME, was {3:0.0} s     Most holds {2}";
        public string BestHoldsText = "     NEW MOST HOLDS, was {2}     Best time {3:0.0} s";
        public string BestBothText = "     NEW BEST TIME AND MOST HOLDS, was {3:0.0} s and {2}";
        public string NoBestText = "     Best time {3:0.0} s     Most holds {2}";

        [Header("Stunt: why an attempt failed")]
        public string FailedOnStreetText = "Landed on the street.";
        public string FailedInBayText = "Landed in the bay.";
        [Tooltip("Back in the cart too soon. {0} holds of this run, {1} holds needed.")]
        public string FailedTooFewText = "Only {0} of {1} holds before the cart.";
        [Tooltip("Seconds these stay.")]
        [Min(0f)] public float FailedTextTime = 3f;

        [Header("Stunt: trying again with R")]
        [Tooltip("Seconds after an attempt in which R still goes back to the start. During an attempt it always does.")]
        [Min(0f)] public float RetryTime = 20f;
        [Tooltip("Stays along the bottom for as long as that works, behind the key for it.")]
        public string RetryHint = "Try the stunt again from the start";
        [Tooltip("How far the camera looks down there, degrees.")]
        [Range(-30f, 60f)] public float RetryPitch = 10f;

        [Header("Noise the orangutan makes")]
        [Tooltip("Hardest landing nobody hears, m/s.")]
        [Min(0f)] public float QuietLanding = 4f;
        [Tooltip("How far a landing is heard, m per m/s.")]
        [Min(0f)] public float LandingNoise = 0.8f;
        [Min(0f)] public float LandingNoiseMax = 10f;
        [Tooltip("A landing harder than this startles everyone nearby, m/s.")]
        [Min(0f)] public float ScaryLanding = 7f;
        [Tooltip("How near, m.")]
        [Min(0f)] public float ScaryLandingRadius = 3.5f;

        [Header("Messages")]
        [TextArea] public string ControlsHint = "WASD move     Mouse look     Space jump / grab / swing     E drive / pick up     LMB throw / blow     R call cart";
        [Min(0f)] public float ControlsHintTime = 16f;
        [Tooltip("Pressing the button at a wall with something that takes both hands. The key next to it puts it down.")]
        public string TooHeavyText = "Too heavy to climb with. Put it down first.";
        [Tooltip("While it hangs from an edge by its hands, behind the keys for moving. Goes away for good once the player has done it.")]
        public string ShimmyHint = "Move along the edge, hand over hand";
        [Tooltip("Seconds it stays.")]
        [Min(0f)] public float ShimmyHintTime = 5f;
        [Tooltip("While it hangs on a hold with another one ahead, behind the key for jumping. Goes away for good once the player has done it.")]
        public string HoldToSwingHint = "Hold to swing on from hold to hold";
        [Tooltip("The same for a player who chose to press once instead of hold.")]
        public string PressToSwingHint = "Press to swing on from hold to hold";
        [Tooltip("While it swings on by itself.")]
        public string LetGoToFlyHint = "Let go of the button to fly off";
        public string PressToFlyHint = "Press again to fly off";
        [Tooltip("Seconds each of these stays.")]
        [Min(0f)] public float SwingOnHintTime = 5f;
        public string CartDeliveredText = "Cart delivered to the nearest bit of road.";
        public string CartSunkText = "The harbour crew fished the cart out. Again.";
        [Tooltip("Shown once this many people have been knocked over.")]
        [Min(1)] public int CouncilAfter = 3;
        public string CouncilText = "The town council would like a word.";
        [Tooltip("How far behind the orangutan a called cart appears on the road, m.")]
        [Min(0f)] public float CallCartBehind = 5f;
    }
}
