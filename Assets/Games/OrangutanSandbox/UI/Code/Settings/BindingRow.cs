using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// One line in the list of keys: what it does, its first and second key, and "Reset" once the player changed it. The
    /// line has the focus as a whole; left and right pick the part that a press or click is about.
    /// </summary>
    [UxmlElement]
    public partial class BindingRow : VisualElement
    {
        public const int Slots = 2;
        /// <summary>The place of "Reset", behind the keys.</summary>
        public const int ResetColumn = Slots;

        private const string Base = "binding";
        private const string CellOn = Base + "__cell--on";
        private const string Nothing = "\u2013";

        private readonly Label nameLabel = new();
        private readonly VisualElement[] cells = new VisualElement[Slots + 1];
        private readonly KeyChip[] chips = new KeyChip[Slots];
        private readonly Label[] blanks = new Label[Slots];
        private readonly List<int> bindings = new();
        private int column;

        public BindingRow()
        {
            focusable = true;
            AddToClassList("menu-item");
            AddToClassList(Base);
            nameLabel.AddToClassList(Base + "__name");
            nameLabel.pickingMode = PickingMode.Ignore;
            Add(nameLabel);
            for (int i = 0; i < Slots; i++)
            {
                chips[i] = new KeyChip();
                blanks[i] = new Label(Nothing);
                blanks[i].AddToClassList(Base + "__blank");
                cells[i] = AddCell(i);
                cells[i].Add(chips[i]);
                cells[i].Add(blanks[i]);
            }
            cells[ResetColumn] = AddCell(ResetColumn);
            cells[ResetColumn].AddToClassList(Base + "__reset");
            cells[ResetColumn].Add(new Label("Reset"));
            RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            RegisterCallback<ClickEvent>(_ => Chosen?.Invoke(this));
            Mark();
        }

        /// <summary>What it does, in the words of the list and of every question about it.</summary>
        [UxmlAttribute]
        public string Label { get => nameLabel.text; set => nameLabel.text = value; }

        /// <summary>Map and action, such as Gameplay/Traverse.</summary>
        [UxmlAttribute]
        public string Action { get; set; }

        /// <summary>For a direction made of keys: up, down, left or right.</summary>
        [UxmlAttribute]
        public string Part { get; set; }

        /// <summary>Shown, but it cannot be changed.</summary>
        [UxmlAttribute]
        public bool IsFixed { get; set; }

        /// <summary>The player wants to change what <see cref="Column"/> says.</summary>
        public event Action<BindingRow> Chosen;

        public int Column
        {
            get => column;
            set
            {
                column = value;
                while (column > 0 && !HasColumn(column))
                {
                    column--;
                }
                Mark();
            }
        }

        public InputAction Input { get; private set; }

        /// <summary>The binding behind a key of this row. -1 for a place without one.</summary>
        public int BindingAt(int slot) => slot < bindings.Count ? bindings[slot] : -1;

        public bool Covers(InputAction action, int binding) => action == Input && bindings.Contains(binding);

        /// <summary>For the tests and for reading aloud.</summary>
        public string TextAt(int slot) => cells[slot].style.visibility == Visibility.Hidden ? null
            : slot == ResetColumn ? "Reset" : blanks[slot].style.display == DisplayStyle.None ? chips[slot].Text : Nothing;

        public void Show(InputActionAsset actions, InputRebinds rebinds, PromptDevice device)
        {
            string scheme = PromptDevices.SchemeOf(device);
            Input = actions.FindAction(Action, true);
            InputRebinds.FindBindings(Input, scheme, Part, bindings);
            if (IsFixed)
            {
                KeepFirst();
            }
            for (int i = 0; i < Slots; i++)
            {
                bool isThere = i < bindings.Count;
                bool isSet = isThere && !string.IsNullOrEmpty(Input.bindings[bindings[i]].effectivePath);
                cells[i].style.visibility = isThere ? Visibility.Visible : Visibility.Hidden;
                chips[i].style.display = isSet ? DisplayStyle.Flex : DisplayStyle.None;
                blanks[i].style.display = isSet ? DisplayStyle.None : DisplayStyle.Flex;
                if (isSet)
                {
                    chips[i].Show(device, PlayerActionLabels.GlyphOf(Input, bindings[i], device));
                }
            }
            bool isOwn = !IsFixed && rebinds.HasOwn(Input, scheme, Part);
            cells[ResetColumn].style.visibility = isOwn ? Visibility.Visible : Visibility.Hidden;
            Column = column;
        }

        public void Step(int side)
        {
            int next = column + side;
            while (next >= 0 && next <= ResetColumn && !HasColumn(next))
            {
                next += side;
            }
            if (next >= 0 && next <= ResetColumn)
            {
                Column = next;
            }
        }

        private bool HasColumn(int i) => cells[i].style.visibility != Visibility.Hidden;

        /// <summary>What cannot be changed needs one example and not every key that does it.</summary>
        private void KeepFirst()
        {
            if (bindings.Count > 1)
            {
                bindings.RemoveRange(1, bindings.Count - 1);
            }
        }

        private VisualElement AddCell(int index)
        {
            var cell = new VisualElement();
            cell.AddToClassList(Base + "__cell");
            cell.RegisterCallback<PointerMoveEvent>(_ => Point(index));
            cell.RegisterCallback<PointerDownEvent>(_ => Point(index));
            Add(cell);
            return cell;
        }

        private void Point(int index)
        {
            if (column != index && HasColumn(index))
            {
                Column = index;
            }
        }

        private void Mark()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i].EnableInClassList(CellOn, i == column);
            }
        }

        private void OnSubmit(NavigationSubmitEvent e)
        {
            e.StopPropagation();
            Chosen?.Invoke(this);
        }
    }
}
