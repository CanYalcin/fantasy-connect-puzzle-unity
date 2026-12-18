using System.Collections.Generic;
using Game.Core;

namespace Game.Tests
{
    /// <summary>
    /// The nine boards of the first playtest with the results of the script that made them. That script shares
    /// no code with the solver, so equal numbers check both. Only the what-if steps come from the solver itself.
    /// </summary>
    internal static class PlaytestBoards
    {
        public sealed class Entry
        {
            public string Name;
            public int Columns;
            public int Rows;
            public int Source;
            public int NetworkSteps;
            public int WhatIfSteps;
            public long NearMisses;
            public byte[] Sides;

            public Board CreateBoard()
            {
                var cells = new Cell[Sides.Length];
                for (int i = 0; i < cells.Length; i++)
                {
                    bool isEnd = (Sides[i] & (Sides[i] - 1)) == 0;
                    if (Sides[i] == 0)
                        continue;
                    cells[i] = i == Source ? Boards.Sun(Sides[i]) : isEnd ? Boards.SunRune(Sides[i]) : Boards.Pipe(Sides[i]);
                }
                return new Board(Columns, Rows, cells);
            }
        }

        public static readonly IReadOnlyList<Entry> All = new[]
        {
            new Entry
            {
                Name = "Level 1", Columns = 5, Rows = 7, Source = 20,
                NetworkSteps = 3, WhatIfSteps = 0, NearMisses = 474,
                Sides = new byte[]
                {
                    2, 2, 2, 40, 32, 33, 1,
                    10, 58, 9, 44, 20, 53, 16,
                    1, 17, 5, 8, 23, 25, 48,
                    3, 11, 37, 42, 9, 24, 48,
                    1, 12, 8, 4, 24, 16, 8
                }
            },
            new Entry
            {
                Name = "Level 2", Columns = 5, Rows = 7, Source = 5,
                NetworkSteps = 0, WhatIfSteps = 1, NearMisses = 190,
                Sides = new byte[]
                {
                    4, 32, 33, 8, 33, 6, 16,
                    18, 18, 11, 10, 21, 53, 16,
                    4, 58, 29, 12, 11, 12, 5,
                    36, 36, 2, 43, 5, 34, 32,
                    8, 4, 1, 20, 20, 8, 4
                }
            },
            new Entry
            {
                Name = "Level 3", Columns = 5, Rows = 7, Source = 5,
                NetworkSteps = 0, WhatIfSteps = 1, NearMisses = 380,
                Sides = new byte[]
                {
                    1, 48, 1, 16, 32, 5, 3,
                    25, 46, 44, 22, 17, 37, 32,
                    8, 36, 2, 3, 40, 4, 50,
                    24, 24, 34, 40, 22, 46, 8,
                    4, 40, 12, 40, 2, 24, 16
                }
            },
            new Entry
            {
                Name = "Level 4", Columns = 6, Rows = 8, Source = 15,
                NetworkSteps = 2, WhatIfSteps = 0, NearMisses = 483,
                Sides = new byte[]
                {
                    1, 40, 2, 3, 1, 33, 6, 16,
                    10, 25, 22, 3, 40, 5, 29, 48,
                    4, 3, 44, 10, 9, 18, 10, 11,
                    36, 22, 10, 37, 25, 37, 23, 16,
                    2, 2, 22, 8, 2, 22, 4, 17,
                    1, 10, 4, 2, 17, 16, 24, 8
                }
            },
            new Entry
            {
                Name = "Level 5", Columns = 6, Rows = 8, Source = 26,
                NetworkSteps = 0, WhatIfSteps = 1, NearMisses = 336,
                Sides = new byte[]
                {
                    8, 33, 1, 24, 12, 8, 33, 1,
                    34, 2, 23, 3, 12, 34, 24, 1,
                    4, 58, 43, 44, 44, 12, 24, 36,
                    34, 5, 18, 8, 10, 23, 42, 32,
                    32, 40, 18, 9, 17, 33, 8, 22,
                    48, 2, 33, 12, 3, 1, 3, 32
                }
            },
            new Entry
            {
                Name = "Level 6", Columns = 7, Rows = 9, Source = 31,
                NetworkSteps = 1, WhatIfSteps = 1, NearMisses = 992,
                Sides = new byte[]
                {
                    1, 34, 34, 34, 1, 1, 48, 1, 1,
                    48, 12, 16, 21, 58, 22, 43, 11, 32,
                    8, 11, 44, 17, 50, 1, 3, 32, 32,
                    2, 4, 48, 36, 46, 58, 22, 44, 3,
                    12, 48, 16, 22, 34, 10, 8, 8, 37,
                    37, 1, 43, 8, 25, 22, 32, 34, 8,
                    2, 20, 20, 20, 16, 8, 8, 1, 48
                }
            },
            new Entry
            {
                Name = "Level 7", Columns = 7, Rows = 7, Source = 24,
                NetworkSteps = 0, WhatIfSteps = 0, NearMisses = 177,
                Sides = new byte[]
                {
                    0, 0, 4, 50, 36, 33, 0,
                    0, 34, 44, 40, 8, 6, 0,
                    0, 12, 8, 3, 48, 16, 40,
                    12, 16, 48, 21, 48, 11, 1,
                    0, 9, 10, 24, 12, 10, 44,
                    0, 22, 25, 32, 32, 36, 0,
                    0, 0, 4, 20, 12, 12, 0
                }
            },
            new Entry
            {
                Name = "Level 8", Columns = 7, Rows = 7, Source = 24,
                NetworkSteps = 1, WhatIfSteps = 0, NearMisses = 302,
                Sides = new byte[]
                {
                    0, 0, 4, 2, 48, 33, 0,
                    0, 32, 44, 40, 50, 8, 0,
                    0, 4, 25, 20, 42, 11, 8,
                    4, 40, 37, 18, 50, 20, 32,
                    0, 2, 50, 21, 40, 37, 32,
                    0, 32, 22, 5, 25, 32, 0,
                    0, 0, 24, 6, 1, 16, 0
                }
            },
            new Entry
            {
                Name = "Level 9", Columns = 7, Rows = 7, Source = 24,
                NetworkSteps = 0, WhatIfSteps = 2, NearMisses = 1173,
                Sides = new byte[]
                {
                    0, 0, 32, 33, 1, 48, 0,
                    0, 3, 53, 8, 24, 40, 0,
                    0, 17, 40, 44, 1, 10, 48,
                    3, 48, 4, 21, 50, 46, 16,
                    0, 2, 16, 25, 8, 1, 48,
                    0, 6, 23, 17, 6, 16, 0,
                    0, 0, 2, 12, 5, 48, 0
                }
            }
        };
    }
}
