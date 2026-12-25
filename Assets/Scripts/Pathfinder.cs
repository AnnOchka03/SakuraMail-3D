using System;
using System.Collections.Generic;

namespace SakuraMail
{
    public enum Mode { Dijkstra, AStar, Prepared, Cached }

    public sealed class Route
    {
        public static readonly Route Missing = new Route(Array.Empty<int>());
        readonly int[] cells;
        public int Length => cells.Length - 1;
        public int this[int step] => cells[step];
        internal Route(int[] path) { cells = path; }
    }

    public sealed class Pathfinder
    {
        public int Visited { get; private set; }
        public int Checks { get; private set; }
        public bool Hit { get; private set; }
        readonly Board map;
        readonly int[] distance, parent, score, stamp, heap, slot;
        readonly Dictionary<long, Route> cache = new Dictionary<long, Route>(64);
        Edges links;
        int generation, size, target, tx, ty;
        bool heuristic;

        public Pathfinder(Board board)
        {
            map = board;
            int n = board.Count;
            distance = new int[n]; parent = new int[n];
            score = new int[n]; stamp = new int[n];
            heap = new int[n]; slot = new int[n];
        }
        public void Prepare()
        {
            if (links == null) links = new Edges(map);
        }

        int Priority(int id, int cost)
        {
            // Для Дейкстры h = 0. Для A* считаем расстояние по клеткам.
            if (!heuristic) return cost;
            int dx = Math.Abs(id % map.Width - tx);
            int dy = Math.Abs(id / map.Width - ty);
            return cost + dx + dy;
        }

        // При равном f выбираем вершину с меньшим остатком пути h.
        bool Earlier(int a, int b)
        {
            if (score[a] != score[b]) return score[a] < score[b];
            if (distance[a] != distance[b]) return distance[a] > distance[b];
            return a < b;
        }
        void Put(int index, int id)
        {
            heap[index] = id;
            slot[id] = index;
        }
        void PushOrDecrease(int id, int at)
        {
            while (at > 0)
            {
                int p = (at - 1) / 2;
                if (!Earlier(id, heap[p])) break;
                Put(at, heap[p]);
                at = p;
            }
            Put(at, id);
        }
        int Pop()
        {
            int best = heap[0], last = heap[--size];
            slot[best] = -1;
            if (size == 0) return best;
            int i = 0;
            while (2 * i + 1 < size)
            {
                int j = 2 * i + 1;
                if (j + 1 < size && Earlier(heap[j+1], heap[j])) ++j;
                if (!Earlier(heap[j], last)) break;
                Put(i, heap[j]);
                i = j;
            }
            Put(i, last);
            return best;
        }

        void Relax(int u, int v)
        {
            int cost = distance[u] + 1;
            bool known = stamp[v] == generation;
            if (known && (slot[v] < 0 || distance[v] <= cost)) return;
            stamp[v] = generation;
            parent[v] = u;
            distance[v] = cost;
            score[v] = Priority(v, cost);
            PushOrDecrease(v, known ? slot[v] : size++);
        }

        public Route Find(int start, int goal, Mode mode)
        {
            Visited = Checks = 0;
            Hit = false;
            if (!map.Open(start) || !map.Open(goal)) return Route.Missing;
            // Ключ учитывает направление. Возвращаем неизменяемый маршрут.
            long key = ((long)start << 32) | (uint)goal;
            if (mode == Mode.Cached && cache.TryGetValue(key, out Route saved))
            {
                Hit = true;
                return saved;
            }
            bool fast = mode == Mode.Prepared || mode == Mode.Cached;
            if (fast) Prepare();
            heuristic = mode != Mode.Dijkstra;
            target = goal;
            tx = goal % map.Width; ty = goal / map.Width;
            Route result = Search(start, fast);
            if (mode == Mode.Cached)
            {
                if (cache.Count >= 64) cache.Clear();
                cache.Add(key, result);
            }
            return result;
        }

        Route Search(int start, bool fast)
        {
            // Метка нового поиска позволяет не обнулять массив всей карты.
            if (!fast || generation == int.MaxValue)
            {
                Array.Clear(stamp, 0, stamp.Length);
                generation = 0;
            }
            ++generation;
            size = 0;
            stamp[start] = generation;
            distance[start] = 0;
            score[start] = Priority(start, 0);
            PushOrDecrease(start, size++);
            while (size != 0)
            {
                int u = Pop();
                ++Visited;
                if (u == target) return Trace();
                if (fast)
                {
                    // В таблице соседей нет стен и выходов за границу.
                    int count = links.Degree[u];
                    Checks += count;
                    for (int j = 0; j < count; ++j)
                        Relax(u, links.Next[4 * u + j]);
                }
                else
                {
                    Checks += 4;
                    for (int j = 0; j < 4; ++j)
                    {
                        int v = map.Neighbor(u, j);
                        if (v >= 0) Relax(u, v);
                    }
                }
            }
            return Route.Missing;
        }
        Route Trace()
        {
            int[] cells = new int[distance[target] + 1];
            int v = target;
            for (int i = cells.Length - 1; i >= 0; --i)
            {
                cells[i] = v;
                if (i != 0) v = parent[v];
            }
            return new Route(cells);
        }
    }
}
