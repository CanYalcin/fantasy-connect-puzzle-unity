using System;

namespace Game.Core
{
    public enum EnergyType : byte { None, Sun, Moon }

    public enum CellKind : byte { Empty, Channel, Rune, Source, Bridge }

    /// <summary>One authored cell of a level, in its starting orientation.</summary>
    [Serializable]
    public struct Cell
    {
        public CellKind Kind;

        /// <summary>Open sides, see <see cref="Hex"/>.</summary>
        public byte Sides;

        /// <summary>Open sides of a bridge's second channel; 0 on every other piece.</summary>
        public byte SecondSides;

        /// <summary>What a source gives or a rune needs.</summary>
        public EnergyType Type;

        public bool Fixed;
    }
}
