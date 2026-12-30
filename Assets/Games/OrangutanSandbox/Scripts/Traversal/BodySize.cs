namespace OrangutanSandbox
{
    /// <summary>The capsule that has to fit, m. Feet are at its lowest point.</summary>
    public readonly struct BodySize
    {
        public readonly float Radius, Height;

        public BodySize(float radius, float height)
        {
            Radius = radius;
            Height = height;
        }
    }
}
