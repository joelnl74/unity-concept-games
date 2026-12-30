namespace OrangutanSandbox
{
    /// <summary>What a hand does at its contact. It decides which hand is shown and which spot of it touches.</summary>
    public enum HandUse
    {
        /// <summary>Curled, standing on the fingers.</summary>
        Knuckles,
        /// <summary>Curled around a bar or an edge.</summary>
        Grip,
        /// <summary>Open and flat.</summary>
        Palm,
    }
}
