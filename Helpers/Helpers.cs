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
}