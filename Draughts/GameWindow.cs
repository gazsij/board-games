using Draughts.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Draughts
{
    public partial class GameWindow : Form
    {
        private const int EmptyBordersSize = 20;
        private const int CellBorderWidth = 4;
        private const int PointWidth = CellBorderWidth * 2;

        private readonly Color boardBackColor;

        private readonly Pen borderPen;
        private readonly Pen chosenPen;

        private readonly SolidBrush player1CellBrush;
        private readonly SolidBrush player2CellBrush;
        private readonly SolidBrush darkSquareBrush;
        private readonly SolidBrush kingBrush;
        private readonly SolidBrush availableMoveBrush;

        private const int BoardSize = 8;

        private Board Board;

        private Location? mouseLocation;
        internal Location? MouseLocation
        {
            get => mouseLocation;
            private set
            {
                if (value == mouseLocation) return;
                mouseLocation = value;
                Console.WriteLine($"Hover: {(value.HasValue ? value.Value.Index : -1)}");
                RedrawBoard();
            }
        }

        private Location? chosenPiece;
        internal Location? ChosenPiece
        {
            get => chosenPiece;
            private set
            {
                if (value == chosenPiece) return;
                chosenPiece = value;
                Console.WriteLine($"Chosen: {(value.HasValue ? value.Value.Index : -1)}");
                RedrawBoard();
            }
        }

        public GameWindow()
        {
            InitializeComponent();

            Board = new Board();

            boardBackColor = Color.LightGray;

            borderPen = new Pen(Color.Black, CellBorderWidth);
            chosenPen = new Pen(Color.PaleGreen, CellBorderWidth);

            player1CellBrush = new SolidBrush(lblPlayer1.ForeColor);
            player2CellBrush = new SolidBrush(lblPlayer2.ForeColor);
            darkSquareBrush = new SolidBrush(Color.SaddleBrown);
            kingBrush = new SolidBrush(Color.Gold);
            availableMoveBrush = new SolidBrush(Color.PaleGreen);

            gameBoard.Paint += GameBoardOnPaint;
            gameBoard.SizeChanged += (sender, args) => RedrawBoard(); //redraw on panel resize
            gameBoard.MouseMove += GameBoardOnMouseMove;
            gameBoard.MouseClick += GameBoardOnMouseClick;

            Restart();
        }

        private void RedrawBoard()
        {
            gameBoard.Invalidate();
        }

        private void GameBoardOnPaint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(boardBackColor);

            

            ulong moves = ChosenPiece.HasValue ? Board.GetMoves(ChosenPiece.Value.Mask) : 0;
            var cellSize = new Size((gameBoard.Width - EmptyBordersSize * 2) / BoardSize, (gameBoard.Height - EmptyBordersSize * 2) / BoardSize);

            for (var x = 0; x < BoardSize; x++)
            {
                for (var y = 0; y < BoardSize; y++)
                {
                    var location = new Location(x, y);
                    DrawCell(g, location, cellSize, moves);
                }
            }
        }

        private void DrawCell(Graphics g, Location location, Size cellSize, ulong moves)
        {
            var cellX = cellSize.Width * location.File + EmptyBordersSize;
            var cellY = cellSize.Height * location.Rank + EmptyBordersSize;

            g.DrawLine(borderPen,
                cellX, cellY,
                cellX + cellSize.Width, cellY);
            g.DrawLine(borderPen,
                cellX, cellY + cellSize.Height,
                cellX + cellSize.Width, cellY + cellSize.Height);
            g.DrawLine(borderPen,
                cellX, cellY,
                cellX, cellY + cellSize.Height);
            g.DrawLine(borderPen,
                cellX + cellSize.Width, cellY,
                cellX + cellSize.Width, cellY + cellSize.Height);

            if (location.Rank % 2 != location.File % 2)
                g.FillRectangle(darkSquareBrush, cellX + 2, cellY + 2, cellSize.Width - 4, cellSize.Height - 4);

            var state = Board.GetCellValue(location);
            if (state == CellState.Empty)
            {
                if ((location.Mask & moves) > 0)
                    g.FillEllipse(availableMoveBrush, cellX + cellSize.Width / 2 - 4, cellY + cellSize.Height / 2 - 4, PointWidth, PointWidth);

                return;
            }

            SolidBrush brush = state == CellState.Player1 ? player1CellBrush : player2CellBrush;
            g.FillEllipse(brush, cellX + 4, cellY + 4, cellSize.Width - 8, cellSize.Height - 8);

            if (ChosenPiece == location)
                g.DrawEllipse(chosenPen, cellX + 4, cellY + 4, cellSize.Width - 8, cellSize.Height - 8);

            if (!Board.IsKing(location))
                return;

            int xOffset = cellX + cellSize.Width / 4 - 2;
            int yOffset = cellY + cellSize.Height / 4 - 2;
            g.FillPolygon(kingBrush, new[]
            {
                new Point(0 + xOffset, 8 + yOffset),
                new Point(9 + xOffset, 29 + yOffset),
                new Point(8 + xOffset, 5 + yOffset),
                new Point(15 + xOffset, 25 + yOffset),
                new Point(20 + xOffset, 0 + yOffset),
                new Point(22 + xOffset, 25 + yOffset),
                new Point(30 + xOffset, 5 + yOffset),
                new Point(29 + xOffset, 29 + yOffset),
                new Point(38 + xOffset, 8 + yOffset),
                new Point(33 + xOffset, 36 + yOffset),
                new Point(5 + xOffset, 36 + yOffset)
            });
        }

        private void Restart()
        {
            Board = new Board();

            lblCurrentMove.Text = "←";

            RedrawBoard();

            //Player1Score = Board.GetScore(0);
            //Player2Score = Board.GetScore(1);
        }

        private void GameBoardOnMouseMove(object sender, MouseEventArgs e)
        {
            var boardX = e.Location.X - EmptyBordersSize;
            var boardY = e.Location.Y - EmptyBordersSize;
            var cellWidth = (gameBoard.Width - EmptyBordersSize * 2) / BoardSize;
            var cellHeight = (gameBoard.Height - EmptyBordersSize * 2) / BoardSize;
            var borderClickWidth = cellWidth / 3;

            //skip borders
            if (boardX + borderClickWidth < 0 || boardX >= cellWidth * BoardSize + borderClickWidth ||
                boardY + borderClickWidth < 0 || boardY >= cellHeight * BoardSize + borderClickWidth)
            {
                MouseLocation = null;
                return;
            }

            var file = boardX / cellWidth;
            if (file == BoardSize)
                file = BoardSize - 1;

            var rank = boardY / cellHeight;
            if (rank == BoardSize)
                rank = BoardSize - 1;

            var location = new Location(file, rank);
            if (ChosenPiece.HasValue && Board.CanPlay(new MoveInfo(ChosenPiece.Value, location)))
            {
                MouseLocation = location;
                return;
            }

            if (!Board.IsCurrentPlayerPiece(location))
            {
                MouseLocation = null;
                return;
            }

            MouseLocation = location;
        }

        private void GameBoardOnMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            if (!MouseLocation.HasValue)
                return;

            if (Board.IsCurrentPlayerPiece(MouseLocation.Value))
            {
                ChosenPiece = MouseLocation;

                return;
            }

            if (!ChosenPiece.HasValue)
                return;

            var move = new MoveInfo(ChosenPiece.Value, MouseLocation.Value);
            if (!Board.CanPlay(move))
                return;

            Board.Play(move);
            ChosenPiece = null;
            MouseLocation = null;

            RedrawBoard();

            if (GameIsOver())
                return;

            bool p1 = Board.GetOpponent() == 0;
            lblCurrentMove.Text = !p1 ? "←" : "→";
        }

        private bool GameIsOver()
        {
            if (!Board.WinningBoardState())
                return false;
            
            MessageBox.Show(
                $"Player{Board.GetOpponent() + 1} wins!",
                "Game over", 
                MessageBoxButtons.OK, 
                MessageBoxIcon.Information
            );

            Restart();

            return true;
        }
    }
}
