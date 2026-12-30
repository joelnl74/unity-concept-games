using System.Collections.Generic;
using UnityEngine;

namespace OrangutanSandbox
{
    /// <summary>
    /// A small chain reaction: the props below this object, in the order they are meant to go. Nothing is scripted once it
    /// starts, one prop knocks over the next. Move this object to move the whole arrangement. The gaps between the props
    /// matter, so run StreetChainTests after changing one.
    /// </summary>
    public class StreetChain : MonoBehaviour
    {
        const float ClearRadius = 0.8f, CartRadius = 2f, ApeRadius = 0.9f, GizmoHeight = 0.3f;

        [Tooltip("Name in the debug panel, as in \"Reset cart chain\".")]
        [SerializeField] string chainName = "new";
        [Tooltip("Where the orangutan is put when it stands in the way of a reset.")]
        [SerializeField] float stepAsideZ = 1.5f;

        readonly List<PropItem> items = new List<PropItem>();

        public string Name => chainName;
        /// <summary>In the order they are meant to go.</summary>
        public IReadOnlyList<PropItem> Items => items;

        public void Init()
        {
            GetComponentsInChildren(items);
            foreach (var i in items) i.Chain = this;
        }

        /// <summary>Puts every prop of this chain back, at rest, and clears away whatever is standing in their places.</summary>
        public void PutBack(SandboxGame game)
        {
            foreach (var i in items)
            {
                game.Ape.Forget(i);
                i.SendHome();
            }
            foreach (var p in game.Level.Props)
                if (p != null && p.Chain != this && !p.Held && AnyHomeWithin(p.transform.position, ClearRadius, false)) p.SendHome();
            var cart = game.Cart.transform.position;
            if (AnyHomeWithin(cart, CartRadius, true)) game.Cart.ResetNear(cart);
            var ape = game.Ape;
            if (ape.State != ApeState.Cart && ape.transform.position.y < game.Rules.StreetHeight && AnyHomeWithin(ape.transform.position, ApeRadius, true))
                ape.Teleport(new Vector3(ape.transform.position.x, 0.4f, stepAsideZ));
            Physics.SyncTransforms();
            foreach (var i in items) i.Body.Sleep();
        }

        bool AnyHomeWithin(Vector3 p, float radius, bool ignoreHeight)
        {
            foreach (var i in items)
            {
                var to = i.Home - p;
                if (ignoreHeight) to.y = 0f;
                if (to.sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.3f);
            for (int i = 1; i < transform.childCount; i++)
                Gizmos.DrawLine(transform.GetChild(i - 1).position + Vector3.up * GizmoHeight, transform.GetChild(i).position + Vector3.up * GizmoHeight);
        }
    }
}
