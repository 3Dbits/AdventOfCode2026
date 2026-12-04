#!/usr/bin/env dotnet
#:include ../Helpers/Helpers.cs

using System.Diagnostics;

Console.WriteLine("Day 4");

var barcodes = Helpers.ReadCharLines("Data.txt")
    .Select(line => new Barcode(line))
    .ToList();

// first part

var sw = Stopwatch.StartNew();
int result = barcodes.Sum(b => b.ShortestKeyLength);
sw.Stop();
Console.WriteLine(result);
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

// second part

sw.Restart();
var barcode = Helpers.ReadAllChars("Data.txt");

var test = new Barcode(barcode);
Console.WriteLine(test.ShortestKeyLength);
sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");


public sealed class Barcode
{
    public const char Unknown = '?';

    private readonly List<char> _chars;
    private readonly Lazy<char[]> _shortestKey;

    public Barcode(IEnumerable<char> chars)
    {
        _chars = chars.ToList();
        _shortestKey = new Lazy<char[]>(ComputeShortestKey);
    }

    public IReadOnlyList<char> Chars => _chars;

    public int Length => _chars.Count;

    public IReadOnlyList<char> FindShortestKey() => _shortestKey.Value;

    public int ShortestKeyLength => _shortestKey.Value.Length;

    public override string ToString() => new string(_chars.ToArray());

    private static bool IsKnown(char c) => c != Unknown;

    /// Tries to repeat a key of the given period over the barcode.
    /// Slots no known char constrains stay '?'.
    private bool TryBuildKey(int period, out char[] key)
    {
        key = new char[period];
        Array.Fill(key, Unknown);

        for (int i = 0; i < _chars.Count; i++)
        {
            char c = _chars[i];
            if (!IsKnown(c)) continue;

            ref char slot = ref key[i % period];
            if (!IsKnown(slot)) slot = c;
            else if (slot != c) return false;   // conflict -> period too short
        }

        return true;
    }

    private char[] ComputeShortestKey()
    {
        for (int p = 1; p <= _chars.Count; p++)
            if (TryBuildKey(p, out var key))
                return key;

        return Array.Empty<char>();
    }
}