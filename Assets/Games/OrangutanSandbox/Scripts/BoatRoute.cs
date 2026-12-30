using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Sails one boat round an oval, with a wake. The middle of the oval is where this object stands.</summary>
    public class BoatRoute : MonoBehaviour
    {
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
        float angle;
        int slot;

        public Transform Boat => boat;

        public void Init(WaterSurface w, int wakeSlot)
        {
            water = w;
            slot = wakeSlot;
            rest = boat.rotation;
            angle = start * Mathf.Deg2Rad;
        }

        void Update()
        {
            if (water == null) return;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            var step = new Vector3(-sin * size.x, 0f, cos * size.y);
            angle += speed / Mathf.Max(1f, step.magnitude) * Time.deltaTime;
            var way = step.normalized;
            var at = transform.position + new Vector3(cos * size.x, 0f, sin * size.y);
            water.Carry(boat, at, way, halfLength, lift, heel, Quaternion.LookRotation(way) * rest);
            water.Wake(slot, at - way * (halfLength * 0.8f), way, wakeLength, wakeWidth * 0.5f, wakeStrength);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.35f, 0.75f, 1f);
            Vector3 On(int i) => transform.position + new Vector3(Mathf.Cos(i * Mathf.PI / 24f) * size.x, 0f, Mathf.Sin(i * Mathf.PI / 24f) * size.y);
            for (int i = 0; i < 48; i++) Gizmos.DrawLine(On(i), On(i + 1));
        }
    }
}
