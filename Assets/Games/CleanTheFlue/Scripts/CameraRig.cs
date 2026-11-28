using ConceptGames;
using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>
    /// Front-on diorama camera. Scroll to zoom, W/S (or arrows, or right-drag) to move along the chimney.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        public bool InputEnabled = true;

        Vector2 focus = new Vector2(0f, 4.4f);
        Vector2 focusTarget;
        float distance = 15f, distanceTarget = 15f;
        float shake;
        const float FocusZ = 3f;
        static readonly Vector2 FocusMin = new Vector2(-5f, 1.2f), FocusMax = new Vector2(5f, 8.6f);
        const float MinDist = 3.5f, MaxDist = 16f;

        public void Init()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.fieldOfView = 48f;
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 200f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.06f, 0.07f, 0.14f);
            Cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            focusTarget = focus;
            Apply();
        }

        /// <summary>Smoothly move to a framing (used for the intro dolly-in).</summary>
        public void FrameTo(float y, float dist)
        {
            focusTarget = new Vector2(focusTarget.x, Mathf.Clamp(y, FocusMin.y, FocusMax.y));
            distanceTarget = Mathf.Clamp(dist, MinDist, MaxDist);
        }

        public void Shake(float amount) { if (ConceptSettings.ScreenShake) shake = Mathf.Max(shake, amount); }

        void Update()
        {
            if (InputEnabled && !ConceptRuntime.Paused)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (Mathf.Abs(scroll) > 0.01f) distanceTarget = Mathf.Clamp(distanceTarget * (1f - scroll * 0.1f), MinDist, MaxDist);

                float speed = 0.55f * distance * Time.deltaTime;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) focusTarget.y += speed;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) focusTarget.y -= speed;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) focusTarget.x -= speed;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) focusTarget.x += speed;
                if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
                {
                    float k = distance * 0.0022f;
                    focusTarget -= new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * k * 12f;
                }
                focusTarget = Vector2.Max(FocusMin, Vector2.Min(FocusMax, focusTarget));
            }

            float t = 1f - Mathf.Exp(-6f * Time.deltaTime);
            focus = Vector2.Lerp(focus, focusTarget, t);
            distance = Mathf.Lerp(distance, distanceTarget, t);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 0.6f);
            Apply();
        }

        void Apply()
        {
            if (Cam == null) return;
            var look = new Vector3(focus.x, focus.y, FocusZ);
            // a slight downward tilt reads better than dead-on
            var pos = look + new Vector3(0f, distance * 0.08f, -distance);
            if (shake > 0f) pos += (Vector3)Random.insideUnitCircle * shake * 0.05f;
            Cam.transform.position = pos;
            Cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
        }
    }
}
