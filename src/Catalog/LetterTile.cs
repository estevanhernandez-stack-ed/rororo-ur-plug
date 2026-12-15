namespace Labs626.UrPlug.Catalog;

public static class LetterTile
{
    public static string LetterFor(string name)
    {
        var s = (name ?? "").TrimStart();
        s = StripWord(s, "RoRoRo");
        s = StripWord(s, "Ur");
        foreach (var ch in s)
        {
            if (char.IsLetterOrDigit(ch)) return char.ToUpperInvariant(ch).ToString();
        }
        return "?";
    }

    // Strips a leading whole word: "Ur Task" and a bare "Ur" lose it, "Urban" keeps it.
    private static string StripWord(string s, string word)
    {
        if (!s.StartsWith(word, StringComparison.OrdinalIgnoreCase)) return s;
        if (s.Length == word.Length) return "";
        return s[word.Length] == ' ' ? s[(word.Length + 1)..] : s;
    }
}
