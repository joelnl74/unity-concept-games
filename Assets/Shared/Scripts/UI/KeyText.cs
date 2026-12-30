using UnityEngine.UIElements;

namespace ConceptGames
{
    /// <summary>A text that names keys: "Hold {Gameplay/Brush} on the soot". Shows the ones of the device in use.</summary>
    [UxmlElement]
    public partial class KeyText : Label
    {
        private string template = "";

        [UxmlAttribute]
        public string Template
        {
            get => template;
            set
            {
                template = value;
                text = value;
            }
        }

        public void Refresh(ConceptInput input) => text = input.Fill(template);
    }
}
