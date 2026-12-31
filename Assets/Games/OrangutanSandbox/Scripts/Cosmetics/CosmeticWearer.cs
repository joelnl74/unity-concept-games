using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// Puts items on an orangutan and hides the parts of the body they cover. It shows what it is told and knows nothing about
    /// owning or saving, so the orangutan of another player uses it as it is: Show(slot, item) with the item that player
    /// confirmed. Until it is told anything it wears what is built into the model, the sunglasses. Nothing here has a collider
    /// or touches the pose.
    /// </summary>
    [DefaultExecutionOrder(60)]     // after the camera, which hides the body when it is too close
    public sealed class CosmeticWearer : MonoBehaviour
    {
        /// <summary>Metres before the middle of the head: where a hat rests when its back is pushed up.</summary>
        public const float FrontEdge = 0.17f;

        [SerializeField] private OrangutanPose pose;
        [SerializeField, Tooltip("Items that are parts of the model itself. They are on until something else, or nothing, is chosen for their place.")]
        private CosmeticDefinition[] builtIn = { };

        [SerializeField, Tooltip("The head tipped back this far against the shoulders starts to push a hat up, and this far has pushed it all the way, degrees.")]
        private Vector2 pushesHat = new Vector2(20f, 80f);

        [Header("What carries an item. A hat goes to the socket of the pose.")]
        [SerializeField, Tooltip("Bibs and backpacks. Moves with the shoulders.")]
        private Transform chestSocket;
        [SerializeField, Tooltip("Skirts and belts. Moves with the hips.")]
        private Transform pelvisSocket;
        [SerializeField, Tooltip("At the ankle.")]
        private Transform leftFootSocket;
        [SerializeField, Tooltip("At the ankle.")]
        private Transform rightFootSocket;

        private readonly Dictionary<CosmeticSlot, WornCosmetic> worn = new Dictionary<CosmeticSlot, WornCosmetic>();
        private readonly List<Renderer> covered = new List<Renderer>();
        private Renderer[] parts;
        private ShadowCastingMode lastMode = ShadowCastingMode.On;
        private IOrangutan[] apes = { };        // what moves this body: its player, or the reports of the other player's window
        private bool isReady, isStowed;

        public OrangutanPose Pose => pose;

        /// <summary>While something is tried on, everything shows, even what is put away in the cart.</summary>
        public bool IsTryingOn { get; set; }

        /// <summary>Null when nothing is worn there.</summary>
        public WornCosmetic At(CosmeticSlot slot)
        {
            GetReady();
            return worn.TryGetValue(slot, out WornCosmetic found) ? found : null;
        }

        /// <summary>Wears this and nothing else in that place. Null takes it off. An item without a model counts as nothing.</summary>
        public void Show(CosmeticSlot slot, CosmeticDefinition item)
        {
            if (item != null && (item.Slot != slot || !item.IsBuiltIn && (item.WearablePrefab == null || SocketOf(item.MainSocket) == null)))
            {
                item = null;
            }
            WornCosmetic now = At(slot);
            if (now?.Item == item)
            {
                return;
            }
            if (now != null)
            {
                worn.Remove(slot);
                foreach (GameObject piece in now.Pieces)
                {
                    piece.SetActive(false);     // Destroy waits for the end of the frame
                    piece.transform.SetParent(null);
                    Destroy(piece);
                }
            }
            if (item != null)
            {
                worn[slot] = Dress(item);
                Stow(worn[slot], isStowed);
                lastMode = ShadowCastingMode.On;
            }
            if (slot == CosmeticSlot.Head)
            {
                pose.HasWideHat = item != null && item.HasWideBrim;
            }
            pose.Covered = At(CosmeticSlot.Head) != null ? BodyCover.Crown : BodyCover.None;
            foreach (WornCosmetic one in worn.Values)
            {
                pose.Covered |= one.Item.HangsOverSeat ? BodyCover.Seat : BodyCover.None;
            }
            Cover();
            enabled = worn.Count > 0;
        }

        public Transform SocketOf(CosmeticSocket socket)
        {
            switch (socket)
            {
                case CosmeticSocket.Head:
                    return pose.HeadSocket;
                case CosmeticSocket.Chest:
                    return chestSocket;
                case CosmeticSocket.Pelvis:
                    return pelvisSocket;
                case CosmeticSocket.FootL:
                    return leftFootSocket;
                case CosmeticSocket.FootR:
                    return rightFootSocket;
                default:
                    return null;
            }
        }

        private void Awake()
        {
            GetReady();
            enabled = worn.Count > 0;
        }

        /// <summary>How far the head is tipped back against the shoulders, degrees. Below 0 it looks down.</summary>
        public float HeadTippedBack
        {
            get
            {
                Vector3 up = Quaternion.Inverse(chestSocket.rotation) * pose.HeadSocket.up;
                return Mathf.Atan2(-up.z, up.y) * Mathf.Rad2Deg;
            }
        }

        /// <summary>The neck and what is on the back push the back of a hat up. It turns about its front edge, so it stays out of the eyes.</summary>
        private void PushHat()
        {
            WornCosmetic hat = At(CosmeticSlot.Head);
            if (hat == null || hat.Visual == null || hat.Item.PushedUp <= 0f || chestSocket == null)
            {
                return;
            }
            float share = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pushesHat.x, pushesHat.y, HeadTippedBack));
            Quaternion turn = Quaternion.Euler(hat.Item.PushedUp * share, 0f, 0f);
            Vector3 edge = Vector3.forward * FrontEdge;
            hat.Visual.SetLocalPositionAndRotation(edge + turn * (hat.Item.Position - edge), turn * hat.Item.Rotation);
        }

        /// <summary>When the camera is so close that the body is only a shadow, so is what it wears.</summary>
        private void LateUpdate()
        {
            PushHat();
            bool isDriving = !IsTryingOn && IsInCart();
            if (isDriving != isStowed)
            {
                isStowed = isDriving;
                foreach (WornCosmetic item in worn.Values)
                {
                    Stow(item, isStowed);
                }
            }
            ShadowCastingMode mode = pose.HeadCrown != null ? pose.HeadCrown.shadowCastingMode : ShadowCastingMode.On;
            if (mode == lastMode)
            {
                return;
            }
            lastMode = mode;
            foreach (WornCosmetic item in worn.Values)
            {
                for (int i = 0; i < item.Looks.Count; i++)
                {
                    item.Looks[i].shadowCastingMode = mode;
                }
            }
        }

        private void GetReady()
        {
            if (isReady)
            {
                return;
            }
            isReady = true;
            apes = GetComponents<IOrangutan>();
            foreach (CosmeticDefinition item in builtIn)
            {
                worn[item.Slot] = new WornCosmetic(item);
            }
        }

        private bool IsInCart()
        {
            foreach (IOrangutan ape in apes)
            {
                if (ape.enabled && ape.State == ApeState.Cart)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Stow(WornCosmetic item, bool isAway)
        {
            if (item.Item.IsHiddenInCart)
            {
                item.SetShown(!isAway);
            }
        }

        private WornCosmetic Dress(CosmeticDefinition item)
        {
            WornCosmetic made = new WornCosmetic(item);
            if (item.IsBuiltIn)
            {
                return made;
            }
            made.Add(Put(item.WearablePrefab, SocketOf(item.MainSocket), item.Position, item.Rotation, item.Scale));
            foreach (CosmeticPiece piece in item.OtherPieces)
            {
                Transform socket = SocketOf(piece.Socket);
                if (piece.Prefab != null && socket != null)
                {
                    made.Add(Put(piece.Prefab, socket, piece.Position, piece.Rotation, item.Scale));
                }
            }
            return made;
        }

        private static GameObject Put(GameObject prefab, Transform socket, Vector3 position, Quaternion rotation, float scale)
        {
            GameObject piece = Instantiate(prefab, socket);
            piece.transform.SetLocalPositionAndRotation(position, rotation);
            piece.transform.localScale = Vector3.one * scale;
            return piece;
        }

        private void Cover()
        {
            foreach (Renderer part in covered)
            {
                part.enabled = true;
            }
            covered.Clear();
            foreach (WornCosmetic item in worn.Values)
            {
                foreach (string part in item.Item.HiddenParts)
                {
                    Hide(part);
                }
            }
            foreach (CosmeticDefinition item in builtIn)
            {
                if (At(item.Slot)?.Item != item)
                {
                    Hide(item.BuiltInPart);
                }
            }
        }

        /// <summary>The model may lose or rename a part; the item is then worn over the fur.</summary>
        private void Hide(string part)
        {
            parts ??= pose.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer look in parts)
            {
                if (look != null && look.enabled && look.name == part)
                {
                    look.enabled = false;
                    covered.Add(look);
                }
            }
        }
    }
}
