using System;
using System.Collections.Generic;
using DelaunatorSharp;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.WorldGen;

// took me a shit ton of patience just to understand what a delaunay graph is
// mst is really easy if you already have a graph that you need to make it a tree in linearithmic time
public readonly struct Edge : IComparable<Edge>
{
    public int U { get; }
    public int V { get; }
    public float Weight { get; }

    public Edge(int u, int v, float weight)
    {
        U = u;
        V = v;
        Weight = weight;
    }
    public int CompareTo(Edge other) => Weight.CompareTo(other.Weight);
}

// Disjoint-Set Data Structure
public class DisjointSet
{
    private int[] _parent;

    public DisjointSet(int n)
    {
        _parent = new int[n];
        for (int i = 0; i < n; i++) _parent[i] = i;
    }

    public int Find(int x)
    {
        if (_parent[x] != x) _parent[x] = Find(_parent[x]);
        return _parent[x];
    }

    public bool Union(int x, int y)
    {
        int rootX = Find(x);
        int rootY = Find(y);

        if (rootX == rootY) return false;
        
        _parent[rootX] = rootY;
        return true;
    }
}

// Minimum Spanning Tree (Kruskal's Algorithm)
public static class DelaunayMST
{
    public static List<Edge> ComputeMST(IReadOnlyList<Vector2> vertices, List<Edge> delaunayEdges)
    {
        int vertexCount = vertices.Count;
        List<Edge> mst = new List<Edge>();
        DisjointSet disjointSet = new DisjointSet(vertexCount);

        foreach (Edge edge in delaunayEdges)
        {
            if (disjointSet.Union(edge.U, edge.V))
            {
                mst.Add(edge);
                if (mst.Count == vertexCount - 1) break;
            }
        }

        return mst;
    }

    public static (List<(Vector2 Start, Vector2 End)> mstLines, List<Edge> finalEdges) BuildMST(Delaunator delaunator, int tileSize, double excessThreshold, Random random)
    {
        Dictionary<IPoint, int> pointIndex = new Dictionary<IPoint, int>();
        for (int i = 0; i < delaunator.Points.Length; i++) pointIndex[delaunator.Points[i]] = i;

        List<Edge> edges = new List<Edge>();
        foreach (IEdge edge in delaunator.GetEdges())
        {
            int u = pointIndex[edge.P];
            int v = pointIndex[edge.Q];

            float dx = (float)(edge.Q.X - edge.P.X);
            float dy = (float)(edge.Q.Y - edge.P.Y);
            edges.Add(new Edge(u, v, dx * dx + dy * dy));
        }

        // Do the Kruskal's Algorithm
        edges.Sort();
        DisjointSet disjointSet = new DisjointSet(delaunator.Points.Length);

        List<Edge> finalEdges = new List<Edge>();
        List<Edge> leftoverEdges = new List<Edge>();

        foreach (Edge edge in edges)
        {
            if (disjointSet.Union(edge.U, edge.V)) finalEdges.Add(edge);
            else leftoverEdges.Add(edge);
        }

        foreach (Edge edge in leftoverEdges) if (random.NextDouble() < excessThreshold) finalEdges.Add(edge);

        List<(Vector2 Start, Vector2 End)> mstLines = new List<(Vector2 Start, Vector2 End)>(delaunator.Points.Length);
        foreach (Edge edge in finalEdges)
        {
            IPoint p = delaunator.Points[edge.U];
            IPoint q = delaunator.Points[edge.V];

            Vector2 start = new Vector2((float)p.X * tileSize, (float)p.Y * tileSize);
            Vector2 end = new Vector2((float)q.X * tileSize, (float)q.Y * tileSize);
            mstLines.Add((start, end));
        }
        return (mstLines, finalEdges);
    }
}
