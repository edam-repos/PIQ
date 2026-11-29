using PIQ.Client.Shared;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins the one-word account label the top banner shows (<c>WAVE-3.15</c>, <c>DEC-139</c>).
/// </summary>
public sealed class PiqDisplayNameTests
{
    [Theory]
    [InlineData("Development Analyst", "Analyst")]
    [InlineData("Development PM", "PM")]
    [InlineData("Development Admin", "Admin")]
    [InlineData("Analyst", "Analyst")]
    [InlineData("Jane Doe", "Jane")]
    [InlineData("  ", "Account")]
    [InlineData(null, "Account")]
    public void TheBannerShowsOneShortWord(string? displayName, string expected) =>
        Assert.Equal(expected, PiqDisplayName.Short(displayName));
}
