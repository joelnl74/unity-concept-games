using UnityEngine;

namespace CleanTheFlue
{
    /// <summary>
    /// Automation upgrade: a spinning brush head on a rod that drops in from the chimney top and works
    /// its way down the soot on its own.
    /// </summary>
    public class AutoBrush : MonoBehaviour
    {
        SootColumn column;
        Upgrades upgrades;
        Transform head, rod;
        AudioSource motor;
        Vector3 target;
        bool hasTarget;
        float retargetTimer;
        float rodTopY;
        readonly System.Random rnd = new System.Random(99);

        public bool Active => upgrades.Level(UpgradeId.Rotary) > 0;

        public void Init(SootColumn column, Upgrades upgrades, Vector3 chimneyTop)
        {
            this.column = column;
            this.upgrades = upgrades;
            rodTopY = chimneyTop.y + 0.6f;

            var iron = GameAssets.Lit(new Color(0.25f, 0.25f, 0.27f), null, 1, 1, 0.5f, 0.7f);
            var bristle = GameAssets.Lit(new Color(0.35f, 0.25f, 0.15f), "burlap", 1, 1, 0.05f);
            rod = Make.Prim(PrimitiveType.Cylinder, "Rod", transform, Vector3.zero, new Vector3(0.04f, 1f, 0.04f), iron).transform;
            head = new GameObject("RotaryHead").transform;
            head.SetParent(transform, false);
            Make.Prim(PrimitiveType.Cylinder, "Bristles", head, Vector3.zero, new Vector3(0.42f, 0.06f, 0.42f), bristle);
            Make.Prim(PrimitiveType.Cylinder, "Hub", head, new Vector3(0, 0.06f, 0), new Vector3(0.12f, 0.05f, 0.12f), iron);
            for (int i = 0; i < 6; i++)
            {
                var spoke = Make.Prim(PrimitiveType.Cube, "Spoke", head, Vector3.zero, new Vector3(0.44f, 0.02f, 0.03f), iron);
                spoke.transform.localRotation = Quaternion.Euler(0, i * 30f, 0);
            }
            // disc faces the camera so the spinning spokes read at a glance
            head.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            head.position = new Vector3(0, rodTopY, chimneyTop.z);

            motor = gameObject.AddComponent<AudioSource>();
            motor.clip = GameAssets.Clip("motor_loop");
            motor.loop = true;
            motor.volume = 0f;
            if (motor.clip != null) motor.Play();
            gameObject.SetActive(false);
        }

        public void Enable()
        {
            gameObject.SetActive(true);
            // a source stops when its object is deactivated, so restart the motor hum
            if (motor != null && motor.clip != null && !motor.isPlaying) motor.Play();
        }

        void Update()
        {
            int level = upgrades.Level(UpgradeId.Rotary);
            float power = upgrades.Value(UpgradeId.Rotary);
            float radius = 0.26f + level * 0.05f;
            float speed = 0.8f + level * 0.5f;

            retargetTimer -= Time.deltaTime;
            if (!hasTarget || retargetTimer <= 0f)
            {
                hasTarget = column.TryFindWorkTarget(rnd, out target);
                retargetTimer = 3.5f;
            }

            float scrubbing = 0f;
            if (hasTarget)
            {
                // keep the head on the front face so the player can see it work
                var goal = new Vector3(target.x, target.y + 0.05f, column.Min.z + column.Cell);
                head.position = Vector3.MoveTowards(head.position, goal, speed * Time.deltaTime);
                if (Vector3.Distance(head.position, goal) < 0.25f)
                {
                    int touched = column.Scrub(head.position + Vector3.forward * column.Cell, radius, power, Time.deltaTime);
                    scrubbing = touched > 0 ? 1f : 0f;
                    if (touched == 0) hasTarget = false;
                }
            }

            head.Rotate(0f, (300f + 400f * scrubbing) * Time.deltaTime, 0f, Space.Self);
            head.localScale = Vector3.one * (radius / 0.21f);
            // rod hangs from above the chimney to the head
            float top = rodTopY, bottom = head.position.y;
            rod.position = new Vector3(head.position.x, (top + bottom) * 0.5f, head.position.z);
            rod.localScale = new Vector3(0.04f, Mathf.Max(0.01f, (top - bottom) * 0.5f), 0.04f);
            if (motor != null) motor.volume = Mathf.MoveTowards(motor.volume, (0.12f + 0.15f * scrubbing) * ConceptGames.ConceptSettings.Sfx, Time.deltaTime);
        }
    }
}
