using System;
using ConceptGames;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace OrangutanSandbox
{
    /// <summary>
    /// The view through a stolen camera for the player of this window, and the pictures it takes. It has a camera of its own.
    /// The ordinary one stands still meanwhile and is kept in the same place, because people, markers and sound ask it where
    /// the player looks from. The orangutan decides when it is up; this follows and never holds anything back.
    /// </summary>
    [DefaultExecutionOrder(55)]     // after the ordinary camera, which it takes over from
    public sealed class Viewfinder : MonoBehaviour
    {
        private const float WallRoom = 0.12f, StaleSeconds = 0.5f;

        [SerializeField, OptionalReference("The prefab cannot know the scene. There it is always set: PhotoTests asks for it.")]
        private SandboxGame game;
        [SerializeField] private PhotoConfig config;
        [SerializeField, Tooltip("Looks through the stolen camera and takes the picture.")]
        private Camera lens;
        [SerializeField, Tooltip("In front of the glass now and then.")]
        private Renderer finger;
        [SerializeField] private UIDocument document;

        private PhotoAlbum album;
        private PhotoShot shot;
        private ViewfinderScreen screen;
        private Vector3 fromPlace, headPlace, headSpeed, homeOffset;
        private Quaternion fromTurn;
        private float homeYaw, homeAngle, fromAngle, share, yaw, pitch, nextShot;
        private bool isUp, holdsView, isPending, isFingered, isOfHimself;
        private int pressedIn;

        public PhotoConfig Config => config;
        public PhotoAlbum Album => album ??= new PhotoAlbum(ProfileStore.Folder, config.Kept);
        public Camera Lens => lens;
        /// <summary>0 is the ordinary view, 1 the one through the camera.</summary>
        public float Share => share;
        /// <summary>How white the screen is right now, 0 to 1.</summary>
        public float Whiteness => screen?.Whiteness ?? 0f;
        /// <summary>What the picture in the corner says. Null when there is none.</summary>
        public string CardShown => screen?.CardShown;
        public RenderTexture LastPicture => shot?.Picture;
        /// <summary>A picture is still on its way to the disk.</summary>
        public bool IsSaving => shot != null && shot.IsBusy;
        /// <summary>Taken since the game began, saved or not.</summary>
        public int Taken { get; private set; }

        /// <summary>The player took a picture, just now. True for one of themselves.</summary>
        public event Action<bool> Shot;

        private void Awake()
        {
            lens.enabled = false;
            finger.enabled = false;
        }

        private void OnDisable()
        {
            if (holdsView)
            {
                GiveBack();
            }
            shot?.Drop();
            screen?.Hold(null);
            finger.enabled = false;
            Leave();
        }

        private void OnDestroy()
        {
            screen?.Dispose();
            shot?.Dispose();
        }

        /// <summary>The orangutan holds the camera up. False while a menu has the view.</summary>
        internal bool Raise()
        {
            ChaseCamera chase = game.Cam;
            if (isUp || !isActiveAndEnabled || !holdsView && !chase.enabled)
            {
                return isUp;
            }
            Prepare();
            isUp = true;
            Transform eye = lens.enabled ? lens.transform : chase.Cam.transform;
            fromAngle = lens.enabled ? lens.fieldOfView : chase.Cam.fieldOfView;
            fromPlace = eye.position;
            fromTurn = eye.rotation;
            share = 0f;
            TakeView(chase);
            // what was in the middle of the view stays there
            Vector3 way = chase.Cam.transform.position + chase.Forward * 14f - Head;
            yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
            chase.Yaw = yaw;
            chase.Pitch = pitch;
            headPlace = Head;
            headSpeed = Vector3.zero;
            lens.enabled = true;
            return true;
        }

        /// <summary>The ordinary view and its keys are back at once; the picture on the screen follows in a moment.</summary>
        internal void Lower()
        {
            if (!isUp)
            {
                return;
            }
            isUp = false;
            fromPlace = lens.transform.position;
            fromTurn = lens.transform.rotation;
            fromAngle = lens.fieldOfView;
            share = 1f;
            GiveBack();
        }

        /// <summary>Presses the button. False when the camera is not up yet or still busy with the last one.</summary>
        public bool Shoot()
        {
            if (!isUp || isPending || Time.unscaledTime < nextShot || share < 1f)
            {
                return false;
            }
            nextShot = Time.unscaledTime + config.PauseSeconds;
            isPending = true;
            isFingered = Taken > 0 && !game.Ape.IsSelfie && Random.value < config.FingerChance;
            pressedIn = Time.frameCount;
            Transform eye = lens.transform;
            // behind the glass, so that the star of the flash is not in the picture
            game.Feedback.Photo(eye.position - eye.forward * 0.2f, eye.forward, game.Ape.IsSelfie || isFingered);
            return true;
        }

        private Vector3 Head => game.Ape.Pose.HeadSocket.position;

        private void LateUpdate()
        {
            if (isUp && !game.Ape.IsPhotographing)
            {
                game.Ape.LowerCamera();     // it was taken away, broke, or its owner has it back
                Lower();
            }
            shot?.Tick();
            if (screen == null)
            {
                return;
            }
            if (shot.Still != null)
            {
                FinishPicture();
            }
            float seconds = Time.unscaledDeltaTime;
            float time = isUp ? config.RaiseSeconds : config.LowerSeconds;
            share = Mathf.MoveTowards(share, isUp ? 1f : 0f, time <= 0f || game.Options.ReduceMotion ? 1f : seconds / time);
            if (isUp)
            {
                Look();
            }
            else if (lens.enabled)
            {
                if (share <= 0f)
                {
                    Leave();
                }
                else
                {
                    Transform eye = game.Cam.Cam.transform;
                    Blend(eye.position, eye.rotation, game.Cam.Cam.fieldOfView, 1f - share);
                }
            }
            screen.Show(lens.enabled ? share : 0f);
            screen.Tick(seconds);
            if (isPending && Time.frameCount > pressedIn)
            {
                TakePicture();
            }
        }

        private void Prepare()
        {
            shot ??= NewShot();
            if (screen == null)
            {
                screen = new ViewfinderScreen(document.rootVisualElement, game, config, shot.Picture);
            }
        }

        private PhotoShot NewShot()
        {
            var made = new PhotoShot(Album, config.Size, config.Quality);
            made.Finished += OnFinished;
            return made;
        }

        // ------------------------------------------------------------------ the ordinary camera
        private void TakeView(ChaseCamera chase)
        {
            if (holdsView)
            {
                return;
            }
            holdsView = true;
            Transform eye = chase.Cam.transform;
            homeOffset = eye.position - game.Ape.Centre;
            homeYaw = chase.Yaw;
            homeAngle = chase.Cam.fieldOfView;
            if (chase.BodyHidden)       // it was so close that only the shadow was drawn
            {
                chase.Follow();
                chase.Yaw = homeYaw;
            }
            chase.enabled = false;
            chase.Cam.enabled = false;
        }

        private void GiveBack()
        {
            holdsView = false;
            ChaseCamera chase = game != null ? game.Cam : null;
            if (chase == null || chase.Cam == null)
            {
                return;
            }
            // behind it again, on the side where it looks now
            Vector3 middle = game.Ape.Centre, offset = Quaternion.Euler(0f, yaw - homeYaw, 0f) * homeOffset;
            float far = offset.magnitude;
            if (Physics.SphereCast(middle, ChaseCamera.Radius, offset, out RaycastHit hit, far, Layers.World, QueryTriggerInteraction.Ignore))
            {
                offset *= hit.distance / far;
            }
            chase.Yaw = yaw;
            chase.Pitch = pitch;
            chase.Cam.transform.SetPositionAndRotation(middle + offset, Quaternion.Euler(pitch, yaw, 0f));
            chase.Cam.fieldOfView = homeAngle;
            chase.Cam.enabled = !lens.enabled || !isActiveAndEnabled;
            chase.enabled = true;
            chase.Snap();
        }

        private void Leave()
        {
            lens.enabled = false;
            isPending = false;
            share = 0f;
            if (game != null && game.Cam != null && game.Cam.Cam != null)
            {
                game.Cam.Cam.enabled = true;
            }
        }

        // ------------------------------------------------------------------ looking
        private void Look()
        {
            OrangutanController ape = game.Ape;
            bool isSelfie = ape.IsSelfie;
            float angle = isSelfie ? config.SelfieAngle : config.PictureAngle;
            Vector2 turned = ape.ExternalInput ? game.Cam.ExternalLook : ape.Input.Current.Look;
            turned *= config.LookSpeed;
            yaw += turned.x;
            pitch = Mathf.Clamp(pitch + (isSelfie ? turned.y : -turned.y), config.PitchLimits.x, config.PitchLimits.y);
            game.Cam.Yaw = yaw;
            game.Cam.Pitch = pitch;

            Vector3 head = Head;
            bool isLeftBehind = (head - headPlace).sqrMagnitude > 4f || Time.deltaTime > StaleSeconds;
            headPlace = isLeftBehind || game.Options.ReduceMotion && ape.State != ApeState.Ground
                ? head : Vector3.SmoothDamp(headPlace, head + ape.Velocity * config.SteadySeconds, ref headSpeed, config.SteadySeconds, 60f, Mathf.Max(Time.deltaTime, 0.0001f));
            Vector3 way = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
            Vector3 place = isSelfie ? way * (config.SelfieReach - config.GlassAhead) + Vector3.up * config.SelfieHeight : way * (config.HeldAhead + config.GlassAhead);
            float far = place.magnitude;
            if (Physics.SphereCast(headPlace, WallRoom, place, out RaycastHit hit, far, Layers.World, QueryTriggerInteraction.Ignore))
            {
                place *= hit.distance / far;
            }
            place += headPlace;
            Quaternion turn = isSelfie ? Quaternion.LookRotation(headPlace + Vector3.down * config.SelfieDown - place) : Quaternion.LookRotation(way);
            Blend(place, turn, ScreenAngle(angle), share);
            game.Cam.Cam.transform.SetPositionAndRotation(place, turn);
            game.Cam.Cam.fieldOfView = lens.fieldOfView;
            screen.Name(ape.IsDriver, isSelfie);
        }

        /// <summary>The picture is only a part of the height of the screen.</summary>
        private float ScreenAngle(float picture) => 2f * Mathf.Atan(Mathf.Tan(picture * 0.5f * Mathf.Deg2Rad) / config.FrameShare) * Mathf.Rad2Deg;

        private void Blend(Vector3 place, Quaternion turn, float angle, float to)
        {
            float eased = Mathf.SmoothStep(0f, 1f, to);
            lens.transform.SetPositionAndRotation(Vector3.Lerp(fromPlace, place, eased), Quaternion.Slerp(fromTurn, turn, eased));
            lens.fieldOfView = Mathf.Lerp(fromAngle, angle, eased);
        }

        // ------------------------------------------------------------------ the picture
        private void TakePicture()
        {
            isPending = false;
            if (!isUp)
            {
                return;     // it was taken from its hands in that very moment
            }
            isOfHimself = game.Ape.IsSelfie;
            finger.enabled = isFingered;
            shot.Open(lens);
            screen.Hold(shot.Still);
            screen.Flash();
        }

        private void FinishPicture()
        {
            finger.enabled = false;
            screen.Hold(null);
            shot.Close(config.FrameShare);
            Taken++;
            screen.ShowCard(isFingered ? config.FingerCaption : isOfHimself ? config.SelfieCaption : IsSomeonePosing() ? config.PeopleCaption : config.PlainCaption);
            Shot?.Invoke(isOfHimself);
        }

        private bool IsSomeonePosing()
        {
            foreach (Townsperson person in game.Level.People)
            {
                Vector3 to = person.transform.position + Vector3.up * 1.4f - lens.transform.position;
                if (person.IsPosing && to.sqrMagnitude < config.PeopleRange * config.PeopleRange && Vector3.Angle(to, lens.transform.forward) < config.PeopleAngle)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnFinished(bool isSaved)
        {
            if (!isSaved)
            {
                game.Toast(config.NotSavedText, ToastKind.Warning, 4f);
            }
        }
    }
}
