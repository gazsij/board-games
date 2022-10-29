using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Draughts.Utilities
{
    internal struct Location
    {
        public int Rank { get; }
        public int File { get; }

        public Location(int f, int r)
        {
            this.File = f;
            this.Rank = r;
        }
        
        public Location(int index) : this (7 - (index >> 3), index % 8) { }
        
        public int Index => ((7 - Rank) << 3) + (File);

        public ulong Mask => 1UL << Index;

        public override bool Equals(object obj)
        {
            return obj is Location l && this == l;
        }

        public override int GetHashCode()
        {
            return Rank.GetHashCode() ^ File.GetHashCode();
        }

        public static bool operator ==(Location x, Location y)
        {
            return x.Index == y.Index;
        }

        public static bool operator !=(Location x, Location y)
        {
            return !(x == y);
        }
    }

    internal class MoveInfo
    {
        public Location From { get; }

        public Location To { get; }

        public MoveInfo(Location from, Location to)
        {
            From = from;
            To = to;
        }
    }
}
