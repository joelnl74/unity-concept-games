using System;
using UnityEngine.UIElements;

namespace OrangutanSandbox
{
    /// <summary>"Harbor Cap found", with the choice to put it on now. It is owned already: closing this never loses it.</summary>
    public sealed class FoundScreen
    {
        private const string Title = "{0} found";
        private const string NotSaved = "That could not be saved. It is still in your wardrobe.";
        private const string EquipText = "Equip now", AgainText = "Try again";

        private readonly PlayerCosmetics cosmetics;
        private readonly Action close;
        private readonly Label title;
        private readonly Label source;
        private readonly Label status;
        private readonly VisualElement icon;
        private readonly Button equip;
        private CosmeticDefinition item;

        public FoundScreen(VisualElement root, PlayerCosmetics cosmetics, Action close)
        {
            this.cosmetics = cosmetics;
            this.close = close;
            title = root.Q<Label>("foundTitle");
            source = root.Q<Label>("foundSource");
            status = root.Q<Label>("foundStatus");
            icon = root.Q("foundIcon");
            equip = root.Q<Button>("foundEquip");
            equip.clicked += Equip;
            root.Q<Button>("foundKeep").clicked += close;
        }

        /// <summary>What was found last.</summary>
        public CosmeticDefinition Item => item;

        public void Fill(CosmeticDefinition found)
        {
            item = found;
            title.text = string.Format(Title, item.DisplayName);
            source.text = item.SourceText;
            icon.style.backgroundImage = new StyleBackground(item.Icon);
            status.text = "";
            equip.text = EquipText;
        }

        private void Equip()
        {
            if (cosmetics.Wear(item.Slot, item))
            {
                cosmetics.SeenNewest();
                close();
                return;
            }
            status.text = NotSaved;
            equip.text = AgainText;
        }
    }
}
