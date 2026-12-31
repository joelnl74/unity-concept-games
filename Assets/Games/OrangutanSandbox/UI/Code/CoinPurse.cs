using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// The coins, the same on the HUD, at a counter and in the treehouse. What came or went stands beside the number for a
    /// moment and then joins it. Coins that come quickly one after another add up in one sign. The plate keeps its place
    /// meanwhile, because the sign hangs beside it.
    /// </summary>
    [UxmlElement]
    public sealed partial class CoinPurse : VisualElement
    {
        private const string Base = "purse", ChangeOn = Base + "__change--on";
        private const long JoinAfter = 1200;        // ms since the last coin

        private readonly Label number = new("120");
        private readonly VisualElement change = new();
        private readonly Label amount = new();
        private readonly Label reason = new();
        private IVisualElementScheduledItem joining;
        private int coins = -1, shown = -1;

        public CoinPurse()
        {
            AddToClassList(Base);
            VisualElement coin = new();
            coin.AddToClassList(Base + "__coin");
            number.AddToClassList(Base + "__number");
            change.AddToClassList(Base + "__change");
            amount.AddToClassList(Base + "__amount");
            reason.AddToClassList(Base + "__reason");
            change.Add(amount);
            change.Add(reason);
            Add(coin);
            Add(number);
            Add(change);
            RegisterCallback<AttachToPanelEvent>(_ => Join());      // what was waiting is lost when the page is made anew
        }

        /// <summary>The number as it can be read now.</summary>
        public string Number => number.text;

        /// <summary>What stands beside it, "+30 for the stunt". Empty when nothing does.</summary>
        public string Change => coins == shown ? "" : reason.text == "" ? amount.text : amount.text + " " + reason.text;

        /// <summary>So many there are, without a word about where they came from.</summary>
        public void Set(int now)
        {
            coins = now;
            Join();
        }

        /// <summary>So many there are now. The first number just stands there; later ones say what came or went, and why if there is a reason.</summary>
        public void Show(int now, string why = null)
        {
            if (now == coins)
            {
                return;
            }
            if (coins < 0)
            {
                Set(now);
                return;
            }
            bool isMore = coins != shown;       // on top of what still stands there
            string words = why ?? "";
            reason.text = !isMore || reason.text == words ? words : "";
            coins = now;
            if (coins == shown)
            {
                Join();
                return;
            }
            amount.text = coins > shown ? "+" + (coins - shown) : "-" + (shown - coins);
            reason.style.display = reason.text == "" ? DisplayStyle.None : DisplayStyle.Flex;
            change.AddToClassList(ChangeOn);
            joining ??= schedule.Execute(Join);
            joining.ExecuteLater(JoinAfter);
        }

        private void Join()
        {
            joining?.Pause();
            change.RemoveFromClassList(ChangeOn);
            if (coins >= 0 && shown != coins)
            {
                shown = coins;
                number.text = coins.ToString();
            }
        }
    }
}
