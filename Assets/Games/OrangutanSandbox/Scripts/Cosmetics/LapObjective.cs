using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Drive the cart once along the whole loop, either way round, and park it at a marked place. Leaping out and back in is
    /// fine: the lap goes on where it was left. Cutting across does not count, and neither does what the cart rolls by itself.
    /// </summary>
    public sealed class LapObjective : CosmeticObjective
    {
        [Header("The lap")]
        [SerializeField, Range(0.5f, 1f), Tooltip("Share of the loop that has to be driven.")]
        private float wholeLap = 0.96f;
        [SerializeField, Range(2f, 20f), Tooltip("Farther from the middle of the road than this does not count, metres.")]
        private float roadWidth = 7f;
        [SerializeField, Range(0.5f, 20f), Tooltip("A longer way within one frame is a reset of the cart, metres.")]
        private float longestStep = 4f;
        [SerializeField, Tooltip("Said after half of it.")]
        private string halfText = "Half a lap done. Keep going!";
        [SerializeField, Tooltip("Said once the lap is full.")]
        private string parkText = "Full lap! Now park the cart by the red flag.";

        [Header("Parking")]
        [SerializeField, Tooltip("Where the cart has to stand.")]
        private Transform parking;
        [SerializeField, Range(1f, 15f), Tooltip("Within this distance, metres.")]
        private float parkingRadius = 5f;
        [SerializeField, Range(0.05f, 3f), Tooltip("Slower than this counts as parked, m/s.")]
        private float parkedSpeed = 0.5f;
        [SerializeField, Range(0f, 5f), Tooltip("For this long, seconds.")]
        private float parkedTime = 0.8f;

        private float at, driven, parkedFor;
        private bool isDriving, isHalfTold, isLapTold;

        /// <summary>Driven so far, 0 to 1.</summary>
        public float Lap { get; private set; }
        public Vector3 Parking => parking.position;

        protected override bool Advance(SandboxGame game)
        {
            if (game.Ape.State != ApeState.Cart)
            {
                isDriving = false;
                parkedFor = 0f;
                return false;
            }
            if (!isLapTold)
            {
                Drive(game);
                return false;
            }
            Vector3 off = game.Cart.transform.position - parking.position;
            off.y = 0f;
            bool isParked = off.magnitude < parkingRadius && Mathf.Abs(game.Cart.Speed) < parkedSpeed;
            parkedFor = isParked ? parkedFor + Time.deltaTime : 0f;
            return parkedFor >= parkedTime;
        }

        private void Drive(SandboxGame game)
        {
            LoopPath loop = game.Level.Loop;
            float now = loop.Closest(game.Cart.transform.position, out float offset);
            bool isOnRoad = offset < roadWidth;
            if (isDriving && isOnRoad)
            {
                float step = loop.Gap(at, now);
                driven += Mathf.Abs(step) < longestStep ? step : 0f;
            }
            isDriving = isOnRoad;
            at = now;
            Lap = Mathf.Clamp01(Mathf.Abs(driven) / loop.Length);
            if (!isHalfTold && Lap >= 0.5f)
            {
                isHalfTold = true;
                Tell(game, halfText);
            }
            if (Lap >= wholeLap)
            {
                isLapTold = true;
                Tell(game, parkText);
            }
        }

        private void OnDrawGizmos()
        {
            if (parking != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(parking.position, parkingRadius);
            }
        }
    }
}
