using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// The bay: a moving sheet of water that other things can float on (Height), stir up (Ring) and leave a wake in (Wake).
    /// Water.shader draws it and adds up the same waves, which it gets from here, so boats sit on what you see. Colours and
    /// clarity are on the Water material. The height of this object is the height of still water.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class WaterSurface : MonoBehaviour
    {
        const int WaveCount = 5, RingCount = 12, WakeCount = 4;      // array sizes in Water.shader
        const float RingLife = 5f, Gravity = 9.81f;

        [Serializable]
        struct Wave
        {
            [Tooltip("Where it runs to, seen from above: x is east, y is north.")] public Vector2 direction;
            [Tooltip("From crest to crest, m.")] public float length;
            [Tooltip("Above still water, m.")] public float height;
        }

        [Tooltip("The first five are added up. Keep their heights together below 0.3 m, or the water comes over the boardwalk.")]
        [SerializeField] Wave[] waves =
        {
            new Wave { direction = new Vector2(0.62f, 0.78f), length = 27f, height = 0.090f },
            new Wave { direction = new Vector2(-0.38f, 0.92f), length = 16.5f, height = 0.060f },
            new Wave { direction = new Vector2(0.94f, 0.34f), length = 10.3f, height = 0.040f },
            new Wave { direction = new Vector2(0.18f, -0.98f), length = 7.1f, height = 0.024f },
            new Wave { direction = new Vector2(-0.86f, 0.51f), length = 5.2f, height = 0.016f }
        };
        [Tooltip("1 is as fast as real waves of this length.")]
        [SerializeField, Range(0f, 2f)] float waveSpeed = 0.72f;

        [Header("Props that fall in")]
        [Tooltip("Seconds a prop bobs about before it is put back where it belongs.")]
        [SerializeField, Min(0f)] float floatTime = 12f;
        [Tooltip("How far its middle rides above the water, m.")]
        [SerializeField] float floatHeight = 0.08f;

        readonly Vector4[] shape = new Vector4[WaveCount], phase = new Vector4[WaveCount];
        readonly Vector4[] rings = new Vector4[RingCount], wakes = new Vector4[WakeCount], wakeSize = new Vector4[WakeCount];
        readonly float[] ringAt = new float[RingCount];
        int nextRing;

        static readonly int WavesId = Shader.PropertyToID("_WaterWaves"), PhaseId = Shader.PropertyToID("_WaterPhase"),
            RingsId = Shader.PropertyToID("_WaterRings"), WakesId = Shader.PropertyToID("_WaterWakes"), WakeSizeId = Shader.PropertyToID("_WaterWakeSize"),
            TimeId = Shader.PropertyToID("_WaterTime"), PlainId = Shader.PropertyToID("_WaterPlain");

        public float Level => transform.position.y;
        public float FloatTime => floatTime;
        public float FloatHeight => floatHeight;

        public void Init()
        {
            for (int i = 0; i < RingCount; i++) ringAt[i] = -RingLife * 2f;
            Plain(false);
            Push();
        }

        /// <summary>Height of the bay at a point on the map right now.</summary>
        public float Height(float x, float z)
        {
            float y = Level;
            for (int i = 0; i < WaveCount; i++) y += Mathf.Sin((x * shape[i].x + z * shape[i].y) * shape[i].z + phase[i].x) * shape[i].w;
            return y;
        }

        /// <summary>Sets something on the water: lifted by the wave under it and tipped along the slope from bow to stern.</summary>
        public void Carry(Transform t, Vector3 at, Vector3 way, float halfLength, float lift, float heel, Quaternion rest)
        {
            var side = new Vector3(way.z, 0f, -way.x);
            float halfWidth = halfLength * 0.4f;
            float bow = HeightAt(at + way * halfLength), stern = HeightAt(at - way * halfLength), right = HeightAt(at + side * halfWidth), left = HeightAt(at - side * halfWidth);
            float pitch = -Mathf.Atan2(bow - stern, 2f * halfLength) * Mathf.Rad2Deg, roll = Mathf.Atan2(right - left, 2f * halfWidth) * Mathf.Rad2Deg * 0.7f + heel;
            at.y = (bow + stern + left + right) * 0.25f + lift;
            t.SetPositionAndRotation(at, Quaternion.AngleAxis(pitch, side) * Quaternion.AngleAxis(roll, way) * rest);
        }

        float HeightAt(Vector3 p) => Height(p.x, p.z);

        /// <summary>Something fell in: rings spread from here. 1 is about an orangutan.</summary>
        public void Ring(Vector3 p, float strength)
        {
            rings[nextRing] = new Vector4(p.x, p.z, 0f, strength);
            ringAt[nextRing] = WorldClock.Now;
            nextRing = (nextRing + 1) % RingCount;
        }

        /// <summary>The trail of a moving boat, from its stern. There is room for four; strength 0 switches one off.</summary>
        public void Wake(int slot, Vector3 stern, Vector3 heading, float length, float halfWidth, float strength)
        {
            if (slot >= WakeCount) return;
            wakes[slot] = new Vector4(stern.x, stern.z, heading.x, heading.z);
            wakeSize[slot] = new Vector4(length, halfWidth, strength, 0f);
        }

        /// <summary>For the map picture, which is taken by a camera that cannot look into the water.</summary>
        public void Plain(bool on) => Shader.SetGlobalFloat(PlainId, on ? 1f : 0f);

        void Update() => Push();

        void Push()
        {
            float t = WorldClock.Now;
            for (int i = 0; i < WaveCount; i++)
            {
                if (i >= waves.Length) { shape[i] = Vector4.zero; continue; }
                var d = waves[i].direction.normalized;
                float k = 2f * Mathf.PI / Mathf.Max(0.5f, waves[i].length);
                shape[i] = new Vector4(d.x, d.y, k, waves[i].height);
                phase[i].x = Mathf.Repeat(-t * Mathf.Sqrt(Gravity * k) * waveSpeed, 2f * Mathf.PI);
            }
            for (int i = 0; i < RingCount; i++)
            {
                rings[i].z = t - ringAt[i];
                if (rings[i].z > RingLife) rings[i].w = 0f;
            }
            Shader.SetGlobalVectorArray(WavesId, shape);
            Shader.SetGlobalVectorArray(PhaseId, phase);
            Shader.SetGlobalVectorArray(RingsId, rings);
            Shader.SetGlobalVectorArray(WakesId, wakes);
            Shader.SetGlobalVectorArray(WakeSizeId, wakeSize);
            Shader.SetGlobalFloat(TimeId, t);
        }
    }
}
