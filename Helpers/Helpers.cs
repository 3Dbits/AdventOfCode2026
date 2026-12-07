using System.Globalization;

static class Helpers
{
    public static List<int> ReadInts(string path) =>
        File.ReadLines(path)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => int.Parse(l.Trim(), CultureInfo.InvariantCulture))
            .ToList();

    public static List<char> ReadChars(string path) =>
        File.ReadAllText(path)
            .Where(c => !char.IsWhiteSpace(c))
            .ToList();

    public static List<char> ReadAllChars(string path) =>
        File.ReadLines(path)
            .SelectMany(line => line.Where(c => !char.IsWhiteSpace(c)))
            .ToList();

    public static List<List<char>> ReadCharLines(string path) =>
        File.ReadLines(path)
            .Select(line => line.Where(c => !char.IsWhiteSpace(c)).ToList())
            .ToList();

    public static bool[][] ReadGrid(string path) =>
        File.ReadLines(path)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(line => line.Select(c => c switch
            {
                '#' => true,
                '.' => false,
                _ => throw new FormatException($"Unexpected character '{c}'")
            }).ToArray())
            .ToArray();

    public static List<string> ReadLines(string path) =>
        File.ReadLines(path)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Trim())
            .ToList();
}