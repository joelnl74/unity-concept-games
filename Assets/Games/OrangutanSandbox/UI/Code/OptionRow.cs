using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// One setting: a name, its value and, for amounts, a bar. The same row works with a mouse (arrows, bar), with keys and
    /// with a controller: left and right change it, submit goes one on.
    /// </summary>
    [UxmlElement]
    public partial class OptionRow : VisualElement
    {
        private const string Base = "option";

        private readonly Label nameLabel = new();
        private readonly Label less = new("‹");
        private readonly Label more = new("›");
        private readonly Label value = new();
        private readonly VisualElement bar = new();
        private readonly VisualElement barFill = new();
        private Func<string> read;
        private Action<int> step;
        private Func<float> readAmount;
        private Action<float> writeAmount;

        public OptionRow()
        {
            focusable = true;
            AddToClassList("menu-item");
            AddToClassList(Base);
            nameLabel.AddToClassList(Base + "__name");
            less.AddToClassList(Base + "__arrow");
            more.AddToClassList(Base + "__arrow");
            value.AddToClassList(Base + "__value");
            bar.AddToClassList(Base + "__bar");
            barFill.AddToClassList(Base + "__fill");
            bar.Add(barFill);
            bar.style.display = DisplayStyle.None;
            Add(nameLabel);
            Add(less);
            Add(bar);
            Add(value);
            Add(more);
            nameLabel.pickingMode = value.pickingMode = barFill.pickingMode = PickingMode.Ignore;
            RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            RegisterCallback<ClickEvent>(OnClick);
            bar.RegisterCallback<PointerDownEvent>(OnBarDown);
            bar.RegisterCallback<PointerMoveEvent>(OnBarMove);
            bar.RegisterCallback<PointerUpEvent>(OnBarUp);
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
            if (step == null)
            {
                return;
            }
            step(direction);
            Refresh();
        }

        public void Refresh()
        {
            if (read == null)
            {
                return;
            }
            value.text = read();
            if (readAmount != null)
            {
                barFill.style.width = Length.Percent(Mathf.Clamp01(readAmount()) * 100f);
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

        private void OnBarUp(PointerUpEvent e) => bar.ReleasePointer(e.pointerId);

        private void Drag(float x)
        {
            writeAmount?.Invoke(Mathf.Clamp01(x / bar.contentRect.width));
            Refresh();
        }
    }
}
