#!/usr/bin/env dotnet

using System;
using System.Text;

using System.Diagnostics;

Console.WriteLine("Day 8");

// part 1
var sw = Stopwatch.StartNew();

var generator = new PasswordGenerator("pwbtjcvn");

string password = generator.Generate(1344, 16);

Console.WriteLine(password);

sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

// part 2
sw.Restart();

password = generator.Generate(1344 + 100000000000000, 16);

Console.WriteLine(password);

sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");


public class StringExpander
{
    private readonly string _seed;
    private readonly long _seedLength;

    public StringExpander(string seed)
    {
        if (string.IsNullOrEmpty(seed) || seed.Length < 2)
            throw new ArgumentException("Seed must contain at least 2 characters.");

        _seed = seed;
        _seedLength = seed.Length;
    }

    // Total length after N expansion steps.
    private long GetTotalLength(long step)
    {
        return (long)(_seedLength + (decimal)step * (step + 1) / 2);
    }

    // Find the step containing the requested position.
    private long FindStep(long position)
    {
        long low = 1;
        long high = 1;

        while (GetTotalLength(high) < position)
            high *= 2;

        while (low < high)
        {
            long mid = low + (high - low) / 2;

            if (GetTotalLength(mid) >= position)
                high = mid;
            else
                low = mid + 1;
        }

        return low;
    }

    // Map an expanded position back to the original seed.
    public char GetCharacterAt(long position)
    {
        if (position < 1)
            throw new ArgumentOutOfRangeException(nameof(position));

        while (position > _seedLength)
        {
            long step = FindStep(position);

            long previousLength = GetTotalLength(step - 1);

            // First position of the block appended in this step.
            long blockStart = previousLength + 1;

            // Map the position through the reversed block.
            long offset = position - blockStart;

            position = 2 * step - 1 - offset;
        }

        return _seed[(int)(position - 1)];
    }
}

public class PasswordGenerator
{
    private readonly StringExpander _expander;

    public PasswordGenerator(string seed)
    {
        _expander = new StringExpander(seed);
    }

    public string Generate(long start, int length)
    {
        if (start < 1)
            throw new ArgumentOutOfRangeException(nameof(start));

        if (length < 0)
            throw new ArgumentOutOfRangeException(nameof(length));

        char[] result = new char[length];

        for (int i = 0; i < length; i++)
        {
            result[i] = _expander.GetCharacterAt(start + i);
        }

        return new string(result);
    }
}
