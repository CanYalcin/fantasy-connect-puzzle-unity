namespace Game.Core
{
    /// <summary>
    /// The shapes a piece may have, before turning. The fork (11) and the four-way piece (23) were chosen by
    /// measurement: they leave the fewest boards that can be filled in from the border.
    /// </summary>
    public static class PieceShapes
    {
        private static readonly byte[] s_All =
        {
            0b000001, // end
            0b000011, // sharp curve
            0b000101, // wide curve
            0b001001, // straight
            0b010101, // Y
            0b001011, // fork
            0b010111  // four-way
        };

        public static System.ReadOnlySpan<byte> All => s_All;

        public static bool IsAllowed(byte sides)
        {
            foreach (byte shape in s_All)
            {
                for (int turn = 0; turn < Hex.Sides; turn++)
                {
                    if (Hex.Rotate(shape, turn) == sides)
                        return true;
                }
            }
            return false;
        }
    }
}
