namespace OrangutanSandbox
{
    /// <summary>A text such as "Take Harbor Cap" that is asked for every frame. Makes a new one only when the name is another.</summary>
    internal sealed class NamedText
    {
        private readonly string before;
        private string name;
        private string text;

        /// <summary>"before" is what stands in front of the name, with its space.</summary>
        public NamedText(string before)
        {
            this.before = before;
        }

        public string For(string now)
        {
            if (text == null || now != name)
            {
                name = now;
                text = before + now;
            }
            return text;
        }
    }
}
