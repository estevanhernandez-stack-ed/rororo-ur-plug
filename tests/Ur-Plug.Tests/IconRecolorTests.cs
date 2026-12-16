using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Labs626.UrPlug.Theming;
using Labs626.UrPlug.UI;
using Xunit.Abstractions;

namespace Labs626.UrPlug.Tests;

public class IconRecolorTests(ITestOutputHelper output)
{
    public static TheoryData<string> Family => new() { "ur-task", "ur-ocr", "ur-afk", "ur-mcp", "ur-plug" };

    // Tolerance under Brand: mean per-channel delta under 6, 99th percentile of the per-pixel worst channel under 24.
    private const double BrandMeanLimit = 6;
    private const int BrandP99Limit = 24;

    private static readonly HostPalette Other = HostPalette.Brand with
    {
        Bg = "#2A0A0A", RowBg = "#3A1414", Cyan = "#FFB000", Magenta = "#00C853",
    };

    private static BitmapSource Load(string name)
        => (BitmapSource)IconDecoder.Decode(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "icons", name + ".png")))!;

    private static byte[] Pixels(ImageSource source)
    {
        var bitmap = (BitmapSource)source;
        var converted = bitmap.Format == PixelFormats.Bgra32 ? bitmap : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[converted.PixelWidth * converted.PixelHeight * 4];
        converted.CopyPixels(pixels, converted.PixelWidth * 4, 0);
        return pixels;
    }

    private static BitmapSource NonFamily()
    {
        const int size = 64;
        var pixels = new byte[size * size * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var yellow = (i / 4 % size) > size / 2;
            pixels[i] = 20;                           // B
            pixels[i + 1] = (byte)(yellow ? 220 : 160); // G
            pixels[i + 2] = (byte)(yellow ? 230 : 40);  // R
            pixels[i + 3] = 255;
        }
        var image = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        image.Freeze();
        return image;
    }

    [Theory]
    [MemberData(nameof(Family))]
    public void Each_family_icon_is_recognised(string name) => Assert.True(IconRecolor.IsFamily(Load(name)));

    [Fact]
    public void A_non_family_image_comes_back_pixel_identical()
    {
        var image = NonFamily();
        Assert.False(IconRecolor.IsFamily(image));
        var result = IconRecolor.Recolor(image, Other);
        Assert.Same(image, result);
        Assert.Equal(Pixels(image), Pixels(result));
    }

    [Theory]
    [MemberData(nameof(Family))]
    public void Under_Brand_the_output_matches_the_input(string name)
    {
        var input = Load(name);
        var before = Pixels(input);
        var after = Pixels(IconRecolor.Recolor(input, HostPalette.Brand));

        var worst = new List<int>();
        double sum = 0;
        long channels = 0;
        for (var i = 0; i < before.Length; i += 4)
        {
            if (before[i + 3] < 250) continue;
            var max = 0;
            for (var c = 0; c < 3; c++)
            {
                var d = Math.Abs(before[i + c] - after[i + c]);
                sum += d;
                channels++;
                max = Math.Max(max, d);
            }
            worst.Add(max);
        }

        worst.Sort();
        var mean = sum / channels;
        var p99 = worst[(int)(worst.Count * 0.99)];
        output.WriteLine($"{name}: mean per-channel delta {mean:F3}, p99 of worst channel {p99}, max {worst[^1]}");
        Assert.True(mean < BrandMeanLimit, $"mean {mean}");
        Assert.True(p99 < BrandP99Limit, $"p99 {p99}");
    }

    [Theory]
    [MemberData(nameof(Family))]
    public void Under_a_different_palette_the_tile_moves_and_the_glyph_stays(string name)
    {
        var input = Load(name);
        var before = Pixels(input);
        var after = Pixels(IconRecolor.Recolor(input, Other));

        // The tile is the corner-adjacent pixel at (8,128): well inside the rounded tile, left of the slab.
        var at = (128 * input.PixelWidth + 8) * 4;
        Assert.Equal(255, before[at + 3]);
        Assert.InRange(after[at + 2], 0x2A - 6, 0x2A + 6);
        Assert.InRange(after[at + 1], 0x0A - 6, 0x0A + 6);
        Assert.InRange(after[at], 0x0A - 6, 0x0A + 6);

        var glyph = 0;
        var moved = 0;
        for (var i = 0; i < before.Length; i += 4)
        {
            if (before[i + 3] < 250) continue;
            if (before[i] >= 0xDC && before[i + 1] >= 0xDC && before[i + 2] >= 0xDC)
            {
                glyph++;
                for (var c = 0; c < 3; c++) Assert.InRange(after[i + c], before[i + c] - 8, 255);
            }
            if (before[i] != after[i] || before[i + 1] != after[i + 1] || before[i + 2] != after[i + 2]) moved++;
        }

        Assert.True(glyph > 100, "fixture has a glyph");
        Assert.True(moved > before.Length / 4 / 2, "most of the icon repainted");
    }

    // Under another palette no pixel may stay a brand accent. Zero is not reachable in principle: an
    // anti-aliased pixel between a recoloured side and the white glyph can land near an accent by chance,
    // so the bound is under 0.2% of opaque pixels. Measured on the five fixtures it is 0 or close to it.
    [Theory]
    [MemberData(nameof(Family))]
    public void Under_a_different_palette_no_brand_accent_is_left(string name)
    {
        var input = Load(name);
        var accents = new List<(int R, int G, int B)> { (0x17, 0xD4, 0xFA), (0x12, 0xA0, 0xC4), (0xF2, 0x2F, 0x89), (0xB8, 0x1F, 0x66) };
        accents.AddRange(IconRecolor.SideColours(input));

        var after = Pixels(IconRecolor.Recolor(input, Other));
        var before = Pixels(input);
        var opaque = 0;
        var left = 0;
        for (var i = 0; i < after.Length; i += 4)
        {
            if (before[i + 3] < 250) continue;
            opaque++;
            foreach (var (r, g, b) in accents)
            {
                double dr = after[i + 2] - r, dg = after[i + 1] - g, db = after[i] - b;
                if (dr * dr + dg * dg + db * db <= 60 * 60) { left++; break; }
            }
        }

        output.WriteLine($"{name}: {left} of {opaque} opaque pixels left within 60 of a brand accent");
        Assert.True(left <= opaque * 0.002, $"{left} of {opaque}");
    }

    [Theory]
    [MemberData(nameof(Family))]
    public void Alpha_is_unchanged_everywhere(string name)
    {
        var input = Load(name);
        var before = Pixels(input);
        foreach (var palette in new[] { HostPalette.Brand, Other })
        {
            var after = Pixels(IconRecolor.Recolor(input, palette));
            for (var i = 3; i < before.Length; i += 4) Assert.Equal(before[i], after[i]);
        }
    }

    [Fact]
    public void The_result_is_frozen_so_any_thread_may_hold_it()
        => Assert.True(IconRecolor.Recolor(Load("ur-plug"), Other).IsFrozen);

    [Fact]
    public void A_source_that_is_not_a_bitmap_comes_back_unchanged()
    {
        var drawing = new DrawingImage();
        Assert.Same(drawing, IconRecolor.Recolor(drawing, Other));
    }

    [Fact]
    public async Task The_store_repaints_its_cards_when_the_palette_changes()
    {
        var original = Load("ur-plug");
        var model = new StoreViewModel(new FakeHost(), new System.Net.Http.HttpClient(), f => f(), _ => null);
        var card = new CardViewModel(new Labs626.UrPlug.Catalog.CatalogEntry("a.one", "One", "", "", "1.0.0", new Uri("https://example.test/a/"), "https://example.test/a/", null), _ => Task.CompletedTask, _ => true) { OriginalIcon = original };
        model.Cards.Add(card);

        await model.ApplyPaletteAsync(Other);

        Assert.NotNull(card.Icon);
        Assert.NotEqual(Pixels(original), Pixels(card.Icon!));
        Assert.Same(original, card.OriginalIcon);
    }

    /// <summary>Opt-in: URPLUG_ICON_PREVIEW=&lt;folder&gt; writes each fixture under Brand and under another palette, plus a sheet.</summary>
    [Fact]
    public void Preview_writes_the_recoloured_icons_when_asked()
    {
        var folder = Environment.GetEnvironmentVariable("URPLUG_ICON_PREVIEW");
        if (string.IsNullOrWhiteSpace(folder)) return;
        Directory.CreateDirectory(folder);

        var names = new[] { "ur-task", "ur-ocr", "ur-afk", "ur-mcp", "ur-plug" };
        const int cell = 256;
        var sheetW = cell * 3;
        var sheetH = cell * names.Length;
        var sheet = new byte[sheetW * sheetH * 4];
        for (var row = 0; row < names.Length; row++)
        {
            var original = Load(names[row]);
            var brand = IconRecolor.Recolor(original, HostPalette.Brand);
            var other = IconRecolor.Recolor(original, Other);
            Save(Path.Combine(folder, names[row] + ".brand.png"), brand);
            Save(Path.Combine(folder, names[row] + ".other.png"), other);
            var variants = new[] { original, brand, other };
            for (var col = 0; col < 3; col++)
            {
                var px = Pixels(variants[col]);
                for (var y = 0; y < cell; y++)
                {
                    Array.Copy(px, y * cell * 4, sheet, ((row * cell + y) * sheetW + col * cell) * 4, cell * 4);
                }
            }
        }

        var image = BitmapSource.Create(sheetW, sheetH, 96, 96, PixelFormats.Bgra32, null, sheet, sheetW * 4);
        image.Freeze();
        Save(Path.Combine(folder, "sheet.png"), image);
    }

    private static void Save(string path, ImageSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create((BitmapSource)image));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
