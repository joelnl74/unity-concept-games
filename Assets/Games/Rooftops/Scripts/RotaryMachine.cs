using ConceptGames;
using UnityEngine;

namespace CleanTheFlue.Rooftops
{
    /// <summary>
    /// A motor bolted to a chimney stack that lowers a spinning brush down the flue and digs from the top.
    /// Loose soot goes into its bin. Every <see cref="SootLine.BagSize"/> units it drops a bag from the spout onto the
    /// roof cell in front of the stack, but only if a chute sits there. Without a line the bin fills and the
    /// machine stalls until you empty it by hand (E).
    /// </summary>
    public class RotaryMachine : MonoBehaviour
    {
        public Chimney Chimney { get; private set; }
        public float Bin { get; private set; }
        public const float BinCap = 80f;
        public bool Stalled => Bin >= BinCap - 0.01f;
        public bool Working { get; private set; }
        public bool Connected => line.Unlocked && line.At(Port.x, Port.y) != null;
        public Vector2Int Port => SootLine.PortOf(Chimney.Index);
        public float Power => 0.9f * (1f + 0.35f * up.Level(RoofUpgrade.Bristles));

        RoofUpgrades up;
        SootLine line;
        Transform rod, head;
        Material lamp;
        AudioSource hum;
        Vector3 spout;
        float topY, topTimer, headY, shipCooldown;
        float cx, top;

        public void Init(Chimney chimney, RoofUpgrades upgrades, SootLine sootLine)
        {
            Chimney = chimney; up = upgrades; line = sootLine;
            cx = chimney.Centre.x; top = RoofGeo.StackTop;
            var body = GameAssets.Lit(new Color(0.35f, 0.42f, 0.32f), null, 1, 1, 0.45f, 0.4f);
            var steel = GameAssets.Lit(new Color(0.55f, 0.56f, 0.6f), null, 1, 1, 0.6f, 0.8f);
            var dark = GameAssets.Lit(new Color(0.1f, 0.1f, 0.11f), null, 1, 1, 0.3f, 0.5f);
            var brass = GameAssets.Lit(new Color(0.8f, 0.6f, 0.3f), null, 1, 1, 0.7f, 0.9f);

            var motor = Make.Prim(PrimitiveType.Cube, "Motor", transform, new Vector3(cx, top + 0.25f, 0.6f), new Vector3(0.62f, 0.42f, 0.34f), body, true);
            var part = motor.AddComponent<ChimneyPart>();
            part.Chimney = chimney;
            part.IsMachine = true;
            Make.Prim(PrimitiveType.Cylinder, "Flywheel", transform, new Vector3(cx + 0.36f, top + 0.27f, 0.6f), new Vector3(0.3f, 0.03f, 0.3f), brass)
                .transform.localRotation = Quaternion.Euler(0, 0, 90f);
            Make.Prim(PrimitiveType.Cube, "Arm", transform, new Vector3(cx, top + 0.5f, 0.28f), new Vector3(0.1f, 0.08f, 0.66f), steel);
            Make.Prim(PrimitiveType.Cylinder, "Chimneylet", transform, new Vector3(cx - 0.18f, top + 0.6f, 0.62f), new Vector3(0.08f, 0.2f, 0.08f), dark);
            lamp = GameAssets.Emissive(new Color(0.4f, 1f, 0.4f), new Color(0.2f, 0.9f, 0.2f) * 2f);
            Make.Prim(PrimitiveType.Sphere, "Lamp", transform, new Vector3(cx + 0.18f, top + 0.5f, 0.6f), Vector3.one * 0.09f, lamp);

            rod = Make.Prim(PrimitiveType.Cylinder, "Rod", transform, Vector3.zero, Vector3.one, steel).transform;
            head = new GameObject("Head").transform;
            head.SetParent(transform, false);
            Make.Prim(PrimitiveType.Cylinder, "Hub", head, Vector3.zero, new Vector3(0.18f, 0.06f, 0.18f), steel);
            for (int i = 0; i < 6; i++)
            {
                var bristle = Make.Prim(PrimitiveType.Cube, "Bristles", head, Vector3.zero, new Vector3(0.8f, 0.05f, 0.08f), dark);
                bristle.transform.localRotation = Quaternion.Euler(0, i * 30f, 0);
            }

            // spout on the stack's street side, angled down at the roof cell in front of it
            var port = SootLine.CellPos(Port.x, Port.y);
            var spoutTop = new Vector3(cx, RoofGeo.StackBase + 0.95f, -RoofGeo.StackHalf - 0.05f);
            spout = Vector3.Lerp(spoutTop, port, 0.55f) + Vector3.up * 0.1f;
            var chute = Make.Prim(PrimitiveType.Cube, "Spout", transform, (spoutTop + spout) * 0.5f,
                new Vector3(0.28f, 0.06f, Vector3.Distance(spoutTop, spout) + 0.1f), steel);
            chute.transform.rotation = Quaternion.LookRotation(spout - spoutTop, Vector3.up);
            Make.Prim(PrimitiveType.Cube, "Hatch", transform, spoutTop + new Vector3(0, 0.08f, 0.02f), new Vector3(0.34f, 0.3f, 0.04f), dark);

            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = GameAssets.Clip("motor_loop");
            hum.loop = true;
            hum.spatialBlend = 1f;
            hum.minDistance = 1.5f;
            hum.maxDistance = 18f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.volume = 0f;
            if (hum.clip != null) hum.Play();

            topY = chimney.TopRemainingY();
            headY = top;
        }

        public void Add(float units) => Bin = Mathf.Min(BinCap, Bin + units);

        /// <summary>Empties the bin (into your sack); returns how much was taken.</summary>
        public float Empty(RoofEconomy eco)
        {
            float taken = eco.Take(Bin);
            Bin -= taken;
            return taken;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            topTimer -= dt;
            if (topTimer <= 0f) { topY = Chimney.TopRemainingY(); topTimer = 0.25f; }

            Working = Chimney.Remaining > 0 && !Stalled;
            float targetY = Chimney.Remaining > 0 ? topY : top - 0.3f;
            headY = Mathf.MoveTowards(headY, targetY, dt * 1.5f);
            if (Working && Mathf.Abs(headY - targetY) < 0.1f)
                Chimney.Scrub(new Vector3(cx, topY, 0f), 0.62f, Power, dt, this);

            // rod from the arm down to the brush head
            float armY = top + 0.46f;
            rod.position = new Vector3(cx, (armY + headY) * 0.5f, 0f);
            rod.localScale = new Vector3(0.05f, Mathf.Max(0.01f, (armY - headY) * 0.5f), 0.05f);
            head.position = new Vector3(cx, headY, 0f);
            if (Working) head.Rotate(0f, 540f * dt, 0f, Space.Self);

            // ship full bags down the line
            shipCooldown -= dt;
            if (shipCooldown <= 0f && line.Unlocked && (Bin >= SootLine.BagSize || (Chimney.Remaining == 0 && Bin > 0.5f)))
            {
                float u = Mathf.Min(Bin, SootLine.BagSize);
                if (line.Emit(Port, u, spout)) { Bin -= u; shipCooldown = 0.35f; }
            }

            var c = Stalled ? new Color(1f, 0.3f, 0.2f) : Working ? new Color(0.3f, 1f, 0.35f) : new Color(1f, 0.75f, 0.2f);
            lamp.color = c;
            if (lamp.HasProperty("_EmissionColor")) lamp.SetColor("_EmissionColor", c * 2f);
            if (hum != null) hum.volume = Mathf.MoveTowards(hum.volume, (Working ? 0.4f : 0f) * ConceptSettings.Sfx, dt);
        }
    }
}
