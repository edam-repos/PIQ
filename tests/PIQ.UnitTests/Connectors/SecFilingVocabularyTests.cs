using PIQ.Domain.Connectors;

namespace PIQ.UnitTests.Connectors;

/// <summary>
/// Pins the filing vocabulary (<c>WAVE-3.49</c>, <c>WI-0230</c>): a form and its items are translated into words a reader can use, and an
/// unknown form or item is left alone rather than given an invented meaning.
/// </summary>
public sealed class SecFilingVocabularyTests
{
    [Fact]
    public void AFormSaysWhatItIs()
    {
        Assert.Equal("Current report (material event)", SecFilingVocabulary.FormLabel("8-K"));
        Assert.Equal("Annual report", SecFilingVocabulary.FormLabel("10-K"));
        Assert.Equal("Quarterly report", SecFilingVocabulary.FormLabel("10-Q"));
        Assert.Equal("Insider transaction", SecFilingVocabulary.FormLabel("4"));
        Assert.Null(SecFilingVocabulary.FormLabel("XX-99"));
        Assert.Null(SecFilingVocabulary.FormLabel(null));
    }

    [Fact]
    public void AnItemSaysWhatItCovers()
    {
        Assert.Equal("Results of operations and financial condition", SecFilingVocabulary.ItemLabel("2.02"));
        Assert.Equal("Departure or appointment of directors or officers", SecFilingVocabulary.ItemLabel("5.02"));
        Assert.Equal("Financial statements and exhibits", SecFilingVocabulary.ItemLabel("9.01"));
        Assert.Null(SecFilingVocabulary.ItemLabel("99.99"));
    }

    [Fact]
    public void AnItemListIsSplitAndTrimmed()
    {
        Assert.Equal(["2.02", "9.01"], SecFilingVocabulary.SplitItems("2.02, 9.01"));
        Assert.Equal(["8.01"], SecFilingVocabulary.SplitItems(" 8.01 "));
        Assert.Empty(SecFilingVocabulary.SplitItems(null));
        Assert.Empty(SecFilingVocabulary.SplitItems("   "));
    }
}
