using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Anything that can be picked up, carried, thrown or knocked over. The leaf blower is a prop you can also run.
    /// It belongs where it stands in the scene: that is where people put it back and where a reset sends it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public partial class PropItem : MonoBehaviour
    {
        const float MovedDistance = 0.3f, TippedAngle = 35f, StirTime = 3f, LargestReach = 0.45f;
        const float QuietAfterLoad = 2f, HitPause = 0.12f, SunkHeight = -3.2f;
        const float BayBelow = -0.9f;       // nothing on land lies this low

        [Tooltip("What kind of thing this is. Shared by every prop of the type.")]
        [SerializeField] PropDefinition definition;

        public PropDefinition Definition => definition;
        public string Type => definition.TypeName;
        public Rigidbody Body { get; private set; }
        public bool IsBlower => definition.IsBlower;
        public bool IsCamera => definition.IsCamera;
        public bool Held { get; private set; }
        public Vector3 Centre => Body.worldCenterOfMass;
        public StreetChain Chain { get; set; }      // the chain reaction it belongs to, if any
        public Vector3 Home => home;
        /// <summary>Set when somebody owns it: a hat, a phone, a snack. Null for the furniture of the street.</summary>
        public Belonging Belonging { get; private set; }
        /// <summary>Somebody picked it up and left it lying about.</summary>
        public bool Handled { get; private set; }
        /// <summary>In a shop and not paid for: it cannot be picked up.</summary>
        public bool IsForSale => stock != null && stock.IsForSale;
        /// <summary>A shop brings a new one, so nobody in the street has to put it back.</summary>
        public bool IsShopStock => stock != null;
        /// <summary>In the bay. It bobs about for a while and is then put back.</summary>
        public bool Afloat => afloatFor > 0f;
        /// <summary>No longer where it belongs, or lying on its side.</summary>
        public bool Moved => Belonging == null && ((transform.position - home).sqrMagnitude > MovedDistance * MovedDistance || Vector3.Angle(transform.up, homeRot * Vector3.up) > TippedAngle);
        /// <summary>Asleep, or as good as: nothing is still falling over because of it.</summary>
        public bool Settled => !Held && (Body.IsSleeping() || Time.time - stirredAt > StirTime);
        /// <summary>Half the width, for walking up to it and for carrying it clear of the chest.</summary>
        public float Reach { get; private set; }

        SandboxGame game;
        Collider[] colliders;
        Renderer look;
        ShopStock stock;
        Transform homeParent;
        Vector3 home;
        Quaternion homeRot;
        float afloatFor, lastHit, stirredAt, slowFor, rocking, damping, spinDamping;
        int holdSteps;

        public void Init(SandboxGame g)
        {
            game = g;
            Belonging = GetComponent<Belonging>();
            stock = GetComponent<ShopStock>();
            homeParent = Belonging != null ? g.Level.transform : transform.parent;      // loose, it no longer follows its owner
            home = transform.position;
            homeRot = transform.rotation;
            Body = GetComponent<Rigidbody>();
            damping = Body.linearDamping;
            spinDamping = Body.angularDamping;
            Body.Sleep();
            colliders = GetComponentsInChildren<Collider>();
            look = GetComponentInChildren<Renderer>();
            FindDrink();
            var size = look.bounds.extents;
            Reach = Mathf.Min(LargestReach, Mathf.Max(size.x, size.z));
        }

        /// <summary>Hangs it exactly on a spot, without a body or colliders of its own.</summary>
        public void Attach(Transform spot)
        {
            Carry(spot);
            transform.localPosition = Vector3.zero;
        }

        public void PickUp(Transform hand)
        {
            if (Belonging != null) Belonging.LeaveOwner();
            Handled = true;
            Carry(hand);
            // hold bulky things by their middle and the blower by its handle
            var local = IsBlower ? definition.Handle : transform.InverseTransformPoint(RendererCentre());
            transform.localPosition = -local;
        }

        void Carry(Transform hand)
        {
            Held = true;
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.None;
            foreach (var c in colliders) if (c != null) c.enabled = false;
            transform.SetParent(hand, true);
            transform.localRotation = Quaternion.identity;
        }

        Vector3 RendererCentre() => look.transform.TransformPoint(look.localBounds.center);

        public void Release(Vector3 position, Vector3 velocity)
        {
            Held = false;
            transform.SetParent(homeParent, true);
            transform.position += position - RendererCentre();
            Body.position = transform.position;     // otherwise the physics lets go of it where the hand is
            Body.rotation = transform.rotation;
            foreach (var c in colliders) if (c != null) c.enabled = true;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.linearVelocity = velocity;
            Body.angularVelocity = Random.insideUnitSphere * Mathf.Min(8f, velocity.magnitude);
        }

        /// <summary>Moves a held prop from the hands to the spot it belongs. At 1 it is let go, upright and at rest.</summary>
        public void PutBack(Vector3 from, Quaternion fromRot, float t)
        {
            if (transform.parent != homeParent) transform.SetParent(homeParent, true);
            float s = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(Vector3.Lerp(from, home, s) + Vector3.up * (0.25f * Mathf.Sin(s * Mathf.PI)), Quaternion.Slerp(fromRot, homeRot, s));
            if (t < 1f) return;
            Held = Handled = false;
            if (Drink != null) Drink.Refill();      // only now: a can that is held is moved to the middle of the hand when it changes its look
            foreach (var c in colliders) if (c != null) c.enabled = true;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.maxDepenetrationVelocity = 1.5f;       // ease out of whoever is standing there
            Body.linearVelocity = Body.angularVelocity = Vector3.zero;
            Body.Sleep();
        }


        /// <summary>Back to where it belongs, asleep.</summary>
        public void SendHome()
        {
            if (Belonging != null) { Belonging.GoHome(); return; }
            Handled = false;
            if (Drink != null) Drink.Refill();
            GoHome();
            holdSteps = 4;      // physics wakes a moved prop once it notices the old contacts are gone
        }

        void GoHome()
        {
            transform.SetPositionAndRotation(home, homeRot);
            Body.position = home;
            Body.rotation = homeRot;
            Body.linearVelocity = Body.angularVelocity = Vector3.zero;
            slowFor = rocking = 0f;
            Body.Sleep();
        }

        /// <summary>Wind from the leaf blower. A parasol catches it high up, so it tips over instead of sliding.</summary>
        public void Blow(Vector3 impulse)
        {
            Blown?.Invoke(this);
            slowFor = rocking = 0f;
            Body.AddForceAtPosition(impulse, definition.WindHeight > 0f ? transform.TransformPoint(0f, definition.WindHeight, 0f) : Centre, ForceMode.Impulse);
        }

        /// <summary>Apples lose their last bit of roll, and a prop that has all but stopped goes to sleep.</summary>
        void Settle()
        {
            if (Held || Body.isKinematic) return;
            if (holdSteps > 0) { holdSteps--; GoHome(); return; }
            if (Body.IsSleeping()) return;
            float v = Body.linearVelocity.magnitude, spin = Body.angularVelocity.magnitude;
            Body.angularDamping = v < definition.RollStopSpeed ? 6f : spinDamping;
            // something still rocking on top of another prop after a few seconds is held back until it stops, an apple that rolls on and on sooner
            rocking = v < definition.RockingSpeed && spin < definition.RockingSpin ? rocking + Time.fixedDeltaTime : 0f;
            float hold = Mathf.Clamp01(rocking - definition.RockingPatience);
            Body.linearDamping = damping + hold * 5f;
            Body.angularDamping += hold * 5f;
            slowFor = v < 0.06f + hold * 0.3f && spin < 0.25f + hold * 1.5f ? slowFor + Time.fixedDeltaTime : 0f;
            if (slowFor > 0.6f) { slowFor = 0f; Body.Sleep(); }
        }

        void OnCollisionEnter(Collision c)
        {
            Struck?.Invoke(this, c);
            float hit = c.relativeVelocity.magnitude;
            if (Belonging != null) Belonging.Hit(hit, c.GetContact(0).point);
            if (game == null || hit < definition.MinHit || Time.time - lastHit < HitPause || Time.timeSinceLevelLoad < QuietAfterLoad) return;
            lastHit = Time.time;
            var at = c.GetContact(0).point;
            game.Audio.PlayAt(definition.HitSound, at, Mathf.Clamp01(0.15f + hit / 9f));
            game.Noise(at, Mathf.Min(definition.NoiseMax, hit * definition.NoisePerSpeed));
            if (hit > definition.DustHit) game.Fx.Puff(at, 3, 0.18f);
            if (hit > definition.BitsHit) game.Fx.Break(definition.Bits, at, -c.relativeVelocity, definition.BitsColor);
        }

        void Splash(Vector3 c)
        {
            var water = game.Level.Water;
            game.Fx.Plop(new Vector3(c.x, water.Level, c.z), 12);
            water.Ring(c, Mathf.Clamp(Body.linearVelocity.magnitude * 0.12f, 0.4f, 1.1f));
            game.Audio.PlayAt("splash", c, 0.35f);
        }

        /// <summary>Everything in this town floats: it bobs on the waves for a while before it is fished out.</summary>
        void Float()
        {
            if (Held || Body.isKinematic || Centre.y > BayBelow) { afloatFor = 0f; return; }
            var water = game.Level.Water;
            var c = Centre;
            float depth = water.Height(c.x, c.z) + water.FloatHeight - c.y;
            if (depth < 0f) return;
            if (afloatFor <= 0f) Splash(c);
            afloatFor += Time.fixedDeltaTime;
            var v = Body.linearVelocity;
            Body.AddForce(Vector3.up * (9.81f * Mathf.Min(2.4f, depth / 0.16f)) - new Vector3(v.x * 0.9f, v.y * 3.2f, v.z * 0.9f), ForceMode.Acceleration);
            Body.AddTorque(-Body.angularVelocity * 1.6f, ForceMode.Acceleration);
            if (afloatFor < water.FloatTime) return;
            afloatFor = 0f;
            SendHome();
        }

        void FixedUpdate()
        {
            if (game == null) return;
            if (IsMirror || settleSteps > 0) { FollowReal(); return; }
            Settle();
            Float();
            if (Held || Body.linearVelocity.sqrMagnitude > 0.06f) stirredAt = Time.time;
            if (!Held && transform.position.y < SunkHeight)   // sank in the bay: put it back where it came from
            {
                if (Belonging != null) { Belonging.GoHome(); return; }
                Body.linearVelocity = Body.angularVelocity = Vector3.zero;
                Body.position = home + Vector3.up * 0.3f;
                Body.rotation = homeRot;
            }
        }
    }
}
