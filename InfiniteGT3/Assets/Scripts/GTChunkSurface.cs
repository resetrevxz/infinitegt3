using System;
using UnityEngine;

namespace InfiniteGT {
/// <summary>
/// The sampled surface of one 160 m chunk. Rendering and scenery placement use
/// these same vertices; no resampling, simplification or voxel approximation.
/// Owned by GTRoad and released when its chunk is recycled.
/// </summary>
public sealed class GTChunkSurface {
    public const int Segments = 40;
    public const int Rows = Segments + 1;
    public const float Step = 4;
    static readonly float[] Cross = {3.7f,4.6f,6,8,11,16,23,33,48,70,100,150,220,330,480,700,1000,1400};
    public static int Columns => Cross.Length;
    public static float Lateral(int column) => Cross[column];

    public readonly struct Frame {
        public readonly Vector3 Center, Right;
        public Frame(Vector3 center, Vector3 right) { Center = center; Right = right; }
    }

    readonly Frame[] frames = new Frame[Rows];
    readonly Vector3[] points = new Vector3[Rows * Columns * 2];
    readonly Vector2[] uv = new Vector2[Rows * Columns * 2];
    readonly Color[] blend;
    readonly double start, originAtBuild;
    public bool Calibration { get; }

    // Appearance is a separate callback so future biomes can change material
    // weights without changing sampling, triangulation or collision geometry.
    public GTChunkSurface(GTRoad road, int index, Func<double,float,Color> appearance = null) {
        start = (double)index * GTRoad.ChunkLength;
        originAtBuild = road.origin;
        Calibration = road.calibration;
        if (appearance != null) blend = new Color[points.Length];
        for (int row = 0; row < Rows; row++) {
            double z = start + row * Step;
            var frame = new Frame(road.Sample(z), road.Right(z));
            frames[row] = frame;
            for (int side = -1; side <= 1; side += 2) {
                for (int column = 0; column < Columns; column++) {
                    int at = Index(row, side, column);
                    float x = side * Cross[column];
                    float height = road.TerrainHeight(z, x);
                    var offset = Vector3.Lerp(frame.Right * x, Vector3.right * x,
                        Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,150,Mathf.Abs(x))));
                    points[at] = frame.Center + offset + Vector3.up * height;
                    uv[at] = new Vector2((x + Mathf.Sign(x) * height * .7f) / 4, (float)(z % 18000) / 4);
                    if (blend != null) blend[at] = appearance(z, x);
                }
            }
        }
    }

    static int Index(int row, int side, int column) => (row * 2 + (side > 0 ? 1 : 0)) * Columns + column;
    public Frame RowFrame(int row) => frames[row];
    public Vector3 Point(int row, int side, int column) => points[Index(row, side, column)];
    public Vector2 UV(int row, int side, int column) => uv[Index(row, side, column)];
    public Color Blend(int row, int side, int column) => blend == null ? Color.white : blend[Index(row, side, column)];

    public static int Interval(float distance) {
        int column = 0;
        while (column < Columns - 2 && distance > Cross[column + 1]) column++;
        return column;
    }

    public Vector3 SurfacePoint(double z, float x, double currentOrigin) {
        int row = (int)Math.Floor((z - start) / Step);
        if (row < 0 || row >= Segments) throw new ArgumentOutOfRangeException(nameof(z));
        int column = Interval(Mathf.Abs(x));
        int side = x < 0 ? -1 : 1;
        float u = Mathf.InverseLerp(Cross[column], Cross[column + 1], Mathf.Abs(x));
        float v = (float)(z - (start + row * Step)) / Step;
        Vector3 a = Point(row,side,column), b = Point(row,side,column+1);
        Vector3 c = Point(row+1,side,column), d = Point(row+1,side,column+1);
        Vector3 result = u+v <= 1 ? a+(b-a)*u+(c-a)*v : d+(c-d)*(1-u)+(b-d)*(1-v);
        // Match the owning chunk's transform after an origin rebase; UVs and
        // biome weights remain in global route coordinates.
        result.z -= (float)(currentOrigin - originAtBuild);
        return result;
    }
}
}
