#!/usr/bin/env dotnet
#:include ../Helpers/Helpers.cs

Console.WriteLine("Day 2");

var chars = Helpers.ReadChars("Data.txt");

// first part
var calculator = new StepCalculator(new ColorCycle());

Console.WriteLine($"Part 1: {calculator.CalculateTotalSteps(chars)}");

// second part
Console.WriteLine($"Part 2: {calculator.CalculateLongestTotalSteps(chars)}");


public sealed class ColorCycle
{
    public const string DefaultColors = "roygbv";

    private readonly Dictionary<char, int> _indexByColor;

    public string Colors { get; }
    public int Length => Colors.Length;

    public ColorCycle() : this(DefaultColors) { }

    public ColorCycle(string colors)
    {
        if (string.IsNullOrWhiteSpace(colors))
            throw new ArgumentException("Colors cannot be empty.", nameof(colors));

        Colors = colors.ToLowerInvariant();

        if (Colors.Distinct().Count() != Colors.Length)
            throw new ArgumentException("Colors must be unique.", nameof(colors));

        _indexByColor = Colors
            .Select((color, index) => (color, index))
            .ToDictionary(x => x.color, x => x.index);
    }

    public bool IsValid(char color) => _indexByColor.ContainsKey(char.ToLowerInvariant(color));

    public int GetIndex(char color)
    {
        if (!_indexByColor.TryGetValue(char.ToLowerInvariant(color), out int index))
            throw new ArgumentException($"Unknown color: '{color}'", nameof(color));
        return index;
    }

    public int StepsBetween(char from, char to)
    {
        return (GetIndex(to) - GetIndex(from) - 1 + Length) % Length + 1;
    }
}

public sealed class StepCalculator
{
    private readonly ColorCycle _cycle;

    public char StartColor { get; }

    public StepCalculator(ColorCycle cycle, char? startColor = null)
    {
        _cycle = cycle;
        StartColor = startColor ?? cycle.Colors[0];
    }

    public long CalculateTotalSteps(string input)
    {
        long total = 0;
        char previous = StartColor;

        foreach (char current in input)
        {
            total += _cycle.StepsBetween(previous, current);
            previous = current;
        }

        return total;
    }

    public long CalculateTotalSteps(IEnumerable<char> input)
    {
        long total = 0;
        char previous = StartColor;

        foreach (char current in input)
        {
            if (!_cycle.IsValid(current))
                continue;

            total += _cycle.StepsBetween(previous, current);
            previous = current;
        }

        return total;
    }

    public long CalculateLongestTotalSteps(IEnumerable<char> input)
    {
        return CalculateTotalSteps(RearrangeForLongestDistance(input));
    }

    private IEnumerable<char> RearrangeForLongestDistance(IEnumerable<char> input)
    {
        var counts = new int[_cycle.Length];
        foreach (char c in input)
        {
            if (_cycle.IsValid(c))
                counts[_cycle.GetIndex(c)]++;
        }

        int remaining = counts.Sum();
        var result = new List<char>(remaining);
        char current = StartColor;

        while (remaining > 0)
        {
            int bestIndex = -1;
            int bestSteps = 0;

            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] == 0)
                    continue;

                int steps = _cycle.StepsBetween(current, _cycle.Colors[i]);
                if (steps > bestSteps)
                {
                    bestSteps = steps;
                    bestIndex = i;
                }
            }

            counts[bestIndex]--;
            remaining--;
            current = _cycle.Colors[bestIndex];
            result.Add(current);
        }

        return result;
    }
}