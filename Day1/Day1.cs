#!/usr/bin/env dotnet
#:include ../Helpers/Helpers.cs

Console.WriteLine("Day 1");

var ints = Helpers.ReadInts("Data.txt");

// first part
var topThree = ints.GroupBy(i => i)
    .OrderByDescending(g => g.Count())
    .Take(3)
    .Select(g => g.Key)
    .ToList();

Console.WriteLine($"Top three numbers with most occurrences: {string.Join(", ", topThree)}");
Console.WriteLine($"Multiplying these IDs together gives {topThree.Aggregate(1, (acc, x) => acc * x)}");

// second part
var bottomThree = ints.GroupBy(i => i)
    .OrderBy(g => g.Count())
    .Take(3)
    .Select(g => g.Key)
    .ToList();

Console.WriteLine($"Bottom three numbers with least occurrences: {string.Join(", ", bottomThree)}");
Console.WriteLine($"Multiplying these IDs together gives {bottomThree.Aggregate(1, (acc, x) => acc * x)}");