using System;
using ConceptGames;
using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>
    /// Diorama camera, slightly turned so the cutaway reads as a 3D house. While playing it follows the
    /// highest remaining soot so the work area fills the screen; scroll, W/S/A/D or right-drag take over
    /// for a few seconds, then it eases back.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public bool InputEnabled = true;
        /// <summary>World height to keep framed while playing (null = no auto-follow).</summary>
        public Func<float> FollowHeight;

        Vector2 focus = new Vector2(0f, 4.4f);
        Vector2 focusTarget;
        float distance = 15f, distanceTarget = 15f;
        float shake;
        float manualTimer;
        const float FocusZ = 3f;
        const float Yaw = -11f;       // degrees; a slight turn shows the cutaway's depth
        const float Pitch = 7f;       // degrees looking down
        const float ManualHold = 4f;  // seconds the camera stays where the player put it
        static readonly Vector2 FocusMin = new Vector2(-5f, 1.0f), FocusMax = new Vector2(5f, 8.8f);
        const float MinDist = 3.5f, MaxDist = 16f;

        public void Init()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.fieldOfView = 40f;
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 200f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.04f, 0.05f, 0.1f);
            Cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            focusTarget = focus;
            Apply();
        }

        /// <summary>Smoothly move to a framing (used for the intro dolly-in).</summary>
        public void FrameTo(float y, float dist)
        {
            focusTarget = new Vector2(0f, Mathf.Clamp(y, FocusMin.y, FocusMax.y));
            distanceTarget = Mathf.Clamp(dist, MinDist, MaxDist);
        }

        public void Shake(float amount) { if (ConceptSettings.ScreenShake) shake = Mathf.Max(shake, amount); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (InputEnabled && !ConceptRuntime.Paused)
            {
                bool moved = false;
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    distanceTarget = Mathf.Clamp(distanceTarget * (1f - scroll * 0.1f), MinDist, MaxDist);
                    moved = true;
                }

                float speed = 0.55f * distance * dt;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) { focusTarget.y += speed; moved = true; }
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) { focusTarget.y -= speed; moved = true; }
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) { focusTarget.x -= speed; moved = true; }
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) { focusTarget.x += speed; moved = true; }
                if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
                {
                    float k = distance * 0.0022f;
                    var delta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * k * 12f;
                    if (delta.sqrMagnitude > 0f) { focusTarget -= delta; moved = true; }
                }
                if (moved) manualTimer = ManualHold;
                else manualTimer -= dt;

                // ease back to the work: keep the top of the soot in the upper part of the frame
                if (manualTimer <= 0f && FollowHeight != null)
                {
                    float visibleHalf = distance * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    float wanted = FollowHeight() - visibleHalf * 0.35f;
                    focusTarget.y = Mathf.Lerp(focusTarget.y, wanted, 1f - Mathf.Exp(-1.5f * dt));
                    focusTarget.x = Mathf.Lerp(focusTarget.x, 0f, 1f - Mathf.Exp(-1.5f * dt));
                }
                focusTarget = Vector2.Max(FocusMin, Vector2.Min(FocusMax, focusTarget));
            }

            float t = 1f - Mathf.Exp(-6f * dt);
            focus = Vector2.Lerp(focus, focusTarget, t);
            distance = Mathf.Lerp(distance, distanceTarget, t);
            shake = Mathf.MoveTowards(shake, 0f, dt * 0.6f);
            Apply();
        }

        void Apply()
        {
            if (Cam == null) return;
            var look = new Vector3(focus.x, focus.y, FocusZ);
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var pos = look - rot * Vector3.forward * distance;
            if (shake > 0f) pos += (Vector3)UnityEngine.Random.insideUnitCircle * shake * 0.05f;
            Cam.transform.position = pos;
            Cam.transform.rotation = rot;
        }
    }
}
