using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// Keeps the orangutan of this window out of the other one. Each window sees the other player a moment late, so two hard capsules
    /// would sink into each other and bounce. Instead this one slows down in time and gives way softly, for where the other one is by now.
    /// </summary>
    [DefaultExecutionOrder(10)]         // after the controller has decided its speed, before the physics step uses it
    public sealed class KeepDistance : MonoBehaviour
    {
        private const float BodyHeight = 1.05f;     // m; above this one jumps over the other

        [SerializeField] private CoopConfig config;
        [SerializeField] private OrangutanController controller;
        [SerializeField] private CapsuleCollider capsule;

        private RemoteOrangutan other;

        private void FixedUpdate()
        {
            var game = SandboxGame.Instance;
            if (!controller.enabled || game == null || game.Everyone.Count < 2)
            {
                return;
            }
            if (other == null || !ReferenceEquals(game.Everyone[1], other))
            {
                other = game.Everyone[1] as RemoteOrangutan;
                if (other == null)
                {
                    return;
                }
                other.PassThrough(capsule);
            }
            if (!other.IsSolid || (controller.State != ApeState.Ground && controller.State != ApeState.Air))
            {
                return;
            }
            var body = controller.Body;
            var to = other.transform.position + other.Velocity * config.PartnerLead - body.position;
            if (Mathf.Abs(to.y) > BodyHeight)
            {
                return;
            }
            to.y = 0f;
            float distance = to.magnitude;
            var way = distance > 0.01f ? to / distance : transform.right;
            float gap = distance - config.PersonalSpace;
            float allowed = gap * (gap > 0f ? config.ApproachRate : config.GiveWayRate);
            float closing = Vector3.Dot(body.linearVelocity, way);
            if (closing > allowed)
            {
                body.linearVelocity += way * (allowed - closing);
            }
        }
    }
}
