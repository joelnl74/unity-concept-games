using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Switches the town's lamps by the day clock: the glowing materials of every group, and the nearest real lights. Every Town
    /// Lamp in the scene is found when the game starts, so a copied lamp just works.
    /// </summary>
    public sealed class TownLamps : MonoBehaviour
    {
        [SerializeField] private DayClock clock;
        [SerializeField] private TownLampsConfig config;
        [Tooltip("Lights near this one are on.")]
        [SerializeField] private Transform viewer;

        private readonly List<TownLamp> lamps = new List<TownLamp>();
        private LampGroup[] groups;
        private GlowMaterial[][] glows;
        private float[] levels;
        private int[] groupOf;
        private float[] distances;
        private float[] nearest;

        public IReadOnlyList<TownLamp> Lamps => lamps;
        public int LightsOn { get; private set; }

        private void OnEnable()
        {
            groups = config.Groups.ToArray();
            levels = new float[groups.Length];
            glows = new GlowMaterial[groups.Length][];
            for (int g = 0; g < groups.Length; g++)
            {
                var entries = groups[g].Glows;
                glows[g] = new GlowMaterial[entries.Length];
                for (int i = 0; i < entries.Length; i++)
                {
                    glows[g][i] = new GlowMaterial(entries[i].Material);
                }
            }
            if (groupOf == null)
            {
                Collect();
            }
        }

        private void OnDisable()
        {
            foreach (var group in glows)
            {
                foreach (var glow in group)
                {
                    glow.PutBack();
                }
            }
        }

        private void Collect()
        {
            transform.root.GetComponentsInChildren(true, lamps);
            groupOf = new int[lamps.Count];
            distances = new float[lamps.Count];
            nearest = new float[config.MostLights + 1];
            for (int i = 0; i < lamps.Count; i++)
            {
                lamps[i].Init();
                groupOf[i] = Array.IndexOf(groups, lamps[i].Group);
                if (groupOf[i] < 0)
                {
                    Debug.LogError($"{lamps[i].name}: its lamp group {lamps[i].Group} is not in {config.name}, so it stays dark. Add it to Groups there.", lamps[i]);
                }
            }
        }

        private void LateUpdate()
        {
            float hour = clock.Hour;
            for (int g = 0; g < groups.Length; g++)
            {
                levels[g] = groups[g].Level(hour);
                var entries = groups[g].Glows;
                for (int i = 0; i < entries.Length; i++)
                {
                    glows[g][i].Show(Color.LerpUnclamped(glows[g][i].Own, entries[i].Lit, levels[g]));
                    glows[g][i].Light(levels[g] > 0f);
                }
            }
            ShineNearest();
        }

        /// <summary>
        /// The first light that no longer fits sets the edge: what is only just nearer is almost dark, so none of them pops when
        /// two change places.
        /// </summary>
        private void ShineNearest()
        {
            Vector3 middle = viewer.position + viewer.forward * config.Ahead;
            Array.Fill(nearest, config.Farthest);
            for (int i = 0; i < distances.Length; i++)
            {
                bool wants = groupOf[i] >= 0 && lamps[i].isActiveAndEnabled && lamps[i].Wanted(levels[groupOf[i]]) > 0f;
                distances[i] = wants ? (lamps[i].transform.position - middle).magnitude : float.MaxValue;
                Insert(distances[i]);
            }
            float edge = nearest[nearest.Length - 1];
            LightsOn = 0;
            for (int i = 0; i < distances.Length; i++)
            {
                float near = Mathf.Clamp01((edge - distances[i]) / config.Fade);
                float share = near > 0f ? near * lamps[i].Wanted(levels[groupOf[i]]) : 0f;
                lamps[i].Shine(share);
                if (share > 0f)
                {
                    LightsOn++;
                }
            }
        }

        private void Insert(float distance)
        {
            for (int k = nearest.Length - 1; k >= 0 && distance < nearest[k]; k--)
            {
                if (k + 1 < nearest.Length)
                {
                    nearest[k + 1] = nearest[k];
                }
                nearest[k] = distance;
            }
        }
    }
}
