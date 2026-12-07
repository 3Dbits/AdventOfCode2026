#!/usr/bin/env dotnet
#:include ../Helpers/Helpers.cs

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Diagnostics;

Console.WriteLine("Day 7");

var lines = Helpers.ReadLines("Data.txt");

// part 1
var sw = Stopwatch.StartNew();

var parser = new InstructionParser();
var instructions = parser.ParseMany(lines);

var solver = new Solver(instructions);
var allCoords = solver.SolveAll();

//foreach (var kvp in allCoords.OrderBy(k => k.Key))
//{
//    Console.WriteLine($"{kvp.Key} -> {kvp.Value}");
//}

string targetName = "SHOVEL";
if (solver.TryFindCoordinate(targetName, out Coordinate shovelPos))
{
    Console.WriteLine($"Coordinate '{targetName}' is at {shovelPos}");
}
else
{
    Console.WriteLine($"Coordinate '{targetName}' could not be resolved.");
}

sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

// part 2
sw.Restart();
targetName = "X";
if (solver.TryFindCoordinate(targetName, out Coordinate xPos))
{
    Console.WriteLine($"Coordinate '{targetName}' is at {xPos}");
}
else
{
    Console.WriteLine($"Coordinate '{targetName}' could not be resolved.");
}
sw.Stop();
Console.WriteLine($"{sw.Elapsed.TotalMilliseconds} ms");

public readonly record struct Coordinate(double X, double Y)
{
    public static Coordinate operator +(Coordinate a, Coordinate b) => new(a.X + b.X, a.Y + b.Y);
    public static Coordinate operator -(Coordinate a, Coordinate b) => new(a.X - b.X, a.Y - b.Y);
    public static Coordinate operator *(Coordinate a, double scalar) => new(a.X * scalar, a.Y * scalar);
    public static Coordinate operator /(Coordinate a, double divisor) => new(a.X / divisor, a.Y / divisor);

    public override string ToString() => $"{X:0.##},{Y:0.##}";
}

public abstract record Instruction(string TargetName)
{
    /// <summary>
    /// Attempts to resolve any unknown coordinates in the map using this instruction.
    /// Returns true if at least one new coordinate was resolved or confirmed.
    /// </summary>
    public abstract bool TryApply(IDictionary<string, Coordinate> knownCoordinates);
}

public sealed record AbsoluteInstruction(string TargetName, Coordinate Position) : Instruction(TargetName)
{
    public override bool TryApply(IDictionary<string, Coordinate> knownCoordinates)
    {
        if (knownCoordinates.TryGetValue(TargetName, out var existing))
        {
            return false; // Already known (all instructions are assumed consistent)
        }

        knownCoordinates[TargetName] = Position;
        return true;
    }
}

public sealed record RelativeOffsetInstruction(string TargetName, string ReferenceName, Coordinate Offset)
    : Instruction(TargetName)
{
    public override bool TryApply(IDictionary<string, Coordinate> knownCoordinates)
    {
        bool changed = false;

        // Forward: Target = Reference + Offset
        if (!knownCoordinates.ContainsKey(TargetName) &&
            knownCoordinates.TryGetValue(ReferenceName, out var referencePos))
        {
            knownCoordinates[TargetName] = referencePos + Offset;
            changed = true;
        }

        // Reverse (bidirectional): Reference = Target - Offset
        if (!knownCoordinates.ContainsKey(ReferenceName) &&
            knownCoordinates.TryGetValue(TargetName, out var targetPos))
        {
            knownCoordinates[ReferenceName] = targetPos - Offset;
            changed = true;
        }

        return changed;
    }
}

public sealed record BetweenInstruction(string TargetName, string FirstName, string SecondName)
    : Instruction(TargetName)
{
    public override bool TryApply(IDictionary<string, Coordinate> knownCoordinates)
    {
        bool changed = false;

        bool hasFirst = knownCoordinates.TryGetValue(FirstName, out var firstPos);
        bool hasSecond = knownCoordinates.TryGetValue(SecondName, out var secondPos);
        bool hasTarget = knownCoordinates.TryGetValue(TargetName, out var targetPos);

        // Forward: Target = (First + Second) / 2
        if (!hasTarget && hasFirst && hasSecond)
        {
            knownCoordinates[TargetName] = (firstPos + secondPos) / 2.0;
            changed = true;
        }
        // Reverse 1: Second = 2 * Target - First
        else if (!hasSecond && hasTarget && hasFirst)
        {
            knownCoordinates[SecondName] = (targetPos * 2.0) - firstPos;
            changed = true;
        }
        // Reverse 2: First = 2 * Target - Second
        else if (!hasFirst && hasTarget && hasSecond)
        {
            knownCoordinates[FirstName] = (targetPos * 2.0) - secondPos;
            changed = true;
        }

        return changed;
    }
}

public sealed class InstructionParser
{
    // Matches: "A is at 10606,13707"
    private static readonly Regex AbsoluteRegex = new(
        @"^(?<target>[A-Za-z0-9_]+)\s+is\s+at\s+(?<x>[+-]?\d+(?:\.\d+)?)\s*,\s*(?<y>[+-]?\d+(?:\.\d+)?)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Matches: "B is +17,-161 from A"
    private static readonly Regex RelativeRegex = new(
        @"^(?<target>[A-Za-z0-9_]+)\s+is\s+(?<dx>[+-]?\d+(?:\.\d+)?)\s*,\s*(?<dy>[+-]?\d+(?:\.\d+)?)\s+from\s+(?<ref>[A-Za-z0-9_]+)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Matches: "SHOVEL is between F and C"
    private static readonly Regex BetweenRegex = new(
        @"^(?<target>[A-Za-z0-9_]+)\s+is\s+between\s+(?<first>[A-Za-z0-9_]+)\s+and\s+(?<second>[A-Za-z0-9_]+)$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public Instruction ParseLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            throw new ArgumentException("Instruction line cannot be empty.", nameof(line));
        }

        string trimmed = line.Trim();

        Match absMatch = AbsoluteRegex.Match(trimmed);
        if (absMatch.Success)
        {
            double x = ParseDouble(absMatch.Groups["x"].Value);
            double y = ParseDouble(absMatch.Groups["y"].Value);
            return new AbsoluteInstruction(absMatch.Groups["target"].Value, new Coordinate(x, y));
        }

        Match relMatch = RelativeRegex.Match(trimmed);
        if (relMatch.Success)
        {
            double dx = ParseDouble(relMatch.Groups["dx"].Value);
            double dy = ParseDouble(relMatch.Groups["dy"].Value);
            return new RelativeOffsetInstruction(
                relMatch.Groups["target"].Value,
                relMatch.Groups["ref"].Value,
                new Coordinate(dx, dy));
        }

        Match betweenMatch = BetweenRegex.Match(trimmed);
        if (betweenMatch.Success)
        {
            return new BetweenInstruction(
                betweenMatch.Groups["target"].Value,
                betweenMatch.Groups["first"].Value,
                betweenMatch.Groups["second"].Value);
        }

        throw new FormatException($"Unrecognized instruction format: '{line}'");
    }

    public IReadOnlyList<Instruction> ParseMany(IEnumerable<string> lines)
    {
        var instructions = new List<Instruction>();
        foreach (string line in lines)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                instructions.Add(ParseLine(line));
            }
        }
        return instructions;
    }

    private static double ParseDouble(string value) =>
        double.Parse(value, NumberStyles.Float | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
}

public sealed class Solver
{
    private readonly IReadOnlyList<Instruction> _instructions;
    private readonly Dictionary<string, Coordinate> _resolved = new(StringComparer.OrdinalIgnoreCase);
    private bool _hasSolved;

    public Solver(IEnumerable<Instruction> instructions)
    {
        _instructions = instructions?.ToList() ?? throw new ArgumentNullException(nameof(instructions));
    }

    public IReadOnlyDictionary<string, Coordinate> SolveAll()
    {
        if (_hasSolved)
        {
            return _resolved;
        }

        // 1. Collect all unique coordinate names
        var nameToIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var indexToName = new List<string>();

        int GetIndex(string name)
        {
            if (!nameToIndex.TryGetValue(name, out int idx))
            {
                idx = indexToName.Count;
                nameToIndex[name] = idx;
                indexToName.Add(name);
            }
            return idx;
        }

        foreach (Instruction inst in _instructions)
        {
            switch (inst)
            {
                case AbsoluteInstruction abs:
                    GetIndex(abs.TargetName);
                    break;
                case RelativeOffsetInstruction rel:
                    GetIndex(rel.TargetName);
                    GetIndex(rel.ReferenceName);
                    break;
                case BetweenInstruction btw:
                    GetIndex(btw.TargetName);
                    GetIndex(btw.FirstName);
                    GetIndex(btw.SecondName);
                    break;
            }
        }

        int numVars = indexToName.Count;
        int numEqs = _instructions.Count;

        // Augmented matrix: [coeffs | rhsX | rhsY]
        double[,] matrix = new double[numEqs, numVars + 2];

        for (int row = 0; row < numEqs; row++)
        {
            switch (_instructions[row])
            {
                case AbsoluteInstruction abs:
                    // Target = Position
                    matrix[row, GetIndex(abs.TargetName)] = 1.0;
                    matrix[row, numVars] = abs.Position.X;
                    matrix[row, numVars + 1] = abs.Position.Y;
                    break;

                case RelativeOffsetInstruction rel:
                    // Target - Reference = Offset
                    matrix[row, GetIndex(rel.TargetName)] = 1.0;
                    matrix[row, GetIndex(rel.ReferenceName)] = -1.0;
                    matrix[row, numVars] = rel.Offset.X;
                    matrix[row, numVars + 1] = rel.Offset.Y;
                    break;

                case BetweenInstruction btw:
                    // 2 * Target - First - Second = 0
                    matrix[row, GetIndex(btw.TargetName)] = 2.0;
                    matrix[row, GetIndex(btw.FirstName)] = -1.0;
                    matrix[row, GetIndex(btw.SecondName)] = -1.0;
                    matrix[row, numVars] = 0.0;
                    matrix[row, numVars + 1] = 0.0;
                    break;
            }
        }

        // 2. Gauss-Jordan elimination to Reduced Row Echelon Form (RREF)
        const double Epsilon = 1e-9;
        int pivotRow = 0;
        int[] pivotColForRow = new int[numEqs];
        Array.Fill(pivotColForRow, -1);

        for (int col = 0; col < numVars && pivotRow < numEqs; col++)
        {
            // Partial pivoting for numerical stability
            int bestRow = pivotRow;
            for (int r = pivotRow + 1; r < numEqs; r++)
            {
                if (Math.Abs(matrix[r, col]) > Math.Abs(matrix[bestRow, col]))
                {
                    bestRow = r;
                }
            }

            if (Math.Abs(matrix[bestRow, col]) < Epsilon)
            {
                continue; // Free variable / redundant column
            }

            // Swap rows
            if (bestRow != pivotRow)
            {
                for (int c = col; c < numVars + 2; c++)
                {
                    (matrix[pivotRow, c], matrix[bestRow, c]) = (matrix[bestRow, c], matrix[pivotRow, c]);
                }
            }

            // Normalize pivot row
            double pivotVal = matrix[pivotRow, col];
            for (int c = col; c < numVars + 2; c++)
            {
                matrix[pivotRow, c] /= pivotVal;
            }

            // Eliminate column in all other rows
            for (int r = 0; r < numEqs; r++)
            {
                if (r == pivotRow) continue;

                double factor = matrix[r, col];
                if (Math.Abs(factor) < Epsilon) continue;

                for (int c = col; c < numVars + 2; c++)
                {
                    matrix[r, c] -= factor * matrix[pivotRow, c];
                }
            }

            pivotColForRow[pivotRow] = col;
            pivotRow++;
        }

        // 3. Extract uniquely determined variables (rows with a single non-zero entry)
        for (int r = 0; r < pivotRow; r++)
        {
            int pCol = pivotColForRow[r];
            bool hasOtherVars = false;

            for (int c = pCol + 1; c < numVars; c++)
            {
                if (Math.Abs(matrix[r, c]) > Epsilon)
                {
                    hasOtherVars = true;
                    break;
                }
            }

            if (!hasOtherVars)
            {
                double x = Math.Round(matrix[r, numVars], 6);
                double y = Math.Round(matrix[r, numVars + 1], 6);
                _resolved[indexToName[pCol]] = new Coordinate(x, y);
            }
        }

        _hasSolved = true;
        return _resolved;
    }

    public Coordinate? FindCoordinate(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        SolveAll();
        return _resolved.TryGetValue(name.Trim(), out Coordinate coord) ? coord : null;
    }

    public bool TryFindCoordinate(string name, out Coordinate coordinate)
    {
        Coordinate? result = FindCoordinate(name);
        if (result.HasValue)
        {
            coordinate = result.Value;
            return true;
        }

        coordinate = default;
        return false;
    }
}