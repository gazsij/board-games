using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotsAndBoxes.Utilities
{
    [Flags]
    internal enum CellState
    {
        Empty = 0,
        Top = 1,
        Left = 2,
        Bottom = 4,
        Right = 8,
        All = Top | Left | Bottom | Right,
        OwnedByPlayer1 = 16, //AllFilled & !OwnedByPlayer1 = OwnedByPlayer2
    }
}
