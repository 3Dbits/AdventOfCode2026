#!/usr/bin/env dotnet
#:include ../Helpers/Helpers.cs

using System.Diagnostics;

Console.WriteLine("Day 3");

var grid = Grid.FromFile("Data.txt");

// first part

var sw = Stopwatch.StartNew();
int squares = new SquareCounter(grid).Count();
sw.Stop();
Console.WriteLine($"{squares} ({sw.Elapsed.TotalMilliseconds} ms)");

// second part

sw.Restart();
squares = new SquareCounter(grid).CountWithRotated();
sw.Stop();
Console.WriteLine($"{squares} ({sw.Elapsed.TotalMilliseconds} ms)");

sw.Restart();
squares = new SquareCounter(grid).CountWithRotated2();
sw.Stop();
Console.WriteLine($"{squares} ({sw.Elapsed.TotalMilliseconds} ms)");


public sealed class Grid
{
    private readonly bool[][] _cells;
    private readonly List<(int x, int y)> _trees = new();

    public int Width { get; }
    public int Height { get; }

    public IReadOnlyList<(int x, int y)> Trees => _trees;

    public Grid(bool[][] cells)
    {
        if (cells.Length == 0)
            throw new ArgumentException("Grid must have at least one row.", nameof(cells));

        Width = cells[0].Length;
        if (cells.Any(r => r.Length != Width))
            throw new ArgumentException("All rows must have the same length.", nameof(cells));

        Height = cells.Length;
        _cells = cells;

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (_cells[y][x])
                    _trees.Add((x, y));
    }

    public static Grid FromFile(string path) => new(Helpers.ReadGrid(path));

    public bool IsInBounds(int x, int y) => 
        x >= 0 && x < Width && y >= 0 && y < Height;

    public bool this[int x, int y]
    {
        get
        {
            if (!IsInBounds(x, y))
                throw new ArgumentOutOfRangeException($"({x}, {y}) is outside the {Width}x{Height} grid.");
            return _cells[y][x];
        }
    }

    public bool IsTree(int x, int y) => IsInBounds(x, y) && _cells[y][x];
}

public sealed class SquareCounter
{
    private readonly Grid _grid;

    public SquareCounter(Grid grid) => _grid = grid;

    public int Count()
    {
        int count = 0;

        for (int y = 0; y < _grid.Height; y++)
        {
            for (int x = 0; x < _grid.Width; x++)
            {
                if (!_grid[x, y]) continue;

                int maxD = Math.Min(_grid.Width - x - 1, _grid.Height - y - 1);
                for (int d = 1; d <= maxD; d++)
                {
                    if (_grid[x + d, y] && _grid[x, y + d] && _grid[x + d, y + d])
                        count++;
                }
            }
        }

        return count;
    }

    public int CountWithRotated()
    {
        int count = 0;

        for (int y = 0; y < _grid.Height; y++)
        {
            for (int x = 0; x < _grid.Width; x++)
            {
                if (!_grid[x, y]) continue;

                for (int dx = 1; x + dx < _grid.Width; dx++)
                {
                    for (int dy = 0; y + dy < _grid.Height; dy++)
                    {
                        if (!_grid[x + dx, y + dy]) continue;           // corner 2

                        int x3 = x + dx - dy, y3 = y + dy + dx;         // corner 3
                        int x4 = x - dy, y4 = y + dx;                   // corner 4

                        if (_grid.IsTree(x3, y3) && _grid.IsTree(x4, y4))
                            count++;
                    }
                }
            }
        }

        return count;
    }

    public int CountWithRotated2()
    {
        int count = 0;

        foreach (var (x, y) in _grid.Trees)
        {
            foreach (var (x2, y2) in _grid.Trees)
            {
                int dx = x2 - x, dy = y2 - y;
                if (dx <= 0 || dy < 0) continue;

                if (_grid.IsTree(x2 - dy, y2 + dx) && _grid.IsTree(x - dy, y + dx))
                    count++;
            }
        }

        return count;
    }
}