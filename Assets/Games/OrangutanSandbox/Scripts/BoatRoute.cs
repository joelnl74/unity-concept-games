using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Sails one boat round an oval, with a wake. The middle of the oval is where this object stands.</summary>
    public class BoatRoute : MonoBehaviour
    {
        const int Corners = 180;        // how finely the way round is measured
        [Tooltip("The boat in the scenery. Its mesh starts with NC_Craft_.")]
        [SerializeField] Transform boat;
        [Tooltip("Half the width of the oval east to west, and north to south, m.")]
        [SerializeField] Vector2 size = new Vector2(100f, 20f);
        [Tooltip("Where on the oval it starts, degrees.")]
        [SerializeField] float start;
        [Tooltip("Metres per second.")]
        [SerializeField] float speed = 4f;

        [Header("On the water")]
        [Tooltip("Half its length, m. A long boat pitches less.")]
        [SerializeField, Min(0.5f)] float halfLength = 5f;
        [Tooltip("How high it rides, m.")]
        [SerializeField] float lift = 0.4f;
        [Tooltip("Leans over this much, degrees.")]
        [SerializeField] float heel;

        [Header("Wake")]
        [SerializeField, Min(0f)] float wakeLength = 30f;
        [SerializeField, Min(0f)] float wakeWidth = 2f;
        [SerializeField, Range(0f, 2f)] float wakeStrength = 1f;

        WaterSurface water;
        Quaternion rest;
        readonly float[] driven = new float[Corners + 1];     // metres from the start to each corner
        int slot;

        public Transform Boat => boat;

        public void Init(WaterSurface w, int wakeSlot)
        {
            water = w;
            slot = wakeSlot;
            rest = boat.rotation;
            for (int i = 1; i <= Corners; i++) driven[i] = driven[i - 1] + (On(AngleOf(i)) - On(AngleOf(i - 1))).magnitude;
        }

        float AngleOf(float corner) => (start + corner * 360f / Corners) * Mathf.Deg2Rad;
        Vector3 On(float angle) => new Vector3(Mathf.Cos(angle) * size.x, 0f, Mathf.Sin(angle) * size.y);

        /// <summary>Where on the oval it is at that time of the WorldClock, radians. Nothing is added up, so two windows with the same clock agree.</summary>
        float AngleAt(float time)
        {
            float round = driven[Corners];
            if (round < 1f) return AngleOf(0f);
            float way = Mathf.Repeat(time * speed, round);
            int i = System.Array.BinarySearch(driven, way);
            i = Mathf.Clamp(i < 0 ? ~i - 1 : i, 0, Corners - 1);
            return AngleOf(i + Mathf.InverseLerp(driven[i], driven[i + 1], way));
        }

        void Update()
        {
            if (water == null) return;
            float angle = AngleAt(WorldClock.Now);
            var way = new Vector3(-Mathf.Sin(angle) * size.x, 0f, Mathf.Cos(angle) * size.y).normalized;
            var at = transform.position + On(angle);
            water.Carry(boat, at, way, halfLength, lift, heel, Quaternion.LookRotation(way) * rest);
            water.Wake(slot, at - way * (halfLength * 0.8f), way, wakeLength, wakeWidth * 0.5f, wakeStrength);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.35f, 0.75f, 1f);
            Vector3 Corner(int i) => transform.position + On(i * Mathf.PI / 24f);
            for (int i = 0; i < 48; i++) Gizmos.DrawLine(Corner(i), Corner(i + 1));
        }
    }
}
