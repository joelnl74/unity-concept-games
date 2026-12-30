using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// The torso: a pelvis and a chest that overlap at the waist, so the spine can bend there and get longer without showing a
    /// gap. Everything here is in the space of the model. See Orangutan_Style_A/CONTRACT_RIG.md.
    /// </summary>
    public partial class OrangutanPose
    {
        const float RestSpine = 0.34f;          // hip line to shoulder line in the rest pose, m

        bool hasSpine;
        Vector3 hipsRest, waistRest;            // pivots of pelvis and chest
        float spineExtra;                       // m longer than at rest

        /// <summary>From the hip line to the shoulder line along both halves of the spine, metres.</summary>
        public float SpineLength => RestSpine + spineExtra;
        /// <summary>Angle between chest and pelvis, degrees.</summary>
        public float SpineBend => hasSpine ? Quaternion.Angle(pelvis.Now, chest.Now) : 0f;

        void InitSpine()
        {
            var missing = new List<string>();
            Need(pelvisPart, "pelvisPart", missing);
            Need(chestPart, "chestPart", missing);
            Need(headSocket, "headSocket", missing);
            Need(headCrown, "headCrown", missing);
            Need(motion, "motion", missing);
            hasSpine = missing.Count == 0;
            if (!hasSpine)
            {
                Debug.LogError("OrangutanPose on '" + name + "' has empty fields, so the back stays straight: " + string.Join(", ", missing)
                    + ". Assign them in Prefabs/Orangutan.prefab, see Orangutan_Style_A/CONTRACT_RIG.md.", this);
                return;
            }
            pelvis = Rest(pelvisPart);
            chest = Rest(chestPart);
            pelvis.Scale = pelvisPart.localScale;
            pelvis.Axis = AxisAlong(pelvis);
            hipsRest = model.InverseTransformPoint(pelvisPart.position);
            waistRest = model.InverseTransformPoint(chestPart.position);
        }

        /// <summary>Turns the torso as a whole. The pelvis makes a part of the turn and the chest the rest, so the back is curved.</summary>
        void Torso(Vector3 euler, float k, float extra = 0f)
        {
            if (!hasSpine)
            {
                return;
            }
            var turn = Quaternion.Euler(euler);
            // both halves are equally long, so the shoulders end up about where one stiff torso would put them
            Spine(Quaternion.SlerpUnclamped(Quaternion.identity, turn, motion.SpinePelvisShare), Quaternion.SlerpUnclamped(Quaternion.identity, turn, 2f - motion.SpinePelvisShare), extra, k);
        }

        /// <summary>
        /// Turns both parts on their own and makes the spine extra metres longer. The hips stay where they are. Bend and length
        /// are kept within the limits of MotionConfig, which is as far as the fur covers the waist.
        /// </summary>
        void Spine(Quaternion pelvisTurn, Quaternion chestTurn, float extra, float k)
        {
            if (!hasSpine)
            {
                return;
            }
            SetQ(pelvis, pelvisTurn, k);
            SetQ(chest, Quaternion.RotateTowards(pelvisTurn, chestTurn, motion.SpineMaxBend), k);
            spineExtra = Mathf.Lerp(spineExtra, Mathf.Clamp(extra, 0f, motion.SpineMaxExtra), k);
            var scale = Vector3.one;
            scale[pelvis.Axis] = 1f + motion.SpinePelvisGrowth * spineExtra / (waistRest.y - hipsRest.y);
            pelvis.T.localScale = Vector3.Scale(pelvis.Scale, scale);
            pelvis.T.position = model.TransformPoint(hipsRest);
            chest.T.position = model.TransformPoint(hipsRest + pelvis.Now * (waistRest - hipsRest + Vector3.up * (spineExtra * 0.5f)) + chest.Now * Vector3.up * (spineExtra * 0.5f));
        }
    }
}
