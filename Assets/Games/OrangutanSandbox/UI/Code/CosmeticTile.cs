using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>
    /// One thing in the backpack or in a shop: its picture, its name and a word about it, such as whether it is worn. A click chooses it, submit on a key or
    /// controller confirms it.
    /// </summary>
    [UxmlElement]
    public sealed partial class CosmeticTile : VisualElement
    {
        private const string Base = "tile";
        private const string On = Base + "--on", Unknown = Base + "--unknown";

        private readonly VisualElement picture = new();
        private readonly Label nameLabel = new();
        private readonly Label mark = new();
        private Label figure;       // only a record has one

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

        /// <summary>A picture that is made while the page is open, such as a photo.</summary>
        public RenderTexture Picture { set => picture.style.backgroundImage = Background.FromRenderTexture(value); }

        /// <summary>The line below the name.</summary>
        public string Note { get => mark.text; set => mark.text = value; }

        public bool IsChosen { set => EnableInClassList(On, value); }

        /// <summary>Not found yet: only the outline of the picture is seen.</summary>
        public bool IsUnknown { set => EnableInClassList(Unknown, value); }

        /// <summary>A number in the place of the picture. Null for none.</summary>
        public string Figure
        {
            set
            {
                if (value == null && figure == null)
                {
                    return;
                }
                if (figure == null)
                {
                    figure = new Label { pickingMode = PickingMode.Ignore };
                    figure.AddToClassList(Base + "__figure");
                    picture.Add(figure);
                }
                figure.text = value ?? "";
            }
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
