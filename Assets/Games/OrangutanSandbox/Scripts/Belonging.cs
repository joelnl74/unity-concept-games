using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A hat, phone, snack or bag that belongs to somebody. As long as they have it, it hangs on them; loose it is a prop
    /// like any other. It is never gone for good: a new one, or the same one, always turns up with its owner again.
    /// </summary>
    [RequireComponent(typeof(PropItem))]
    public class Belonging : MonoBehaviour
    {
        const float LastFlashAfter = 0.35f;

        [SerializeField] BelongingDefinition definition;
        [Tooltip("Hidden while it is in a pocket.")]
        [SerializeField] GameObject look;
        [Tooltip("Shown once it is broken. Empty for things that do not break.")]
        [SerializeField] GameObject[] cracks = new GameObject[0];

        public BelongingDefinition Definition => definition;
        public BelongingKind Kind => definition.Kind;
        public PropItem Item { get; private set; }
        public TownspersonThings Owner { get; private set; }
        /// <summary>With its owner, also when it is in a pocket.</summary>
        public bool Worn { get; private set; }
        public bool Broken { get; private set; }
        /// <summary>It broke in this window. Told to the other one.</summary>
        public event System.Action<Belonging> Broke;
        public bool Visible => look.activeSelf;
        /// <summary>When it left its owner.</summary>
        public float LostAt { get; private set; }
        public Vector3 Position => Item.Held ? transform.position : Item.Centre;

        SandboxGame game;
        Renderer[] parts;
        bool fallsApart;
        float flashAt = -1f;

        public void Init(SandboxGame g, TownspersonThings owner)
        {
            game = g;
            Owner = owner;
            Item = GetComponent<PropItem>();
            parts = look.GetComponentsInChildren<Renderer>(true);
            Repair();
        }

        /// <summary>Hangs it on its owner. Out of sight means in a pocket.</summary>
        public void Wear(Transform spot, bool visible)
        {
            Item.Attach(spot);
            Worn = true;
            fallsApart = false;
            look.SetActive(visible);
            Shade(Kind != BelongingKind.Hat);
        }

        /// <summary>A hat somebody wears throws no shadow, so that the face under it can be read from across the street.</summary>
        void Shade(bool on)
        {
            foreach (var r in parts) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Hide() => look.SetActive(false);

        /// <summary>Somebody or something else has it, or it is on the ground.</summary>
        public void LeaveOwner()
        {
            if (!Worn) return;
            Worn = false;
            LostAt = Time.time;
            look.SetActive(true);
            Shade(true);
            Owner.Left(this);
        }

        /// <summary>Out of their hands and through the air. What can break breaks where it comes down.</summary>
        public void KnockAway(Vector3 v)
        {
            var from = transform.position;
            LeaveOwner();
            Item.Release(from, v);
            Item.Body.angularVelocity = Random.onUnitSphere * 11f;
            fallsApart = definition.BreakSpeed > 0f;
        }

        /// <summary>Straight back to its owner, wherever it is.</summary>
        public void GoHome() => Owner.Replace(this);

        public void Repair()
        {
            Broken = false;
            foreach (var c in cracks) c.SetActive(false);
        }

        public void Crack()
        {
            Broken = true;
            foreach (var c in cracks) c.SetActive(true);
        }

        public void Hit(float speed, Vector3 at)
        {
            if (Broken || Worn || Item.IsMirror || definition.BreakSpeed <= 0f || speed < definition.BreakSpeed && !fallsApart) return;
            Break(at);
            Broke?.Invoke(this);
        }

        public void Break(Vector3 at)
        {
            Crack();
            fallsApart = false;
            game.Fx.Sparks(at);
            game.Audio.PlayAt("phone_crack", at, 0.9f);
            flashAt = Time.time + LastFlashAfter;
        }

        void Update()
        {
            // one last picture, of nothing in particular
            if (flashAt < 0f || Time.time < flashAt) return;
            flashAt = -1f;
            if (Worn) return;
            game.Fx.Flash(Position + Vector3.up * 0.6f, 0.4f);
            game.Fx.Sparks(Position);
            game.Audio.PlayAt("camera_shutter", Position, 0.5f, 0.35f);
        }
    }
}
