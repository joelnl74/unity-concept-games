using UnityEngine;
using UnityEngine.EventSystems;

namespace CleanTheFlue
{
    /// <summary>
    /// The player's hand brush: hold the left mouse button over the soot to scrub.
    /// Also handles clicking the sack and the ring, and drives the draught gauge (a "metal detector"
    /// that reads stronger as the brush nears the lost ring).
    /// </summary>
    public class BrushController : MonoBehaviour
    {
        GameBootstrap game;
        Camera cam;
        Transform cursor;
        Material cursorMat;
        float spin;
        float tickTimer;

        public float GaugeReading { get; private set; }
        public bool OverWork { get; private set; }
        public bool HoveringSack { get; private set; }
        public bool HoveringRing { get; private set; }
        public float SecondsBrushing { get; private set; }

        public void Init(GameBootstrap game, Camera cam)
        {
            this.game = game;
            this.cam = cam;
            cursorMat = GameAssets.Transparent("brush_cursor", new Color(1f, 0.92f, 0.75f, 0.9f));
            cursor = Make.Prim(PrimitiveType.Quad, "BrushCursor", transform, Vector3.zero, Vector3.one, cursorMat).transform;
            cursor.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cursor.gameObject.SetActive(false);
        }

        void Update()
        {
            HoveringSack = HoveringRing = false;
            OverWork = false;
            bool playing = game.Phase == GamePhase.Playing && !game.InputBlocked;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!playing || overUI)
            {
                cursor.gameObject.SetActive(false);
                game.Audio.SetBrush(0f, 1f);
                GaugeReading = Mathf.MoveTowards(GaugeReading, 0f, Time.deltaTime);
                return;
            }

            var column = game.Column;
            float radius = game.Upgrades.Value(UpgradeId.Brush);
            float power = game.Upgrades.Value(UpgradeId.Bristles);
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);

            Vector3 point;
            bool havePoint = false;
            if (Physics.Raycast(ray, out var hit, 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponent<SootSack>() != null) HoveringSack = true;
                else if (hit.collider.GetComponent<LostRing>() != null) HoveringRing = true;
            }

            if (HoveringSack || HoveringRing)
            {
                point = hit.point;
                if (Input.GetMouseButtonDown(0))
                {
                    if (HoveringSack) game.SellSoot();
                    else game.CollectRing();
                }
                ShowCursor(point, 0.12f, false);
                game.Audio.SetBrush(0f, 1f);
                return;
            }

            if (hit.collider != null && column.IsSoot(hit.collider))
            {
                point = hit.point;
                havePoint = true;
            }
            else
            {
                // through a cleared hole (or past the edge): slide the brush on the flue's middle plane
                var plane = new Plane(Vector3.back, new Vector3(0, 0, column.WorkPlaneZ));
                if (plane.Raycast(ray, out float enter))
                {
                    point = ray.GetPoint(enter);
                    havePoint = column.ContainsPoint(point, radius * 0.6f);
                }
                else point = Vector3.zero;
            }

            OverWork = havePoint;
            UpdateGauge(havePoint ? point : (Vector3?)null);

            if (!havePoint)
            {
                cursor.gameObject.SetActive(false);
                game.Audio.SetBrush(0f, 1f);
                return;
            }

            bool scrubbing = Input.GetMouseButton(0);
            int touched = 0;
            if (scrubbing)
            {
                // scrub a sphere pushed slightly into the soot
                touched = column.Scrub(point + Vector3.forward * radius * 0.35f, radius, power, Time.deltaTime);
                SecondsBrushing += Time.deltaTime;
            }
            spin += Time.deltaTime * (scrubbing ? 540f : 40f);
            ShowCursor(point, radius, scrubbing);
            game.Audio.SetBrush(touched > 0 ? 1f : 0f, 0.9f + Mathf.Min(power, 6f) * 0.05f);
        }

        void ShowCursor(Vector3 point, float radius, bool scrubbing)
        {
            cursor.gameObject.SetActive(true);
            var toCam = (cam.transform.position - point).normalized;
            cursor.position = point + toCam * 0.45f; // in front of the lumps so it isn't clipped
            cursor.rotation = Quaternion.LookRotation(-toCam, Vector3.up) * Quaternion.Euler(0, 0, spin);
            float wobble = scrubbing ? 1f + Mathf.Sin(Time.time * 40f) * 0.04f : 1f;
            cursor.localScale = Vector3.one * radius * 2.3f * wobble;
            cursorMat.color = scrubbing ? new Color(1f, 0.85f, 0.55f, 1f) : new Color(1f, 0.95f, 0.85f, 0.75f);
        }

        void UpdateGauge(Vector3? point)
        {
            var ring = game.Ring;
            float target = 0f;
            if (point.HasValue && ring != null && !ring.Collected)
            {
                float d = Vector3.Distance(new Vector3(point.Value.x, point.Value.y, 0), new Vector3(ring.WorldPos.x, ring.WorldPos.y, 0));
                target = Mathf.Clamp01(1f - d / 2.2f);
                target *= target;
            }
            GaugeReading = Mathf.MoveTowards(GaugeReading, target, Time.deltaTime * 2.5f);

            if (GaugeReading > 0.05f)
            {
                tickTimer -= Time.deltaTime;
                if (tickTimer <= 0f)
                {
                    game.Audio.Play("tick", 0.25f + GaugeReading * 0.5f, 0f, 0.9f + GaugeReading * 0.6f);
                    tickTimer = Mathf.Lerp(0.9f, 0.07f, GaugeReading);
                }
            }
        }
    }
}
