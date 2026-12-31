using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// All loose coins of the town: gives them to the player of this window on touch, draws them in one call and brings them back
    /// in the morning. Which ones are gone is in the save. The placed coins have no script and no collider.
    /// In co-op a coin that either of the two touches is taken for both, and each gets it in the own wallet: nobody is robbed, and
    /// none stays hanging where the other has just run through. Both windows see both orangutans, so nothing is sent.
    /// </summary>
    [DefaultExecutionOrder(50)]         // after the orangutan has moved
    public sealed class LooseCoins : MonoBehaviour
    {
        /// <summary>A longer way in one frame is a teleport, and what lies between was not touched, m.</summary>
        private const float LongestStep = 5f;

        [SerializeField] private SandboxGame game;
        [SerializeField] private LooseCoinConfig config;
        [SerializeField, Tooltip("What a coin looks like. The placed ones show the same in the Editor.")]
        private Mesh mesh;
        [SerializeField] private Material material;

        private enum Stage : byte { There, Flying, Gone, Due }

        private CoinTrail[] trails;
        private bool[] isOpen;
        private Vector3[] places;
        private int[] trailOf, firstOf;
        private Stage[] stages;
        private float[] takenAt;
        private Matrix4x4[] drawn;
        private RenderParams look;
        private Bounds everywhere;

        /// <summary>Where each orangutan was in the last frame.</summary>
        private readonly List<(IOrangutan Who, Vector3 At)> before = new List<(IOrangutan, Vector3)>(2);
        private int lastTrail = -1, step, nextDue;
        private float lastAt = float.NegativeInfinity;

        public int Count => places.Length;
        public LooseCoinConfig Config => config;
        public IReadOnlyList<CoinTrail> Trails => trails;
        /// <summary>This coin was taken, by whoever.</summary>
        public event Action<int> Taken;

        public Vector3 PlaceOf(int coin) => places[coin];
        public CoinTrail TrailOf(int coin) => trails[trailOf[coin]];
        /// <summary>Not taken in this window since the last morning. Its trail may still be closed.</summary>
        public bool IsThere(int coin) => stages[coin] == Stage.There;

        private void Awake()
        {
            trails = GetComponentsInChildren<CoinTrail>();
            List<Vector3> all = new List<Vector3>();
            List<int> owners = new List<int>();
            firstOf = new int[trails.Length];
            for (int i = 0; i < trails.Length; i++)
            {
                firstOf[i] = all.Count;
                trails[i].AddPlaces(all);
                while (owners.Count < all.Count)
                {
                    owners.Add(i);
                }
            }
            isOpen = new bool[trails.Length];
            places = all.ToArray();
            trailOf = owners.ToArray();
            stages = new Stage[places.Length];
            takenAt = new float[places.Length];
            drawn = new Matrix4x4[places.Length];
            foreach (Renderer placed in GetComponentsInChildren<Renderer>())
            {
                placed.enabled = false;         // they are for whoever lays out the town; from here on they are drawn together
            }
            everywhere = places.Length > 0 ? new Bounds(places[0], Vector3.zero) : default;
            foreach (Vector3 place in places)
            {
                everywhere.Encapsulate(place);
            }
            everywhere.Expand(4f);
        }

        private void Start()
        {
            PlayerProfile save = game.Cosmetics.Store.Current;
            for (int i = 0; i < places.Length; i++)
            {
                stages[i] = save.HasTaken(TrailOf(i).TrailId, NumberOf(i)) ? Stage.Gone : Stage.There;
            }
            look = new RenderParams(material)
            {
                camera = game.Cam.Cam,
                layer = gameObject.layer,
                worldBounds = everywhere,
                receiveShadows = true,
                shadowCastingMode = config.CastsShadow ? ShadowCastingMode.On : ShadowCastingMode.Off
            };
            if (game.Day != null)
            {
                game.Day.NightChanged += OnNightChanged;
            }
        }

        private void OnDestroy()
        {
            if (game != null && game.Day != null)
            {
                game.Day.NightChanged -= OnNightChanged;
            }
        }

        private void LateUpdate()
        {
            if (places.Length == 0)
            {
                return;
            }
            for (int i = 0; i < trails.Length; i++)
            {
                isOpen[i] = trails[i].IsOpen;
            }
            if (!game.IsWaiting && game.Ape != null)
            {
                IReadOnlyList<IOrangutan> everyone = game.Everyone;
                for (int i = 0; i < everyone.Count; i++)
                {
                    if (i == before.Count)
                    {
                        before.Add((everyone[i], everyone[i].Centre));
                    }
                    Take(everyone[i], i);
                }
                BringOneBack(game.Ape.Centre);
            }
            else
            {
                before.Clear();
            }
            Draw();
        }

        private void Take(IOrangutan who, int index)
        {
            Vector3 now = who.Centre;
            (IOrangutan Who, Vector3 At) last = before[index];
            Vector3 from = last.Who == who && (now - last.At).sqrMagnitude < LongestStep * LongestStep ? last.At : now;
            before[index] = (who, now);
            bool isOwn = ReferenceEquals(who, game.Ape);
            float reach = who.State == ApeState.Cart ? config.CartReach : config.Reach;
            Vector3 way = now - from;
            float length = way.sqrMagnitude;
            for (int i = 0; i < places.Length; i++)
            {
                if (stages[i] != Stage.There || !isOpen[trailOf[i]])
                {
                    continue;
                }
                float share = length > 0f ? Mathf.Clamp01(Vector3.Dot(places[i] - from, way) / length) : 0f;
                if ((from + way * share - places[i]).sqrMagnitude < reach * reach)
                {
                    Give(i, isOwn);
                }
            }
        }

        private int NumberOf(int coin) => coin - firstOf[trailOf[coin]];

        private void Give(int coin, bool isOwn)
        {
            stages[coin] = Stage.Flying;
            takenAt[coin] = Time.time;
            CoinMark mark = new CoinMark(TrailOf(coin).TrailId, NumberOf(coin), true);
            if (!isOwn)
            {
                game.Feedback.CoinOfFriend(places[coin]);
                game.Wallet.PickUp(config.Worth, mark, game.Wallet.Rules.FriendReason);
                Taken?.Invoke(coin);
                return;
            }
            bool goesOn = trailOf[coin] == lastTrail && Time.time - lastAt < config.StreakTime;
            step = goesOn ? step + 1 : 0;
            lastTrail = trailOf[coin];
            lastAt = Time.time;
            game.Feedback.Coin(places[coin], step);
            game.Wallet.PickUp(config.Worth, mark);
            Taken?.Invoke(coin);
        }

        private void OnNightChanged(bool isNight)
        {
            if (isNight)
            {
                return;
            }
            for (int i = 0; i < stages.Length; i++)
            {
                stages[i] = stages[i] == Stage.There ? Stage.There : Stage.Due;
            }
        }

        /// <summary>Looks at one coin a frame, which is often enough for the morning.</summary>
        private void BringOneBack(Vector3 player)
        {
            nextDue = (nextDue + 1) % places.Length;
            if (stages[nextDue] == Stage.Due && !IsWatched(places[nextDue], player))
            {
                stages[nextDue] = Stage.There;
                game.Wallet.Note(new CoinMark(TrailOf(nextDue).TrailId, NumberOf(nextDue), false));
            }
        }

        private bool IsWatched(Vector3 place, Vector3 player)
        {
            if ((place - player).sqrMagnitude < config.ReturnsBeyond * config.ReturnsBeyond)
            {
                return true;
            }
            Camera view = game.Cam.Cam;
            if ((place - view.transform.position).sqrMagnitude > config.SeenFrom * config.SeenFrom)
            {
                return false;
            }
            Vector3 at = view.WorldToViewportPoint(place);
            return at.z > 0f && at.x > -0.1f && at.x < 1.1f && at.y > -0.1f && at.y < 1.1f;
        }

        private void Draw()
        {
            Vector3 eye = game.Cam.Cam.transform.position;
            float turned = Time.time * config.TurnSpeed;
            bool isCalm = game.Options.ReduceMotion;
            int count = 0;
            for (int i = 0; i < places.Length; i++)
            {
                if (stages[i] == Stage.Gone || stages[i] == Stage.Due || !isOpen[trailOf[i]])
                {
                    continue;
                }
                Vector3 at = places[i];
                Vector3 to = eye - at;
                float size = Mathf.Clamp01((config.SeenFrom - to.magnitude) / config.GrowsOver);
                if (stages[i] == Stage.Flying)
                {
                    float share = (Time.time - takenAt[i]) / config.FlightTime;
                    if (share >= 1f)
                    {
                        stages[i] = Stage.Gone;
                        continue;
                    }
                    at.y += share * config.FlightHeight;
                    size *= 1f - share * share;
                }
                if (size <= 0f)
                {
                    continue;
                }
                // the neighbours in a trail are a little behind each other, so the turn runs along it
                float angle = isCalm ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : turned - i * 25f;
                drawn[count++] = Matrix4x4.TRS(at, Quaternion.Euler(0f, angle, 0f), new Vector3(size, size, size));
            }
            // a window without a screen (a test partner) cannot draw, and would write an error every frame
            if (count > 0 && SystemInfo.supportsInstancing)
            {
                Graphics.RenderMeshInstanced(look, mesh, 0, drawn, count);
            }
        }
    }
}
