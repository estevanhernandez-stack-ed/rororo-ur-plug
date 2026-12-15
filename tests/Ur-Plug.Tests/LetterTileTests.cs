using Labs626.UrPlug.Catalog;

namespace Labs626.UrPlug.Tests;

public class LetterTileTests
{
    [Theory]
    [InlineData("RoRoRo Ur Task", "T")]
    [InlineData("RoRoRo Ur MCP", "M")]
    [InlineData("RoRoRo Ur OCR", "O")]
    [InlineData("rororo ur afk", "A")]
    [InlineData("Ur Score", "S")]
    [InlineData("Ur", "?")]
    [InlineData("", "?")]
    [InlineData("RoRoRo ", "?")]
    [InlineData("RoRoRo Ur ", "?")]
    [InlineData("  Pet Tool", "P")]
    [InlineData("RoRoRo 9 Lives", "9")]
    [InlineData("--- !!!", "?")]
    [InlineData("Urban", "U")]
    public void The_first_letter_or_digit_after_the_prefixes(string name, string expected)
    {
        Assert.Equal(expected, LetterTile.LetterFor(name));
    }
}
