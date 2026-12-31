using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace OrangutanSandbox
{
    /// <summary>
    /// The skeleton that clips are played on. It is never seen: OrangutanPose asks it how the body is at some moment of a clip and turns
    /// the parts of the model itself, so nothing else ever writes to those. A clip is asked for by its time and not started, so it is the
    /// same at every frame rate and in every window.
    /// </summary>
    public sealed class ClipRig : MonoBehaviour
    {
        [SerializeField, Tooltip("On the skeleton from OrangutanRig.fbx, without a controller.")]
        private Animator animator;
        [SerializeField] private Transform pelvis;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform head;
        [SerializeField, Tooltip("Only its size is used.")]
        private Transform belly;
        [SerializeField, Tooltip("The middle of what it holds.")]
        private Transform can;
        [Tooltip("In all of these: left, then right.")]
        [SerializeField] private Transform[] upperArms = new Transform[2];
        [SerializeField] private Transform[] forearms = new Transform[2];
        [SerializeField] private Transform[] hands = new Transform[2];

        private readonly List<AnimationClip> clips = new List<AnimationClip>();
        private readonly List<AnimationClipPlayable> players = new List<AnimationClipPlayable>();
        private readonly Transform[] bones = new Transform[ClipPose.Count];
        private readonly Quaternion[] rest = new Quaternion[ClipPose.Count];
        private Quaternion canRest;
        private float backRest;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private int shown = -1;

        public bool IsReady => graph.IsValid();

        /// <summary>Finds out about the rest pose and gets ready for these clips. Before the first Sample.</summary>
        public void Prepare(params AnimationClip[] wanted)
        {
            bones[ClipPose.Pelvis] = pelvis;
            bones[ClipPose.Chest] = chest;
            bones[ClipPose.Head] = head;
            for (int i = 0; i < 2; i++)
            {
                bones[ClipPose.UpperArm + i] = upperArms[i];
                bones[ClipPose.Forearm + i] = forearms[i];
                bones[ClipPose.Hand + i] = hands[i];
            }
            Quaternion back = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < bones.Length; i++)
            {
                rest[i] = Quaternion.Inverse(back * bones[i].rotation);
            }
            canRest = Quaternion.Inverse(back * can.rotation);
            backRest = (chest.position - pelvis.position).magnitude;

            graph = PlayableGraph.Create(nameof(ClipRig));
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, wanted.Length);
            foreach (AnimationClip clip in wanted)
            {
                AnimationClipPlayable player = AnimationClipPlayable.Create(graph, clip);
                player.SetApplyFootIK(false);
                graph.Connect(player, 0, mixer, clips.Count);
                clips.Add(clip);
                players.Add(player);
            }
            AnimationPlayableOutput.Create(graph, "Skeleton", animator).SetSourcePlayable(mixer);
        }

        private void OnDestroy()
        {
            if (graph.IsValid())
            {
                graph.Destroy();
            }
        }

        /// <summary>How the body is, so many seconds into this clip.</summary>
        public void Sample(AnimationClip clip, float seconds, ClipPose pose)
        {
            int wanted = clips.IndexOf(clip);
            if (wanted != shown)
            {
                if (shown >= 0)
                {
                    mixer.SetInputWeight(shown, 0f);
                }
                mixer.SetInputWeight(wanted, 1f);
                shown = wanted;
            }
            players[wanted].SetTime(Mathf.Clamp(seconds, 0f, clip.length));
            graph.Evaluate();

            Quaternion back = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < bones.Length; i++)
            {
                pose.Turns[i] = back * bones[i].rotation * rest[i];
            }
            pose.Hips = transform.InverseTransformPoint(pelvis.position);
            pose.Extra = (chest.position - pelvis.position).magnitude - backRest;
            Vector3 size = belly.localScale;
            pose.Belly = Mathf.Sqrt(size.x * size.y * size.z);      // it only grows in two directions
            pose.Wrists[0] = transform.InverseTransformPoint(hands[0].position);
            pose.Wrists[1] = transform.InverseTransformPoint(hands[1].position);
            pose.Can = transform.InverseTransformPoint(can.position);
            pose.CanTurn = back * can.rotation * canRest;
        }
    }
}
