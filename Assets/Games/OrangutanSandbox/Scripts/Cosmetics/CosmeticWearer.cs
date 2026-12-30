using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrangutanSandbox
{
    /// <summary>
    /// Puts items on an orangutan and hides the fur they cover. It shows what it is told and knows nothing about owning or
    /// saving, so the orangutan of another player uses it as it is: Show(slot, item) with the item that player confirmed.
    /// Nothing here has a collider or touches the pose.
    /// </summary>
    [DefaultExecutionOrder(60)]     // after the camera, which hides the body when it is too close
    public sealed class CosmeticWearer : MonoBehaviour
    {
        [SerializeField] private OrangutanPose pose;

        private readonly Dictionary<CosmeticSlot, WornCosmetic> worn = new Dictionary<CosmeticSlot, WornCosmetic>();
        private readonly List<Renderer> covered = new List<Renderer>();
        private Renderer[] parts;
        private ShadowCastingMode lastMode = ShadowCastingMode.On;

        public OrangutanPose Pose => pose;

        /// <summary>Null when nothing is worn there.</summary>
        public WornCosmetic At(CosmeticSlot slot) => worn.TryGetValue(slot, out WornCosmetic found) ? found : null;

        /// <summary>Wears this and nothing else in that place. Null takes it off. An item without a model counts as nothing.</summary>
        public void Show(CosmeticSlot slot, CosmeticDefinition item)
        {
            Transform socket = SocketOf(slot);
            if (item != null && (item.WearablePrefab == null || item.Slot != slot || socket == null))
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
                now.Visual.gameObject.SetActive(false);     // Destroy waits for the end of the frame
                now.Visual.SetParent(null);
                Destroy(now.Visual.gameObject);
            }
            if (item != null)
            {
                GameObject visual = Instantiate(item.WearablePrefab, socket);
                visual.transform.SetLocalPositionAndRotation(item.Position, item.Rotation);
                visual.transform.localScale = Vector3.one * item.Scale;
                worn[slot] = new WornCosmetic(item, visual);
                lastMode = ShadowCastingMode.On;
            }
            Cover();
            enabled = worn.Count > 0;
        }

        private void Awake() => enabled = worn.Count > 0;

        /// <summary>When the camera is so close that the body is only a shadow, so is what it wears.</summary>
        private void LateUpdate()
        {
            ShadowCastingMode mode = pose.HeadCrown != null ? pose.HeadCrown.shadowCastingMode : ShadowCastingMode.On;
            if (mode == lastMode)
            {
                return;
            }
            lastMode = mode;
            foreach (WornCosmetic item in worn.Values)
            {
                foreach (Renderer look in item.Looks)
                {
                    look.shadowCastingMode = mode;
                }
            }
        }

        private Transform SocketOf(CosmeticSlot slot) => slot == CosmeticSlot.Head ? pose.HeadSocket : null;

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
