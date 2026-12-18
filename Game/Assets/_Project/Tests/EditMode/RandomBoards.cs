using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Tests
{
    /// <summary>Small random boards grown as trees, so every one has a solution until pieces are fixed wrongly.</summary>
    internal static class RandomBoards
    {
        public static Board Create(int seed, int columns, int rows, int sources, bool bridges, int fixedPieces, int emptyCells = 0, EnergyType second = EnergyType.Moon)
        {
            var random = new Random(seed);
            var cells = new Cell[columns * rows];
            var owner = new EnergyType[cells.Length];
            var blocked = new bool[cells.Length];
            for (int i = 0; i < emptyCells; i++)
                blocked[random.Next(cells.Length)] = true;
            for (int i = 0; i < sources; i++)
            {
                int cell = random.Next(cells.Length);
                while (owner[cell] != EnergyType.None || blocked[cell])
                    cell = random.Next(cells.Length);
                owner[cell] = i % 2 == 0 ? EnergyType.Sun : second;
                cells[cell] = new Cell { Kind = CellKind.Source, Type = owner[cell] };
            }
            var moves = new List<(int From, int Side, int Over, int To)>();
            while (true)
            {
                FindMoves(cells, owner, blocked, columns, rows, bridges, moves);
                if (moves.Count == 0)
                    break;
                (int from, int side, int over, int to) = moves[random.Next(moves.Count)];
                cells[from].Sides |= (byte)(1 << side);
                if (over >= 0)
                {
                    cells[over].Kind = CellKind.Bridge;
                    cells[over].SecondSides = (byte)(1 << side | 1 << Hex.Opposite(side));
                }
                owner[to] = owner[from];
                cells[to].Kind = CellKind.Channel;
                cells[to].Sides = (byte)(1 << Hex.Opposite(side));
            }
            for (int cell = 0; cell < cells.Length; cell++)
            {
                bool isEnd = (cells[cell].Sides & (cells[cell].Sides - 1)) == 0;
                if (cells[cell].Kind == CellKind.Source && cells[cell].Sides == 0)
                    return null; // walled in
                if (cells[cell].Kind == CellKind.Channel && isEnd)
                {
                    cells[cell].Kind = CellKind.Rune;
                    cells[cell].Type = owner[cell];
                }
                int turns = random.Next(Hex.Sides);
                cells[cell].Sides = Hex.Rotate(cells[cell].Sides, turns);
                cells[cell].SecondSides = Hex.Rotate(cells[cell].SecondSides, turns);
            }
            for (int i = 0; i < fixedPieces; i++)
                cells[random.Next(cells.Length)].Fixed = true;
            return new Board(columns, rows, cells);
        }

        private static void FindMoves(Cell[] cells, EnergyType[] owner, bool[] blocked, int columns, int rows, bool bridges, List<(int, int, int, int)> moves)
        {
            moves.Clear();
            for (int from = 0; from < cells.Length; from++)
            {
                if (owner[from] == EnergyType.None || cells[from].Kind == CellKind.Bridge)
                    continue;
                for (int side = 0; side < Hex.Sides; side++)
                {
                    int next = Hex.Neighbour(from, side, columns, rows);
                    byte grown = (byte)(cells[from].Sides | 1 << side);
                    if (next < 0 || grown == cells[from].Sides || !PieceShapes.IsAllowed(grown))
                        continue;
                    if (blocked[next])
                        continue;
                    if (owner[next] == EnergyType.None)
                    {
                        moves.Add((from, side, -1, next));
                        continue;
                    }
                    int beyond = Hex.Neighbour(next, side, columns, rows);
                    bool isStraight = cells[next].Kind == CellKind.Channel && (cells[next].Sides == 9 || cells[next].Sides == 18 || cells[next].Sides == 36);
                    if (bridges && isStraight && (cells[next].Sides >> side & 1) == 0 && beyond >= 0 && owner[beyond] == EnergyType.None && !blocked[beyond])
                        moves.Add((from, side, next, beyond));
                }
            }
        }
    }
}
