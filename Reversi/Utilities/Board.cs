using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Reversi.Utilities
{
    internal class Board
    {
        private const int Height = 8;
        private const int Width = 8;

        public int Moves { get; set; }
        private readonly Stack<ulong> history;

        
        // Masks for east and west shift are used to prevent bitboard wraparound
        private const ulong MASK_E = 0b11111110_11111110_11111110_11111110_11111110_11111110_11111110_11111110;
        private const ulong MASK_W = 0b01111111_01111111_01111111_01111111_01111111_01111111_01111111_01111111;

        private readonly ulong[] boardState;

        internal Board()
        {
            boardState = new[]
            {
                0b00000000_00000000_00000000_00010000_00001000_00000000_00000000_00000000UL, //initial black stones
                0b00000000_00000000_00000000_00001000_00010000_00000000_00000000_00000000UL  //initial white stones
            };

            Moves = 0;
            history = new Stack<ulong>();
        }

        internal int GetCurrentPlayer() => Moves % 2;
        internal int GetOpponent() => (Moves + 1) % 2;

        // Methods to shift a players bitboard in one of the 8 possible directions (N,S,E,W,NW,NE,SW,SE)
        private static ulong ShiftN(ulong bb) => bb << Height;
        private static ulong ShiftS(ulong bb) => bb >> Height;
        private static ulong ShiftE(ulong bb) => (bb & MASK_E) >> 1;
        private static ulong ShiftW(ulong bb) => (bb & MASK_W) << 1;
        private static ulong ShiftNW(ulong bb) => ShiftN(ShiftW(bb));
        private static ulong ShiftNE(ulong bb) => ShiftN(ShiftE(bb));
        private static ulong ShiftSW(ulong bb) => ShiftS(ShiftW(bb));
        private static ulong ShiftSE(ulong bb) => ShiftS(ShiftE(bb));

        private readonly Func<ulong, ulong>[] Shifts = new Func<ulong, ulong>[]
        {
            ShiftN,
            ShiftS,
            ShiftW,
            ShiftE,
            ShiftNW,
            ShiftNE,
            ShiftSW,
            ShiftSE
        };

        private ulong Eval(ulong input, ulong oppBoard, Func<ulong, ulong> shift)
        {
            ulong captured = shift(input) & oppBoard;
            for (int i = 0; i < 5; i++)
                captured |= shift(captured) & oppBoard;

            return captured;
        }

        public ulong GenerateMoves()
        {
            int self = GetCurrentPlayer();
            int opp = GetOpponent();

            ulong selfBoard = boardState[self];
            ulong oppBoard = boardState[opp];

            return GenerateMoves(selfBoard, oppBoard);
        }

        /// <summary>
        /// Shifts a players bitboard in each possible direction and compares to the enemies.
        /// When a capture is possible further shifts and compares with non zero bit arrays occur.
        /// Final check ensures move is an open square.
        /// </summary>
        /// <returns>bitboard where each 1 bit represents a legal move</returns>
        private ulong GenerateMoves(ulong selfBoard, ulong oppBoard)
        {
            ulong moves = 0L;
            ulong open = ~(selfBoard | oppBoard);

            foreach (var shift in Shifts)
            {
                ulong captured = Eval(selfBoard, oppBoard, shift);
                moves |= shift(captured) & open;
            }

            return moves;
        }

        public int CoordsToIndex(int col, int row)
        {
            return (Height * Width - 1) - (Width * row + col);
        }

        private ulong GetMove(int col, int row)
        {
            int pos = CoordsToIndex(col, row);
            return 1UL << pos;
        }

        /// <summary>
        /// Updates the players bitboard using given move and turn. Shifts provided move in each direction
        /// and compares to enemy bitboard.A check on self bitboard ensures existence of capping stone.
        /// Assumes that the move provided is valid.
        /// </summary>
        /// <returns>updated bitboards for both players</returns>
        public void Play(int col, int row)
        {
            ulong move = GetMove(col, row);

            int self = GetCurrentPlayer();
            int opp = GetOpponent();

            ulong selfBoard = boardState[self];
            ulong oppBoard = boardState[opp];

            selfBoard |= move;

            foreach (var shift in Shifts)
            {
                ulong captured = Eval(move, oppBoard, shift);
                if ((shift(captured) & selfBoard) == 0)
                    continue;
                
                selfBoard |= captured;
                oppBoard &= ~captured;
            }

            history.Push(move);
            Moves++;

            boardState[self] = selfBoard;
            boardState[opp] = oppBoard;
        }

        internal void BackTrack()
        {
            var opp = GetOpponent();
            var move = history.Pop();
            boardState[opp] ^= move;
            Moves--;
        }

        internal CellState GetCellValue(int col, int row)
        {
            int pos = CoordsToIndex(col, row);

            if (((boardState[0] >> pos) & 1) > 0)
                return CellState.Player1;
            
            if (((boardState[1] >> pos) & 1) > 0)
                return CellState.Player2;
            
            return CellState.Empty;
        }

        internal bool CanPlay(int col, int row)
        {
            ulong move = GetMove(col, row);
            ulong legalMoves = GenerateMoves();

            return (move & legalMoves) > 0;
        }
        
        /// <summary>
        /// Tests each of the three potential conditions for a game over
        /// </summary>
        public bool WinningBoardState()
        {
            int self = GetCurrentPlayer();
            int opp = GetOpponent();

            ulong selfBoard = boardState[self];
            ulong oppBoard = boardState[opp];

            bool fullBoard = (selfBoard | oppBoard) == ulong.MaxValue;
            if (fullBoard)
                return true;

            bool noChips = selfBoard == 0 || oppBoard == 0;
            if (noChips)
                return true;

            ulong validMoves = GenerateMoves(selfBoard, oppBoard);
            bool noValidMoves = validMoves == 0;
            if (noValidMoves)
                return true;

            return false;
        }

        public int GetScore(int player)
        {
            ulong board = boardState[player];
            return CountStones(board);
        }

        private int CountStones(ulong board)
        {
            board -= ((board >> 1) & 0x5555555555555555UL);
            board = (board & 0x3333333333333333UL) + ((board >> 2) & 0x3333333333333333UL);
            return (int)(unchecked(((board + (board >> 4)) & 0xF0F0F0F0F0F0F0FUL) * 0x101010101010101UL) >> 56);
        }
    }
}
