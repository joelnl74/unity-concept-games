using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>A key or button, and next to it what it does. Not shown while the device in use has no key for the action.</summary>
    [UxmlElement]
    public partial class KeyHint : VisualElement
    {
        private const string Base = "cg-key";

        private readonly Label chip = new();
        private readonly Label label = new();

        public KeyHint()
        {
            AddToClassList(Base);
            chip.AddToClassList(Base + "__chip");
            label.AddToClassList(Base + "__text");
            Add(chip);
            Add(label);
            pickingMode = chip.pickingMode = label.pickingMode = PickingMode.Ignore;
            Text = "";
        }

        /// <summary>Map and action, for example "Shortcuts/Sell".</summary>
        [UxmlAttribute]
        public string Action { get; set; }

        [UxmlAttribute]
        public string Text
        {
            get => label.text;
            set
            {
                label.text = value;
                label.style.display = string.IsNullOrEmpty(value) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }

        public string Key => chip.text;

        /// <summary>For a hint that changes while the game runs. An empty action leaves only the text.</summary>
        public void Set(string action, string text, ConceptInput input)
        {
            Text = text;
            if (Action != action)
            {
                Action = action;
                Refresh(input);
            }
        }

        public void Refresh(ConceptInput input)
        {
            bool isPlain = string.IsNullOrEmpty(Action);
            chip.text = isPlain ? "" : input.LabelOf(Action);
            chip.style.display = isPlain ? DisplayStyle.None : DisplayStyle.Flex;
            style.display = !isPlain && chip.text == "" ? DisplayStyle.None : DisplayStyle.Flex;
            EnableInClassList(Base + "--pad", input.IsGamepad);
            EnableInClassList(Base + "--wide", chip.text.Length > 1);
        }
    }
}
