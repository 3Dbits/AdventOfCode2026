#!/usr/bin/env dotnet

using System;
using System.Text;

using System.Diagnostics;

Console.WriteLine("Day 8");

// part 1
var sw = Stopwatch.StartNew();
var expanding = new ExpandingString("pwbtjcvn");
var generator = new PasswordGenerator(expanding);

Console.WriteLine(generator.Generate(start: 1344, length: 16));

sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

// part 2
sw.Restart();

Console.WriteLine(generator.Generate(start: 100000000000000 + 1344, length: 16));

sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

public interface ICharSource
{
    char CharAt(long position);
}

/// <summary>Describes one step: which block of the string it produced.</summary>
public readonly record struct Step(long Number, long BlockStart, long BlockEnd)
{
    /// <summary>Position (1-based) that this step copied for a given offset inside its block.</summary>
    public long SourcePosition(long position)
    {
        long k = position - BlockStart;
        return 2 * Number - 1 - k;
    }
}

/// <summary>Knows the geometry of the growth: where each step starts and ends.</summary>
public sealed class StepLocator
{
    private readonly long _seedLength;

    public StepLocator(long seedLength) => _seedLength = seedLength;

    public long LengthAfter(long n) => _seedLength + n * (n + 1) / 2;

    public Step Locate(long position)
    {
        if (position <= _seedLength)
            throw new ArgumentOutOfRangeException(nameof(position), "Position is inside the seed.");

        long t = position - _seedLength;
        // smallest n with n(n+1)/2 >= t
        long n = (long)Math.Ceiling((-1 + Math.Sqrt(1 + 8.0 * t)) / 2);
        while (LengthAfter(n) < position) n++;
        while (n > 1 && LengthAfter(n - 1) >= position) n--;

        return new Step(n, LengthAfter(n - 1) + 1, LengthAfter(n));
    }
}

/// <summary>The virtual, never-materialized expanding string.</summary>
public sealed class ExpandingString : ICharSource
{
    private readonly string _seed;
    private readonly StepLocator _locator;

    public ExpandingString(string seed)
    {
        if (string.IsNullOrEmpty(seed))
            throw new ArgumentException("Seed must not be empty.", nameof(seed));

        _seed = seed;
        _locator = new StepLocator(seed.Length);
    }

    public char CharAt(long position)
    {
        if (position < 1)
            throw new ArgumentOutOfRangeException(nameof(position), "Positions are 1-based.");

        // Iterative version of the recursion
        while (position > _seed.Length)
        {
            Step step = _locator.Locate(position);
            position = step.SourcePosition(position);
        }
        return _seed[(int)position - 1];
    }
}

/// <summary>Extracts a password from any char source.</summary>
public sealed class PasswordGenerator
{
    private readonly ICharSource _source;

    public PasswordGenerator(ICharSource source) => _source = source;

    public string Generate(long start, int length)
    {
        var sb = new StringBuilder(length);
        for (long p = start; p < start + length; p++)
            sb.Append(_source.CharAt(p));
        return sb.ToString();
    }
}