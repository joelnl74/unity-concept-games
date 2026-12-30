using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Third-person camera. The mouse always wins; left alone it drifts behind the direction of travel.</summary>
    public class ChaseCamera : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public float Yaw { get; set; } = 90f;
        public float Pitch { get; set; } = 10f;
        public Vector3 Forward => Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward;

        SandboxGame game;
        Vector3 focus, focusVel;
        float dist = 5f, mouseIdle, shake;

        public void Init(SandboxGame g)
        {
            game = g;
            gameObject.tag = "MainCamera";
            Cam = gameObject.AddComponent<Camera>();
            Cam.nearClipPlane = 0.12f;
            Cam.farClipPlane = 1100f;
            Cam.fieldOfView = 62f;
            gameObject.AddComponent<AudioListener>();
            focus = g.Ape.Centre;
        }

        public void Shake(float amount) { if (ConceptSettings.ScreenShake) shake = Mathf.Max(shake, amount); }

        public void Snap() { focus = game.Ape.Centre; focusVel = Vector3.zero; }

        /// <summary>True when something hides the orangutan. Posts and bars are ignored, or every swing would jolt the camera.</summary>
        bool Wall(Quaternion rot, float want, out float clear)
        {
            clear = want;
            var back = rot * Vector3.back;
            // hidden means that no part of the body can be seen from there
            var eye = focus + back * want;
            var body = game.Ape.Centre;
            bool seen = false;
            for (int i = 0; i < 5 && !seen; i++)
            {
                var p = body + rot * new Vector3(i == 1 ? -0.25f : i == 2 ? 0.25f : 0f, i == 3 ? 0.55f : i == 4 ? -0.4f : 0f, 0f);
                // both ways, because thin roofs such as awnings only stop rays from above
                seen = !Physics.Linecast(p, eye, Layers.World, QueryTriggerInteraction.Ignore) && !Physics.Linecast(eye, p, Layers.World, QueryTriggerInteraction.Ignore);
            }
            if (!seen)
            {
                if (Physics.SphereCast(body, 0.15f, back, out var hit, want, Layers.World, QueryTriggerInteraction.Ignore)) clear = hit.distance;
                if (Physics.Linecast(eye, body, out hit, Layers.World, QueryTriggerInteraction.Ignore)) clear = Mathf.Min(clear, (body - hit.point).magnitude - 0.3f);
                return true;
            }
            // never end up inside something, even if it is narrow
            if (!Physics.CheckSphere(eye, 0.2f, Layers.World, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.SphereCast(focus, 0.2f, back, out var near, want, Layers.World, QueryTriggerInteraction.Ignore)) clear = near.distance;
            return true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var ape = game.Ape;
            if (!game.InputBlocked && !ape.ExternalInput)
            {
                float mx = Input.GetAxisRaw("Mouse X") * 2.1f, my = Input.GetAxisRaw("Mouse Y") * 1.7f;
                Yaw += mx;
                Pitch = Mathf.Clamp(Pitch - my, -38f, 68f);
                mouseIdle = Mathf.Abs(mx) + Mathf.Abs(my) > 0.05f ? 0f : mouseIdle + dt;
            }

            var v = ape.Velocity;
            var flat = new Vector3(v.x, 0f, v.z);
            bool driving = ape.State == ApeState.Cart;
            bool flying = ape.State == ApeState.Swing || ape.State == ApeState.Reach || ape.State == ApeState.Air;
            if (mouseIdle > (driving ? 0.7f : 1.4f) && flat.magnitude > 2.5f && ape.State != ApeState.Swing)
            {
                var dir = driving && Vector3.Dot(flat, game.Cart.transform.forward) > 0f ? game.Cart.transform.forward : flat;
                float want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float off = Mathf.DeltaAngle(Yaw, want);
                if (Mathf.Abs(off) < 150f) Yaw += off * (1f - Mathf.Exp(-(driving ? 2.4f : 0.9f) * dt));
                Pitch = Mathf.Lerp(Pitch, driving ? 13f : 9f, 1f - Mathf.Exp(-0.9f * dt));
            }

            var target = ape.Centre + Vector3.up * (driving ? 0.85f : 0.5f) + Vector3.ClampMagnitude(flat * 0.05f, 0.6f);
            focus = Vector3.SmoothDamp(focus, target, ref focusVel, driving ? 0.05f : 0.09f, 200f, dt);
            if ((focus - target).sqrMagnitude > 64f) focus = target;

            float wantDist = driving ? 5.6f + Mathf.Clamp(v.magnitude * 0.08f, 0f, 1f) : flying ? 5.0f : 3.9f;
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var shoulder = focus + rot * new Vector3(driving ? 0f : 0.35f, 0f, 0f);
            if (Wall(rot, wantDist, out float clear)) dist = Mathf.Min(dist, Mathf.Max(0.9f, clear));
            else dist = Mathf.Lerp(dist, wantDist, 1f - Mathf.Exp(-4f * dt));
            if (dist > wantDist) dist = Mathf.Lerp(dist, wantDist, 1f - Mathf.Exp(-6f * dt));

            shake = Mathf.MoveTowards(shake, 0f, dt * 1.1f);
            var jitter = new Vector3(Mathf.PerlinNoise(Time.time * 31f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 29f) - 0.5f, 0f) * shake;
            transform.SetPositionAndRotation(shoulder + rot * (Vector3.back * dist + jitter), rot);
            float fov = 60f + Mathf.Clamp(v.magnitude - 5f, 0f, 10f) * 1.2f;
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, 1f - Mathf.Exp(-3f * dt));
        }
    }
}
