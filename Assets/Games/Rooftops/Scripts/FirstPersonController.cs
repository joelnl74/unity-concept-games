using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    /// <summary>Walk-and-look controller for the rooftops (CharacterController, legacy input axes).</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public Light Headlamp { get; private set; }
        public bool InputEnabled;
        public float SpeedMult = 1f;
        public float LookSensitivity = 2.2f;
        public bool Grounded => cc.isGrounded;
        public float Height => cc.height;

        CharacterController cc;
        float yaw, pitch, bob, verticalVel;
        Vector3 camBase = new Vector3(0f, 1.62f, 0f);
        const float WalkSpeed = 3.2f, RunMult = 1.6f, Gravity = -18f, JumpSpeed = 6.2f;

        public void Init(Vector3 position, float startYaw)
        {
            gameObject.layer = 2; // Ignore Raycast, so the brush ray never hits our own capsule
            cc = GetComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.35f;
            cc.skinWidth = 0.04f;

            var camGo = new GameObject("PlayerCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = camBase;
            Cam = camGo.AddComponent<Camera>();
            Cam.fieldOfView = 72f;
            Cam.nearClipPlane = 0.03f;
            Cam.farClipPlane = 220f;
            Cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();

            var lampGo = new GameObject("Headlamp");
            lampGo.transform.SetParent(camGo.transform, false);
            lampGo.transform.localPosition = new Vector3(0.12f, 0.1f, 0f);
            Headlamp = lampGo.AddComponent<Light>();
            Headlamp.type = LightType.Spot;
            Headlamp.color = new Color(1f, 0.93f, 0.8f);
            Headlamp.intensity = 2.4f * Make.LightScale;
            Headlamp.range = 16f;
            Headlamp.spotAngle = 58f;
            Headlamp.innerSpotAngle = 30f;
            Headlamp.shadows = LightShadows.Soft;

            Teleport(position, startYaw);
        }

        public void Teleport(Vector3 position, float newYaw)
        {
            cc.enabled = false;
            transform.position = position;
            cc.enabled = true;
            yaw = newYaw;
            pitch = 8f;
            verticalVel = 0f;
            Apply();
        }

        void Apply()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Vector3 move = Vector3.zero;
            bool jump = false, run = false;
            if (InputEnabled)
            {
                yaw += Input.GetAxisRaw("Mouse X") * LookSensitivity;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * LookSensitivity, -85f, 88f);
                move = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
                if (move.sqrMagnitude > 1f) move.Normalize();
                jump = Input.GetKeyDown(KeyCode.Space);
                run = Input.GetKey(KeyCode.LeftShift);
            }
            Apply();

            var world = transform.TransformDirection(move) * WalkSpeed * SpeedMult * (run ? RunMult : 1f);
            if (cc.isGrounded)
            {
                verticalVel = -2f;
                if (jump) verticalVel = JumpSpeed;
            }
            verticalVel += Gravity * dt;
            world.y = verticalVel;
            cc.Move(world * dt);

            // gentle head bob while walking
            float speed = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            if (cc.isGrounded && speed > 0.3f) bob += dt * speed * 2.6f;
            float b = Mathf.Sin(bob) * 0.035f * Mathf.Clamp01(speed / 3f);
            Cam.transform.localPosition = camBase + new Vector3(0f, b, 0f);
        }
    }
}
