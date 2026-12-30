using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>Anything that can be picked up, carried, thrown or knocked over. The leaf blower is a prop you can also run.</summary>
    public class PropItem : MonoBehaviour
    {
        public string Type { get; private set; }
        public Rigidbody Body { get; private set; }
        public bool IsBlower => Type == "LeafBlower";
        public bool Held { get; private set; }
        public Vector3 Centre => Body.worldCenterOfMass;

        Collider[] colliders;
        Vector3 home;
        Quaternion homeRot;
        float lastHit;

        static float MassOf(string type)
        {
            switch (type)
            {
                case "Apple": case "Banana": return 0.4f;
                case "Table": return 9f;
                case "Umbrella": case "Bin": return 7f;
                case "Crate": return 6f;
                case "LeafBlower": return 3f;
                default: return 2.5f;
            }
        }

        public void Init(string type)
        {
            Type = type;
            home = transform.position;
            homeRot = transform.rotation;
            foreach (var mf in GetComponentsInChildren<MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.convex = true;
                mc.sharedMesh = mf.sharedMesh;
                if (type == "Umbrella") { Destroy(mc); AddUmbrellaColliders(); }
            }
            foreach (var t in GetComponentsInChildren<Transform>()) t.gameObject.layer = Layers.Prop;
            Body = gameObject.AddComponent<Rigidbody>();
            Body.mass = MassOf(type);
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.linearDamping = 0.1f;
            Body.angularDamping = type == "Apple" ? 0.2f : 0.6f;
            if (type == "Umbrella") Body.centerOfMass = new Vector3(0f, 0.5f, 0f);
            Body.Sleep();
            colliders = GetComponentsInChildren<Collider>();
        }

        void AddUmbrellaColliders()
        {
            var pole = gameObject.AddComponent<CapsuleCollider>();
            pole.center = new Vector3(0f, 1.2f, 0f); pole.height = 2.4f; pole.radius = 0.05f;
            var foot = gameObject.AddComponent<BoxCollider>();
            foot.center = new Vector3(0f, 0.04f, 0f); foot.size = new Vector3(0.44f, 0.08f, 0.44f);
            var top = gameObject.AddComponent<BoxCollider>();
            top.center = new Vector3(0f, 2.2f, 0f); top.size = new Vector3(1.8f, 0.3f, 1.8f);
        }

        public void PickUp(Transform hand)
        {
            Held = true;
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.None;
            foreach (var c in colliders) if (c != null) c.enabled = false;
            transform.SetParent(hand, true);
            transform.localRotation = Quaternion.identity;
            // hold bulky things by their middle and the blower by its handle
            var local = IsBlower ? Vector3.up * 0.16f : transform.InverseTransformPoint(RendererCentre());
            transform.localPosition = -local;
        }

        Vector3 RendererCentre()
        {
            var r = GetComponentInChildren<Renderer>();
            return r.transform.TransformPoint(r.localBounds.center);
        }

        public void Release(Vector3 position, Vector3 velocity)
        {
            Held = false;
            transform.SetParent(SandboxGame.Instance.Level.transform, true);
            transform.position += position - RendererCentre();
            foreach (var c in colliders) if (c != null) c.enabled = true;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.linearVelocity = velocity;
            Body.angularVelocity = Random.insideUnitSphere * Mathf.Min(8f, velocity.magnitude);
        }

        void OnCollisionEnter(Collision c)
        {
            float hit = c.relativeVelocity.magnitude;
            if (hit < 2.2f || Time.time - lastHit < 0.12f || Time.timeSinceLevelLoad < 2f) return;
            lastHit = Time.time;
            var g = SandboxGame.Instance;
            if (g == null) return;
            g.Audio.PlayAt(Type == "Crate" || Type == "Chair" || Type == "Table" || Type == "Sign" ? "knock_wood" : "knock_soft", c.GetContact(0).point, Mathf.Clamp01(hit / 10f));
            if (hit > 7f) g.Fx.Puff(c.GetContact(0).point, 3, 0.18f);
        }

        void FixedUpdate()
        {
            if (!Held && transform.position.y < -3.2f)   // sank in the bay: put it back where it came from
            {
                Body.linearVelocity = Body.angularVelocity = Vector3.zero;
                Body.position = home + Vector3.up * 0.3f;
                Body.rotation = homeRot;
            }
        }
    }
}
