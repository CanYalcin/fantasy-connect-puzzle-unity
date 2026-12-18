using Game.Core;

namespace Game.Tests
{
    /// <summary>Small boards for the rule tests. In a column, 8 opens down, 1 opens up and 9 both.</summary>
    internal static class Boards
    {
        public static Board Column(params Cell[] cells) => new Board(1, cells.Length, cells);

        public static Cell Sun(byte sides) => new Cell { Kind = CellKind.Source, Sides = sides, Type = EnergyType.Sun };
        public static Cell Moon(byte sides) => new Cell { Kind = CellKind.Source, Sides = sides, Type = EnergyType.Moon };
        public static Cell SunRune(byte sides) => new Cell { Kind = CellKind.Rune, Sides = sides, Type = EnergyType.Sun };
        public static Cell MoonRune(byte sides) => new Cell { Kind = CellKind.Rune, Sides = sides, Type = EnergyType.Moon };
        public static Cell Pipe(byte sides) => new Cell { Kind = CellKind.Channel, Sides = sides };
        public static Cell Bridge(byte first, byte second) => new Cell { Kind = CellKind.Bridge, Sides = first, SecondSides = second };

        public static EnergyFlow Flow(Board board)
        {
            var flow = new EnergyFlow(board);
            flow.Recompute();
            return flow;
        }

        public static bool Solved(Board board, WinRule rule) => Rules.IsSolved(board, Flow(board), rule);
    }
}
