using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// One thing in the wardrobe: its picture, its name and whether it is worn. A click chooses it, submit on a key or
    /// controller confirms it.
    /// </summary>
    [UxmlElement]
    public sealed partial class CosmeticTile : VisualElement
    {
        private const string Base = "tile";
        private const string On = Base + "--on";

        private readonly VisualElement picture = new();
        private readonly Label nameLabel = new();
        private readonly Label mark = new();

        public CosmeticTile()
        {
            focusable = true;
            AddToClassList("menu-item");
            AddToClassList(Base);
            VisualElement plate = new();
            plate.AddToClassList(Base + "__plate");
            picture.AddToClassList(Base + "__picture");
            nameLabel.AddToClassList(Base + "__name");
            mark.AddToClassList(Base + "__mark");
            plate.Add(picture);
            plate.Add(nameLabel);
            plate.Add(mark);
            Add(plate);
            plate.pickingMode = picture.pickingMode = nameLabel.pickingMode = mark.pickingMode = PickingMode.Ignore;
            RegisterCallback<ClickEvent>(_ => Clicked?.Invoke(this));
            RegisterCallback<NavigationSubmitEvent>(OnSubmit);
        }

        public event Action<CosmeticTile> Clicked;
        public event Action<CosmeticTile> Submitted;

        [UxmlAttribute]
        public string Title { get => nameLabel.text; set => nameLabel.text = value; }

        /// <summary>Null stands for wearing nothing.</summary>
        public CosmeticDefinition Item { get; private set; }

        public void Fill(CosmeticDefinition item, string title, Texture2D icon)
        {
            Item = item;
            Title = title;
            picture.style.backgroundImage = new StyleBackground(icon);
        }

        public void Mark(bool isChosen, bool isWorn) => Mark(isChosen, isWorn ? "Wearing" : "");

        /// <summary>The note is the line below the name.</summary>
        public void Mark(bool isChosen, string note)
        {
            EnableInClassList(On, isChosen);
            mark.text = note;
        }

        private void OnSubmit(NavigationSubmitEvent e)
        {
            e.StopPropagation();
            Submitted?.Invoke(this);
        }
    }
}
