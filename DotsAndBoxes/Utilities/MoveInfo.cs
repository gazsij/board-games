using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotsAndBoxes.Utilities
{
    internal class MoveInfo
    {
        public int X { get; set; }
        public int Y { get; set; }
        public CellState Border { get; set; }
    }
}
