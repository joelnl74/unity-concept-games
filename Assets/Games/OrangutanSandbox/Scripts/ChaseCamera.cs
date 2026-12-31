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
        const float HoldShare = 0.65f;      // while hanging, how much the camera follows the hold instead of the body
        const float Post = 0.25f;           // things thinner than twice this may pass between camera and orangutan
        const float Gap = 0.2f;             // extra space to a wall after stepping aside, so that a small turn does not touch it
        const int Things = 1 << Layers.Prop;                // parasols, bins, crates: they never stop the camera, but they hide things
        const int Blocking = Layers.World | Things;
        const float BodyWide = 0.5f, BodyHigh = 0.62f;      // half the room the orangutan needs in the picture, m

        public Camera Cam { get; private set; }


        public float Yaw { get; set; } = 90f;
        public float Pitch { get; set; } = 10f;
        /// <summary>Where the camera looks: for aiming and throwing.</summary>
        public Vector3 Forward => Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward;
        /// <summary>Forward for the stick. The same as Forward, except after the camera hurried round a corner by itself: then the stick keeps its meaning until it is moved or let go.</summary>
        public Vector3 StickForward => Quaternion.Euler(Pitch, Yaw - bent, 0f) * Vector3.forward;
        /// <summary>True while the camera is turning towards the next hold by itself.</summary>
        public bool Leading { get; private set; }
        /// <summary>True when the camera is so close that the orangutan is not drawn.</summary>
        public bool BodyHidden { get; private set; }
        /// <summary>Turn of the view in degrees per frame for tests, used when the orangutan has external input.</summary>
        public Vector2 ExternalLook;

        SandboxGame game;
        Vector3 focus, focusVel;
        float dist = 5f, side = 0.35f, mouseIdle, onWall, shake, ease, yawVel, pitchVel, detourAt;
        float squeezedFor, keptDist;        // seconds without room for the normal distance, and the distance before that
        Vector3 keptOffset, lastPos;
        Vector3 glide, glideVel, lastOffset;    // what is left of a sudden step, in view space, and last frame's offset from the focus
        bool settled, tracking;
        float coveredFor;                   // seconds in which the smoothed position did not show the orangutan
        Vector3 lastEye;                    // where the camera was last frame, without shake
        float slidFor;                      // seconds spent going round something that is in the way
        float turnRate;                     // degrees per second at which the player looks round, evened out
        Vector3 aside;                      // the way round it, and how far it still has to go that way
        float asideLeft;
        const float AsideSpeed = 9f;        // metres per second, as long as the orangutan is in sight
        Vector3 lastBody, restAt;           // where the orangutan has been on this hold lately, and how fast
        float restSpeed, hiddenFor;
        Vector2 detour;                     // yaw and pitch added to see around something
        float shoulder = 1f;                // which side of the orangutan to look past: 1 right, -1 left
        float leadYaw;
        float tilt;                         // pitch added to keep a steep target inside the picture
        Vector3 relief, reliefVel;              // yaw, pitch and step to the side (m) because something is in the way, and the speed of it
        Vector4 reliefTo;                       // the same, wanted, and how much closer, m
        float closer, closerVel;                // how much closer it is now
        float reliefAt, troubleFor, freeFor;
        float bent, bentStick;                  // how far it hurried round a corner while the stick was held, and where the stick was, degrees
        bool isLost, lostOnTheWay;              // hardly anything of it to be seen, and that while it walks
        bool ledHere;                       // the angle comes from leading to a hold, not from the player
        Renderer[] looks;

        // changes of angle to try, cheapest first: over the top, around the sides, from below
        static readonly Vector2[] Detours =
        {
            Vector2.zero, new Vector2(0f, 10f), new Vector2(14f, 0f), new Vector2(-14f, 0f), new Vector2(0f, -12f), new Vector2(0f, 20f),
            new Vector2(14f, 12f), new Vector2(-14f, 12f), new Vector2(27f, 0f), new Vector2(-27f, 0f), new Vector2(27f, 14f), new Vector2(-27f, 14f),
            new Vector2(0f, 34f), new Vector2(42f, 6f), new Vector2(-42f, 6f), new Vector2(58f, 8f), new Vector2(-58f, 8f), new Vector2(42f, 26f), new Vector2(-42f, 26f)
        };

        // on foot: yaw, pitch, a step to the side and one closer, m. The first ones leave the way the stick points, stay below a ceiling and do not end up behind the next window. With those after them the camera
        // also looks over a counter while the player turns, who decides on the direction. The rest is for standing still
        const int WhileMoving = 6, WhileTurning = 11;
        static readonly Vector4[] Reliefs =
        {
            new Vector4(0f, 10f, 0f, 0f), new Vector4(0f, 20f, 0f, 0f), new Vector4(0f, 0f, 0f, 1.5f), new Vector4(0f, 8f, 0f, 2.2f), new Vector4(0f, 16f, 0f, 1.5f), new Vector4(0f, 30f, 0f, 1.5f),
            new Vector4(0f, 30f, 0f, 0f), new Vector4(0f, 40f, 0f, 0f), new Vector4(0f, 50f, 0f, 0f), new Vector4(0f, 40f, 0f, 1.5f), new Vector4(0f, 50f, 0f, 1.5f),
            new Vector4(0f, 62f, 0f, 0f), new Vector4(0f, 0f, 1f, 0f), new Vector4(0f, 0f, -1f, 0f), new Vector4(0f, 14f, 1f, 0f), new Vector4(0f, 14f, -1f, 0f),
            new Vector4(16f, 4f, 0f, 0f), new Vector4(-16f, 4f, 0f, 0f), new Vector4(30f, 6f, 0f, 0f), new Vector4(-30f, 6f, 0f, 0f), new Vector4(30f, 24f, 0f, 0f), new Vector4(-30f, 24f, 0f, 0f),
            new Vector4(48f, 8f, 0f, 0f), new Vector4(-48f, 8f, 0f, 0f), new Vector4(48f, 28f, 0f, 0f), new Vector4(-48f, 28f, 0f, 0f), new Vector4(66f, 12f, 0f, 0f), new Vector4(-66f, 12f, 0f, 0f),
            new Vector4(0f, 0f, 0f, 2.8f)       // between crates: right behind it
        };
        static readonly int ThinEye = Shader.PropertyToID("_ThinEye"), ThinBody = Shader.PropertyToID("_ThinBody");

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

        /// <summary>Straight to its place, after the orangutan was put somewhere else. Nothing of the old place may linger.</summary>
        public void Snap()
        {
            focus = restAt = lastBody = game.Ape.Centre;
            focusVel = glide = glideVel = Vector3.zero;
            yawVel = pitchVel = hiddenFor = onWall = turnRate = 0f;
            restSpeed = 10f;
            detour = Vector2.zero;
            settled = tracking = Leading = ledHere = false;
            Settle();
        }

        void OnDisable() => Shader.SetGlobalVector(ThinEye, Vector4.zero);      // whoever uses this camera now sees everything whole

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
            var centre = ape.State == ApeState.Swing ? Vector3.Lerp(ape.Centre, ape.HoldPoint + Vector3.down * 0.85f, HoldShare) : ape.Centre;
            var goal = centre + Vector3.up * (driving ? config.FocusHeightDriving : config.FocusHeight);
            if (ape.State != ApeState.Swing) goal += Vector3.ClampMagnitude(flat * 0.05f, 0.6f);
            onWall = Mathf.MoveTowards(onWall, ape.State == ApeState.Climb ? 1f : 0f, dt / 0.7f);
            goal += Vector3.up * (config.ClimbFocusUp * Mathf.SmoothStep(0f, 1f, onWall));
            focus = Vector3.SmoothDamp(focus, goal, ref focusVel, driving ? 0.05f : flying ? 0.12f : 0.09f, 200f, dt);
            if ((focus - goal).sqrMagnitude > 64f) { focus = goal; glide = glideVel = Vector3.zero; settled = tracking = false; }

            float wantDist = driving ? config.DistanceDriving + Mathf.Clamp(v.magnitude * config.DistancePerSpeed, 0f, 1f) : flying ? config.DistanceFlying : config.DistanceOnFoot;
            wantDist = Mathf.Max(wantDist, Mathf.Lerp(wantDist, config.ClimbDistance, onWall));
            bool swinging = ape.State == ApeState.Swing;
            // measured, because pressed against a wall it has speed but does not move
            restAt = swinging ? Vector3.Lerp(restAt, ape.Centre, Smooth(4f, dt)) : ape.Centre;
            restSpeed = swinging ? Mathf.Lerp(restSpeed, Mathf.Min((ape.Centre - lastBody).magnitude / dt, 10f), Smooth(4f, dt)) : 10f;
            lastBody = ape.Centre;
            bool half = swinging && Hidden(lastEye, ape.Centre, transform.rotation) >= 0.5f;
            hiddenFor = Mathf.Clamp(hiddenFor + (half ? dt : -0.3f * dt), 0f, swinging ? 0.5f : 0f);
            Turn(ape, flat, goal, driving, flying, wantDist, dt);
            closer = Mathf.SmoothDamp(closer, reliefTo.w, ref closerVel, config.ReliefTime * (reliefTo.w > closer ? 0.4f : 1f), 12f, dt);      // in quickly, out slowly
            wantDist -= closer;
            side = Mathf.Lerp(side, driving ? 0f : flying ? config.ShoulderFlying * shoulder : ape.Carried != null ? config.ShoulderAiming : config.ShoulderOnFoot + reliefTo.z, Smooth(4f, dt));

            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var body = Outside(ape.Centre, rot, out bool moved);
            float clear = Reachable(body, ape.Centre, focus, rot, side, wantDist, out var origin);
            // whoever turns round fast has the next shelf in between a moment later: it comes in before that, not at once when it is there
            float soon = clear;
            if (ape.OnFeet && Mathf.Abs(turnRate) > 40f)
                for (float t = 0.1f; t < 0.25f; t += 0.1f)
                    soon = Mathf.Min(soon, Reachable(body, ape.Centre, focus, Quaternion.Euler(Pitch, Yaw + turnRate * t, 0f), side, wantDist, out _));
            // the same for whoever runs round a corner, unless the way ends at a wall
            var ahead = flat * 0.2f;
            if (ape.OnFeet && flat.sqrMagnitude > 4f && !Physics.Raycast(ape.Centre, flat, ahead.magnitude + 0.4f, Layers.World, QueryTriggerInteraction.Ignore))
                soon = Mathf.Min(soon, Mathf.Max(1.2f, Reachable(body + ahead, ape.Centre + ahead, focus + ahead, rot, side, wantDist, out _)));
            // and for whoever falls past an awning: the camera is close by when the cloth comes in between, so it has little way to make up
            if (ape.State == ApeState.Air && v.y < -1f)
                for (float t = 0.1f; t < 0.25f; t += 0.1f)
                {
                    var fall = v * t + Vector3.down * (0.5f * ape.Tuning.Gravity * t * t);
                    if (Physics.Raycast(ape.Centre, fall, fall.magnitude + 0.4f, Layers.World, QueryTriggerInteraction.Ignore)) break;
                    soon = Mathf.Min(soon, Mathf.Max(1.2f, Reachable(body + fall, ape.Centre + fall, focus + fall, rot, side, wantDist, out _)));
                }
            dist = clear < dist ? clear : Mathf.Lerp(dist, soon, Smooth(soon < dist ? 12f : 4f, dt));
            float at = PullIn(dist, origin, rot * Vector3.back);
            // on its way out it has to hop over the bar the orangutan hangs from, or it would stay stuck in front of it
            if (at < dist) for (float d = dist; d <= clear; d += 0.1f) if (!Touching(origin + rot * Vector3.back * d)) { at = d; break; }
            dist = at;
            dist = Uncover(dist, origin, rot, ape.Centre, moved);
            var pos = Framed(origin + rot * Vector3.back * dist, rot, ape.Centre);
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
            pos = lastEye = Glide(pos, rot, ape.Centre, dt);

            shake = game.ShakeAllowed ? Mathf.MoveTowards(shake, 0f, dt * config.ShakeDecay) : 0f;
            if (shake > 0f)
            {
                var jitter = pos + rot * new Vector3(Mathf.PerlinNoise(Time.time * 31f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 29f) - 0.5f, 0f) * shake;
                if (!Touching(jitter)) pos = jitter;
            }
            transform.SetPositionAndRotation(pos, rot);
            // leaves and small things in between are thinned out by their shader, for this camera only. See ThinOut.hlsl
            Shader.SetGlobalVector(ThinEye, new Vector4(pos.x, pos.y, pos.z, config.ThinNear));
            Shader.SetGlobalVector(ThinBody, new Vector4(ape.Centre.x, ape.Centre.y + 0.1f, ape.Centre.z, config.ThinWide));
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
            if (tracking && coveredFor > 0f && coveredFor + dt * Haste(lastEye, body, rot) > config.FlyTime && IsFree(lastEye, pos))
            {
                // nothing is in the way: it flies there quickly, which is still not a jump. It starts well before the patience ends, because the
                // place it wants moves on and a beam may come in between again
                var near = Vector3.MoveTowards(lastEye, pos, config.LostSpeed * dt);
                glide = Quaternion.Inverse(rot) * (near - pos);
                glideVel = Vector3.zero;
                if (!Worse(near, pos, body, rot)) coveredFor = 0f;
                return near;
            }
            if (tracking && mouseIdle > 0f && GoRound(pos, rot, body, dt, out var round)) return round;
            tracking = true;
            if (glide.sqrMagnitude < 0.0001f) return pos;
            // a post or a cart roof that covers it for a few frames is no reason to jump
            coveredFor = Worse(pos + rot * glide, pos, body, rot) ? coveredFor + dt * Haste(pos + rot * glide, body, rot) : 0f;
            for (float part = 1f; part > 0.05f; part -= 0.1f)
            {
                var p = pos + rot * glide * part;
                if (Touching(p) || Enclosed(p) || coveredFor > config.LostTime && Worse(p, pos, body, rot)) continue;
                if (part < 1f) { glide *= part; glideVel *= part; }
                return p;
            }
            glide = glideVel = Vector3.zero;
            return pos;
        }

        /// <summary>
        /// A beam or post across the way of the camera: slides round it instead of skipping to the other side. The way it falls
        /// behind is made up by Glide. False when nothing is in the way, or when it has to skip after all.
        /// </summary>
        bool GoRound(Vector3 pos, Quaternion rot, Vector3 body, float dt, out Vector3 p)
        {
            var to = pos + rot * glide;
            p = Slide(lastEye, to);
            // a way round once chosen is walked to its end, unless all of the way has become free
            if ((p - to).sqrMagnitude < 0.0001f && (asideLeft <= 0f || IsFree(lastEye, pos))) { slidFor = asideLeft = 0f; return false; }
            float speed = coveredFor > 0f ? config.LostSpeed : AsideSpeed;
            // straight on it would only be held up, so go to the nearest spot from which the way is free, and stay with that choice
            if (asideLeft <= 0f)
            {
                asideLeft = WayRound(lastEye, pos, focusVel / speed, to, out aside);
                if (asideLeft > 0f) asideLeft += 0.15f;      // the place it wants moves on meanwhile: just past the edge it would be held up again at once
            }
            if (asideLeft > 0f)
            {
                float step = Mathf.Min(asideLeft, speed * dt);
                p = Slide(lastEye, lastEye + aside * step);
                asideLeft = (p - lastEye).magnitude < step * 0.3f ? 0f : asideLeft - step;
                // the rest of the time it already goes on, or at few pictures a second the same edge would be in the way again in the next one
                if (asideLeft <= 0f) p = Slide(p, Vector3.MoveTowards(p, pos, config.LostSpeed * dt - step));
            }
            if (Touching(p) || Enclosed(p)) p = lastEye;      // slid off one thing and into the next: wait a frame
            slidFor += dt;
            coveredFor = Worse(p, pos, body, rot) ? coveredFor + dt * Haste(p, body, rot) : 0f;
            if (slidFor > config.GoRoundTime || coveredFor > config.LostTime || (p - pos).sqrMagnitude > 16f || Touching(p) || Enclosed(p)) return false;
            glide = Quaternion.Inverse(rot) * (p - pos);
            glideVel = Vector3.ClampMagnitude(glideVel, 6f);
            return true;
        }

        /// <summary>Is much more of the orangutan hidden from here than from the place where the camera wants to be?</summary>
        static bool Worse(Vector3 here, Vector3 there, Vector3 body, Quaternion rot) => Hidden(here, body, rot) > Hidden(there, body, rot) + 0.4f;

        /// <summary>Behind something that hides all of it but a hand or a foot, the time it may stay there runs faster.</summary>
        static float Haste(Vector3 here, Vector3 body, Quaternion rot) => Hidden(here, body, rot) > 0.8f ? 1.7f : 1f;

        static bool IsFree(Vector3 from, Vector3 to) => (Slide(from, to) - to).sqrMagnitude < 0.0001f;

        /// <summary>Moves a ball the size of the camera and lets it slide along what it meets.</summary>
        static Vector3 Slide(Vector3 from, Vector3 to)
        {
            const float gap = 0.02f;
            for (int i = 0; i < 4; i++)
            {
                var left = to - from;
                float len = left.magnitude;
                if (len < 0.001f || !Physics.SphereCast(from, Radius, left / len, out var hit, len + gap, Layers.World, QueryTriggerInteraction.Ignore)) return to;
                var off = (from + left / len * hit.distance - hit.point).normalized;
                from = hit.point + off * (Radius + gap);
                to = from + Vector3.ProjectOnPlane(to - from, off);
            }
            return from;
        }

        /// <summary>How far to the side the way past an obstacle is free, to the end if there is such a side. 0 when it is not, within the reach of the camera.
        /// drift: how far the end moves on for every metre to the side.</summary>
        static float WayRound(Vector3 p, Vector3 end, Vector3 drift, Vector3 to, out Vector3 side)
        {
            // best is a side from which all of the way is free, or it would be held up again by the same beam
            var all = end - p;
            if (all.sqrMagnitude > 0.01f)
            {
                var facing = Quaternion.LookRotation(all);
                for (float d = 0.1f; d <= 1.2f; d += 0.1f)
                    for (int i = 0; i < 8; i++)
                    {
                        side = facing * Quaternion.Euler(0f, 0f, i * 45f) * Vector3.up;
                        var on = end + drift * d - (p + side * d);      // where it wants to be by then
                        if (!Physics.SphereCast(p, Radius, side, out _, d, Layers.World, QueryTriggerInteraction.Ignore)
                            && !Physics.SphereCast(p + side * d, Radius, on.normalized, out _, on.magnitude, Layers.World, QueryTriggerInteraction.Ignore)) return d;
                    }
            }
            var way = to - p;
            float len = way.magnitude;
            side = Vector3.zero;
            if (len < 0.05f) return 0f;
            var turn = Quaternion.LookRotation(way);
            for (float d = 0.1f; d <= 1.2f; d += 0.1f)
                for (int i = 0; i < 8; i++)
                {
                    side = turn * Quaternion.Euler(0f, 0f, i * 45f) * Vector3.up;
                    if (!Physics.SphereCast(p, Radius, side, out _, d, Layers.World, QueryTriggerInteraction.Ignore)
                        && !Physics.SphereCast(p + side * d, Radius, way / len, out _, len + 0.3f, Layers.World, QueryTriggerInteraction.Ignore)) return d;
                }
            return 0f;
        }

        // ------------------------------------------------------------------ where to look
        void Turn(OrangutanController ape, Vector3 flat, Vector3 goal, bool driving, bool flying, float wantDist, float dt)
        {
            bool wasLeading = Leading;
            Leading = false;
            // a jump or something in the hand does not end it. A hold or the cart does: there the camera leads on its own
            if (bent != 0f && (driving || ape.State == ApeState.Swing || ape.MoveInput.sqrMagnitude < 0.01f || Mathf.Abs(Mathf.DeltaAngle(bentStick, Stick(ape))) > 25f)) bent = 0f;
            if (game.InputBlocked) { turnRate = 0f; return; }
            var hand = ape.Input.Current;
            var look = ape.ExternalInput ? ExternalLook : hand.Look;
            turnRate = Mathf.Lerp(turnRate, Mathf.Clamp(look.x / dt, -200f, 200f), Smooth(20f, dt));
            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, Mathf.Min(config.MousePitch.x, Pitch), config.MousePitch.y);      // the camera itself may look up further than the mouse
            // a stick that is barely tilted turns less than this in a frame, and still nothing may work against it
            if (Mathf.Abs(look.x) + Mathf.Abs(look.y) > 0.05f || !ape.ExternalInput && hand.IsLooking)
            {
                mouseIdle = ease = yawVel = pitchVel = 0f;
                detour = Vector2.zero;
                ledHere = false;
                var kept = reliefTo.w;
                bool tilts = Mathf.Abs(look.y) > Mathf.Max(0.05f, Mathf.Abs(look.x) * 0.35f);
                if (tilts || driving || !ape.OnFeet || ape.Carried != null)
                {
                    Settle();
                    reliefTo.w = kept;      // it does not go out through the door again because the player looks round
                }
                else
                {
                    // who turns round before a counter gets behind it: the direction is the player's, the height helps to see over it
                    relief.x = reliefTo.x = reliefVel.x = reliefTo.z = 0f;
                    Relieve(ape, flat, goal, wantDist, dt, Mathf.Clamp(look.x / dt, -200f, 200f) * 0.25f);
                }
                return;
            }
            mouseIdle += dt;

            if (flying && LeadPoint(ape, out var next))
            {
                if (mouseIdle < config.MouseRest) return;
                Settle();
                ledHere = true;
                if (!wasLeading) leadYaw = Yaw;
                ease = Mathf.MoveTowards(ease, 1f, dt / 0.6f);
                Leading = true;
                // choose the angle for the place where the orangutan hangs, not for every swing
                bool hangs = ape.Hold != null && next != ape.HoldPoint;
                var there = ape.Hold != null ? OrangutanController.HangPoint(ape.HoldPoint) : ape.Centre;
                var middle = hangs ? there + Vector3.up * config.FocusHeight : goal;
                var to = next - middle;
                float across = new Vector2(to.x, to.z).magnitude;
                if (across > 1.2f) leadYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;      // straight above or below there is no direction
                float yaw = leadYaw;
                float pitch = config.RestPitch - Mathf.Atan2(to.y, Mathf.Max(across, 1f)) * Mathf.Rad2Deg * 0.6f;
                if (Time.time >= detourAt) 
                {
                    detourAt = Time.time + 0.1f;
                    FindDetour(there, ape.Hold != null ? there + Vector3.up * config.FocusHeight : goal, next, yaw, pitch, wantDist, across <= 1.2f);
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
            if (ape.State == ApeState.Climb)
            {
                Settle();
                // the way up and the way round the trunk stay in the picture; it turns with the climber, not with every step
                if (mouseIdle < config.ClimbDelay) return;
                Yaw += Mathf.DeltaAngle(Yaw, ape.Facing) * Smooth(config.ClimbRate, dt);
                float climbPitch = ape.IsAtTop ? config.ClimbPitch.y : ape.Velocity.y - ape.WallVelocity.y < -0.5f ? config.ClimbPitch.z : config.ClimbPitch.x;
                Pitch = Mathf.Lerp(Pitch, climbPitch, Smooth(0.6f * config.ClimbRate, dt));
                return;
            }
            // everything below turns the view the player has without the relief, so that it is still there when the relief ends
            Vector2 eased = relief;
            Yaw -= eased.x;
            Pitch -= eased.y;
            Drift(ape, flat, driving, dt);
            Yaw += eased.x;
            Pitch += eased.y;
            if (driving || ape.State != ApeState.Swing && !ape.OnFeet || ape.Carried != null && ape.OnFeet) Settle();      // what it throws goes where the camera looks
            else Relieve(ape, flat, goal, wantDist, dt);
        }

        void Drift(OrangutanController ape, Vector3 flat, bool driving, float dt)
        {
            // the steep angle of the last hold is of no use once it stands
            if (ledHere && ape.OnFeet && mouseIdle > config.MouseRest) Pitch = Mathf.Lerp(Pitch, config.RestPitch, Smooth(2.5f, dt));
            // round a corner, a door post or a boat the free view is the one from behind, so it does not take its time
            bool hurries = lostOnTheWay && !driving && ape.OnFeet && ape.Carried == null && mouseIdle > config.MouseRest;
            if (!hurries && (mouseIdle <= (driving ? config.DriftDelayDriving : config.DriftDelay) || flat.magnitude <= 2.5f) || ape.State == ApeState.Swing) return;
            var dir = driving && Vector3.Dot(flat, game.Cart.transform.forward) > 0f ? game.Cart.transform.forward : flat;
            float off = Mathf.DeltaAngle(Yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            if (hurries && Mathf.Abs(off) < 150f)
            {
                // the way it walks must not bend with the view, so the stick keeps its meaning until it is moved or let go
                if (bent == 0f) bentStick = Stick(ape);
                float turn = Mathf.Clamp(off, -1f, 1f) * Mathf.Min(Mathf.Abs(off), Mathf.Clamp(Mathf.Abs(off) * Smooth(config.DriftRateLost, dt), 90f * dt, config.DriftSpeedLost * dt));
                Yaw += turn;
                bent += turn;
            }
            else if (Mathf.Abs(off) < 150f)
            {
                float turn = off * Smooth(driving ? config.DriftRateDriving : config.DriftRate, dt);
                Yaw += turn;
                if (bent != 0f) bent += turn;
            }
            Pitch = Mathf.Lerp(Pitch, driving ? config.RestPitchDriving : config.RestPitch, Smooth(driving ? 1.8f : 0.9f, dt));
        }

        /// <summary>Where the stick points, seen from the direction that counts as forward for it.</summary>
        float Stick(OrangutanController ape) => Mathf.Atan2(ape.MoveInput.x, ape.MoveInput.z) * Mathf.Rad2Deg - (Yaw - bent);

        /// <summary>From here on the angle the camera has is the player's own.</summary>
        void Settle()
        {
            relief = reliefVel = Vector3.zero;
            reliefTo = Vector4.zero;
            troubleFor = freeFor = 0f;
            isLost = lostOnTheWay = false;
        }

        /// <summary>
        /// On foot, or on a hold with nothing to go to: when a railing, a rack or a wall behind it spoils the view for a moment,
        /// the camera looks past it, over the top if it can. The angle of the player comes back as soon as it is good again.
        /// </summary>
        void Relieve(OrangutanController ape, Vector3 flat, Vector3 goal, float wantDist, float dt, float turning = 0f)
        {
            bool turns = turning != 0f;
            if (!turns && mouseIdle < config.ReliefDelay * 0.3f) return;
            bool moves = flat.magnitude > 0.5f;
            if (moves && relief.x != 0f) relief.x = reliefTo.x = reliefVel.x = 0f;       // the stick steers by the view: turning it back would bend the path
            if (Time.time >= reliefAt)
            {
                reliefAt = Time.time + 0.1f;
                float yaw = Yaw - relief.x, pitch = Pitch - relief.y;
                // on the way through a door it matters just as much what the view will be a few steps on
                var ahead = moves ? flat * 0.35f : Vector3.zero;
                if (moves && Physics.Raycast(ape.Centre, flat, ahead.magnitude + 0.3f, Layers.World, QueryTriggerInteraction.Ignore)) ahead = Vector3.zero;
                float Bad(Vector4 d, float limit)
                {
                    float at = Trouble(ape, moves, Vector3.zero, goal, yaw + d.x, pitch + d.y, config.ShoulderOnFoot + d.z, wantDist - d.w, limit);
                    return at >= limit || ahead == Vector3.zero && !turns ? at : Mathf.Max(at, Trouble(ape, moves, ahead, goal, yaw + d.x + turning, pitch + d.y, config.ShoulderOnFoot + d.z, wantDist - d.w, limit));
                }
                float now = Bad(Vector4.zero, float.MaxValue);
                bool lost = now > config.ReliefFrom * 2.5f;       // hardly anything of it to be seen: no time to wait
                bool bad = now > config.ReliefFrom && (lost || turns || mouseIdle > config.ReliefDelay);
                isLost = lost;
                lostOnTheWay = lost && moves;
                troubleFor = bad ? troubleFor + 0.1f : 0f;
                freeFor = now < config.ReliefFrom * 0.7f ? freeFor + 0.1f : 0f;
                if (freeFor > 0.4f) reliefTo = Vector4.zero;
                else if (troubleFor > (lost ? 0.05f : 0.25f))
                {
                    float best = now - 0.4f;
                    var pick = Vector4.zero;
                    for (int k = 0; k < (turns ? WhileTurning : moves ? WhileMoving : Reliefs.Length); k++)
                    {
                        var d = Reliefs[k];
                        if (pitch + d.y > config.LeadPitch.y) continue;
                        // in a doorway it is better to follow close behind than to look through the next window, and who turns round has beams and shelves behind
                        float cost = Mathf.Abs(d.x) / 30f + d.y / 45f + Mathf.Abs(d.z) * 0.25f + d.w * (turns ? -0.1f : moves ? 0.2f : 0.5f) - (d == reliefTo ? 0.4f : 0f);
                        if (cost < best) cost += Bad(d, best - cost);
                        if (cost < best) { best = cost; pick = d; }
                    }
                    // when nothing helps for a moment, going down and up again does not either. Once it stands still there is time to try
                    if (pick != Vector4.zero || !lost || !turns && !moves && Bad(reliefTo, now + 0.1f) > now) reliefTo = pick;
                }
            }
            var was = relief;
            Vector3 to = reliefTo;
            relief = Vector3.SmoothDamp(relief, to, ref reliefVel, config.ReliefTime * (isLost ? 0.6f : 1f), config.LeadTurnInView, dt);
            if ((relief - to).sqrMagnitude < 0.0004f) relief = to;
            Yaw += relief.x - was.x;
            Pitch += relief.y - was.y;
        }

        /// <summary>How bad the picture would be from this angle, or anything above the limit when it is worse than that: 0 is a free view of the whole orangutan, 1 about a quarter of it hidden. What is close to the lens counts half on the move, because it passes by.</summary>
        float Trouble(OrangutanController ape, bool moves, Vector3 ahead, Vector3 goal, float yaw, float pitch, float beside, float wantDist, float limit)
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var centre = ape.Centre + ahead;
            goal += ahead;
            var body = Outside(centre, rot, out bool moved);
            float room = PullIn(Reachable(body, centre, goal, rot, beside, wantDist, out var origin), origin, rot * Vector3.back);
            room = Uncover(room, origin, rot, centre, moved);
            var eye = Framed(origin + rot * Vector3.back * room, rot, centre);
            float deep = Vector3.Dot(centre - eye, rot * Vector3.forward);
            float bad = Hidden(eye, centre, rot) * 4f + Mathf.Max(0f, 1.5f - deep) * 3f;
            if (bad >= limit) return bad;
            bad += Crowded(eye, rot, 2.4f) * (moves ? 2f : 4f);
            if (bad >= limit) return bad;
            if (Enclosed(eye)) bad += 12f;
            if (Physics.CheckSphere(eye, Radius, Things, QueryTriggerInteraction.Ignore)) bad += 3f;
            if (ape.Target != null)
            {
                var to = Quaternion.Inverse(rot) * (ape.TargetPoint - eye);
                if (to.z < 0.1f || Mathf.Abs(to.y) > to.z * 0.55f) bad += 0.7f;
            }
            return bad;
        }

        /// <summary>
        /// Close by, the offsets that keep the way ahead free would push the orangutan out of the picture. This moves the camera
        /// back in front of it, just as far as needed, never through anything.
        /// </summary>
        Vector3 Framed(Vector3 eye, Quaternion rot, Vector3 centre)
        {
            var off = OffPicture(eye, rot, centre);
            if (off == Vector2.zero) return eye;
            var to = Slide(eye, eye + rot * off);
            return Touching(to) || Enclosed(to) ? eye : to;
        }

        /// <summary>How far the orangutan reaches out of the picture to the right and at the top, m. Zero when all of it is inside.</summary>
        Vector2 OffPicture(Vector3 eye, Quaternion rot, Vector3 centre)
        {
            var at = Quaternion.Inverse(rot) * (centre - eye);
            if (at.z < 0.2f) return Vector2.zero;       // right on top of it no step would help
            float high = at.z * Mathf.Tan(config.FieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector2(Over(at.x, high * Cam.aspect - BodyWide), Over(at.y, high - BodyHigh)) * Mathf.InverseLerp(0.2f, 0.7f, at.z);
        }

        /// <summary>How far a value lies outside plus or minus a limit.</summary>
        static float Over(float value, float limit) => value - Mathf.Clamp(value, -Mathf.Max(0f, limit), Mathf.Max(0f, limit));

        /// <summary>What the player is heading for: what Space would use, or in mid-flight what it will use after the grab.</summary>
        bool LeadPoint(OrangutanController ape, out Vector3 p)
        {
            var grip = ape.Target ?? ape.Upcoming;
            if (ape.ReachingCart || (ape.CartTargeted || ape.UpcomingCart) && !SteersAway(ape, CartPoint)) p = CartPoint;
            else if (grip != null) p = ape.Target != null ? ape.TargetPoint : ape.UpcomingPoint;
            else if (ape.State == ApeState.Reach) p = ape.ReachPoint;
            else { p = default; return false; }
            return true;
        }

        /// <summary>Just out of the cart it is always on offer. Who steers away from it wants to see where that leads.</summary>
        static bool SteersAway(OrangutanController ape, Vector3 from)
        {
            var to = from - ape.Centre;
            return ape.State == ApeState.Air && ape.MoveInput.x * to.x + ape.MoveInput.z * to.z < -0.2f * new Vector2(to.x, to.z).magnitude;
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
            // once it hardly moves any more, or has been half hidden for a moment, only the place counts where it is now. That may
            // be behind the railing it hangs from
            float still = Mathf.Max(1f - Mathf.Clamp01(restSpeed / 1.5f), Mathf.InverseLerp(0.12f, 0.3f, hiddenFor));
            // a wide swing goes up to the height of the hold on both sides, and over the top of it
            var ahead = Vector3.ProjectOnPlane(next - centre, Vector3.up).normalized * 0.75f;
            var swung = centre + ahead + Vector3.up * 0.4f;
            Vector3 front = centre + ahead + Vector3.up * 0.8f, back = centre - ahead + Vector3.up * 0.8f, top = centre + Vector3.up * 1.6f;
            Vector3 eye = default;
            var turned = Quaternion.identity;
            float Swung(Vector3 at) => Hidden(eye + (at - centre) * (1f - HoldShare), at, turned);      // the camera follows a part of the swing
            var pick = Vector2.zero;
            for (float s = shoulder, n = 0; n < 2; s = -s, n++)
            for (int k = 0; k < Detours.Length + (steep ? Turns.Length : 0); k++)
            {
                var d = k < Detours.Length ? Detours[k] : Turns[k - Detours.Length];
                float cost = (k < Detours.Length ? d.magnitude / 14f : 3f + d.magnitude / 90f) - (d == detour ? 0.8f : 0f) + (s == shoulder ? 0f : 3f);
                if (cost >= best) continue;
                float lean = 0f, room = 0f;
                Vector3 seen = default;
                for (int i = 0; i < 5; i++)
                {
                    float p = Mathf.Clamp(pitch + d.y + lean, config.LeadPitch.x, config.LeadPitch.y);
                    var rot = Quaternion.Euler(p, yaw + d.x, 0f);
                    room = PullIn(Reachable(body, centre, goal, rot, config.ShoulderFlying * s, wantDist, out var origin), origin, rot * Vector3.back);
                    room = Uncover(room, origin, rot, centre, moved);
                    eye = Framed(origin + rot * Vector3.back * room, rot, centre);
                    seen = Quaternion.Inverse(rot) * (next - eye);
                    float up = Mathf.Atan2(seen.y, new Vector2(seen.x, seen.z).magnitude) * Mathf.Rad2Deg;
                    if (Mathf.Abs(up) < 20f) break;
                    lean -= up - Mathf.Sign(up) * 17f;
                }
                float high = Mathf.Abs(Mathf.Atan2(seen.y, seen.z)) * Mathf.Rad2Deg, wide = Mathf.Abs(Mathf.Atan2(seen.x, seen.z)) * Mathf.Rad2Deg;
                if (high > 25f || wide > 36f) cost += 8f;
                cost += Mathf.Max(0f, 2.6f - room) * 3f;
                if (Enclosed(eye)) cost += 12f;
                if (Physics.CheckSphere(eye, Radius, Things, QueryTriggerInteraction.Ignore)) cost += 3f;
                if (!Sees(eye, next)) cost += 10f;
                if (Near(eye, next, centre, 0.42f) || Near(eye, next, centre + Vector3.up * 0.45f, 0.32f) || Near(eye, next, swung, 0.36f)) cost += 2.5f;
                turned = Quaternion.Euler(pitch + d.y + lean, yaw + d.x, 0f);
                if (cost < best) cost += Mathf.Lerp((Hidden(eye, centre, turned) + Swung(front) + Swung(back) + Swung(top)) / 4f, Swung(restAt) * 2f, still) * config.HiddenWeight;
                if (cost < best) cost += Crowded(eye, turned, 1.9f) * 5f + OffPicture(eye, turned, centre).magnitude * 4f;
                if (cost < best) { best = cost; pick = d; bestTilt = lean; bestSide = s; }
            }
            detour = pick;
            tilt = bestTilt;
            shoulder = bestSide;
        }

        /// <summary>Share of the picture taken up by scenery right in front of the lens, such as a sign or an awning.</summary>
        static float Crowded(Vector3 eye, Quaternion rot, float range)
        {
            int hits = 0;
            for (int y = -1; y <= 1; y++)
                for (int x = -2; x <= 2; x++)
                    if (Physics.Raycast(eye, rot * new Vector3(x * 0.42f, y * 0.45f, 1f), range, Blocking, QueryTriggerInteraction.Ignore)) hits++;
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
        static bool Touching(Vector3 p) => Physics.CheckSphere(p, Radius, Layers.World, QueryTriggerInteraction.Ignore) || Swallowed(p);

        /// <summary>In the middle of a planter or a crate nothing touches the camera, but there are walls of the same thing on all four sides.</summary>
        static bool Swallowed(Vector3 p)
        {
            foreach (var dir in Around) if (!Ends(p + dir * 1.2f, -dir, 1.2f, out _)) return false;
            return true;
        }

        /// <summary>
        /// How far back the camera can go. Starts from a free spot at the body (centre) and moves to the shoulder first. A body
        /// that leans on a railing has its free spot on one side of it; the shoulder may be on the other, as long as it sees the body.
        /// </summary>
        static float Reachable(Vector3 centre, Vector3 body, Vector3 focusPoint, Quaternion rot, float side, float want, out Vector3 origin)
        {
            var shoulder = focusPoint + rot * Vector3.right * side;
            origin = Along(centre, focusPoint - centre);
            origin = Along(origin, rot * Vector3.right * side);
            if (Enclosed(origin)) origin = centre;
            if ((origin - shoulder).sqrMagnitude > 0.01f && !Touching(shoulder) && Hidden(shoulder, body, rot) < 0.5f && !Enclosed(shoulder)) origin = shoulder;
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

        static readonly Vector2[] Spots = { new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(0f, -0.5f), new Vector2(0.26f, 0.22f), new Vector2(-0.26f, 0.22f), new Vector2(0.24f, -0.24f), new Vector2(-0.24f, -0.24f) };

        /// <summary>Share of the orangutan behind scenery, 0 to 1.</summary>
        static float Hidden(Vector3 eye, Vector3 centre, Quaternion rot)
        {
            int hidden = 0;
            foreach (var s in Spots) if (Physics.Linecast(eye, centre + rot * s, Blocking, QueryTriggerInteraction.Ignore)) hidden++;
            return hidden / (float)Spots.Length;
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
            // the smaller steps find the gaps between the bars of a railing or a rack
            for (float r = Post; r > 0.08f; r -= 0.075f)
                if (!Solid(Vector3.left * r) && !Solid(Vector3.right * r) || !Solid(Vector3.up * r) && !Solid(Vector3.down * r)) return true;
            return false;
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
