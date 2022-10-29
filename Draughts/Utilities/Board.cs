using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Draughts.Utilities
{
    internal class Board
    {
        private const int Size = 8;

        // Masks for east and west shift are used to prevent bitboard wraparound
        private const ulong MASK_E = 0b11111110_11111110_11111110_11111110_11111110_11111110_11111110_11111110;
        private const ulong MASK_W = 0b01111111_01111111_01111111_01111111_01111111_01111111_01111111_01111111;

        private readonly ulong[] oppositeRanks = new[] 
        {
            0b11111111_00000000_00000000_00000000_00000000_00000000_00000000_00000000UL,
            0b00000000_00000000_00000000_00000000_00000000_00000000_00000000_11111111UL
        };

        public int Moves { get; set; }
        private readonly Stack<Stack<MoveInfo>> history;
        private Stack<MoveInfo> currentMove;
        private ulong currentPiece;

        private readonly ulong[] boardState;
        private ulong kings;

        internal Board()
        {
            boardState = new[]
            {
                0b00000000_00000000_00000000_00000000_00000000_01010101_10101010_01010101UL, //initial black stones
                0b10101010_01010101_10101010_00000000_00000000_00000000_00000000_00000000UL,  //initial white stones
            };
            kings = 0b00000000_00000000_00000000_00000000_00000000_00000000_00000000_00000000;

            Moves = 0;
            history = new Stack<Stack<MoveInfo>>();
            currentMove = new Stack<MoveInfo>();
            currentPiece = ulong.MaxValue;
        }

        internal int GetCurrentPlayer() => Moves % 2;
        internal int GetOpponent() => (Moves + 1) % 2;

        // Methods to shift a players bitboard in one of the 8 possible directions (N,S,E,W,NW,NE,SW,SE)
        private static ulong ShiftN(ulong bb) => bb << Size;
        private static ulong ShiftS(ulong bb) => bb >> Size;
        private static ulong ShiftE(ulong bb) => (bb & MASK_E) >> 1;
        private static ulong ShiftW(ulong bb) => (bb & MASK_W) << 1;
        private static ulong ShiftNW(ulong bb) => ShiftN(ShiftW(bb));
        private static ulong ShiftNE(ulong bb) => ShiftN(ShiftE(bb));
        private static ulong ShiftSW(ulong bb) => ShiftS(ShiftW(bb));
        private static ulong ShiftSE(ulong bb) => ShiftS(ShiftE(bb));

        private readonly Func<ulong, ulong>[] RShifts = new Func<ulong, ulong>[]
        {
            ShiftNE,
            ShiftSE
        };

        private readonly Func<ulong, ulong>[] LShifts = new Func<ulong, ulong>[]
        {
            ShiftNW,
            ShiftSW
        };

        internal void Play(MoveInfo move)
        {
            int self = GetCurrentPlayer();
            int opp = GetOpponent();

            ulong to = move.To.Mask;
            ulong from = move.From.Mask;

            ulong captures = GetCaptures();

            currentMove.Push(move);
            currentPiece = to;

            boardState[self] |= to;
            if ((kings & from) != 0 || (to & oppositeRanks[self]) != 0)
                kings |= to;

            boardState[self] &= ~from;
            kings &= ~from;

            if (captures != 0)
            {
                int dir = (move.To.Index - move.From.Index) / 2;
                ulong mask = ~((dir > 0 ? from : to) << Math.Abs(dir));
                boardState[opp] &= mask;
                kings &= mask;

                if (GetManCaptureMoves(to) != 0)
                    return;

                if (GetKingCaptureMoves(to) != 0)
                    return;
            }

            Moves++;
            history.Push(currentMove);
            currentMove = new Stack<MoveInfo>();
            currentPiece = ulong.MaxValue;
        }

        internal bool CanPlay(MoveInfo move)
        {
            ulong fromMask = move.From.Mask;
            ulong toMask = move.To.Mask;

            if ((fromMask & currentPiece) == 0)
                return false;

            ulong captures = GetCaptures();

            bool hasCaptures = captures != 0;
            bool isKing = (kings & fromMask) != 0;

            if (hasCaptures && (captures & toMask) == 0)
                return false;

            ulong moves = isKing
                ? (hasCaptures ? GetKingCaptureMoves(fromMask) : GetKingMoves(fromMask))
                : (hasCaptures ? GetManCaptureMoves(fromMask) : GetManMoves(fromMask));

            return (moves & toMask) != 0;
        }

        private ulong GetEmptyPlaces()
        {
            return ~(boardState[0] | boardState[1] | kings);
        }

        private ulong GetCaptures()
        {
            ulong empty = GetEmptyPlaces();

            int self = GetCurrentPlayer();
            ulong selfBoard = boardState[self];
            ulong oppBoard = boardState[GetOpponent()];
            ulong king = boardState[GetCurrentPlayer()] & kings;

            ulong captures = (ShiftNE(ShiftNE(king) & oppBoard) & empty) |
                             (ShiftNW(ShiftNW(king) & oppBoard) & empty) |
                             (ShiftSE(ShiftSE(king) & oppBoard) & empty) |
                             (ShiftSW(ShiftSW(king) & oppBoard) & empty);

            var rattack = RShifts[self];
            var lattack = LShifts[self];
            captures |= (rattack(rattack(selfBoard) & oppBoard) & empty) |
                        (lattack(lattack(selfBoard) & oppBoard) & empty);

            return captures;
        }

        private ulong GetManCaptureMoves(ulong mask)
        {
            ulong empty = GetEmptyPlaces();

            int self = GetCurrentPlayer();
            ulong oppBoard = boardState[GetOpponent()];

            var rshift = RShifts[self];
            var lshift = LShifts[self];

            ulong rattacks = (rshift(rshift(mask) & oppBoard) & empty);
            ulong lattacks = (lshift(lshift(mask) & oppBoard) & empty);

            return rattacks | lattacks;
        }

        private ulong GetKingCaptureMoves(ulong mask)
        {
            if (!IsKing(mask))
                return 0;

            ulong empty = GetEmptyPlaces();

            ulong oppBoard = boardState[GetOpponent()];

            return (ShiftNE(ShiftNE(mask) & oppBoard) & empty) |
                   (ShiftNW(ShiftNW(mask) & oppBoard) & empty) |
                   (ShiftSE(ShiftSE(mask) & oppBoard) & empty) |
                   (ShiftSW(ShiftSW(mask) & oppBoard) & empty);
        }

        internal ulong GetMoves(ulong mask)
        {
            var captures = GetCaptures();
            var isKing = (kings & mask) > 0;

            return isKing
                ? captures > 0 ? GetKingCaptureMoves(mask) : GetKingMoves(mask)
                : captures > 0 ? GetManCaptureMoves(mask) : GetManMoves(mask);
        }

        private ulong GetMoves()
        {
            ulong empty = GetEmptyPlaces();

            int self = GetCurrentPlayer();
            ulong selfBoard = boardState[self];
            ulong oppBoard = boardState[GetOpponent()];
            ulong king = boardState[GetCurrentPlayer()] & kings;

            ulong moves = (ShiftNE(king) & empty) |
                          (ShiftNW(king) & empty) |
                          (ShiftSE(king) & empty) |
                          (ShiftSW(king) & empty);

            var rattack = RShifts[self];
            var lattack = LShifts[self];
            moves |= (rattack(selfBoard) & empty) |
                     (lattack(selfBoard) & empty);

            return moves;
        }

        private ulong GetManMoves(ulong mask)
        {
            int self = GetCurrentPlayer();
            ulong empty = GetEmptyPlaces();

            ulong moves = RShifts[self](mask) 
                        | LShifts[self](mask);

            return moves & empty;
        }

        private ulong GetKingMoves(ulong mask)
        {
            ulong empty = GetEmptyPlaces();

            ulong moves = ShiftNE(mask)
                        | ShiftNW(mask)
                        | ShiftSE(mask)
                        | ShiftSW(mask);

            return moves & empty;
        }

        internal CellState GetCellValue(Location location)
        {
            ulong mask = location.Mask;

            if ((boardState[0] & mask) > 0)
                return CellState.Player1;

            if ((boardState[1] & mask) > 0)
                return CellState.Player2;

            return CellState.Empty;
        }

        internal bool IsKing(Location location)
        {
            return IsKing(location.Mask);
        }

        private bool IsKing(ulong mask)
        {
            return (kings & mask) > 0;
        }

        internal bool IsCurrentPlayerPiece(Location location)
        {
            return (boardState[GetCurrentPlayer()] & location.Mask) != 0;
        }
        
        internal bool WinningBoardState()
        {
            ulong selfBoard = boardState[GetCurrentPlayer()];

            if (selfBoard > 0)
                return false;

            ulong moves = GetMoves();
            return moves == 0;
        }
    }
}
