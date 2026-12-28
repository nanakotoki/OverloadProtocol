using System;

namespace Overload.Core
{
    // Bounded arena. Each entity is linked into one bucket by its pool index.
    public sealed class SpatialHashGrid
    {
        readonly int columns, rows, cell;
        readonly int[] heads, next;

        public SpatialHashGrid(int width, int height, int cell, int capacity)
        {
            this.cell = cell;
            columns = (width + cell - 1) / cell;
            rows = (height + cell - 1) / cell;
            heads = new int[columns * rows];
            next = new int[capacity];
            Clear();
        }
        int X(float x) => Math.Clamp((int)(x / cell), 0, columns - 1);
        int Y(float y) => Math.Clamp((int)(y / cell), 0, rows - 1);
        public void Clear() => Array.Fill(heads, -1);
        public void Insert(int index, Vec2 p)
        {
            int bucket = Y(p.y) * columns + X(p.x);
            next[index] = heads[bucket];
            heads[bucket] = index;
        }

        // Broad phase only. Callers own the scratch buffer and perform the narrow phase.
        public int Query(Vec2 center, float radius, int[] results)
        {
            int count = 0;
            int xmax = X(center.x + radius), ymax = Y(center.y + radius);
            for (int y = Y(center.y - radius); y <= ymax; y++)
                for (int x = X(center.x - radius); x <= xmax; x++)
                    for (int i = heads[y * columns + x]; i >= 0; i = next[i])
                        results[count++] = i;
            return count;
        }
    }
}
