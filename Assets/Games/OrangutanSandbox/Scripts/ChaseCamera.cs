using ConceptGames;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Third-person camera. The player's hand always wins; once it has been still for a moment the camera eases back. In the air
    /// it turns towards the next hold (or the cart), otherwise it drifts behind the direction of travel.
    /// </summary>
    [DefaultExecutionOrder(50)]     // after the orangutan has moved, before the HUD projects its markers
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        [SerializeField] ChaseCameraConfig config;

        /// <summary>Free space kept around the camera. Larger than the distance to the corner of the near plane.</summary>
        public const float Radius = 0.25f;
        const float Post = 0.25f;           // things thinner than twice this may pass between camera and orangutan
        const float Gap = 0.2f;             // extra space to a wall after stepping aside, so that a small turn does not touch it


        public Camera Cam { get; private set; }


        public float Yaw { get; set; } = 90f;
        public float Pitch { get; set; } = 10f;
        public Vector3 Forward => Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward;
        /// <summary>True while the camera is turning towards the next hold by itself.</summary>
        public bool Leading { get; private set; }
        /// <summary>True when the camera is so close that the orangutan is not drawn.</summary>
        public bool BodyHidden { get; private set; }
        /// <summary>Turn of the view in degrees per frame for tests, used when the orangutan has external input.</summary>
        public Vector2 ExternalLook;

        SandboxGame game;
        Vector3 focus, focusVel;
        float dist = 5f, side = 0.35f, mouseIdle, shake, ease, yawVel, pitchVel, detourAt;
        float squeezedFor, keptDist;        // seconds without room for the normal distance, and the distance before that
        Vector3 keptOffset, lastPos;
        Vector3 glide, glideVel, lastOffset;    // what is left of a sudden step, in view space, and last frame's offset from the focus
        bool settled;
        float coveredFor;                   // seconds in which the smoothed position did not show the orangutan
        Vector2 detour;                     // yaw and pitch added to see around something
        float shoulder = 1f;                // which side of the orangutan to look past: 1 right, -1 left
        float leadYaw;
        float tilt;                         // pitch added to keep a steep target inside the picture
        Renderer[] looks;

        // changes of angle to try, cheapest first: over the top, around the sides, from below
        static readonly Vector2[] Detours =
        {
            Vector2.zero, new Vector2(0f, 10f), new Vector2(14f, 0f), new Vector2(-14f, 0f), new Vector2(0f, -12f), new Vector2(0f, 20f),
            new Vector2(14f, 12f), new Vector2(-14f, 12f), new Vector2(27f, 0f), new Vector2(-27f, 0f), new Vector2(27f, 14f), new Vector2(-27f, 14f),
            new Vector2(0f, 34f), new Vector2(42f, 6f), new Vector2(-42f, 6f), new Vector2(58f, 8f), new Vector2(-58f, 8f), new Vector2(42f, 26f), new Vector2(-42f, 26f)
        };

        // for a hold straight above or below every direction is as good, so the camera may also go right round to the open side
        static readonly Vector2[] Turns = { new Vector2(90f, 0f), new Vector2(-90f, 0f), new Vector2(125f, 0f), new Vector2(-125f, 0f), new Vector2(180f, 0f) };

        static readonly Vector3[] Ways = MakeWays();

        static Vector3[] MakeWays()
        {
            var all = new System.Collections.Generic.List<Vector3>();
            for (int z = -1; z <= 1; z++)
                for (int y = 1; y >= -1; y--)
                    for (int x = 1; x >= -1; x--)
                        if (x != 0 || y != 0 || z != 0) all.Add(new Vector3(x, y, z).normalized);
            return all.ToArray();
        }

        public void Init(SandboxGame g)
        {
            game = g;
            Cam = GetComponent<Camera>();
            Yaw = g.Ape.Facing;
            focus = g.Ape.Centre;
        }

        public void Shake(float amount) { if (game.ShakeAllowed) shake = Mathf.Max(shake, amount); }

        public void Snap() { focus = game.Ape.Centre; focusVel = Vector3.zero; yawVel = pitchVel = 0f; detour = Vector2.zero; glide = glideVel = Vector3.zero; settled = false; }

        /// <summary>Another orangutan became the one of this window.</summary>
        public void Follow()
        {
            HideBody(false);
            looks = null;
            Yaw = game.Ape.Facing;
            Snap();
        }

        static float Smooth(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var ape = game.Ape;
            var v = ape.Velocity;
            var flat = new Vector3(v.x, 0f, v.z);
            bool driving = ape.State == ApeState.Cart;
            bool flying = ape.State == ApeState.Swing || ape.State == ApeState.Reach || ape.State == ApeState.Air;

            // while hanging, follow the hold more than the body, so the view does not rock with every swing
            var centre = ape.State == ApeState.Swing ? Vector3.Lerp(ape.Centre, ape.HoldPoint + Vector3.down * 0.85f, 0.65f) : ape.Centre;
            var goal = centre + Vector3.up * (driving ? config.FocusHeightDriving : config.FocusHeight);
            if (ape.State != ApeState.Swing) goal += Vector3.ClampMagnitude(flat * 0.05f, 0.6f);
            focus = Vector3.SmoothDamp(focus, goal, ref focusVel, driving ? 0.05f : flying ? 0.12f : 0.09f, 200f, dt);
            if ((focus - goal).sqrMagnitude > 64f) { focus = goal; glide = glideVel = Vector3.zero; settled = false; }

            float wantDist = driving ? config.DistanceDriving + Mathf.Clamp(v.magnitude * config.DistancePerSpeed, 0f, 1f) : flying ? config.DistanceFlying : config.DistanceOnFoot;
            Turn(ape, flat, goal, driving, flying, wantDist, dt);
            side = Mathf.Lerp(side, driving ? 0f : flying ? config.ShoulderFlying * shoulder : ape.Carried != null ? config.ShoulderAiming : config.ShoulderOnFoot, Smooth(4f, dt));

            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var body = Outside(ape.Centre, rot, out bool moved);
            float clear = Reachable(body, focus, rot, side, wantDist, out var origin);
            dist = clear < dist ? clear : Mathf.Lerp(dist, clear, Smooth(4f, dt));
            float at = PullIn(dist, origin, rot * Vector3.back);
            // on its way out it has to hop over the bar the orangutan hangs from, or it would stay stuck in front of it
            if (at < dist) for (float d = dist; d <= clear; d += 0.1f) if (!Touching(origin + rot * Vector3.back * d)) { at = d; break; }
            dist = at;
            dist = Uncover(dist, origin, rot, ape.Centre, moved);
            var pos = origin + rot * Vector3.back * dist;
            while (dist > 0f && Enclosed(pos)) { dist = Mathf.Max(0f, dist - 0.2f); pos = origin + rot * Vector3.back * dist; }
            if (Touching(pos)) pos = Outside(pos, rot, out _);      // squeezed in between two things

            // when the body swings through the edge of a slab there is no room for a few frames; coming close for that would be a jolt
            var kept = focus + rot * keptOffset;
            squeezedFor = dist < 1.5f ? squeezedFor + dt : 0f;
            if (squeezedFor > 0f && squeezedFor < 0.25f && keptDist > 1.5f && !Touching(kept) && !Enclosed(kept)
                && !Physics.Linecast(lastPos, kept, Layers.World, QueryTriggerInteraction.Ignore) && !Physics.Linecast(kept, lastPos, Layers.World, QueryTriggerInteraction.Ignore))
            {
                pos = kept;
                dist = keptDist;
            }
            else { keptOffset = Quaternion.Inverse(rot) * (pos - focus); keptDist = dist; }
            lastPos = pos;
            pos = Glide(pos, rot, ape.Centre, dt);

            shake = game.ShakeAllowed ? Mathf.MoveTowards(shake, 0f, dt * config.ShakeDecay) : 0f;
            if (shake > 0f)
            {
                var jitter = pos + rot * new Vector3(Mathf.PerlinNoise(Time.time * 31f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 29f) - 0.5f, 0f) * shake;
                if (!Touching(jitter)) pos = jitter;
            }
            transform.SetPositionAndRotation(pos, rot);
            HideBody((pos - ape.Centre).magnitude < 0.95f);

            // opens quickly and closes slowly, otherwise it would pump with every swing
            float fov = config.FieldOfView + config.SpeedWiden * Mathf.InverseLerp(config.SpeedWidenRange.x, config.SpeedWidenRange.y, v.magnitude);
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, fov, Smooth(fov > Cam.fieldOfView ? 3f : 1f, dt));
        }

        /// <summary>
        /// Stepping around scenery moves the camera at once. This keeps the picture where it was and lets the difference
        /// fade, but never through or into anything. Only the position is touched, so the mouse still turns the view at once.
        /// </summary>
        Vector3 Glide(Vector3 pos, Quaternion rot, Vector3 body, float dt)
        {
            var offset = Quaternion.Inverse(rot) * (pos - focus);
            if (settled)
            {
                var step = offset - lastOffset;
                glide -= step - Vector3.ClampMagnitude(step, config.FreeStep * dt);
            }
            lastOffset = offset;
            settled = true;
            glide = Vector3.ClampMagnitude(Vector3.SmoothDamp(glide, Vector3.zero, ref glideVel, config.GlideTime, 60f, dt), 4f);
            if (glide.sqrMagnitude < 0.0001f) return pos;
            // a post or a cart roof that covers it for a few frames is no reason to jump
            bool covered = !Seen(pos + rot * glide, body, rot) && Seen(pos, body, rot);
            coveredFor = covered ? coveredFor + dt : 0f;
            for (float part = 1f; part > 0.05f; part -= 0.1f)
            {
                var p = pos + rot * glide * part;
                if (Touching(p) || Enclosed(p) || coveredFor > 0.15f && !Seen(p, body, rot)) continue;
                if (part < 1f) { glide *= part; glideVel *= part; }
                return p;
            }
            glide = glideVel = Vector3.zero;
            return pos;
        }

        // ------------------------------------------------------------------ where to look
        void Turn(OrangutanController ape, Vector3 flat, Vector3 goal, bool driving, bool flying, float wantDist, float dt)
        {
            bool wasLeading = Leading;
            Leading = false;
            if (game.InputBlocked) return;
            var hand = ape.Input.Current;
            var look = ape.ExternalInput ? ExternalLook : hand.Look;
            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, Mathf.Min(config.MousePitch.x, Pitch), config.MousePitch.y);      // the camera itself may look up further than the mouse
            // a stick that is barely tilted turns less than this in a frame, and still nothing may work against it
            if (Mathf.Abs(look.x) + Mathf.Abs(look.y) > 0.05f || !ape.ExternalInput && hand.IsLooking)
            {
                mouseIdle = ease = yawVel = pitchVel = 0f;
                detour = Vector2.zero;
                return;
            }
            mouseIdle += dt;

            if (flying && LeadPoint(ape, out var next))
            {
                if (mouseIdle < config.MouseRest) return;
                if (!wasLeading) leadYaw = Yaw;
                ease = Mathf.MoveTowards(ease, 1f, dt / 0.6f);
                Leading = true;
                var to = next - (ape.State == ApeState.Reach && ape.Hold != null && next != ape.HoldPoint ? OrangutanController.HangPoint(ape.HoldPoint) + Vector3.up * 0.5f : goal);
                float across = new Vector2(to.x, to.z).magnitude;
                if (across > 1.2f) leadYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;      // straight above or below there is no direction
                float yaw = leadYaw;
                float pitch = config.RestPitch - Mathf.Atan2(to.y, Mathf.Max(across, 1f)) * Mathf.Rad2Deg * 0.6f;
                if (Time.time >= detourAt) 
                {
                    detourAt = Time.time + 0.1f;
                    // choose the angle for the place where the orangutan hangs, not for every swing
                    var there = ape.Hold != null ? OrangutanController.HangPoint(ape.HoldPoint) : ape.Centre;
                    FindDetour(there, ape.State == ApeState.Reach && ape.Hold != null ? there + Vector3.up * 0.5f : goal, next, yaw, pitch, wantDist, across <= 1.2f);
                }
                // hurry when the player cannot see it yet
                var at = Cam.WorldToViewportPoint(next);
                bool inView = at.z > 0f && at.x > 0.05f && at.x < 0.95f && at.y > 0.05f && at.y < 0.95f;
                float slow = Mathf.Lerp(1.1f, inView ? config.LeadTimeInView : config.LeadTime, ease);
                Yaw = Mathf.SmoothDampAngle(Yaw, yaw + detour.x, ref yawVel, slow, inView ? config.LeadTurnInView : config.LeadTurn, dt);
                Pitch = Mathf.SmoothDamp(Pitch, Mathf.Clamp(pitch + detour.y + tilt, config.LeadPitch.x, ape.ReachingCart ? config.DropPitch : config.LeadPitch.y), ref pitchVel, slow, 160f, dt);
                return;
            }

            yawVel = pitchVel = 0f;
            detour = Vector2.zero;
            if (mouseIdle <= (driving ? config.DriftDelayDriving : config.DriftDelay) || flat.magnitude <= 2.5f || ape.State == ApeState.Swing) return;
            var dir = driving && Vector3.Dot(flat, game.Cart.transform.forward) > 0f ? game.Cart.transform.forward : flat;
            float off = Mathf.DeltaAngle(Yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            if (Mathf.Abs(off) < 150f) Yaw += off * Smooth(driving ? config.DriftRateDriving : config.DriftRate, dt);
            Pitch = Mathf.Lerp(Pitch, driving ? config.RestPitchDriving : config.RestPitch, Smooth(driving ? 1.8f : 0.9f, dt));
        }

        /// <summary>What the player is heading for: what Space would use, or in mid-flight what it will use after the grab.</summary>
        bool LeadPoint(OrangutanController ape, out Vector3 p)
        {
            var grip = ape.Target ?? ape.Upcoming;
            if (ape.CartTargeted || ape.UpcomingCart || ape.ReachingCart) p = CartPoint;
            else if (grip != null) p = ape.Target != null ? ape.TargetPoint : ape.UpcomingPoint;
            else if (ape.State == ApeState.Reach) p = ape.ReachPoint;
            else { p = default; return false; }
            return true;
        }

        Vector3 CartPoint => game.Cart.SeatPosition + Vector3.up * 0.7f + game.Cart.Body.linearVelocity * 0.25f;

        /// <summary>
        /// Looks for the smallest change of angle from which the next hold is inside the picture, not behind a wall or the
        /// orangutan, and the camera has room.
        /// </summary>
        void FindDetour(Vector3 centre, Vector3 goal, Vector3 next, float yaw, float pitch, float wantDist, bool steep)
        {
            float best = float.MaxValue, bestTilt = 0f;
            float bestSide = shoulder;
            var body = Outside(centre, Quaternion.Euler(pitch, yaw, 0f), out bool moved);
            var swung = centre + Vector3.ProjectOnPlane(next - centre, Vector3.up).normalized * 0.75f + Vector3.up * 0.4f;
            var pick = Vector2.zero;
            for (float s = shoulder, n = 0; n < 2; s = -s, n++)
            for (int k = 0; k < Detours.Length + (steep ? Turns.Length : 0); k++)
            {
                var d = k < Detours.Length ? Detours[k] : Turns[k - Detours.Length];
                float cost = (k < Detours.Length ? d.magnitude / 14f : 3f + d.magnitude / 90f) - (d == detour ? 0.8f : 0f) + (s == shoulder ? 0f : 3f);
                if (cost >= best) continue;
                float lean = 0f, room = 0f;
                Vector3 eye = default, seen = default;
                for (int i = 0; i < 5; i++)
                {
                    float p = Mathf.Clamp(pitch + d.y + lean, config.LeadPitch.x, config.LeadPitch.y);
                    var rot = Quaternion.Euler(p, yaw + d.x, 0f);
                    room = PullIn(Reachable(body, goal, rot, config.ShoulderFlying * s, wantDist, out var origin), origin, rot * Vector3.back);
                    room = Uncover(room, origin, rot, centre, moved);
                    eye = origin + rot * Vector3.back * room;
                    seen = Quaternion.Inverse(rot) * (next - eye);
                    float up = Mathf.Atan2(seen.y, new Vector2(seen.x, seen.z).magnitude) * Mathf.Rad2Deg;
                    if (Mathf.Abs(up) < 20f) break;
                    lean -= up - Mathf.Sign(up) * 17f;
                }
                float high = Mathf.Abs(Mathf.Atan2(seen.y, seen.z)) * Mathf.Rad2Deg, wide = Mathf.Abs(Mathf.Atan2(seen.x, seen.z)) * Mathf.Rad2Deg;
                if (high > 25f || wide > 36f) cost += 8f;
                cost += Mathf.Max(0f, 2.6f - room) * 3f;
                if (Enclosed(eye)) cost += 12f;
                if (!Sees(eye, next)) cost += 10f;
                if (Near(eye, next, centre, 0.42f) || Near(eye, next, centre + Vector3.up * 0.45f, 0.32f) || Near(eye, next, swung, 0.36f)) cost += 2.5f;
                if (!Seen(eye, centre, Quaternion.Euler(pitch + d.y + lean, yaw + d.x, 0f))) cost += 2f;
                if (cost < best) cost += Crowded(eye, Quaternion.Euler(pitch + d.y + lean, yaw + d.x, 0f)) * 5f;
                if (cost < best) { best = cost; pick = d; bestTilt = lean; bestSide = s; }
            }
            detour = pick;
            tilt = bestTilt;
            shoulder = bestSide;
        }

        /// <summary>Share of the picture taken up by scenery right in front of the lens, such as a sign or an awning.</summary>
        static float Crowded(Vector3 eye, Quaternion rot)
        {
            int hits = 0;
            for (int y = -1; y <= 1; y++)
                for (int x = -2; x <= 2; x++)
                    if (Physics.Raycast(eye, rot * new Vector3(x * 0.42f, y * 0.45f, 1f), 1.9f, Layers.World, QueryTriggerInteraction.Ignore)) hits++;
            return hits / 15f;
        }

        static bool Near(Vector3 a, Vector3 b, Vector3 p, float r)
        {
            float t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return (a + (b - a) * t - p).sqrMagnitude < r * r;
        }

        /// <summary>True when no scenery is between two points. The last bit is ignored because a hold is itself solid.</summary>
        public static bool Sees(Vector3 from, Vector3 to)
        {
            var d = to - from;
            return d.magnitude < 0.5f || !Physics.Raycast(from, d.normalized, d.magnitude - 0.45f, Layers.World, QueryTriggerInteraction.Ignore);
        }

        // ------------------------------------------------------------------ staying out of walls and roofs
        static bool Touching(Vector3 p) => Physics.CheckSphere(p, Radius, Layers.World, QueryTriggerInteraction.Ignore);

        /// <summary>How far back the camera can go. Starts from the body and moves to the shoulder first.</summary>
        static float Reachable(Vector3 centre, Vector3 focusPoint, Quaternion rot, float side, float want, out Vector3 origin)
        {
            origin = Along(centre, focusPoint - centre);
            origin = Along(origin, rot * Vector3.right * side);
            if (Enclosed(origin)) origin = centre;
            var back = rot * Vector3.back;
            float at = 0f, clear = want;
            for (int i = 0; i < 12 && at < want; i++)
            {
                if (!Physics.Raycast(origin + back * at, back, out var hit, want - at + Radius, Layers.World, QueryTriggerInteraction.Ignore)) break;
                at += hit.distance;
                if (!Narrow(origin + back * at, back, rot)) { clear = Mathf.Max(0f, at - Radius); break; }
                at += 0.02f;
            }
            // and back again: awnings are single-sided and only stop rays from above
            at = clear;
            for (int i = 0; i < 12 && at > 0.05f; i++)
            {
                if (!Physics.Raycast(origin + back * at, -back, out var hit, at, Layers.World, QueryTriggerInteraction.Ignore)) break;
                at -= hit.distance;
                if (!Narrow(origin + back * at, -back, rot)) clear = Mathf.Max(0f, at - Radius);
                at -= 0.02f;
            }
            return Ends(origin, back, clear, out float firstEntry) ? Mathf.Max(0f, firstEntry - Radius) : clear;
        }

        /// <summary>True when a line goes into something and does not come out again before its end.</summary>
        static bool Ends(Vector3 from, Vector3 dir, float len, out float first)
        {
            int inside = 0;
            first = len;
            float at = 0f;
            for (int i = 0; i < 12 && at < len && Physics.Raycast(from + dir * at, dir, out var hit, len - at, Layers.World, QueryTriggerInteraction.Ignore); i++)
            {
                at += hit.distance;
                if (i == 0) first = at;
                at += 0.005f;
                inside++;
            }
            at = len;
            for (int i = 0; i < 12 && inside > 0 && at > 0f && Physics.Raycast(from + dir * at, -dir, out var hit, at, Layers.World, QueryTriggerInteraction.Ignore); i++)
            {
                at -= hit.distance + 0.005f;
                inside--;
            }
            return inside > 0;
        }

        /// <summary>True when some part of the orangutan can be seen.</summary>
        static bool Seen(Vector3 eye, Vector3 centre, Quaternion rot)
        {
            bool Shows(float x, float y) => !Physics.Linecast(eye, centre + rot * new Vector3(x, y, 0f), Layers.World, QueryTriggerInteraction.Ignore);
            return Shows(0f, 0f) || Shows(0f, 0.45f) || Shows(0f, -0.4f) || Shows(0.3f, 0.1f) || Shows(-0.3f, 0.1f);
        }

        /// <summary>Moves closer until some part of the orangutan can be seen, for example from above an awning to below it.</summary>
        static float Uncover(float d, Vector3 origin, Quaternion rot, Vector3 centre, bool stuckInWall)
        {
            float start = d;
            while (d > 0.3f)
            {
                var eye = origin + rot * Vector3.back * d;
                if (Seen(eye, centre, rot)) return d;
                d -= 0.25f;
                if (stuckInWall && d < 1.5f) return start;      // it cannot be seen from anywhere, so keep the wide view
            }
            return Mathf.Max(0f, d);
        }

        /// <summary>
        /// The body itself, or when it leans into a wall, slab or railing while hanging, the most open spot beside it.
        /// </summary>
        static Vector3 Outside(Vector3 centre, Quaternion rot, out bool moved)
        {
            bool enclosed = Enclosed(centre);
            moved = false;
            if (!enclosed && !Touching(centre)) return centre;
            float best = float.MinValue;
            var pick = centre;
            for (int k = 1; k <= 5; k++)
                foreach (var way in Ways)
                {
                    float d = 0.3f * k;
                    var p = centre + rot * way * d;
                    if (Touching(p) || Enclosed(p)) continue;
                    // seen from both sides nothing is in between; if the body overlaps an edge that is not always possible
                    bool behind = (Physics.Linecast(centre, p, Layers.World, QueryTriggerInteraction.Ignore) || Physics.Linecast(p, centre, Layers.World, QueryTriggerInteraction.Ignore));
                    float open = Physics.Raycast(p, rot * Vector3.back, out var hit, 5f, Layers.World, QueryTriggerInteraction.Ignore) ? hit.distance : 5f;
                    float score = open - d * 2f - (behind ? 6f : 0f);
                    if (score > best) { best = score; pick = p; moved = behind; }
                }
            return pick;
        }

        /// <summary>Inside a building: under its roof and behind at least two of its walls. Shop fronts are open, so not all four count.</summary>
        public static bool Enclosed(Vector3 p)
        {
            if (!Ends(p + Vector3.up * 60f, Vector3.down, 60f, out _)) return false;
            int walls = 0;
            foreach (var dir in Around)
                if (Ends(p + dir * 60f, -dir, 60f, out _)) walls++;
            return walls >= 2;
        }

        static readonly Vector3[] Around = { Vector3.right, Vector3.back, Vector3.left, Vector3.forward };

        static Vector3 Along(Vector3 from, Vector3 move)
        {
            float len = move.magnitude;
            if (len < 0.001f) return from;
            var dir = move / len;
            // the ray also catches scenery that the sphere already touches at the start
            // the bar it hangs from often runs along this very line, and must not stop the camera from stepping aside
            if (Physics.SphereCast(from, Radius, dir, out var hit, len, Layers.World, QueryTriggerInteraction.Ignore) && !Narrow(hit.point, dir, Quaternion.LookRotation(dir))) len = Mathf.Max(0f, hit.distance - Gap);
            if (Physics.Raycast(from, dir, out hit, len + Radius + Gap, Layers.World, QueryTriggerInteraction.Ignore) && !Narrow(hit.point, dir, Quaternion.LookRotation(dir))) len = Mathf.Min(len, Mathf.Max(0f, hit.distance - Radius - Gap));
            if (Physics.Raycast(from + dir * len, -dir, out hit, len, Layers.World, QueryTriggerInteraction.Ignore) && !Narrow(hit.point, -dir, Quaternion.LookRotation(dir))) len = Mathf.Max(0f, len - hit.distance - Radius);
            return from + dir * len;
        }

        /// <summary>Posts, bars and wires do not pull the camera in, or every swing would jolt it.</summary>
        static bool Narrow(Vector3 p, Vector3 dir, Quaternion rot)
        {
            bool Solid(Vector3 off) => Physics.Raycast(p + rot * off - dir * 0.3f, dir, 0.8f, Layers.World, QueryTriggerInteraction.Ignore);
            return !Solid(Vector3.left * Post) && !Solid(Vector3.right * Post) || !Solid(Vector3.up * Post) && !Solid(Vector3.down * Post);
        }

        /// <summary>Moves forward until nothing at all touches the camera.</summary>
        static float PullIn(float d, Vector3 origin, Vector3 back)
        {
            while (d > 0f && Touching(origin + back * d)) d -= 0.1f;
            return Mathf.Max(0f, d);
        }

        /// <summary>With its back to a wall the camera can end up inside the orangutan; then only its shadow is drawn.</summary>
        void HideBody(bool hide)
        {
            if (hide == BodyHidden) return;
            BodyHidden = hide;
            looks ??= game.Ape.Visual.GetComponentsInChildren<Renderer>();
            foreach (var r in looks)
                if (r != null) r.shadowCastingMode = hide ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
}
