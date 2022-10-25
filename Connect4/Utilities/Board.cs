using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Connect4.Utilities
{
    internal class Board
    {
        public int Moves { get; set; }
        public int Width { get; }
        public int Height { get; }

        private readonly long[] boardState;
        private readonly int[] colHeights;
        private readonly Stack<int> history;
        private readonly int[] bitShifts;
        private readonly int[] baseSearchOrder;

        internal Board(int width, int height)
        {
            Width = width;
            Height = height;
            Moves = 0;

            boardState = new[] { 0L, 0L };
            colHeights = Enumerable.Range(0, Width).Select(c => c * (Height + 1)).ToArray();
            history = new Stack<int>();

            bitShifts = new[] {
                1,          // | vertical
                Height,     // \ diagonal
                Height + 1, // - horizontal
                Height + 2  // / diagonal
            };

            baseSearchOrder = Enumerable.Range(0, Width)
                .OrderBy(x => Math.Abs(Width / 2 - x))
                .ToArray();
        }

        internal int GetCurrentPlayer()
        {
            return Moves % 2;
        }

        internal int GetOpponent()
        {
            return (Moves + 1) % 2;
        }

        internal int[] GetSearchOrder()
        {
            return baseSearchOrder
                .Where(s => CanPlay(s))
                .OrderByDescending(s => ColSort(s))
                .ToArray();
        }

        internal long GetMask()
        {
            return boardState[0] | boardState[1];
        }

        internal long GetKey() {
            return GetMask() + boardState[GetCurrentPlayer()];
        }

        internal bool CanPlay(int col)
        {
            return (GetMask() & 1L << (Height + 1) * col + (Height - 1)) == 0;
        }

        internal int Play(int col)
        {
            var player = GetCurrentPlayer();
            var move = 1L << colHeights[col];
            colHeights[col] += 1;
            boardState[player] |= move;
            history.Push(col);
            Moves += 1;

            return Height - (colHeights[col] - (col * Width));
        }

        internal void BackTrack()
        {
            var opp = GetOpponent();
            var col = history.Pop();
            colHeights[col]--;
            var move = 1 << (colHeights[col]);
            boardState[opp] ^= move;
            Moves--;
        }

        internal bool WinningBoardState()
        {
            var opp = GetOpponent();
            foreach (var shift in bitShifts)
            {
                var test = boardState[opp] & boardState[opp] >> shift;
                if ((test & (test >> 2 * shift)) != 0)
                    return true;
            }
            return false;
        }

        internal int GetScore()
        {
            return -(Width * Height + 1 - Moves); // 2
        }

        internal int ColSort(int col)
        {
            var player = GetCurrentPlayer();
            var move = 1L << colHeights[col];
            var count = 0;
            var state = boardState[player] | move;

            foreach (var shift in bitShifts)
            {
                var test = state & (state >> shift) & (state >> 2 * shift);
                if (test != 0)
                    count += Convert.ToString(test, 2).Count(c => c == '1');
            }

            return count;
        }

        internal CellState GetCellValue(int x, int y)
        {
            int col = x;
            int row = (Height - 1) - y;

            long pos = 1L << (Height + 1) * col + row;
            
            if ((boardState[0] & pos) == pos)
                return CellState.Player1;

            if ((boardState[1] & pos) == pos)
                return CellState.Player2;

            return CellState.Empty;
        }

        internal int PlayableRow(int col)
        {
            return (Height - 1) - (colHeights[col] - (col * Width));
        }
    }
}
