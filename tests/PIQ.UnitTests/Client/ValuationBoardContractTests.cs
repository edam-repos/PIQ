using PIQ.Application.Analytics;

namespace PIQ.UnitTests.Client;

/// <summary>
/// Pins <c>WAVE-4.11</c> (<c>WI-0262</c>): the client binds the board the API serves, cell for cell — a number or its named
/// absence — and the client's contracts carry exactly the server's fields.
/// </summary>
public sealed class ValuationBoardContractTests
{
    [Fact]
    public void TheClientCarriesEveryFieldTheServerServes()
    {
        AssertSameShape(typeof(PIQ.Client.Shared.BoardCell), typeof(PIQ.Application.Analytics.BoardCell));
        AssertSameShape(typeof(PIQ.Client.Shared.ValuationBoardTier), typeof(PIQ.Application.Analytics.ValuationBoardTier));
        AssertSameShape(typeof(PIQ.Client.Shared.ValuationBoardTechnical), typeof(PIQ.Application.Analytics.ValuationBoardTechnical));
        AssertSameShape(typeof(PIQ.Client.Shared.ValuationBoardRow), typeof(PIQ.Application.Analytics.ValuationBoardRow));
        AssertSameShape(typeof(PIQ.Client.Shared.ValuationBoardRead), typeof(ValuationBoardRead));
    }

    private static void AssertSameShape(Type client, Type server)
    {
        var clientNames = client.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Select(property => property.Name.ToLowerInvariant())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        var serverNames = server.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Select(property => property.Name.ToLowerInvariant())
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(serverNames, clientNames);
    }
}
