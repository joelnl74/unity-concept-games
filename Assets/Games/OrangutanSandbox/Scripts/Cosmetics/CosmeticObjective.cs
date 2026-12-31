using System.Collections.Generic;
using ConceptGames;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// Something to wear that is earned instead of found. It stands in the town as a place that shows the item and, to whoever
    /// comes near, says what to do. Everybody at a machine of their own earns it for themselves, once: PlayerCosmetics saves
    /// it and ignores a second time. What has to be done is up to the class that derives from this.
    /// </summary>
    public abstract partial class CosmeticObjective : MonoBehaviour
    {
        private const float RetryTime = 5f;
        /// <summary>The player has left once this many times further away, so that standing on the border is not coming and going.</summary>
        private const float LeaveFactor = 1.3f;
        /// <summary>Faster than this at the wheel nobody reads, m/s.</summary>
        private const float ReadingSpeed = 1f;

        [AutoStaticsCleanup]
        private static readonly List<CosmeticObjective> All = new List<CosmeticObjective>();

        /// <summary>Until then one of them is still being read, so the next one waits.</summary>
        [AutoStaticsCleanup]
        private static float isReadUntil;

        [Header("What is earned")]
        [SerializeField, Tooltip("What the player gets.")]
        private CosmeticDefinition item;
        [SerializeField, Tooltip("What disappears once the player owns it: the item on show and the glint over it.")]
        private GameObject display;
        [SerializeField, Tooltip("On: the panel with \"Equip now\" opens. Off: only a line appears, for moments that must not be interrupted.")]
        private bool showsPanel = true;
        [SerializeField, Range(0f, 5f), Tooltip("From the end of the job until the item is given, seconds.")]
        private float giveAfter = 0.6f;

        [Header("Telling the player")]
        [SerializeField, TextArea, Tooltip("What to do. Shown to a player who comes near, not to one who starts there.")]
        private string taskText = "";
        [SerializeField, Range(2f, 20f), Tooltip("Closer than this is near, metres.")]
        private float tellRange = 6f;
        [SerializeField, Range(5f, 300f), Tooltip("Not told again within this time, seconds.")]
        private float tellPause = 45f;
        [SerializeField, Range(2f, 12f), Tooltip("How long it is shown, seconds.")]
        private float tellTime = 7f;

        private bool isNear = true;     // whoever starts here has not come to see it
        private bool isWaiting;         // near, but the player has no eyes for it yet
        private float toldAt = float.NegativeInfinity;
        private float giveAt = float.PositiveInfinity;

        /// <summary>Every objective that is in the town now.</summary>
        public static IReadOnlyList<CosmeticObjective> Placed => All;

        public CosmeticDefinition Item => item;
        public string TaskText => taskText;
        /// <summary>On show, so the player at this machine has not earned it yet.</summary>
        public bool IsOpen => display.activeSelf;

        /// <summary>Called in every frame while the player has not earned it. True when the job is done.</summary>
        protected abstract bool Advance(SandboxGame game);

        protected void Tell(SandboxGame game, string text)
        {
            isReadUntil = Time.time + tellTime;
            game.Toast(text, ToastKind.Info, tellTime);
        }

        protected virtual void OnEnable() => All.Add(this);

        protected virtual void OnDisable() => All.Remove(this);

        private void Update()
        {
            SandboxGame game = SandboxGame.Instance;
            if (game == null || game.Cosmetics == null || game.Cosmetics.Store == null || game.Ape == null || item == null)
            {
                return;
            }
            bool isOpen = !game.Cosmetics.Owns(item);
            if (display.activeSelf != isOpen)
            {
                display.SetActive(isOpen);
            }
            if (!isOpen)
            {
                giveAt = float.PositiveInfinity;
                return;
            }
            if (!float.IsPositiveInfinity(giveAt))
            {
                if (Time.time >= giveAt && !game.Cosmetics.Earn(item, showsPanel))
                {
                    giveAt = Time.time + RetryTime;     // it could not be saved; the player was told, and the job stays done
                }
                return;
            }
            TellWhenNear(game);
            if (Advance(game))
            {
                giveAt = Time.time + giveAfter;
            }
        }

        private void TellWhenNear(SandboxGame game)
        {
            if (game.InputBlocked)
            {
                return;
            }
            bool wasNear = isNear;
            float range = tellRange * (wasNear ? LeaveFactor : 1f);
            isNear = (game.Ape.transform.position - transform.position).sqrMagnitude < range * range;
            if (!wasNear && isNear && Time.time - toldAt >= tellPause)
            {
                isWaiting = true;
            }
            isWaiting &= isNear;
            bool isBusy = game.Ape.State == ApeState.Cart && Mathf.Abs(game.Cart.Speed) > ReadingSpeed;
            if (!isWaiting || isBusy || Time.time < isReadUntil)
            {
                return;
            }
            isWaiting = false;
            toldAt = Time.time;
            Tell(game, taskText);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, tellRange);
        }
    }
}
