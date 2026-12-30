using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>
    /// One setting: a name, its value and, for amounts, a bar. Works with a mouse (arrows, bar), with keys and with a
    /// controller: left and right change it, submit goes one on.
    /// </summary>
    [UxmlElement]
    public partial class SettingRow : VisualElement
    {
        private const string Base = "cg-setting";

        private readonly Label nameLabel = new();
        private readonly Label less = new("\u2039");
        private readonly Label more = new("\u203A");
        private readonly Label value = new();
        private readonly VisualElement bar = new();
        private readonly VisualElement fill = new();
        private Func<string> read;
        private Action<int> step;
        private Func<float> readAmount;
        private Action<float> writeAmount;

        public SettingRow()
        {
            focusable = true;
            AddToClassList(MenuFocus.ItemClass);
            AddToClassList(Base);
            nameLabel.AddToClassList(Base + "__name");
            less.AddToClassList(Base + "__arrow");
            more.AddToClassList(Base + "__arrow");
            value.AddToClassList(Base + "__value");
            bar.AddToClassList(Base + "__bar");
            fill.AddToClassList(Base + "__fill");
            bar.Add(fill);
            bar.style.display = DisplayStyle.None;
            Add(nameLabel);
            Add(less);
            Add(bar);
            Add(value);
            Add(more);
            nameLabel.pickingMode = value.pickingMode = fill.pickingMode = PickingMode.Ignore;
            RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            RegisterCallback<ClickEvent>(OnClick);
            bar.RegisterCallback<PointerDownEvent>(OnBarDown);
            bar.RegisterCallback<PointerMoveEvent>(OnBarMove);
            bar.RegisterCallback<PointerUpEvent>(e => bar.ReleasePointer(e.pointerId));
        }

        [UxmlAttribute]
        public string Label { get => nameLabel.text; set => nameLabel.text = value; }

        public string Value => value.text;

        /// <summary>A choice: step(-1) goes back, step(1) goes on.</summary>
        public void Bind(Func<string> read, Action<int> step)
        {
            this.read = read;
            this.step = step;
            Refresh();
        }

        /// <summary>An amount from 0 to 1, with a bar.</summary>
        public void Bind(Func<string> read, Action<int> step, Func<float> readAmount, Action<float> writeAmount)
        {
            this.readAmount = readAmount;
            this.writeAmount = writeAmount;
            bar.style.display = DisplayStyle.Flex;
            Bind(read, step);
        }

        public void Step(int direction)
        {
            step(direction);
            Refresh();
        }

        public void Refresh()
        {
            value.text = read();
            if (readAmount != null)
            {
                fill.style.width = Length.Percent(Mathf.Clamp01(readAmount()) * 100f);
            }
        }

        private void OnSubmit(NavigationSubmitEvent e)
        {
            if (readAmount == null)
            {
                Step(1);
            }
            e.StopPropagation();
        }

        private void OnClick(ClickEvent e)
        {
            if (e.target == less)
            {
                Step(-1);
            }
            else if (e.target == more || readAmount == null)
            {
                Step(1);
            }
        }

        private void OnBarDown(PointerDownEvent e)
        {
            bar.CapturePointer(e.pointerId);
            Drag(e.localPosition.x);
        }

        private void OnBarMove(PointerMoveEvent e)
        {
            if (bar.HasPointerCapture(e.pointerId))
            {
                Drag(e.localPosition.x);
            }
        }

        private void Drag(float x)
        {
            writeAmount(Mathf.Clamp01(x / bar.contentRect.width));
            Refresh();
        }
    }
}
