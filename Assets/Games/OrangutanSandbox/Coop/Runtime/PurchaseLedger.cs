using System;
using System.Collections.Generic;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// What the guest paid for a thing over the counter and the host has not confirmed yet. The guest pays and has it in hand at once;
    /// should the host have been faster, exactly what was paid comes back, once. Every purchase leaves this list in one of two ways: by
    /// the answer of the host, or because the connection ended. After that nothing can be paid back for it any more.
    /// </summary>
    public sealed class PurchaseLedger
    {
        private struct Purchase
        {
            public int Item, Price;
            public byte Turn;
            /// <summary>The host's window took the thing away again, so the answer can only be no.</summary>
            public bool IsLost;
        }

        private readonly List<Purchase> open = new List<Purchase>();

        public int Count => open.Count;

        /// <summary>The number of the turn is the name of the purchase: each one has its own, see Turn.</summary>
        public void Add(int item, byte turn, int price) => open.Add(new Purchase { Item = item, Turn = turn, Price = price });

        /// <summary>Not answered yet.</summary>
        public bool IsOpen(int item, byte turn) => IndexOf(item, turn) >= 0;

        /// <summary>Sold again before the answer came: the shop has paid that much back already.</summary>
        public void Sold(int item, int price) => Change(item, true, purchase =>
        {
            purchase.Price = Math.Max(0, purchase.Price - price);
            return purchase;
        });

        /// <summary>The other window has the thing now.</summary>
        public void Lose(int item) => Change(item, false, purchase =>
        {
            purchase.IsLost = true;
            return purchase;
        });

        /// <summary>The answer of the host. Returns the coins to give back; 0 for a second answer.</summary>
        public int Settle(int item, byte turn, bool isSold)
        {
            int at = IndexOf(item, turn);
            if (at < 0)
            {
                return 0;
            }
            int back = isSold ? 0 : open[at].Price;
            open.RemoveAt(at);
            return back;
        }

        /// <summary>
        /// No answer will come any more. What the other window took away is paid back. The rest stays in this town, and stays paid for.
        /// </summary>
        public int Close()
        {
            int back = 0;
            foreach (Purchase purchase in open)
            {
                back += purchase.IsLost ? purchase.Price : 0;
            }
            open.Clear();
            return back;
        }

        private int IndexOf(int item, byte turn) => open.FindIndex(purchase => purchase.Item == item && purchase.Turn == turn);

        private void Change(int item, bool isNewestOnly, Func<Purchase, Purchase> change)
        {
            for (int i = open.Count - 1; i >= 0; i--)
            {
                if (open[i].Item != item)
                {
                    continue;
                }
                open[i] = change(open[i]);
                if (isNewestOnly)
                {
                    return;
                }
            }
        }
    }
}
