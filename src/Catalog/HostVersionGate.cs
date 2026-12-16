namespace Labs626.UrPlug.Catalog;

/// <summary>
/// Compares a catalog row's minimum host version with the connected host's. Versions take 2 to 4 numeric parts.
/// A missing or unparsable value on either side gates nothing.
/// </summary>
public static class HostVersionGate
{
    /// <summary>"Needs RoRoRo 1.46 or newer. You have 1.45." when the host is older; empty otherwise.</summary>
    public static string Line(string? minHostVersion, string? hostVersion)
    {
        if (!TryParse(minHostVersion, out var min) || !TryParse(hostVersion, out var host)) return "";
        if (Compare(host, min) >= 0) return "";
        return $"Needs RoRoRo {Display(min)} or newer. You have {Display(host)}.";
    }

    private static bool TryParse(string? text, out int[] parts)
    {
        parts = Array.Empty<int>();
        if (string.IsNullOrWhiteSpace(text)) return false;
        var pieces = text.Trim().Split('.');
        if (pieces.Length is < 2 or > 4) return false;
        var result = new int[4];
        for (var i = 0; i < pieces.Length; i++)
        {
            var piece = pieces[i];
            if (piece.Length == 0 || !piece.All(char.IsAsciiDigit) || !int.TryParse(piece, out result[i])) return false;
        }
        parts = result;
        return true;
    }

    private static int Compare(int[] a, int[] b)
    {
        for (var i = 0; i < 4; i++)
        {
            if (a[i] != b[i]) return a[i] < b[i] ? -1 : 1;
        }
        return 0;
    }

    /// <summary>Drops trailing zero parts, keeping at least two: 1.46.0.0 shows as 1.46.</summary>
    private static string Display(int[] parts)
    {
        var count = 4;
        while (count > 2 && parts[count - 1] == 0) count--;
        return string.Join('.', parts.Take(count));
    }
}
