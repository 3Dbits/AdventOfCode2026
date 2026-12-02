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
}