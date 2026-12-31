using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Stands behind a counter: looks at the nearest orangutan, waves when one comes in and nods after a sale. It has no plans
    /// and nothing to steal, so it is no Townsperson, and a shared town sends nothing about it.
    /// </summary>
    public sealed class Shopkeeper : MonoBehaviour
    {
        private const float NodTime = 0.7f;

        [Header("Parts of the model")]
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField, Tooltip("Left, then right.")]
        private Transform[] arms = new Transform[2];
        [SerializeField, Tooltip("Left, then right.")]
        private Transform[] forearms = new Transform[2];
        [SerializeField, Tooltip("Shown most of the time.")]
        private GameObject calmFace;
        [SerializeField, Tooltip("Shown while waving and after a sale.")]
        private GameObject happyFace;

        [Header("How it behaves")]
        [SerializeField, Min(1f), Tooltip("Looks at an orangutan within this distance, metres.")]
        private float looksWithin = 7f;
        [SerializeField, Min(1f), Tooltip("Waves when one comes this close, metres.")]
        private float wavesWithin = 4.5f;
        [SerializeField, Min(0.5f), Tooltip("Seconds.")]
        private float waveTime = 1.8f;
        [SerializeField, Range(10f, 90f), Tooltip("How far the head turns, degrees.")]
        private float neck = 65f;

        private readonly Quaternion[] rest = new Quaternion[6];
        private float yaw;
        private float wavedAt = -100f;
        private float noddedAt = -100f;
        private bool wasNear;

        public bool IsWaving => Time.time - wavedAt < waveTime;

        /// <summary>Something was bought or sold.</summary>
        public void Thank() => noddedAt = Time.time;

        private void Awake()
        {
            rest[0] = torso.localRotation;
            rest[1] = head.localRotation;
            for (int i = 0; i < 2; i++)
            {
                rest[2 + i] = arms[i].localRotation;
                rest[4 + i] = forearms[i].localRotation;
            }
        }

        private void Update()
        {
            SandboxGame game = SandboxGame.Instance;
            if (game == null || game.Everyone.Count == 0)
            {
                return;
            }
            Vector3 to = game.NearestOrangutan(transform.position).transform.position - transform.position;
            float gap = to.magnitude;
            bool isNear = gap < wavesWithin;
            if (isNear && !wasNear)
            {
                wavedAt = Time.time;
            }
            wasNear = isNear || wasNear && gap < looksWithin;

            Vector3 local = transform.InverseTransformDirection(to);
            float wanted = gap < looksWithin ? Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -neck, neck) : 0f;
            yaw = Mathf.Lerp(yaw, wanted, 1f - Mathf.Exp(-6f * Time.deltaTime));
            float nod = Mathf.Clamp01((Time.time - noddedAt) / NodTime);
            float bow = 16f * Mathf.Sin(nod * Mathf.PI);
            float breath = Mathf.Sin(Time.time * 1.7f);

            torso.localRotation = rest[0] * Quaternion.Euler(1.5f + breath * 0.8f + bow * 0.4f, yaw * 0.2f, 0f);
            head.localRotation = rest[1] * Quaternion.Euler(bow, yaw * 0.8f, 0f);
            bool isHappy = IsWaving || nod < 1f;
            calmFace.SetActive(!isHappy);
            happyFace.SetActive(isHappy);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                bool isWave = i == 1 && IsWaving;
                // at ease the hands are near the counter; the right one waves
                Quaternion upper = isWave ? Quaternion.Euler(-12f, 0f, side * -118f) : Quaternion.Euler(-22f, 0f, side * -9f);
                Quaternion lower = isWave ? Quaternion.Euler(-46f, 0f, 26f * Mathf.Sin(Time.time * 11f)) : Quaternion.Euler(-58f + breath * 2f, 0f, 0f);
                float ease = 1f - Mathf.Exp(-14f * Time.deltaTime);
                arms[i].localRotation = Quaternion.Slerp(arms[i].localRotation, rest[2 + i] * upper, ease);
                forearms[i].localRotation = Quaternion.Slerp(forearms[i].localRotation, rest[4 + i] * lower, ease);
            }
        }
    }
}
