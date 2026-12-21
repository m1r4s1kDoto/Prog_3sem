using System;
using System.Collections.Generic;

namespace Wargame40000.Models
{
    //Тип клетки
    public enum CellType
    {
        /// <summary>Обычная проходимая клетка без бонусов.</summary>
        Normal,

        /// <summary>Укрытие: снижает входящий урон по стоящему на ней юниту.</summary>
        Cover,

        /// <summary>Стена: непроходима и блокирует линию видимости при стрельбе.</summary>
        Wall
    }

    /// <summary>
    /// Координаты клетки на прямоугольном поле (класс вместо структуры по требованиям проекта).
    /// </summary>
    public sealed class Position
    {
        /// <summary>Индекс строки сверху вниз (0..Rows-1).</summary>
        public int Row { get; }

        /// <summary>Индекс столбца слева направо (0..Cols-1).</summary>
        public int Col { get; }

        /// <summary>Создаёт объект позиции с заданными строкой и столбцом.</summary>
        public Position(int row, int col)
        {
            Row = row;
            Col = col;
        }

        /// <summary>Вычисляет чебышёвское расстояние (максимум по осям, с учётом диагоналей).</summary>
        public int ChebyshevDistanceTo(Position other) =>
            Math.Max(Math.Abs(Row - other.Row), Math.Abs(Col - other.Col));

        /// <summary>Проверяет, лежит ли целевая клетка на одной горизонтали или вертикали.</summary>
        public bool IsOrthogonalTo(Position other) =>
            Row == other.Row || Col == other.Col;

        /// <summary>Проверяет, лежит ли целевая клетка на строгой диагонали.</summary>
        public bool IsDiagonalTo(Position other) =>
            Math.Abs(Row - other.Row) == Math.Abs(Col - other.Col) && !IsSame(other);

        /// <summary>
        /// Возвращает список клеток на прямой линии между текущей позицией и целью
        /// по алгоритму Брезенхэма (используется для проверки стен).
        /// </summary>
        public List<Position> GetLineTo(Position target)
        {
            var result = new List<Position>();
            int x0 = Col, y0 = Row;
            int x1 = target.Col, y1 = target.Row;

            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                result.Add(new Position(y0, x0));
                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }

            return result;
        }

        /// <summary>Безопасно сравнивает две позиции по координатам.</summary>
        public bool IsSame(Position? other) =>
            other != null && Row == other.Row && Col == other.Col;

        /// <summary>Возвращает человекочитаемые координаты в формате (строка, столбец) с 1.</summary>
        public override string ToString() => $"({Row + 1}, {Col + 1})";
    }

    /// <summary>
    /// Клетка игрового поля, объединяющая координаты и тип поверхности.
    /// </summary>
    public sealed class GridCell
    {
        /// <summary>Координаты клетки на поле.</summary>
        public Position Pos { get; }

        /// <summary>Текущий тип клетки.</summary>
        public CellType Type { get; set; }

        /// <summary>Инициализирует клетку указанной позиции и типа.</summary>
        public GridCell(int row, int col, CellType type = CellType.Normal)
        {
            Pos = new Position(row, col);
            Type = type;
        }

        /// <summary>Признак того, что по клетке можно перемещаться.</summary>
        public bool IsWalkable => Type != CellType.Wall;

        /// <summary>Признак того, что клетка перекрывает линию выстрела.</summary>
        public bool BlocksLineOfSight => Type == CellType.Wall;
    }
}