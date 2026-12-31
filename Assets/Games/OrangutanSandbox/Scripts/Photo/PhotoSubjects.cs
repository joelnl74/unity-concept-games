using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Tells people that they are in the picture of an orangutan with a camera, of either player. Only in the window where
    /// people think for themselves; the other one is shown what they do.
    /// </summary>
    public sealed class PhotoSubjects : MonoBehaviour
    {
        private const float HeadHeight = 1.5f, NotHidden = 0.25f;

        [SerializeField, OptionalReference("The prefab cannot know the scene. There it is always set: PhotoTests asks for it.")]
        private SandboxGame game;
        [SerializeField] private PhotoConfig config;

        private float nextLook;

        private void Update()
        {
            if (Time.time < nextLook || !game.DecidesWorld)
            {
                return;
            }
            nextLook = Time.time + config.LookEvery;
            var everyone = game.Everyone;
            for (int i = 0; i < everyone.Count; i++)
            {
                if (everyone[i].IsPhotographing)
                {
                    Show(everyone[i]);
                }
            }
        }

        private void Show(IOrangutan by)
        {
            Vector3 aim = by.AimForward, lens = by.Centre + Vector3.up * 0.4f + aim * (by.IsSelfie ? config.SelfieReach : config.HeldAhead);
            Vector3 way = by.IsSelfie ? -aim : aim;
            foreach (Townsperson person in game.Level.People)
            {
                if (IsInPicture(person, lens, way))
                {
                    person.SeesLens(by, config);
                }
            }
        }

        private bool IsInPicture(Townsperson person, Vector3 lens, Vector3 way)
        {
            Vector3 head = person.transform.position + Vector3.up * HeadHeight, to = head - lens;
            float far = to.magnitude;
            return far < config.PeopleRange && Vector3.Angle(to, way) < config.PeopleAngle
                && !Physics.Raycast(lens, to, far - NotHidden, Layers.World, QueryTriggerInteraction.Ignore);
        }
    }
}
