namespace OrangutanSandbox
{
    /// <summary>One moment of drinking. See DrinkConfig.At.</summary>
    public struct DrinkShape
    {
        /// <summary>0 the hand at rest, 1 the can at the lips.</summary>
        public float Lift;
        /// <summary>How far the can is tipped towards the mouth, degrees.</summary>
        public float Tip;
        /// <summary>0 to 1, how far the head is back.</summary>
        public float Back;
        /// <summary>0 to 1 and back with every gulp.</summary>
        public float Gulp;
        /// <summary>0 to 1 and back: the burp.</summary>
        public float Burp;
        /// <summary>0 to 1 and back: the hand closes round the empty can.</summary>
        public float Crush;

        /// <summary>So much of it is left, 1 to 0, while the can goes down again after it was broken off.</summary>
        public DrinkShape Left(float share)
        {
            DrinkShape left = this;
            left.Lift *= share;
            left.Tip *= share;
            left.Back *= share;
            left.Gulp *= share;
            left.Burp *= share;
            left.Crush *= share;
            return left;
        }
    }
}
