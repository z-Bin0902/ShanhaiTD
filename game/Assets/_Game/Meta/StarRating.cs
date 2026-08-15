namespace ShanhaiTD.Meta
{
    /// <summary>
    /// Scroll-seal (卷印) rating rules. The P0/P1 convention: clearing a level earns one
    /// scroll, keeping the fortitude at least 12 earns two, and at least 18 earns three.
    /// Failure earns none. Pure rule code so the same numbers drive results and tests.
    /// </summary>
    public static class StarRating
    {
        public const int TwoStarsAtFortitude = 12;
        public const int ThreeStarsAtFortitude = 18;

        public static int Calculate(bool victory, int fortitudeRemaining)
        {
            if (!victory)
            {
                return 0;
            }

            if (fortitudeRemaining >= ThreeStarsAtFortitude)
            {
                return 3;
            }

            if (fortitudeRemaining >= TwoStarsAtFortitude)
            {
                return 2;
            }

            return 1;
        }
    }
}
