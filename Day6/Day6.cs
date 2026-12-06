#!/usr/bin/env dotnet

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;

Console.WriteLine("Day 6");

var network = new LightNetworkParser().ParseFile("Data.txt");

// part 1
var sw = Stopwatch.StartNew();
var layout = new GridLayoutBuilder().TryBuild(network)
    ?? throw new InvalidOperationException("These wires can't be drawn as a grid.");
//Console.Write(new LightNetworkPrinter().Render(network, layout));
if (layout.Center is Light middle)
    Console.WriteLine($"Middle light: {middle}");
else
    Console.WriteLine("The grid has no single middle light.");
sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

// part 2
sw.Restart();
var answer = new GridOrienter().Locate(
    layout,
    (new Light(1), (47, 30)),
    (new Light(2), (29, 59)),
    (new Light(3), (56, 35)),
    new Light(2026));

Console.WriteLine($"{answer.X},{answer.Y}");
sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

public readonly struct Light : IComparable<Light>, IEquatable<Light>
{
    public int Id { get; }

    public Light(int id)
    {
        if (id < 1)
            throw new ArgumentOutOfRangeException(nameof(id), $"Light id must be 1 or greater, got {id}.");
        Id = id;
    }

    public int CompareTo(Light other) => Id.CompareTo(other.Id);
    public bool Equals(Light other) => Id == other.Id;
    public override bool Equals(object? obj) => obj is Light other && Equals(other);
    public override int GetHashCode() => Id;
    public override string ToString() => Id.ToString();

    public static bool operator ==(Light a, Light b) => a.Equals(b);
    public static bool operator !=(Light a, Light b) => !a.Equals(b);
}

public readonly record struct Wire(Light From, Light To);

public class LightNetwork
{
    private readonly Dictionary<Light, HashSet<Light>> _adjacency = new();

    // Every light that appears in at least one wire, in id order.
    public IEnumerable<Light> Lights => _adjacency.Keys.OrderBy(l => l);

    public static LightNetwork FromWires(IEnumerable<Wire> wires)
    {
        var network = new LightNetwork();
        foreach (var wire in wires)
            network.AddWire(wire);
        return network;
    }

    public void AddWire(Wire wire)
    {
        GetOrCreate(wire.From).Add(wire.To);
        GetOrCreate(wire.To).Add(wire.From); // undirected
    }

    public bool AreConnected(Light a, Light b) =>
        _adjacency.TryGetValue(a, out var neighbours) && neighbours.Contains(b);

    public IEnumerable<Light> GetNeighbours(Light light) =>
        _adjacency.TryGetValue(light, out var neighbours)
            ? neighbours.OrderBy(l => l)
            : Enumerable.Empty<Light>();

    private HashSet<Light> GetOrCreate(Light light)
    {
        if (!_adjacency.TryGetValue(light, out var neighbours))
            _adjacency[light] = neighbours = new HashSet<Light>();
        return neighbours;
    }
}

public class LightNetworkParser
{
    public LightNetwork ParseFile(string path) => Parse(File.ReadLines(path));

    public LightNetwork Parse(IEnumerable<string> lines)
    {
        var wires = lines
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .SelectMany(ParseLine)
            .ToList();

        if (wires.Count == 0)
            throw new FormatException("File contains no wires.");

        return LightNetwork.FromWires(wires);
    }

    // "5-7,6,2" -> (5,7) (5,6) (5,2)
    private static IEnumerable<Wire> ParseLine(string rawLine)
    {
        var parts = rawLine.Trim().Split('-', 2);
        if (parts.Length != 2)
            throw new FormatException($"Invalid line: '{rawLine}'");

        var source = new Light(int.Parse(parts[0].Trim()));

        return parts[1]
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => new Wire(source, new Light(int.Parse(t.Trim()))));
    }
}

public class GridLayout
{
    private readonly Light[,] _cells;

    public int Rows { get; }
    public int Columns { get; }

    public Light? Center =>
        Rows % 2 == 1 && Columns % 2 == 1
            ? _cells[Rows / 2, Columns / 2]
            : null;

    public GridLayout(Light[,] cells)
    {
        _cells = cells;
        Rows = cells.GetLength(0);
        Columns = cells.GetLength(1);
    }

    public Light this[int row, int column] => _cells[row, column];

    public IEnumerable<Light> AllLights()
    {
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
                yield return _cells[r, c];
    }

    public IEnumerable<(Light Light, int Row, int Column)> Positions()
    {
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
                yield return (_cells[r, c], r, c);
    }
}

public class GridLayoutBuilder
{
    public GridLayout? TryBuild(LightNetwork network)
    {
        var lights = BreadthFirstOrder(network);
        int n = lights.Count;
        if (n == 0) return null;

        // Try the squarest shapes first: 3x3 for 9 lights, 2x4 for 8, etc.
        for (int rows = (int)Math.Sqrt(n); rows >= 1; rows--)
        {
            if (n % rows != 0) continue;
            int cols = n / rows;

            var cells = new Light?[rows, cols];
            var positions = new Dictionary<Light, (int R, int C)>();

            if (Place(0, lights, network, cells, positions))
                return ToLayout(cells);
        }
        return null; // no grid arrangement exists
    }

    private static bool Place(int index, List<Light> lights, LightNetwork network,
                              Light?[,] cells, Dictionary<Light, (int R, int C)> positions)
    {
        if (index == lights.Count) return true;

        var light = lights[index];

        for (int r = 0; r < cells.GetLength(0); r++)
            for (int c = 0; c < cells.GetLength(1); c++)
            {
                if (cells[r, c] != null || !Fits(light, r, c, network, positions))
                    continue;

                cells[r, c] = light;
                positions[light] = (r, c);

                if (Place(index + 1, lights, network, cells, positions))
                    return true;

                cells[r, c] = null;
                positions.Remove(light);
            }
        return false;
    }

    // A light fits if every already-placed light it is wired to ends up adjacent.
    private static bool Fits(Light light, int r, int c, LightNetwork network,
                             Dictionary<Light, (int R, int C)> positions)
    {
        foreach (var neighbour in network.GetNeighbours(light))
        {
            if (!positions.TryGetValue(neighbour, out var p)) continue;
            if (Math.Abs(p.R - r) + Math.Abs(p.C - c) != 1) return false;
        }
        return true;
    }

    // Placing in BFS order means each new light (except the first of a component)
    // already has a placed neighbour, which prunes the search heavily.
    private static List<Light> BreadthFirstOrder(LightNetwork network)
    {
        var order = new List<Light>();
        var seen = new HashSet<Light>();

        foreach (var start in network.Lights)
        {
            if (!seen.Add(start)) continue;
            var queue = new Queue<Light>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                order.Add(current);
                foreach (var next in network.GetNeighbours(current))
                    if (seen.Add(next))
                        queue.Enqueue(next);
            }
        }
        return order;
    }

    private static GridLayout ToLayout(Light?[,] cells)
    {
        var result = new Light[cells.GetLength(0), cells.GetLength(1)];
        for (int r = 0; r < result.GetLength(0); r++)
            for (int c = 0; c < result.GetLength(1); c++)
                result[r, c] = cells[r, c]!.Value;
        return new GridLayout(result);
    }
}

public class LightNetworkPrinter
{
    public string Render(LightNetwork network, GridLayout layout)
    {
        // Widest id decides the cell width, so multi-digit ids still line up.
        int width = Enumerable.Range(0, layout.Rows)
            .SelectMany(r => Enumerable.Range(0, layout.Columns).Select(c => layout[r, c].Id.ToString().Length))
            .Max();

        var sb = new StringBuilder();

        for (int r = 0; r < layout.Rows; r++)
        {
            // Row of lights, with "--" between horizontally connected neighbours
            var lightLine = new StringBuilder();
            for (int c = 0; c < layout.Columns; c++)
            {
                lightLine.Append(layout[r, c].Id.ToString().PadLeft(width));
                if (c < layout.Columns - 1)
                    lightLine.Append(network.AreConnected(layout[r, c], layout[r, c + 1]) ? "--" : "  ");
            }
            sb.AppendLine(lightLine.ToString().TrimEnd());

            if (r == layout.Rows - 1) break;

            // Row of "|" between vertically connected neighbours
            var barLine = new StringBuilder();
            for (int c = 0; c < layout.Columns; c++)
            {
                var cell = new char[width];
                Array.Fill(cell, ' ');
                if (network.AreConnected(layout[r, c], layout[r + 1, c]))
                    cell[width / 2] = '|';

                barLine.Append(cell);
                if (c < layout.Columns - 1)
                    barLine.Append("  ");
            }
            sb.AppendLine(barLine.ToString().TrimEnd());
        }

        return sb.ToString();
    }
}

public class GridOrienter
{
    private static readonly Func<(int R, int C), (int X, int Y)>[] Orientations =
    {
        p => ( p.R,  p.C), p => ( p.R, -p.C), p => (-p.R,  p.C), p => (-p.R, -p.C),
        p => ( p.C,  p.R), p => ( p.C, -p.R), p => (-p.C,  p.R), p => (-p.C, -p.R),
    };

    public (int X, int Y) Locate(GridLayout layout,
        (Light Light, (int X, int Y) At) a1,
        (Light Light, (int X, int Y) At) a2,
        (Light Light, (int X, int Y) At) a3,
        Light target)
    {
        var pos = layout.Positions().ToDictionary(p => p.Light, p => (p.Row, p.Column));

        foreach (var orient in Orientations)
        {
            var p1 = orient(pos[a1.Light]);
            var shift = (X: a1.At.X - p1.X, Y: a1.At.Y - p1.Y);

            (int X, int Y) Place(Light l)
            {
                var p = orient(pos[l]);
                return (p.X + shift.X, p.Y + shift.Y);
            }

            if (Place(a2.Light) == a2.At && Place(a3.Light) == a3.At)
                return Place(target);
        }
        throw new InvalidOperationException("No orientation matches the three anchors.");
    }
}