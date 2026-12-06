#!/usr/bin/env dotnet

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using System.Diagnostics;

Console.WriteLine("Day 5");

var buttons = StepParser.ReadFile("Data.txt");

// part 1
var sw = Stopwatch.StartNew();
var reachable = Solver.Reachable(buttons, maxSteps: 3);

//foreach (var (value, path) in reachable.OrderBy(kv => kv.Key))
//{
//    Console.WriteLine($"{value}: {(path.Count == 0 ? "(no buttons pushed)" : string.Concat(path))}");
//}

var sum = reachable.Keys.Aggregate(BigInteger.Zero, (acc, v) => acc + v);
sw.Stop();
Console.WriteLine($"Sum: {sum}");
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

// part 2
sw.Restart();
var reachable2 = Solver.ReachableV2(buttons, maxDigits: 4);

//foreach (var (value, path) in reachable2.OrderBy(kv => kv.Key))
//{
//    Console.WriteLine($"{value}: {(path.Count == 0 ? "(no buttons pushed)" : string.Concat(path))}");
//}

var sum2 = reachable2.Keys.Aggregate(BigInteger.Zero, (acc, v) => acc + v);
sw.Stop();
Console.WriteLine($"Sum: {sum2}");
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");


public static class Solver
{
    public static Dictionary<BigInteger, List<Step>> Reachable(
        IReadOnlyList<Step> buttons, int maxSteps)
    {
        // value -> shortest known button sequence (the memo / visited set)
        var seen = new Dictionary<BigInteger, List<Step>> { [BigInteger.Zero] = [] };
        var frontier = new List<BigInteger> { BigInteger.Zero };

        for (int depth = 0; depth < maxSteps; depth++)
        {
            var next = new List<BigInteger>();

            foreach (var value in frontier)
            {
                foreach (var button in buttons)
                {
                    var result = button.Apply(value);
                    if (seen.ContainsKey(result)) continue;

                    seen[result] = [.. seen[value], button];
                    next.Add(result);
                }
            }

            frontier = next;
        }

        return seen;
    }

    public static Dictionary<BigInteger, List<Step>> ReachableV2(
        IReadOnlyList<Step> buttons, int maxDigits = 4)
    {
        var limit = BigInteger.Pow(10, maxDigits);

        var seen = new Dictionary<BigInteger, List<Step>> { [BigInteger.Zero] = [] };
        var queue = new Queue<BigInteger>();
        queue.Enqueue(BigInteger.Zero);

        while (queue.Count > 0)
        {
            var value = queue.Dequeue();

            foreach (var button in buttons)
            {
                var result = button.Apply(value);

                if (result >= limit) continue;
                if (seen.ContainsKey(result)) continue;

                seen[result] = [.. seen[value], button];
                queue.Enqueue(result);
            }
        }

        return seen;
    }
}

public abstract record Step
{
    public abstract BigInteger Apply(BigInteger current);
}

/// [A] - append digits (A may be multi-digit)
public sealed record AppendStep(string Digits) : Step
{
    public override BigInteger Apply(BigInteger current) =>
        BigInteger.Parse(current == 0 ? Digits : current.ToString() + Digits);
    public override string ToString() => $"[{Digits}]";
}

/// [*A] - multiply
public sealed record MultiplyStep(BigInteger Factor) : Step
{
    public override BigInteger Apply(BigInteger current) => current * Factor;
    public override string ToString() => $"[*{Factor}]";
}

/// [/A] - integer divide (rounded down; values are non-negative)
public sealed record DivideStep(BigInteger Divisor) : Step
{
    public override BigInteger Apply(BigInteger current) =>
        BigInteger.Divide(current, Divisor);
    public override string ToString() => $"[/{Divisor}]";
}

/// [A->B] - replace digit-string A with B in the displayed value
public sealed record ReplaceStep(string From, string To) : Step
{
    public override BigInteger Apply(BigInteger current) =>
        BigInteger.Parse(current.ToString().Replace(From, To));
    public override string ToString() => $"[{From}->{To}]";
}

/// [oct] - value becomes the digits of its octal representation
public sealed record OctStep : Step
{
    public override BigInteger Apply(BigInteger current)
    {
        if (current.IsZero) return 0;

        var sb = new System.Text.StringBuilder();
        var n = current;
        while (n > 0)
        {
            sb.Insert(0, (char)('0' + (int)(n % 8)));
            n /= 8;
        }
        return BigInteger.Parse(sb.ToString());
    }
    public override string ToString() => "[oct]";
}

/// [bksp] - remove rightmost digit (single digit -> 0)
public sealed record BackspaceStep : Step
{
    public override BigInteger Apply(BigInteger current)
    {
        var s = current.ToString();
        return s.Length <= 1 ? 0 : BigInteger.Parse(s[..^1]);
    }
    public override string ToString() => "[bksp]";
}


public static class StepParser
{
    private static readonly Regex TokenRx = new(@"\[([^\[\]]+)\]", RegexOptions.Compiled);

    public static List<Step> ReadFile(string path) =>
        Parse(File.ReadAllText(path));

    public static List<Step> Parse(string text) =>
        TokenRx.Matches(text)
            .Select(m => ParseToken(m.Groups[1].Value.Trim()))
            .ToList();

    private static Step ParseToken(string t) => t switch
    {
        "oct" => new OctStep(),
        "bksp" => new BackspaceStep(),
        ['*', .. var factor] => new MultiplyStep(BigInteger.Parse(factor)),
        ['/', .. var divisor] => new DivideStep(BigInteger.Parse(divisor)),
        _ when t.IndexOf("->", StringComparison.Ordinal) is > 0 and var i => new ReplaceStep(t[..i], t[(i + 2)..]),
        _ when t.All(char.IsDigit) => new AppendStep(t),
        _ => throw new FormatException($"Unknown command: [{t}]")
    };
}