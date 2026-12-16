using System.Windows.Media;
using System.Windows.Media.Imaging;
using Labs626.UrPlug.Theming;

namespace Labs626.UrPlug.UI;

/// <summary>
/// Repaints a plugin-family icon in RoRoRo's active theme. Every Ur plugin icon is a navy tile with an
/// isometric slab and a white glyph, but the exact colours differ per plugin, so the roles are read from
/// each icon's own pixels and never from fixed hex values.
/// <para>
/// Each role colour carries a shift: how far its palette slot has moved from RoRoRo's Brand value. The
/// tile follows Bg, the face follows RowBg, a cyan or teal side follows Cyan, a magenta side follows
/// Magenta (a darker shade moves by the same lightness ratio), and the glyph stays. A pixel takes the
/// shift of the nearest pair of roles, interpolated by its position between them, so anti-aliased edges
/// move with both neighbours. Under the Brand palette every shift is zero and the image comes back as it
/// went in. An icon that is not in the family comes back as the same object.
/// </para>
/// </summary>
public static class IconRecolor
{
    private const double FamilyTileShare = 0.40;
    private const double RoleShare = 0.005;
    private const double MaxDistance = 48;
    private const int OpaqueAlpha = 250;

    private enum Kind { Tile, Face, Glyph, Cyan, Magenta }

    private readonly record struct Role(int R, int G, int B, Kind Kind);

    /// <summary>The image in the palette's colours. The same object when it is not a family icon or not a bitmap.</summary>
    public static ImageSource Recolor(ImageSource source, HostPalette palette)
    {
        if (source is not BitmapSource bitmap) return source;
        try
        {
            var converted = bitmap.Format == PixelFormats.Bgra32 ? bitmap : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
            var width = converted.PixelWidth;
            var height = converted.PixelHeight;
            var stride = width * 4;
            var pixels = new byte[stride * height];
            converted.CopyPixels(pixels, stride, 0);

            var output = RecolorPixels(pixels, palette);
            if (output is null) return source;

            var result = BitmapSource.Create(width, height, bitmap.DpiX, bitmap.DpiY, PixelFormats.Bgra32, null, output, stride);
            result.Freeze();
            return result;
        }
        catch
        {
            return source;
        }
    }

    /// <summary>Whether the image has the family's shape. Tests read this.</summary>
    public static bool IsFamily(ImageSource source)
    {
        if (source is not BitmapSource bitmap) return false;
        var converted = bitmap.Format == PixelFormats.Bgra32 ? bitmap : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        return FindRoles(pixels) is not null;
    }

    /// <summary>The icon's own cyan, teal and magenta side colours. Tests read this.</summary>
    internal static IReadOnlyList<(int R, int G, int B)> SideColours(ImageSource source)
    {
        var bitmap = (BitmapSource)source;
        var converted = bitmap.Format == PixelFormats.Bgra32 ? bitmap : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        return (FindRoles(pixels) ?? [])
            .Where(r => r.Kind is Kind.Cyan or Kind.Magenta).Select(r => (r.R, r.G, r.B)).ToList();
    }

    /// <summary>Recoloured BGRA32 pixels, or null when the pixels are not a family icon. Alpha is never touched.</summary>
    internal static byte[]? RecolorPixels(byte[] bgra, HostPalette palette)
    {
        var roles = FindRoles(bgra);
        if (roles is null) return null;

        var shifts = roles.Select(r => ShiftFor(r, palette)).ToArray();
        var hueShifts = new HueShifts(palette);
        var output = (byte[])bgra.Clone();
        var cache = new Dictionary<int, (double R, double G, double B)>();

        for (var i = 0; i < bgra.Length; i += 4)
        {
            if (bgra[i + 3] == 0) continue;
            int b = bgra[i], g = bgra[i + 1], r = bgra[i + 2];
            var key = r << 16 | g << 8 | b;
            if (!cache.TryGetValue(key, out var shift))
            {
                shift = ShiftAt(r, g, b, roles, shifts, hueShifts);
                cache[key] = shift;
            }

            output[i] = Clamp(b + shift.B);
            output[i + 1] = Clamp(g + shift.G);
            output[i + 2] = Clamp(r + shift.R);
        }

        return output;
    }

    private static (double R, double G, double B) ShiftAt(int r, int g, int b, Role[] roles, (double R, double G, double B)[] shifts, HueShifts hueShifts)
    {
        for (var i = 0; i < roles.Length; i++)
        {
            if (roles[i].R == r && roles[i].G == g && roles[i].B == b) return shifts[i];
        }

        // The bright rim round the top face and the accents inside the glyph are saturated cyan, magenta or
        // the purple between them, and are not role colours. They follow the palette by hue.
        if (hueShifts.For(r, g, b) is { } byHue) return byHue;

        var best = double.MaxValue;
        var bestShift = (R: 0.0, G: 0.0, B: 0.0);
        for (var i = 0; i < roles.Length; i++)
        {
            for (var j = i + 1; j < roles.Length; j++)
            {
                var (distance, t) = DistanceToSegment(r, g, b, roles[i], roles[j]);
                if (distance >= best) continue;
                best = distance;
                bestShift = (
                    shifts[i].R + (shifts[j].R - shifts[i].R) * t,
                    shifts[i].G + (shifts[j].G - shifts[i].G) * t,
                    shifts[i].B + (shifts[j].B - shifts[i].B) * t);
            }
        }

        // Far from every pair of roles: not part of the drawing's palette, so leave it alone.
        return best > MaxDistance ? (0, 0, 0) : bestShift;
    }

    /// <summary>
    /// Shifts for any saturated pixel by hue: cyan and teal follow Cyan, magenta follows Magenta, the
    /// purple between them blends the two by hue position, and a light pixel fades out so the glyph's
    /// anti-aliased edge stays near-white. Brand shifts are zero, so Brand in is Brand out.
    /// </summary>
    private sealed class HueShifts(HostPalette palette)
    {
        private const double CyanEnd = 215, MagentaStart = 295, SaturationFloor = 0.45;
        private readonly HostPalette _brand = HostPalette.Brand;

        public (double R, double G, double B)? For(int r, int g, int b)
        {
            var (h, s, l) = Hsl(r << 16 | g << 8 | b);
            if (s < SaturationFloor || l <= 0.2 || l >= 0.9 || h < 150 || h > 360) return null;

            var cyan = Scaled(palette.Cyan, _brand.Cyan, r, g, b);
            var magenta = Scaled(palette.Magenta, _brand.Magenta, r, g, b);
            var w = h <= CyanEnd ? 0 : h >= MagentaStart ? 1 : (h - CyanEnd) / (MagentaStart - CyanEnd);
            var fade = l <= 0.7 ? 1 : (0.9 - l) / 0.2;
            return (
                (cyan.R + (magenta.R - cyan.R) * w) * fade,
                (cyan.G + (magenta.G - cyan.G) * w) * fade,
                (cyan.B + (magenta.B - cyan.B) * w) * fade);
        }

        private static (double R, double G, double B) Scaled(string to, string from, int r, int g, int b)
        {
            var (br, bg, bb) = Parse(from);
            var k = Math.Clamp(Luma(r, g, b) / Luma(br, bg, bb), 0.2, 1.2);
            return Difference(to, from, k);
        }
    }

    private static (double Distance, double T) DistanceToSegment(int r, int g, int b, Role a, Role c)
    {
        double dr = c.R - a.R, dg = c.G - a.G, db = c.B - a.B;
        var length2 = dr * dr + dg * dg + db * db;
        var t = length2 == 0 ? 0 : ((r - a.R) * dr + (g - a.G) * dg + (b - a.B) * db) / length2;
        t = Math.Clamp(t, 0, 1);
        double er = r - (a.R + dr * t), eg = g - (a.G + dg * t), eb = b - (a.B + db * t);
        return (Math.Sqrt(er * er + eg * eg + eb * eb), t);
    }

    private static (double R, double G, double B) ShiftFor(Role role, HostPalette palette)
    {
        var brand = HostPalette.Brand;
        switch (role.Kind)
        {
            case Kind.Tile: return Difference(palette.Bg, brand.Bg, 1);
            case Kind.Face: return Difference(palette.RowBg, brand.RowBg, 1);
            case Kind.Cyan: return Difference(palette.Cyan, brand.Cyan, Ratio(role, brand.Cyan));
            case Kind.Magenta: return Difference(palette.Magenta, brand.Magenta, Ratio(role, brand.Magenta));
            default: return (0, 0, 0);
        }
    }

    /// <summary>How much darker or lighter the role is than RoRoRo's slot, so a shade moves as a shade.</summary>
    private static double Ratio(Role role, string brandHex)
    {
        var (r, g, b) = Parse(brandHex);
        return Math.Clamp(Luma(role.R, role.G, role.B) / Luma(r, g, b), 0.2, 1.2);
    }

    private static (double R, double G, double B) Difference(string to, string from, double scale)
    {
        var (tr, tg, tb) = Parse(to);
        var (fr, fg, fb) = Parse(from);
        return ((tr - fr) * scale, (tg - fg) * scale, (tb - fb) * scale);
    }

    /// <summary>The icon's role colours, or null when it is not in the family (no tile, or no side).</summary>
    private static Role[]? FindRoles(byte[] bgra)
    {
        var counts = new Dictionary<int, int>();
        var opaque = 0;
        for (var i = 0; i < bgra.Length; i += 4)
        {
            if (bgra[i + 3] < OpaqueAlpha) continue;
            opaque++;
            var key = bgra[i + 2] << 16 | bgra[i + 1] << 8 | bgra[i];
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }

        if (opaque == 0) return null;

        var ordered = counts.OrderByDescending(p => p.Value).ToList();
        var tileKey = ordered.Where(p => IsTileColour(p.Key)).Select(p => (int?)p.Key).FirstOrDefault();
        if (tileKey is null || counts[tileKey.Value] < opaque * FamilyTileShare) return null;

        var roles = new List<Role> { ToRole(tileKey.Value, Kind.Tile) };
        var sides = 0;
        foreach (var (key, count) in ordered)
        {
            if (key == tileKey || count < opaque * RoleShare) continue;
            var kind = Classify(key);
            if (kind is null) continue;
            if (kind is Kind.Cyan or Kind.Magenta) sides++;
            roles.Add(ToRole(key, kind.Value));
        }

        return sides == 0 ? null : roles.ToArray();
    }

    private static Role ToRole(int key, Kind kind) => new(key >> 16 & 0xFF, key >> 8 & 0xFF, key & 0xFF, kind);

    private static bool IsTileColour(int key)
    {
        var (h, s, l) = Hsl(key);
        return l < 0.30 && s > 0.15 && h is >= 190 and <= 250;
    }

    private static Kind? Classify(int key)
    {
        var (h, s, l) = Hsl(key);
        if (l > 0.75 && s < 0.6) return Kind.Glyph;
        if (s > 0.5 && l is > 0.25 and < 0.85)
        {
            if (h is >= 150 and <= 215) return Kind.Cyan;
            if (h is >= 300 and <= 350) return Kind.Magenta;
        }
        if (l < 0.35 && s < 0.6 && h is >= 190 and <= 250) return Kind.Face;
        return null;
    }

    private static (double H, double S, double L) Hsl(int key)
    {
        double r = (key >> 16 & 0xFF) / 255.0, g = (key >> 8 & 0xFF) / 255.0, b = (key & 0xFF) / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var l = (max + min) / 2;
        if (max == min) return (0, 0, l);
        var d = max - min;
        var s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
        double h;
        if (max == r) h = (g - b) / d + (g < b ? 6 : 0);
        else if (max == g) h = (b - r) / d + 2;
        else h = (r - g) / d + 4;
        return (h * 60, s, l);
    }

    private static double Luma(int r, int g, int b) => 0.2126 * r + 0.7152 * g + 0.0722 * b;

    private static byte Clamp(double v) => (byte)Math.Clamp((int)Math.Round(v), 0, 255);

    private static (int R, int G, int B) Parse(string hex) => (
        Convert.ToInt32(hex.Substring(1, 2), 16),
        Convert.ToInt32(hex.Substring(3, 2), 16),
        Convert.ToInt32(hex.Substring(5, 2), 16));
}
