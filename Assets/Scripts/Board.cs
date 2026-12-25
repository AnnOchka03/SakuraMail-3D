using System;

namespace SakuraMail
{
    // Карта неизменна. Кэш и таблица смежности относятся к одному экземпляру.
    public sealed class Board
    {
        public readonly int Width, Height, Obstacles;
        readonly bool[] blocked;
        public int Count => blocked.Length;
        public int Cell(int x, int y) => y * Width + x;
        public bool Open(int id) => id >= 0 && id < Count && !blocked[id];

        public Board(int width, int height, bool[] mask)
        {
            if (width < 1 || height < 1 || mask.Length != checked(width * height))
                throw new ArgumentException("Неправильные размеры поля");
            Width = width;
            Height = height;
            blocked = (bool[])mask.Clone();
            foreach (bool wall in blocked) if (wall) Obstacles++;
        }

        public static Board Garden()
        {
            string[] rows = {
                "...#....#....",
                ".#...##.#.##.",
                ".###..#......",
                "....#...###..",
                ".##...#...#.#",
                "...##.###...#",
                ".#....#...#..",
                "...#....#...."
            };
            var mask = new bool[rows.Length * rows[0].Length];
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                mask[y * rows[0].Length + x] = rows[y][x] == '#';
            return new Board(rows[0].Length, rows.Length, mask);
        }

        // Граница строки не соединяет правый край с левым краем следующей.
        public int Neighbor(int id, int side)
        {
            int next;
            switch (side)
            {
                case 0: next = id % Width == Width - 1 ? -1 : id + 1; break;
                case 1: next = id + Width; break;
                case 2: next = id % Width == 0 ? -1 : id - 1; break;
                default: next = id - Width; break;
            }
            return Open(next) ? next : -1;
        }
    }

    public sealed class Edges
    {
        public readonly int[] Next;
        public readonly byte[] Degree;

        public Edges(Board map)
        {
            Next = new int[4 * map.Count];
            Degree = new byte[map.Count];
            // Проверяем стены один раз и сохраняем только допустимые переходы.
            for (int id = 0; id < map.Count; ++id)
            {
                if (!map.Open(id)) continue;
                for (int side = 0; side < 4; ++side)
                {
                    int v = map.Neighbor(id, side);
                    if (v >= 0) Next[4 * id + Degree[id]++] = v;
                }
            }
        }
    }
}
