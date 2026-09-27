using System;
using System.Collections.Generic;

namespace InfiniteGT {
/// <summary>Material-independent index generation for regular surface grids.</summary>
public static class GTMeshTopology {
    // Only the handful of road grid shapes are cached. No per-chunk retained data.
    static readonly Dictionary<(int columns,int rows,bool reverse),int[]> grids =
        new Dictionary<(int,int,bool),int[]>();

    public static void AddTriangle(List<int> indices, int a, int b, int c) {
        indices.Add(a); indices.Add(b); indices.Add(c);
    }

    public static void AddQuad(List<int> indices, int a, int b, int c, int d) {
        AddTriangle(indices,a,b,c);
        AddTriangle(indices,c,b,d);
    }

    public static void AddGrid(List<int> indices, int columns, int rows, bool reverse = false) {
        if (columns < 1 || rows < 1) throw new ArgumentOutOfRangeException(nameof(columns));
        var key = (columns,rows,reverse);
        if (!grids.TryGetValue(key,out var pattern)) {
            pattern = new int[checked(columns * rows * 6)];
            int at = 0;
            for (int row = 0; row < rows; row++) for (int col = 0; col < columns; col++) {
                int a = row*(columns+1)+col, next = a+columns+1;
                pattern[at++]=a;
                pattern[at++]=reverse?a+1:next;
                pattern[at++]=reverse?next:a+1;
                pattern[at++]=a+1;
                pattern[at++]=reverse?next+1:next;
                pattern[at++]=reverse?next:next+1;
            }
            // Bound the cache if a future caller introduces many arbitrary sizes.
            if (grids.Count < 16) grids.Add(key,pattern);
        }
        indices.AddRange(pattern);
    }
}
}
