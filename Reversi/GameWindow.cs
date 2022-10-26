using Reversi.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Reversi
{
    public partial class GameWindow : Form
    {
        private const int EmptyBordersSize = 20;
        private const int CellBorderWidth = 4;
        private const int PointWidth = CellBorderWidth * 2;

        private readonly Color boardBackColor;

        private readonly Pen borderPen;

        private readonly SolidBrush player1CellBrush;
        private readonly SolidBrush player2CellBrush;
        private readonly SolidBrush previewColumnBrush;

        private const int Columns = 8;
        private const int Rows = 8;

        private Board Board;

        private int mouseColumn;
        internal int MouseColumn
        {
            get => mouseColumn;
            set
            {
                if (value == mouseColumn) return;
                mouseColumn = value;
                RedrawBoard();
            }
        }

        private int mouseRow;
        internal int MouseRow
        {
            get => mouseRow;
            private set
            {
                if (value == mouseRow) return;
                mouseRow = value;
                RedrawBoard();
            }
        }

        private int player1Score;
        internal int Player1Score
        {
            get => player1Score;
            set
            {
                if (value == player1Score) return;
                player1Score = value;
                lblPlayer1Score.Text = player1Score.ToString();
            }
        }

        private int player2Score;
        internal int Player2Score
        {
            get => player2Score;
            set
            {
                if (value == player2Score) return;
                player2Score = value;
                lblPlayer2Score.Text = player2Score.ToString();
            }
        }

        public GameWindow()
        {
            InitializeComponent();

            Board = new Board();

            boardBackColor = Color.Green;

            borderPen = new Pen(Color.Black, CellBorderWidth);

            player1CellBrush = new SolidBrush(lblPlayer1.ForeColor);
            player2CellBrush = new SolidBrush(lblPlayer2.ForeColor);
            previewColumnBrush = new SolidBrush(Color.PaleGreen);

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
            
            var cellSize = new Size((gameBoard.Width - EmptyBordersSize * 2) / Columns, (gameBoard.Height - EmptyBordersSize * 2) / Rows);

            for (var x = 0; x < Columns; x++)
            {
                for (var y = 0; y < Rows; y++)
                {
                    var cellValue = Board.GetCellValue(x, y);
                    DrawCell(g, x, y, cellSize, cellValue);
                }
            }
        }

        private void DrawCell(Graphics g, int x, int y, Size cellSize, CellState state)
        {
            var cellX = cellSize.Width * x + EmptyBordersSize;
            var cellY = cellSize.Height * y + EmptyBordersSize;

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

            if (Board.CanPlay(x, y))
                g.FillEllipse(previewColumnBrush, cellX + 4, cellY + 4, PointWidth, PointWidth);

            if (MouseColumn == x  && MouseRow == y)
                g.FillRectangle(previewColumnBrush, cellX + 4, cellY + 4, cellSize.Width - 8, cellSize.Height - 8);

            if (state == CellState.Empty)
                return;

            SolidBrush brush = state == CellState.Player1 ? player1CellBrush : player2CellBrush;
            g.FillEllipse(brush, cellX + 4, cellY + 4, cellSize.Width - 8, cellSize.Height - 8);
        }

        private void Restart()
        {
            Board = new Board();

            lblCurrentMove.Text = "←";

            RedrawBoard();

            Player1Score = Board.GetScore(0);
            Player2Score = Board.GetScore(1);
        }

        private void GameBoardOnMouseMove(object sender, MouseEventArgs e)
        {

            var boardX = e.Location.X - EmptyBordersSize;
            var boardY = e.Location.Y - EmptyBordersSize;
            var cellWidth = (gameBoard.Width - EmptyBordersSize * 2) / Columns;
            var cellHeight = (gameBoard.Height - EmptyBordersSize * 2) / Rows;
            var borderClickWidth = cellWidth / 3;

            //skip borders
            if (boardX + borderClickWidth < 0 || boardX >= cellWidth * Columns + borderClickWidth ||
                boardY + borderClickWidth < 0 || boardY >= cellHeight * Rows + borderClickWidth)
            {
                MouseColumn = -1;
                MouseRow = -1;
                return;
            }

            var column = boardX / cellWidth;
            if (column == Columns)
                column = Columns - 1;

            var row = boardY / cellHeight;
            if (row == Rows)
                row = Rows - 1;

            if (!Board.CanPlay(column, row))
            {
                MouseColumn = -1;
                return;
            }
            
            MouseColumn = column;
            MouseRow = row;
        }

        private void GameBoardOnMouseClick(object sender, MouseEventArgs e)
        {

            if (e.Button != MouseButtons.Left)
                return;

            if (MouseColumn == -1)
                return;
            
            if (!Board.CanPlay(MouseColumn, MouseRow))
                return;

            Board.Play(MouseColumn, MouseRow);

            Player1Score = Board.GetScore(0);
            Player2Score = Board.GetScore(1);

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
                Player1Score != Player2Score ? 
                Player1Score > Player2Score ? 
                "Player1 wins!" : 
                "Player2 wins!" : 
                "Tie!",
                "Game over", 
                MessageBoxButtons.OK, 
                MessageBoxIcon.Information
            );

            Restart();

            return true;
        }
    }
}
