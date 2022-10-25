using Connect4.Utilities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Connect4
{
    public partial class GameWindow : Form
    {
        private const int EmptyBordersSize = 20;
        private const int CellBorderWidth = 4;

        private readonly Color boardBackColor;

        private readonly Pen borderPen;
        private readonly Pen lastMoveBorderPen;

        private readonly SolidBrush player1CellBrush;
        private readonly SolidBrush player2CellBrush;
        private readonly SolidBrush previewColumnBrush;

        private const int Columns = 7;
        private const int Rows = 6;

        private Board Board;
        private MoveInfo lastMove;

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

        public GameWindow()
        {
            InitializeComponent();

            Board = new Board(Columns, Rows);

            boardBackColor = Color.White;

            lastMoveBorderPen = new Pen(Color.Black, CellBorderWidth);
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

            if (lastMove == null)
                return;

            g.DrawEllipse(
                lastMoveBorderPen, 
                cellSize.Width * lastMove.Col + EmptyBordersSize + 4, 
                cellSize.Height * lastMove.Row + EmptyBordersSize + 4, 
                cellSize.Width - 8, 
                cellSize.Height - 8
            );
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

            if (MouseColumn == x)
                g.FillRectangle(previewColumnBrush, cellX + 4, cellY + 4, cellSize.Width - 8, cellSize.Height - 8);

            if (state == CellState.Empty)
                return;

            SolidBrush brush = state == CellState.Player1 ? player1CellBrush : player2CellBrush;
            g.FillEllipse(brush, cellX + 4, cellY + 4, cellSize.Width - 8, cellSize.Height - 8);
        }

        private void Restart()
        {
            Board = new Board(Columns, Rows);

            lblCurrentMove.Text = "←";
            lastMove = null;

            RedrawBoard();
        }

        private void GameBoardOnMouseMove(object sender, MouseEventArgs e)
        {

            var boardX = e.Location.X - EmptyBordersSize;
            var boardY = e.Location.Y - EmptyBordersSize;
            var columnWidth = (gameBoard.Width - EmptyBordersSize * 2) / Columns;
            var columnHeight = (gameBoard.Height - EmptyBordersSize * 2);
            var borderClickWidth = columnWidth / 3;

            //skip borders
            if (boardX + borderClickWidth < 0 || boardX >= columnWidth * Columns + borderClickWidth ||
                boardY + borderClickWidth < 0 || boardY >= columnHeight + borderClickWidth)
            {
                MouseColumn = -1;
                return;
            }

            var column = boardX / columnWidth;
            if (column == Columns) column = Columns - 1;

            if (!Board.CanPlay(column))
            {
                MouseColumn = -1;
                return;
            }

            MouseColumn = column;
        }

        private void GameBoardOnMouseClick(object sender, MouseEventArgs e)
        {

            if (e.Button != MouseButtons.Left)
                return;

            if (MouseColumn == -1)
                return;

            if (!Board.CanPlay(MouseColumn))
                return;

            int rowPlayed = Board.Play(MouseColumn);
            lastMove = new MoveInfo { Row = rowPlayed, Col = MouseColumn };

            bool p1 = Board.GetOpponent() == 0;

            RedrawBoard();

            if (GameIsOver())
                return;

            lblCurrentMove.Text = !p1 ? "←" : "→";
        }

        private bool GameIsOver()
        {
            if (!Board.WinningBoardState())
                return false;

            MessageBox.Show(
                Board.GetOpponent() == 0 ? "Player1 wins!" : "Player2 wins!",
                "Game over", 
                MessageBoxButtons.OK, 
                MessageBoxIcon.Information
            );

            Restart();

            return true;
        }
    }
}
