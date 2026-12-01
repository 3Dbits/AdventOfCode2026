using System.Globalization;

static class Helpers
{
    public static List<int> ReadInts(string path) =>
        File.ReadLines(path)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => int.Parse(l.Trim(), CultureInfo.InvariantCulture))
            .ToList();
}