using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace OrangutanSandbox.Coop
{
    /// <summary>
    /// The loose things of a shared town. A prop is moved by the window of whoever touched it last, so throwing, kicking and bumping
    /// into things feel the same as alone; the other window takes it along. When both touch it at the same moment the host wins, see
    /// Turn. Nothing is sent about a prop at rest. What people wear and carry of their own works the same way: either player can take
    /// it at once, and the host decides everything its owner does with it. Small debris is not a prop and stays in each window.
    /// </summary>
    [DefaultExecutionOrder(45)]         // after the orangutans and the props themselves
    public sealed class CoopItems : NetworkBehaviour
    {
        private const float StrayDistance = 0.03f, StrayAngle = 5f;     // m, degrees; less than this nobody sees
        private const float LongestStray = 2.5f;    // s
        private const float ThrowSpeed = 5f;        // m/s; slower is putting it down

        [SerializeField] private CoopConfig config;

        private readonly Dictionary<PropItem, SharedItem> byProp = new Dictionary<PropItem, SharedItem>();
        private SharedItem[] items = new SharedItem[0];
        private PropItem[] inHands = new PropItem[0], inBeaks = new PropItem[0];       // host: what each townsperson and each gull carries
        private PropItem inOwnHand;
        private readonly PurchaseLedger purchases = new PurchaseLedger();
        private PlayerWallet wallet;
        private SandboxGame game;
        private float sinceSent;

        public IReadOnlyList<SharedItem> Items => items;
        /// <summary>This window knows where everything is. The guest does once the host has answered; until then it touches nothing.</summary>
        public bool IsTold { get; private set; }
        /// <summary>Props on the move, which are told about all the time. 0 when everything rests or is held.</summary>
        public int ActiveCount
        {
            get
            {
                int n = 0;
                foreach (var item in items)
                {
                    n += item.IsActive && item.Holder == ItemEvent.Nobody ? 1 : 0;
                }
                return n;
            }
        }

        public override void OnNetworkSpawn()
        {
            game = SandboxGame.Instance;
            wallet = game.Wallet;
            var props = game.Level.Props;
            items = new SharedItem[props.Count];
            inHands = new PropItem[game.Level.People.Count];
            inBeaks = new PropItem[game.Life.Gulls.Count];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = new SharedItem(i, props[i]) { IsMine = IsServer };
                byProp.Add(props[i], items[i]);
                props[i].Struck += OnStruck;
                props[i].Blown += OnBlown;
                if (props[i].Drink != null)
                {
                    props[i].Drink.Changed += OnDrunk;
                }
                if (props[i].Belonging != null)
                {
                    props[i].Belonging.Broke += OnBroke;
                }
            }
            game.Left += OnLeft;
            game.Bought += OnBought;
            game.Sold += OnSold;
            IsTold = IsServer;
            if (!IsServer)
            {
                ArrivedRpc();
            }
        }

        public override void OnNetworkDespawn()
        {
            GiveBack(purchases.Close());        // also when the town went first
            if (game == null)
            {
                return;
            }
            foreach (var item in items)
            {
                if (item.Prop != null)
                {
                    item.Prop.Struck -= OnStruck;
                    item.Prop.Blown -= OnBlown;
                    if (item.Prop.Drink != null)
                    {
                        item.Prop.Drink.Changed -= OnDrunk;
                    }
                    if (item.Prop.Belonging != null)
                    {
                        item.Prop.Belonging.Broke -= OnBroke;
                    }
                }
            }
            game.Left -= OnLeft;
            game.Bought -= OnBought;
            game.Sold -= OnSold;
            if (!IsServer)
            {
                LetGoOfAll();
            }
            game = null;
        }

        /// <summary>
        /// A player stands in the town now. They are told about every single thing, also what never moved: that is about 3 KB, once,
        /// and leaves no room for a difference nobody thought of. What was sent while their town loaded may be lost.
        /// </summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void ArrivedRpc()
        {
            if (game == null)
            {
                return;
            }
            var batch = new Batch<ItemEvent>(CoopTime.Clock);
            foreach (var item in items)
            {
                batch.Add(Report(item));
                if (batch.IsFull)
                {
                    TownItemsRpc(batch, false);
                    batch = new Batch<ItemEvent>(batch.Clock);
                }
            }
            foreach (var item in items)
            {
                if (item.Prop.Belonging != null && item.Prop.Belonging.Broken && !item.Prop.Belonging.Worn)
                {
                    WasBrokenRpc((byte)item.Index);
                }
                if (item.Prop.Drink != null)
                {
                    WasDrunkRpc((byte)item.Index, item.Prop.Drink.IsEmpty);     // also the full ones: this window may have played on alone
                }
            }
            TownItemsRpc(batch, true);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void TownItemsRpc(Batch<ItemEvent> batch, bool isLast)
        {
            if (game == null)
            {
                return;
            }
            double at = CoopTime.Partner.Hear(batch.Clock, CoopTime.Heard);
            for (int i = 0; i < batch.Count; i++)
            {
                Adopt(batch[i], at);
            }
            IsTold |= isLast;
        }

        /// <summary>
        /// Where the host has it when this window comes in. Whatever this window thought so far does not count, and neither does the
        /// number of its turn: compared with the 0 of a fresh town, a number above 127 would look like old news for ever.
        /// </summary>
        public void Adopt(in ItemEvent report, double at)
        {
            if (report.Index >= items.Length)
            {
                return;
            }
            var item = items[report.Index];
            item.Turn = report.Turn;
            byte now = item.WornNow;
            bool isRight = report.Holder == now && (now != ItemEvent.Nobody || (!item.IsActive && !HasStrayed(item.Prop.transform, report.Position, report.Rotation)));
            if (!isRight)
            {
                Receive(report, at);
                return;
            }
            item.Prop.ShowHandled(report.IsHandled);
            item.RestHandled = report.IsHandled;
        }

        /// <summary>It broke long ago, so without the sparks.</summary>
        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void WasBrokenRpc(byte index)
        {
            if (game != null && index < items.Length && items[index].Prop.Belonging != null)
            {
                items[index].Prop.Belonging.Crack();
            }
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void WasDrunkRpc(byte index, bool isEmpty)
        {
            if (game != null)
            {
                AdoptDrunk(index, isEmpty);
            }
        }

        /// <summary>How a can is by now, for a window that did not see it being drunk.</summary>
        public void AdoptDrunk(int index, bool isEmpty)
        {
            if (index < items.Length && items[index].Prop.Drink != null)
            {
                items[index].HasPendingDrink = false;
                items[index].Prop.Drink.Show(isEmpty);
            }
        }

        private static bool HasStrayed(Transform thing, Vector3 from, Quaternion rotation)
        {
            return (thing.position - from).sqrMagnitude >= StrayDistance * StrayDistance || Quaternion.Angle(thing.rotation, rotation) >= StrayAngle;
        }

        /// <summary>What the other window is told about it now.</summary>
        public static ItemEvent Report(SharedItem item, bool isBought = false) => Report(item, item.Holder, isBought);

        private static ItemEvent Report(SharedItem item, byte holder, bool isBought = false)
        {
            var at = item.Prop.transform;
            return new ItemEvent(item.Index, item.Turn, holder, at.position, at.rotation, CoopTime.Clock, item.Prop.Handled, isBought);
        }

        // ------------------------------------------------------------------ this window touches something
        /// <summary>
        /// From now on it moves here and the other window follows. False when the other player has it in hand, or is about to be shown
        /// with it. A townsperson does not ask: they are the host's, and the host wins.
        /// </summary>
        public bool Claim(SharedItem item, byte holder = ItemEvent.Nobody)
        {
            bool isInHand = SharedItem.IsInHand(item.Holder) || (item.HasPending && SharedItem.IsInHand(item.Pending.Holder));
            if (!item.IsMine && isInHand && holder < ItemEvent.FirstPerson)
            {
                return false;
            }
            if (!item.IsMine || !item.IsActive || holder != ItemEvent.Nobody)
            {
                item.Turn++;
            }
            item.HasPending = false;
            item.IsMine = item.IsActive = true;
            item.Holder = holder;
            item.StrayFor = 0f;
            item.Prop.EndMirror();
            sinceSent = float.MaxValue;
            return true;
        }

        private void OnBlown(PropItem prop)
        {
            var item = byProp[prop];
            if (IsTold && (!item.IsMine || !item.IsActive))
            {
                Claim(item);
            }
        }

        private void OnStruck(PropItem prop, Collision c)
        {
            var item = byProp[prop];
            if (!IsTold || (item.IsMine && item.IsActive) || c.rigidbody == null)
            {
                return;
            }
            // what the other player set moving stays theirs, unless this one touches it in person
            bool isInPerson = c.rigidbody == game.Ape.Body || (c.rigidbody == game.Cart.Body && !game.Cart.IsMirror);
            if (isInPerson || (!item.IsActive && c.rigidbody.TryGetComponent(out PropItem other) && byProp.TryGetValue(other, out var cause) && cause.IsMine && cause.IsActive))
            {
                Claim(item);
            }
        }

        private void LateUpdate()
        {
            if (!IsSpawned || game == null || !IsTold)
            {
                return;
            }
            Follow(ref inOwnHand, game.Ape.Carried, ItemEvent.Orangutan);
            if (IsServer)
            {
                var people = game.Level.People;
                for (int i = 0; i < inHands.Length; i++)
                {
                    Follow(ref inHands[i], people[i].Carrying, (byte)(ItemEvent.FirstPerson + i));
                }
                for (int i = 0; i < inBeaks.Length; i++)
                {
                    Follow(ref inBeaks[i], game.Life.Gulls[i].Loot, (byte)(ItemEvent.FirstGull + i));
                }
            }
            foreach (var item in items)
            {
                if (item.IsMine && item.Prop.Belonging != null)
                {
                    FollowOwner(item);
                }
                if (!item.IsActive)
                {
                    LookAfter(item, Time.deltaTime);
                }
            }
            Send();
        }

        /// <summary>Notices what somebody of this window took in hand or let go of.</summary>
        private void Follow(ref PropItem was, PropItem now, byte holder)
        {
            if (was == now)
            {
                return;
            }
            if (was != null && byProp[was].Holder == holder && byProp[was].IsMine)
            {
                byProp[was].Holder = ItemEvent.Nobody;
                sinceSent = float.MaxValue;
            }
            was = now;
            if (now == null)
            {
                return;
            }
            if (Claim(byProp[now], holder))
            {
                ItemEventRpc(Report(byProp[now]));
            }
            else
            {
                LetGo(byProp[now]);
            }
        }

        /// <summary>
        /// This player paid for something and has it in hand. The host knows at once whether it was too late. The guest goes ahead and is
        /// answered: the thing is told about together with the purchase, so the host decides about both in one step.
        /// </summary>
        private void OnBought(PropItem prop, int price)
        {
            var item = byProp[prop];
            Follow(ref inOwnHand, null, ItemEvent.Orangutan);       // what it held before, when that was in this same frame
            if (!IsTold)
            {
                game.Ape.Forget(prop);
                GiveBack(price);
                return;
            }
            if (!Claim(item, ItemEvent.Orangutan))
            {
                LetGo(item);
                GiveBack(price);
                return;
            }
            inOwnHand = prop;
            if (!IsServer)
            {
                purchases.Add(item.Index, item.Turn, price);
            }
            ItemEventRpc(Report(item, true));
        }

        private void OnSold(PropItem prop, int price) => purchases.Sold(byProp[prop].Index, price);

        private void GiveBack(int coins)
        {
            if (coins > 0)
            {
                wallet.Refund(coins);
            }
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void AnswerRpc(byte index, byte turn, bool isSold)
        {
            if (game != null)
            {
                Answer(index, turn, isSold);
            }
        }

        /// <summary>Guest: what the host says about a purchase.</summary>
        public void Answer(int index, byte turn, bool isSold)
        {
            if (!purchases.IsOpen(index, turn))
            {
                return;
            }
            var item = items[index];
            if (!isSold && item.IsMine && item.Turn == turn)
            {
                GiveUp(item);       // where it is now is told as well, but may take longer
            }
            GiveBack(purchases.Settle(index, turn, isSold));
        }

        /// <summary>Notices that a belonging is with its owner again, somewhere else on them, or knocked out of their hands.</summary>
        private void FollowOwner(SharedItem item)
        {
            byte now = item.WornNow;
            if (now == item.Holder || (now == ItemEvent.Nobody && !SharedItem.IsWorn(item.Holder)))
            {
                return;
            }
            Claim(item, now);
            if (now == ItemEvent.Nobody)
            {
                return;             // it flies, and is told about like everything that does
            }
            if (IsServer)
            {
                ItemEventRpc(Report(item));
                return;
            }
            // what its owner does with it is the host's to say
            item.IsMine = false;
            ItemEventRpc(Report(item, ItemEvent.GivenBack));
        }

        /// <summary>
        /// A prop at rest has moved although nobody touched it: something next to it gave way. If that was the doing of this player it is
        /// told about like the rest. If it happened in one window only, the host's is right.
        /// </summary>
        private void LookAfter(SharedItem item, float dt)
        {
            if (item.IsMine && item.Prop.Handled != item.RestHandled)
            {
                Claim(item);        // back on the shelf or tidied away: it is for sale again, even when it hardly moved
                return;
            }
            var at = item.Prop.transform;
            if (!HasStrayed(at, item.RestPosition, item.RestRotation))
            {
                item.StrayFor = 0f;
                return;
            }
            item.StrayFor += dt;
            if (IsOwnDoing(at.position) || (IsServer && item.StrayFor > config.StrayTime))
            {
                Claim(item);
            }
            else if (!IsServer && item.StrayFor > config.StrayTime && (item.Prop.Body.IsSleeping() || item.StrayFor > LongestStray))
            {
                item.Prop.SettleAt(item.RestPosition, item.RestRotation);
                item.StrayFor = 0f;
            }
        }

        private bool IsOwnDoing(Vector3 at)
        {
            float own = config.CauseRadius * config.CauseRadius, other = float.MaxValue;
            bool isOwn = false;
            void Look(Vector3 cause, bool isMine)
            {
                float gap = (cause - at).sqrMagnitude;
                if (isMine && gap < own)
                {
                    own = gap;
                    isOwn = true;
                }
                else if (!isMine)
                {
                    other = Mathf.Min(other, gap);
                }
            }
            for (int i = 0; i < game.Everyone.Count; i++)
            {
                Look(game.Everyone[i].transform.position, i == 0);
            }
            Look(game.Cart.transform.position, !game.Cart.IsMirror);
            foreach (var item in items)
            {
                if (item.IsActive)
                {
                    Look(item.Prop.transform.position, item.IsMine);
                }
            }
            return isOwn && own < other;
        }

        private void Send()
        {
            sinceSent += Time.unscaledDeltaTime;
            if (sinceSent < config.ItemInterval - Time.unscaledDeltaTime * 0.5f)
            {
                return;
            }
            sinceSent = 0f;
            var batch = new Batch<ItemSnapshot>(CoopTime.Clock);
            foreach (var item in items)
            {
                if (!item.IsMine || !item.IsActive || item.Holder != ItemEvent.Nobody)
                {
                    continue;
                }
                if (item.Prop.Body.IsSleeping())
                {
                    item.IsActive = false;
                    item.IsMine = IsServer;
                    item.RestHere();
                    ItemEventRpc(Report(item));
                    continue;
                }
                var at = item.Prop.transform;
                batch.Add(new ItemSnapshot(item.Index, item.Turn, at.position, at.rotation, item.Prop.Body.linearVelocity, batch.Clock));
                if (batch.IsFull)
                {
                    ItemsRpc(batch);
                    batch = new Batch<ItemSnapshot>(batch.Clock);
                }
            }
            if (batch.Count > 0)
            {
                ItemsRpc(batch);
            }
        }

        private void OnBroke(Belonging belonging) => BrokeRpc((byte)byProp[belonging.Item].Index);

        private void OnDrunk(DrinkCan can) => DrunkRpc((byte)byProp[can.GetComponentInParent<PropItem>(true)].Index, can.IsEmpty, CoopTime.Clock);

        // ------------------------------------------------------------------ the other window touches something
        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Everyone)]
        private void BrokeRpc(byte index)
        {
            if (game != null && index < items.Length && items[index].Prop.Belonging != null)
            {
                items[index].Prop.Belonging.Break(items[index].Prop.Centre);
            }
        }

        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Everyone)]
        private void DrunkRpc(byte index, bool isEmpty, ushort clock)
        {
            if (game != null)
            {
                ReceiveDrunk(index, isEmpty, CoopTime.Partner.Hear(clock, CoopTime.Heard));
            }
        }

        /// <summary>It is shown when the other orangutan is shown crushing it, not before.</summary>
        public void ReceiveDrunk(int index, bool isEmpty, double at)
        {
            if (index >= items.Length || items[index].Prop.Drink == null)
            {
                return;
            }
            var item = items[index];
            item.HasPendingDrink = true;
            item.IsDrunk = isEmpty;
            item.DrunkAt = at;
        }

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Everyone)]
        private void ItemsRpc(Batch<ItemSnapshot> batch)
        {
            if (game == null)
            {
                return;
            }
            double at = CoopTime.Partner.Hear(batch.Clock, CoopTime.Heard);
            for (int i = 0; i < batch.Count; i++)
            {
                Receive(batch[i], at);
            }
        }

        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Everyone)]
        private void ItemEventRpc(ItemEvent report)
        {
            if (game != null)
            {
                Receive(report, CoopTime.Partner.Hear(report.Clock, CoopTime.Heard));
            }
        }

        public void Receive(in ItemSnapshot report, double at)
        {
            if (report.Index < items.Length && at > items[report.Index].Since && Accept(items[report.Index], report.Turn, false))
            {
                items[report.Index].Track.AddAt(report, at);
            }
        }

        /// <summary>Whether it counts here. For a purchase that is what the guest is answered.</summary>
        public bool Receive(in ItemEvent report, double at)
        {
            if (report.Index >= items.Length)
            {
                return false;
            }
            bool isNews = at > items[report.Index].Since || (report.IsBought && at == items[report.Index].Since);
            bool isAccepted = isNews && Accept(items[report.Index], report.Turn, report.IsBought);
            if (IsServer && report.IsBought)
            {
                AnswerRpc((byte)report.Index, report.Turn, isAccepted);
            }
            if (isAccepted)
            {
                Take(report, at);
            }
            return isAccepted;
        }

        private void Take(in ItemEvent report, double at)
        {
            var item = items[report.Index];
            if (item.HasPending)
            {
                Show(item);
            }
            if (report.Holder == ItemEvent.Nobody)
            {
                item.Track.AddAt(new ItemSnapshot(item.Index, item.Turn, report.Position, report.Rotation, Vector3.zero, report.Clock), at);
            }
            Await(item, report, at);
        }

        private static void Await(SharedItem item, in ItemEvent report, double at)
        {
            item.Pending = report;
            item.PendingAt = item.Since = at;
            item.HasPending = true;
        }

        /// <summary>Whether the other window moves it now. This window then lets go of it, in the other sense as well.</summary>
        private bool Accept(SharedItem item, byte turn, bool isBought)
        {
            if (!Turn.IsAccepted(IsServer, item.IsMine, turn, item.Turn))
            {
                return false;
            }
            if (IsServer && item.IsMine && (SharedItem.IsInHand(item.Holder) || (isBought && item.Prop.Handled)))
            {
                // somebody here has it in hand, or bought it before the guest did, and the guest has not heard yet
                item.Turn = turn;
                ItemEventRpc(Report(item));
                return false;
            }
            item.Turn = turn;
            if (item.IsMine || !item.IsActive)
            {
                GiveUp(item);
            }
            return true;
        }

        /// <summary>From now on the other window says where it is.</summary>
        private void GiveUp(SharedItem item)
        {
            item.IsMine = false;
            item.IsActive = true;
            item.Holder = ItemEvent.Nobody;
            item.Track.Clear();
            purchases.Lose(item.Index);
            LetGo(item);
        }

        private void LetGo(SharedItem item)
        {
            if (game.Ape.Carried != item.Prop)
            {
                return;
            }
            inOwnHand = null;
            game.Ape.Forget(item.Prop);
            game.Toast(string.Format(config.ItemLostText, IsServer ? SeatClaims.Guest : SeatClaims.Host));
        }

        private void FixedUpdate()
        {
            if (game == null)
            {
                return;
            }
            double now = CoopTime.NextStep, shown = CoopTime.Partner.HasAny ? CoopTime.Partner.PlayTime(now, config.InterpolationDelay) : double.MinValue;
            foreach (var item in items)
            {
                if (item.HasPendingDrink && item.DrunkAt <= shown)
                {
                    item.HasPendingDrink = false;
                    item.Prop.Drink.Show(item.IsDrunk);
                }
                if (item.IsMine || !item.IsActive)
                {
                    continue;
                }
                if (item.HasPending && item.PendingAt <= shown && (item.Pending.Holder != ItemEvent.Orangutan || Partner() != null))
                {
                    Show(item);
                }
                if (item.IsActive)
                {
                    Move(item, now, shown);
                }
            }
        }

        private void Move(SharedItem item, double now, double shown)
        {
            bool isHeld = item.Holder != ItemEvent.Nobody;
            if (!item.Track.HasReport(isHeld ? item.PendingAt : double.MinValue, shown) ||
                !item.Track.Sample(now, config.InterpolationDelay, config.MaxExtrapolation, config.JumpDistance, out var from, out var to, out float blend, out var position))
            {
                return;
            }
            var rotation = Quaternion.Slerp(from.Rotation, to.Rotation, blend);
            var prop = item.Prop;
            if (isHeld)
            {
                PutDown(item, from.Velocity.magnitude > ThrowSpeed);
            }
            if (isHeld || !prop.IsMirror)
            {
                item.Handover.Begin(now, prop.Body.position, prop.Body.rotation, position, rotation, config.HandoverLimit);
                prop.BeginMirror();
            }
            item.Handover.Apply(now, config.HandoverTime, ref position, ref rotation);
            prop.Mirror(position, rotation);
        }

        /// <summary>The moment has come at which the other window took it in hand, or at which it came to rest.</summary>
        private void Show(SharedItem item)
        {
            item.HasPending = false;
            item.WasInHand = SharedItem.IsInHand(item.Holder);
            var report = item.Pending;
            item.Prop.ShowHandled(report.IsHandled);
            if (item.Holder != ItemEvent.Nobody)
            {
                PutDown(item, false);
            }
            if (report.Holder == ItemEvent.Nobody)
            {
                item.Prop.SettleAt(report.Position, report.Rotation);
                item.IsActive = false;
                item.IsMine = IsServer;
                item.RestHere();
                return;
            }
            if (report.Holder >= ItemEvent.Worn)
            {
                ShowWorn(item, report.Holder);
                return;
            }
            var belonging = item.Prop.Belonging;
            if (IsServer && belonging != null && belonging.Worn && Partner() != null)
            {
                belonging.Owner.Snatch(belonging, Partner().transform);     // they notice who took it
            }
            item.Holder = report.Holder;
            item.Prop.BeginMirror();
            if (report.Holder >= ItemEvent.FirstGull)
            {
                game.Life.Gulls[report.Holder - ItemEvent.FirstGull].ShowLoot(item.Prop);
                return;
            }
            int person = report.Holder - ItemEvent.FirstPerson;
            if (person >= 0 && person < game.Level.People.Count)
            {
                game.Level.People[person].ShowCarrying(item.Prop);
            }
            else if (Partner() != null)
            {
                Partner().Take(item.Prop);
            }
        }

        /// <summary>It is with its owner. In the host's window that is the guest's word, and the owner does the rest.</summary>
        private void ShowWorn(SharedItem item, byte holder)
        {
            var belonging = item.Prop.Belonging;
            if (belonging == null)
            {
                return;
            }
            item.Prop.EndMirror();
            if (!IsServer)
            {
                item.Holder = holder;
                belonging.Owner.Show(belonging, (TownspersonThings.Place)(holder - ItemEvent.Worn & 3), (holder - ItemEvent.Worn & ItemEvent.BrokenFlag) != 0);
                return;
            }
            // from hand to hand, or it had sunk and turned up again
            if (item.WasInHand && belonging.Owner.Who.Approachable)
            {
                belonging.Owner.TakeBack(belonging);
            }
            else
            {
                belonging.Owner.Replace(belonging);
            }
            item.IsMine = true;
            item.Holder = ItemEvent.Nobody;     // FollowOwner tells where it hangs
        }

        private void PutDown(SharedItem item, bool isThrown)
        {
            int person = item.Holder - ItemEvent.FirstPerson;
            if (SharedItem.IsWorn(item.Holder))
            {
                item.Prop.Belonging.Owner.ShowLost(item.Prop.Belonging);
            }
            else if (item.Holder >= ItemEvent.FirstGull)
            {
                game.Life.Gulls[item.Holder - ItemEvent.FirstGull].ShowLoot(null);
            }
            else if (person >= 0 && person < game.Level.People.Count)
            {
                game.Level.People[person].ShowCarrying(null);
            }
            else if (Partner() != null)
            {
                Partner().LetGo(isThrown);
            }
            item.Holder = ItemEvent.Nobody;
            item.Prop.LetGo();
        }

        private RemoteOrangutan Partner() => game.Everyone.Count > 1 ? game.Everyone[1] as RemoteOrangutan : null;

        private void OnLeft(IOrangutan other)
        {
            if (IsServer)
            {
                LetGoOfAll();
            }
        }

        /// <summary>
        /// The other player is gone: what they held falls down here, and what they threw flies on. When it was the host, so does
        /// what the townspeople and gulls held, and everything belongs to this window from now on.
        /// </summary>
        private void LetGoOfAll()
        {
            foreach (var item in items)
            {
                if (item.HasPending && item.Pending.Holder != ItemEvent.Orangutan)
                {
                    Show(item);
                }
                item.HasPending = false;
                if (item.HasPendingDrink)
                {
                    item.HasPendingDrink = false;
                    item.Prop.Drink.Show(item.IsDrunk);
                }
                item.Track.Clear();
                item.Since = double.MinValue;
                if (item.IsMine)
                {
                    continue;
                }
                item.IsMine = true;
                if (!IsServer && SharedItem.IsInHand(item.Holder))
                {
                    PutDown(item, false);
                }
                item.Holder = ItemEvent.Nobody;
                if (item.WornNow == ItemEvent.Nobody)
                {
                    item.Prop.LetGo();
                }
                item.Prop.EndMirror();
                item.Turn++;
            }
        }
    }
}
