using System;
using Game.Core;
using Game.Runtime.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor
{
    /// <summary>Draws a board in the editor and reports clicks on its cells.</summary>
    public sealed class LevelBoardField : VisualElement
    {
        private readonly Palette m_Palette;
        private Board m_Board;
        private Board m_Grid;
        private EnergyFlow m_Flow;

        public LevelBoardField(Palette palette)
        {
            m_Palette = palette;
            style.backgroundColor = palette.Background;
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(OnPointerDown);
        }

        /// <summary>The cell and the mouse button, 0 for left and 1 for right.</summary>
        public event Action<int, int> CellClicked;

        /// <summary>Shows the board as its pieces lie now; null clears the field.</summary>
        public void Show(Board board)
        {
            m_Board = board;
            m_Flow = board == null ? null : new EnergyFlow(board);
            m_Flow?.Recompute();
            m_Grid = null;
            if (board != null)
            {
                // A full board of the same size, so that empty cells keep their place and can be clicked.
                var cells = new Cell[board.Count];
                Array.Fill(cells, new Cell { Kind = CellKind.Channel, Sides = 1 });
                m_Grid = new Board(board.Columns, board.Rows, cells);
            }
            MarkDirtyRepaint();
        }

        private HexLayout Layout() => new HexLayout(m_Grid, contentRect.width - 16, contentRect.height - 16);

        private void OnPointerDown(PointerDownEvent pointer)
        {
            if (m_Board == null)
                return;
            int cell = Layout().CellAt(pointer.localPosition.x - contentRect.center.x, contentRect.center.y - pointer.localPosition.y);
            if (cell >= 0)
                CellClicked?.Invoke(cell, pointer.button);
        }

        private void Draw(MeshGenerationContext context)
        {
            if (m_Board == null || contentRect.width < 32 || contentRect.height < 32)
                return;
            Painter2D painter = context.painter2D;
            HexLayout layout = Layout();
            for (int cell = 0; cell < m_Board.Count; cell++)
                DrawTile(painter, layout, cell);
            for (int cell = 0; cell < m_Board.Count; cell++)
            {
                if (m_Board[cell].Kind != CellKind.Empty)
                    DrawPiece(painter, layout, cell);
            }
        }

        private Vector2 Centre(HexLayout layout, int cell)
        {
            (float x, float y) = layout.CentreOf(cell);
            return contentRect.center + new Vector2(x, -y);
        }

        private void DrawTile(Painter2D painter, HexLayout layout, int cell)
        {
            bool isEmpty = m_Board[cell].Kind == CellKind.Empty;
            Vector2 centre = Centre(layout, cell);
            painter.BeginPath();
            for (int corner = 0; corner < Hex.Sides; corner++)
            {
                float angle = corner * Mathf.PI / 3;
                Vector2 point = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (layout.Side * 0.96f);
                if (corner == 0)
                    painter.MoveTo(point);
                else
                    painter.LineTo(point);
            }
            painter.ClosePath();
            Color tile = m_Flow.TypeOf(cell, 0) != EnergyType.None ? m_Palette.PoweredTile : m_Palette.Tile;
            tile.a = isEmpty ? 0.15f : 1;
            painter.fillColor = tile;
            painter.Fill();
            if (!m_Board[cell].Fixed || isEmpty)
                return;
            painter.strokeColor = Color.white;
            painter.lineWidth = layout.Side * 0.08f;
            painter.Stroke();
        }

        private void DrawPiece(Painter2D painter, HexLayout layout, int cell)
        {
            Vector2 centre = Centre(layout, cell);
            byte sides = m_Board.SidesOf(cell, 0);
            Color colour = m_Flow.TypeOf(cell, 0) != EnergyType.None ? m_Palette.PoweredLine : m_Palette.DimLine;
            painter.strokeColor = colour;
            painter.lineWidth = layout.Side * 0.18f;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            int openSides = OpenSides(sides);
            bool isFirst = true;
            Vector2 first = default;
            Vector2 last = default;
            for (int side = 0; side < Hex.Sides; side++)
            {
                if ((sides >> side & 1) == 0)
                    continue;
                float angle = side * Mathf.PI / 3 - Mathf.PI / 2;
                last = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (layout.Side * 0.866f);
                first = isFirst ? last : first;
                isFirst = false;
                if (openSides == 2)
                    continue;
                painter.MoveTo(last);
                painter.LineTo(centre);
            }
            if (openSides == 2)
            {
                painter.MoveTo(first);
                painter.QuadraticCurveTo(centre, last);
            }
            painter.Stroke();
            if (m_Board[cell].Kind == CellKind.Channel)
                return;
            bool isSource = m_Board[cell].Kind == CellKind.Source;
            painter.fillColor = colour;
            painter.BeginPath();
            painter.Arc(centre, layout.Side * (isSource ? 0.48f : 0.36f), 0, 360);
            painter.Fill();
            painter.fillColor = isSource ? m_Palette.PoweredMark : m_Palette.Tile;
            painter.BeginPath();
            painter.Arc(centre, layout.Side * (isSource ? 0.26f : 0.12f), 0, 360);
            painter.Fill();
        }

        private static int OpenSides(byte sides)
        {
            int count = 0;
            for (int side = 0; side < Hex.Sides; side++)
                count += sides >> side & 1;
            return count;
        }
    }
}
